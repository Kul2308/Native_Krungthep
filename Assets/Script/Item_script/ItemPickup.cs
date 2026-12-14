using UnityEngine;
using UnityEngine.EventSystems;

public class ItemPickup : MonoBehaviour
{
    public ItemData item;
    public int amount = 1;
    public string uniqueId;       // ตั้งไม่ซ้ำกันทุกชิ้น เช่น "mrt_m150_01"

    [SerializeField] private bool collectOnClick;

    private const float ClickPaddingPixels = 8f;
    private SpriteRenderer pickupSprite;
    private Collider2D pickupCollider;
    private bool collected;
    internal bool IsCollected => collected || Inventory.HasCollected(uniqueId);
    internal SceneChanger2D ChaseTrigger { get; set; }

    void Awake()
    {
        pickupSprite = GetComponent<SpriteRenderer>();
        pickupCollider = GetComponent<Collider2D>();
    }

    void Start()
    {
        if (Inventory.HasCollected(uniqueId) && (ChaseTrigger == null || !ChaseTrigger.IsReplayPickup(this)))
            Destroy(gameObject);
    }

    public void Collect()
    {
        if (collected || item == null || (ChaseTrigger != null && ChaseTrigger.IsTransitioning)) return;

        if (Inventory.HasCollected(uniqueId))
        {
            if (ChaseTrigger != null && ChaseTrigger.IsReplayPickup(this))
            {
                if (!ChaseTrigger.OnItemCollected(this))
                {
                    ItemToast.Show(ChaseTrigger.GetConversationHint());
                    return;
                }

                collected = true;
                ItemToast.Show("Boss spotted! Get ready to run!");
                Destroy(gameObject);
            }
            return;
        }

        int added = Inventory.Add(item, amount);
        if (added <= 0)
        {
            // กระเป๋าเต็มชนิดนี้: ของยังอยู่ที่เดิม
            ItemToast.Show("Can't carry any more " + item.itemName, item.icon);
            return;
        }

        collected = true;
        Inventory.MarkCollected(uniqueId);
        bool startsChase = ChaseTrigger != null && ChaseTrigger.OnItemCollected(this);
        ItemToast.Show(item, added, startsChase ? "Boss spotted! Get ready to run!" : null);
        Destroy(gameObject);
    }

    internal bool TryGetClickDistance(Camera camera, Vector2 pointer, out float distance)
    {
        distance = float.PositiveInfinity;
        if (collected || item == null) return false;

        if (pickupSprite == null || !pickupSprite.enabled || pickupSprite.sprite == null ||
            (camera.cullingMask & (1 << pickupSprite.gameObject.layer)) == 0)
            return false;

        Bounds bounds = pickupSprite.bounds;
        if (pickupCollider != null && pickupCollider.enabled)
            bounds.Encapsulate(pickupCollider.bounds);

        Vector3 min = camera.WorldToScreenPoint(bounds.min);
        Vector3 max = camera.WorldToScreenPoint(bounds.max);
        Vector3 center = camera.WorldToScreenPoint(pickupSprite.bounds.center);
        if (center.z <= 0f || pointer.x < min.x - ClickPaddingPixels ||
            pointer.x > max.x + ClickPaddingPixels || pointer.y < min.y - ClickPaddingPixels ||
            pointer.y > max.y + ClickPaddingPixels)
            return false;

        distance = (pointer - (Vector2)center).sqrMagnitude;
        return true;
    }

    void Update()
    {
        if (!collectOnClick || ChaseTrigger != null || !Input.GetMouseButtonDown(0) ||
            PauseController.IsGamePaused || PauseController.LastPauseChangeFrame == Time.frameCount ||
            TutorialPanelClickToClose.BlocksPointerInputThisFrame ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            return;

        Camera camera = Camera.main;
        if (camera != null && TryGetClickDistance(camera, Input.mousePosition, out _))
            Collect();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!collectOnClick && ChaseTrigger == null && other.CompareTag("Player"))
            Collect();
    }
}
