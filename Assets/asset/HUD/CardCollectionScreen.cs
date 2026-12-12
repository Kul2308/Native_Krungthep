using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Card collection screen: same behaviour as InventoryScreen
// (open button / key, click outside or Esc to close, pauses the game),
// but shows cards through CardGrid.
//
// IMPORTANT: put this script on an Empty object that is always active,
// NOT on the CardPanel itself (same rule as InventoryScreen).
public class CardCollectionScreen : MonoBehaviour
{
    public GameObject panel;          // CardPanel
    public CardGrid grid;
    public CardViewer viewer;         // optional: big single-card view (click = next card)
    [Tooltip("With 1 card per page and no Viewer: clicking the card goes to the next card")]
    public bool clickCardGoesToNext = true;
    public Button openButton;         // the book button
    public Button closeButton;        // optional
    public KeyCode toggleKey = KeyCode.C;

    [Header("Fallback cards (used only when the collection is empty)")]
    public List<CollectedCard> testCards = new List<CollectedCard>();

    [Header("Other screens")]
    public InventoryScreen inventory; // closed automatically when this opens (optional)

    [Header("Close behaviour")]
    public bool closeOnClickOutside = true;
    [Tooltip("Optional: clicks inside THIS area don't close. Leave empty to use the whole CardPanel. " +
             "Set it to the card itself if CardPanel is bigger than the visible card.")]
    public RectTransform insideArea;
    public bool closeOnEscape = true;
    [Tooltip("Clicks inside these areas will not close the panel (e.g. the book button)")]
    public RectTransform[] ignoreAreas;

    List<CollectedCard> shown = new List<CollectedCard>();
    bool open;
    int openFrame = -1;
    Camera uiCam;
    RectTransform panelRect;

    void Awake()
    {
        if (panel == null)
        {
            Debug.LogError("CardCollectionScreen: Panel is empty. Drag CardPanel in.");
            return;
        }

        if (gameObject == panel || transform.IsChildOf(panel.transform))
        {
            Debug.LogError("CardCollectionScreen: this script is on (or under) the panel, so it gets " +
                           "disabled with it. Move it to a separate always-active Empty object.");
            return;
        }

        panelRect = panel.GetComponent<RectTransform>();

        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) uiCam = canvas.worldCamera;
        }

        panel.SetActive(false);

        if (openButton != null) openButton.onClick.AddListener(Toggle);
        if (closeButton != null && closeButton != openButton) closeButton.onClick.AddListener(Close);
    }

    void OnEnable()
    {
        SubscribeToCollection();
    }

    void SubscribeToCollection()
    {
        if (CardCollectionManager.Instance == null) return;
        CardCollectionManager.Instance.OnCollectionChanged -= RefreshOpenCollection;
        CardCollectionManager.Instance.OnCollectionChanged += RefreshOpenCollection;
    }

    void OnDisable()
    {
        if (CardCollectionManager.Instance != null)
            CardCollectionManager.Instance.OnCollectionChanged -= RefreshOpenCollection;
    }

    void RefreshOpenCollection()
    {
        if (!open || grid == null) return;
        shown = GetCards();
        grid.Show(shown, OnCardClicked);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) { Toggle(); return; }
        if (!open) return;

        // while the big card view is open it handles clicks / Esc itself
        if (viewer != null && viewer.IsOpen) return;

        if (closeOnEscape && Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }

        if (closeOnClickOutside && Input.GetMouseButtonDown(0))
        {
            if (Time.frameCount <= openFrame) return;
            if (IsOver(insideArea != null ? insideArea : panelRect)) return;
            if (IsOverIgnoredArea()) return;
            Close();
        }
    }

    bool IsOver(RectTransform r)
    {
        return r != null && r.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(r, Input.mousePosition, uiCam);
    }

    bool IsOverIgnoredArea()
    {
        if (ignoreAreas == null) return false;
        foreach (var r in ignoreAreas)
            if (IsOver(r)) return true;
        return false;
    }

    // Prefer the real card collection. Keep the inspector list as a useful
    // fallback while no cards have been unlocked yet.
    List<CollectedCard> GetCards()
    {
        if (CardCollectionManager.Instance != null)
        {
            List<CollectedCard> unlocked = new List<CollectedCard>();
            foreach (CardData data in CardCollectionManager.Instance.unlockedCards)
            {
                if (data == null || data.cardPrefab == null) continue;
                unlocked.Add(BuildDisplayCard(data));
            }

            return unlocked;
        }

        return new List<CollectedCard>(testCards);
    }

    CollectedCard BuildDisplayCard(CardData data)
    {
        GameObject prefab = data.cardPrefab;
        TMP_Text nameLabel = FindCardText(prefab, "Name");
        TMP_Text hpLabel = FindCardText(prefab, "HP");
        TMP_Text firstDescription = FindCardText(prefab, "native (2)");
        TMP_Text secondDescription = FindCardText(prefab, "native (3)");

        string description = "";
        if (firstDescription != null) description = firstDescription.text;
        if (secondDescription != null && !string.IsNullOrWhiteSpace(secondDescription.text))
            description = string.IsNullOrWhiteSpace(description)
                ? secondDescription.text
                : description + "\n" + secondDescription.text;

        int hp = 0;
        if (hpLabel != null)
        {
            string hpText = hpLabel.text.Replace("HP", "").Trim();
            int.TryParse(hpText, out hp);
        }

        Image artwork = FindCardImage(prefab, "MonsterImage");

        return new CollectedCard
        {
            cardName = nameLabel != null ? nameLabel.text : data.cardID,
            hp = hp,
            description = description,
            image = artwork != null ? artwork.sprite : null
        };
    }

    TMP_Text FindCardText(GameObject prefab, string childName)
    {
        foreach (TMP_Text text in prefab.GetComponentsInChildren<TMP_Text>(true))
            if (text.gameObject.name == childName)
                return text;
        return null;
    }

    Image FindCardImage(GameObject prefab, string childName)
    {
        foreach (Image image in prefab.GetComponentsInChildren<Image>(true))
            if (image.gameObject.name == childName)
                return image;
        return null;
    }

    // ---- 2) WHAT HAPPENS WHEN A CARD IS CLICKED ---------------------------
    // Opens the big view on that card; clicking there goes to the next card.
    void OnCardClicked(CollectedCard card)
    {
        if (card == null) return;

        if (viewer != null)
        {
            viewer.Open(shown, shown.IndexOf(card));
            return;
        }

        if (clickCardGoesToNext && grid != null)
            grid.NextPage();
    }

    public void Toggle()
    {
        if (open) Close(); else Open();
    }

    public void Open()
    {
        if (open) return;
        if (panel == null) { Debug.LogError("CardCollectionScreen: Panel is empty"); return; }
        if (grid == null) { Debug.LogError("CardCollectionScreen: Grid is empty (drag CardGrid in)"); return; }

        // close the bag first so the two screens never overlap
        if (inventory != null) inventory.Close();

        if (PauseController.IsGamePaused)
        {
            Debug.LogWarning("CardCollectionScreen: can't open, PauseController.IsGamePaused = true");
            return;
        }

        // The persistent collection manager may be created after this UI object.
        SubscribeToCollection();

        open = true;
        openFrame = Time.frameCount;
        panel.SetActive(true);
        shown = GetCards();
        grid.Show(shown, OnCardClicked);
        PauseController.SetPause(true);
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        if (viewer != null) viewer.Close();
        if (panel != null) panel.SetActive(false);
        PauseController.SetPause(false);
    }
}
