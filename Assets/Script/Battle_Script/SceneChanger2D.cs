using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class SceneChanger2D : MonoBehaviour
{
    public string nextSceneName;

    [SerializeField] private VideoClip preTransitionVideo;
    [SerializeField] private Collider2D clickChaseTarget;
    [SerializeField] private QuizManager quizBeforeClick;

    [SerializeField] private bool triggerFromItems;
    [SerializeField, Range(0f, 1f)] private float minimumCollectedFraction = 0.3f;

    [SerializeField, Min(1)] private int requiredNpcConversations = 2;

    private bool isTransitioning;
    private int totalPickups;
    private NPCdiacs[] conversations = System.Array.Empty<NPCdiacs>();
    private int collectedCount;
    private int triggerAtCount;
    private ItemPickup replayPickup;
    private ItemPickup[] pickups = System.Array.Empty<ItemPickup>();
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    internal bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (!triggerFromItems) return;

        GameObject[] roots = gameObject.scene.GetRootGameObjects();
        conversations = roots.SelectMany(root => root.GetComponentsInChildren<NPCdiacs>(true)).ToArray();
        pickups = roots
            .SelectMany(root => root.GetComponentsInChildren<ItemPickup>(true))
            .Where(pickup => pickup.item != null && pickup.amount > 0 && !string.IsNullOrEmpty(pickup.uniqueId))
            .ToArray();

        totalPickups = pickups.Length;
        if (totalPickups == 0) return;

        foreach (ItemPickup pickup in pickups)
            pickup.ChaseTrigger = this;

        collectedCount = pickups.Count(pickup => Inventory.HasCollected(pickup.uniqueId));
        if (collectedCount == pickups.Length)
        {
            // A completed map can still be replayed without granting duplicate items.
            ItemPickup[] visiblePickups = pickups.Where(pickup => pickup.gameObject.activeSelf).ToArray();
            if (visiblePickups.Length > 0)
                replayPickup = visiblePickups[Random.Range(0, visiblePickups.Length)];
            return;
        }

        int minimumCount = Mathf.CeilToInt(pickups.Length * minimumCollectedFraction);
        int firstEligibleCount = Mathf.Max(minimumCount, collectedCount + 1);
        // Roll a pickup position so even the last remaining item can start the chase.
        triggerAtCount = Random.Range(firstEligibleCount, pickups.Length + 1);
    }

    private void Update()
    {
        if ((!triggerFromItems && clickChaseTarget == null) || isTransitioning || !Input.GetMouseButtonDown(0) ||
            PauseController.IsGamePaused || PauseController.LastPauseChangeFrame == Time.frameCount ||
            TutorialPanelClickToClose.BlocksPointerInputThisFrame)
            return;

        Camera camera = Camera.main;
        if (camera == null) return;

        Vector2 pointer = Input.mousePosition;
        if (IsOverInteractiveUi(pointer)) return;

        if (clickChaseTarget != null)
        {
            if (!clickChaseTarget.OverlapPoint(camera.ScreenToWorldPoint(pointer))) return;

            if (quizBeforeClick != null && !quizBeforeClick.HasCompletedQuiz)
            {
                ItemToast.Show("Finish the quiz before checking the coins.");
                return;
            }

            ItemToast.Show("Boss spotted! Get ready to run!");
            StartChase();
            return;
        }

        // Resolve against the visible pickups instead of the first physics collider under the cursor.
        ItemPickup selected = null;
        float bestDistance = float.PositiveInfinity;
        foreach (ItemPickup pickup in pickups)
        {
            if (pickup == null || !pickup.isActiveAndEnabled ||
                !pickup.TryGetClickDistance(camera, pointer, out float distance) || distance >= bestDistance)
                continue;

            selected = pickup;
            bestDistance = distance;
        }

        if (selected != null) selected.Collect();
    }

    private bool IsOverInteractiveUi(Vector2 pointer)
    {
        EventSystem events = EventSystem.current;
        if (events == null) return false;

        uiHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = pointer }, uiHits);
        foreach (RaycastResult hit in uiHits)
        {
            if (!(hit.module is GraphicRaycaster)) continue;
            if (hit.gameObject.GetComponentInParent<Selectable>() != null ||
                ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != null)
                return true;
        }

        return false;
    }

    private void OnEnable()
    {
        if (triggerFromItems) NPCdiacs.DialogueFinished += OnDialogueFinished;
    }

    private void OnDisable()
    {
        NPCdiacs.DialogueFinished -= OnDialogueFinished;
    }

    private int ConversationsRemaining =>
        Mathf.Max(0, requiredNpcConversations - conversations.Count(npc => npc != null && npc.HasFinishedDialogue));

    internal bool IsReplayPickup(ItemPickup pickup) => pickup == replayPickup;

    internal string GetConversationHint()
    {
        int remaining = ConversationsRemaining;
        return remaining == 1 ? "Talk to one more NPC to find the boss." :
            $"Talk to {remaining} more NPCs to find the boss.";
    }

    internal bool OnItemCollected(ItemPickup pickup)
    {
        if (isTransitioning) return false;
        if (pickup != replayPickup && ++collectedCount < triggerAtCount) return false;
        if (ConversationsRemaining > 0)
        {
            if (pickup != replayPickup && collectedCount == totalPickups)
                ItemToast.Show(GetConversationHint());
            return false;
        }

        StartChase();
        return true;
    }

    private void OnDialogueFinished(NPCdiacs npc)
    {
        // If the last pickup was found first, finish its pending encounter after the dialogue.
        if (!isTransitioning && replayPickup == null && totalPickups > 0 &&
            collectedCount == totalPickups && npc.gameObject.scene == gameObject.scene &&
            ConversationsRemaining == 0)
        {
            ItemToast.Show("Boss spotted! Get ready to run!");
            StartChase();
        }
    }

    private void StartChase()
    {
        isTransitioning = true;
        StartCoroutine(PlayCutsceneThenLoad(new WaitForSecondsRealtime(0.9f)));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerFromItems || clickChaseTarget != null || isTransitioning || !other.CompareTag("Player")) return;

        isTransitioning = true;
        if (preTransitionVideo == null)
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        StartCoroutine(PlayCutsceneThenLoad());
    }

    private IEnumerator PlayCutsceneThenLoad(WaitForSecondsRealtime delay = null)
    {
        if (delay != null) yield return delay;

        if (preTransitionVideo != null)
        {
            SceneBackgroundMusicFallback fallback = FindAnyObjectByType<SceneBackgroundMusicFallback>();
            yield return ChaseGameManager.PlayCutscene(new[] { preTransitionVideo }, fallback);
        }

        if (triggerFromItems || clickChaseTarget != null) PauseController.SetPause(false);
        SceneManager.LoadScene(nextSceneName);
    }
}
