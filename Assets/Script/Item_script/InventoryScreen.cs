using UnityEngine;
using UnityEngine.UI;

// กระเป๋าในซีนสำรวจ: ดูของและอ่าน tooltip ได้ แต่ใช้ไม่ได้ (ใช้ได้เฉพาะตอนสู้บอส)
public class InventoryScreen : MonoBehaviour
{
    public GameObject panel;
    public ItemGrid grid;
    public Button openButton;     // ว่างได้ (ถ้าผูก OnClick -> Toggle ใน Inspector แทน)
    public Button closeButton;    // ว่างได้
    public KeyCode toggleKey = KeyCode.I;

    [Header("Close behaviour")]
    public bool closeOnClickOutside = true;
    public bool closeOnEscape = true;
    [Tooltip("คลิกในพื้นที่เหล่านี้จะไม่ปิดแผง: ใส่ปุ่ม Bag (ปุ่มที่เปิด/ปิดเอง) และปุ่มอื่นที่อยู่นอกแผงแต่ไม่ควรปิด")]
    public RectTransform[] ignoreAreas;

    [Header("Message when clicking an item")]
    public string usableMessage = "Can only be used in a boss battle!";
    public string keyItemMessage = "This is a key item. It can't be used.";
    public float messageCooldown = 1.2f;   // กันกดรัวแล้วแถบเรียงคิวยาว

    bool open;
    int openFrame = -1;
    float lastMessageTime = -99f;
    Camera uiCam;
    RectTransform panelRect;

    void Awake()
    {
        if (panel == null)
        {
            Debug.LogError("InventoryScreen: ช่อง Panel ว่าง ลาก Panel กระเป๋าใส่");
            return;
        }

        // สคริปต์อยู่บน Panel เอง หรือเป็นลูกของ Panel: ปิด Panel แล้วสคริปต์จะหยุดทำงานไปด้วย
        if (gameObject == panel || transform.IsChildOf(panel.transform))
        {
            Debug.LogError("InventoryScreen: สคริปต์นี้อยู่บน Panel หรือใต้ Panel ทำให้ถูกปิดไปด้วย " +
                           "ให้ย้ายไปไว้ที่ Empty object แยกต่างหากที่เปิดอยู่ตลอด");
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

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) { Toggle(); return; }
        if (!open) return;

        if (closeOnEscape && Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }

        if (closeOnClickOutside && Input.GetMouseButtonDown(0))
        {
            if (Time.frameCount <= openFrame) return;   // คลิกที่เพิ่งเปิดแผง ไม่นับ
            if (IsOver(panelRect)) return;              // คลิกในแผง (รวมช่องไอเทม) ไม่ปิด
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

    // เรียกเมื่อคลิกช่องไอเทมในกระเป๋า
    void OnItemClicked(ItemData item)
    {
        if (item == null) return;
        if (Time.unscaledTime - lastMessageTime < messageCooldown) return;
        lastMessageTime = Time.unscaledTime;

        ItemToast.Show(item.CanUseInBattle ? usableMessage : keyItemMessage, item.icon);
    }

    public void Toggle()
    {
        if (open) Close(); else Open();
    }

    public void Open()
    {
        if (open) return;
        if (panel == null) { Debug.LogError("InventoryScreen: Panel ว่าง"); return; }
        if (grid == null) { Debug.LogError("InventoryScreen: Grid ว่าง (ต้องลาก ItemGrid ใส่)"); return; }

        if (PauseController.IsGamePaused)
        {
            Debug.LogWarning("InventoryScreen: เปิดไม่ได้เพราะ PauseController.IsGamePaused = true (กำลังคุยหรือมีเมนูอื่นเปิดอยู่)");
            return;
        }

        open = true;
        openFrame = Time.frameCount;
        panel.SetActive(true);
        grid.Show(Inventory.All(false), OnItemClicked);   // คลิกช่อง = ขึ้นข้อความ ไม่ได้ใช้ไอเทมจริง
        PauseController.SetPause(true);
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        if (panel != null) panel.SetActive(false);
        PauseController.SetPause(false);
    }
}
