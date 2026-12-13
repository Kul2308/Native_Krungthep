using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ทัวทอเรียลซีนต่อสู้: จอมืด + เปิดไฟส่องทีละส่วนของ UI พร้อมกล่องคำอธิบาย
public class BattleTutorial : MonoBehaviour
{
    public enum Placement { Auto, Above, Below, Left, Right, Center }

    [Serializable]
    public class Step
    {
        public string title = "TITLE";
        [TextArea(2, 6)] public string text;
        [Tooltip("ส่วนของ UI ที่จะส่องไฟ ใส่ได้หลายอัน (ส่องครอบทุกอัน) | ว่าง = จอมืดทั้งจอ แล้วโชว์กล่องข้อความกลางจอ")]
        public RectTransform[] targets;
        public Placement boxPlacement = Placement.Auto;
        public float padding = 14f;       // ขยายกรอบไฟส่องออกจากขอบ UI
    }

    [Header("Steps")]
    public List<Step> steps = new List<Step>();

    [Header("When to show")]
    public bool showOnlyOnce = true;                  // โชว์ครั้งแรกครั้งเดียว (ติ๊กออกตอนทดสอบ)
    public string prefsKey = "battle_tutorial_v1";    // เปลี่ยนชื่อ = ให้ผู้เล่นเห็นทัวทอเรียลใหม่อีกรอบ
    public float startDelay = 0.3f;

    [Header("Canvas / Font")]
    public Canvas canvas;                             // ว่าง = หาให้เอง
    public TMP_FontAsset pixelFont;                   // ฟอนต์พิกเซล

    [Header("Look")]
    public Color dimColor = new Color(0f, 0f, 0f, 0.78f);
    public Color frameColor = new Color(1f, 0.84f, 0.2f, 1f);
    public float frameThickness = 4f;
    public Color boxColor = new Color(0.1f, 0.08f, 0.07f, 0.96f);
    public Color titleColor = new Color(1f, 0.84f, 0.2f);
    public Color bodyColor = Color.white;
    public float boxWidth = 560f;
    public float boxPadding = 20f;
    public float boxGap = 24f;                        // ระยะห่างกล่องข้อความกับกรอบไฟส่อง
    public float screenMargin = 24f;
    public float titleSize = 32f;
    public float bodySize = 24f;
    public float hintSize = 18f;

    [Header("Texts")]
    public string hintNext = "Click or press Space to continue";
    public string hintLast = "Click to start the fight!";
    public string skipLabel = "SKIP";

    // ---------- runtime ----------
    GameObject rootGo;
    RectTransform root, boxRt, skipRt;
    Image dimTop, dimBottom, dimLeft, dimRight, holeBlock;
    Image[] frame = new Image[4];
    TextMeshProUGUI bodyText, hintText;
    readonly Vector3[] corners = new Vector3[4];
    int index;
    bool running;
    int shownFrame;

    IEnumerator Start()
    {
        if (steps == null || steps.Count == 0) yield break;
        if (showOnlyOnce && PlayerPrefs.GetInt(prefsKey, 0) == 1) yield break;

        // รอให้ BattleManager.Start และเลย์เอาต์ UI เสร็จก่อน
        yield return null;
        yield return null;
        if (startDelay > 0f) yield return new WaitForSecondsRealtime(startDelay);

        Begin();
    }

    // เรียกจากปุ่ม "?" ได้ (OnClick -> Replay) เพื่อดูซ้ำ
    public void Replay()
    {
        if (!running) Begin();
    }

    public void Begin()
    {
        if (running || steps == null || steps.Count == 0) return;
        if (!BuildUI()) return;

        index = 0;
        running = true;
        shownFrame = Time.frameCount;
        Canvas.ForceUpdateCanvases();
        ShowStep();
    }

    void Update()
    {
        if (!running) return;

        // กรอบกะพริบเบาๆ
        float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
        foreach (var f in frame)
        {
            if (f == null) continue;
            Color c = frameColor; c.a = a;
            f.color = c;
        }

        if (Time.frameCount <= shownFrame) return;   // กันคลิกที่เพิ่งเรียกให้เริ่มไหลมาข้ามสเต็ป

        if (Input.GetKeyDown(KeyCode.Escape)) { Finish(); return; }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.D))
        {
            Next();
            return;
        }

        if (Input.GetMouseButtonDown(0) && !OverSkip()) Next();
    }

    void Next()
    {
        index++;
        if (index >= steps.Count) Finish();
        else ShowStep();
    }

    void Finish()
    {
        if (!running) return;
        running = false;

        if (showOnlyOnce)
        {
            PlayerPrefs.SetInt(prefsKey, 1);
            PlayerPrefs.Save();
        }
        if (rootGo != null) Destroy(rootGo);
    }

    // ---------- แสดงแต่ละสเต็ป ----------
    void ShowStep()
    {
        var s = steps[index];
        Rect R = root.rect;
        bool hasHole = TryGetHole(s, out Rect h);

        // จอมืดรอบๆ กรอบไฟส่อง
        if (hasHole)
        {
            SetRect(dimTop, R.xMin, h.yMax, R.xMax, R.yMax);
            SetRect(dimBottom, R.xMin, R.yMin, R.xMax, h.yMin);
            SetRect(dimLeft, R.xMin, h.yMin, h.xMin, h.yMax);
            SetRect(dimRight, h.xMax, h.yMin, R.xMax, h.yMax);
            SetRect(holeBlock, h.xMin, h.yMin, h.xMax, h.yMax);

            float t = frameThickness;
            SetRect(frame[0], h.xMin - t, h.yMax, h.xMax + t, h.yMax + t);   // บน
            SetRect(frame[1], h.xMin - t, h.yMin - t, h.xMax + t, h.yMin);       // ล่าง
            SetRect(frame[2], h.xMin - t, h.yMin, h.xMin, h.yMax);       // ซ้าย
            SetRect(frame[3], h.xMax, h.yMin, h.xMax + t, h.yMax);       // ขวา
        }
        else
        {
            SetRect(dimTop, R.xMin, R.yMin, R.xMax, R.yMax);
            SetRect(dimBottom, 0, 0, 0, 0);
            SetRect(dimLeft, 0, 0, 0, 0);
            SetRect(dimRight, 0, 0, 0, 0);
            SetRect(holeBlock, 0, 0, 0, 0);
            foreach (var f in frame) SetRect(f, 0, 0, 0, 0);
        }

        // ข้อความ
        bodyText.text =
            $"<size={Mathf.RoundToInt(titleSize)}><color=#{ColorUtility.ToHtmlStringRGB(titleColor)}>{s.title}</color></size>\n" +
            $"<size={Mathf.RoundToInt(bodySize)}>{s.text}</size>";

        bool last = index >= steps.Count - 1;
        hintText.text = $"{index + 1}/{steps.Count}    {(last ? hintLast : hintNext)}";

        LayoutRebuilder.ForceRebuildLayoutImmediate(boxRt);
        float w = boxRt.rect.width;
        float bh = boxRt.rect.height;

        // ตำแหน่งกล่องข้อความ
        Vector2 c = Vector2.zero;
        if (hasHole)
        {
            Placement pl = s.boxPlacement;
            if (pl == Placement.Auto)
            {
                float spaceAbove = R.yMax - h.yMax;
                float spaceBelow = h.yMin - R.yMin;
                bool fitsBelow = spaceBelow >= bh + boxGap + screenMargin;
                bool fitsAbove = spaceAbove >= bh + boxGap + screenMargin;

                if (fitsBelow && fitsAbove) pl = spaceBelow >= spaceAbove ? Placement.Below : Placement.Above;
                else if (fitsBelow) pl = Placement.Below;
                else if (fitsAbove) pl = Placement.Above;
                else pl = (R.xMax - h.xMax >= h.xMin - R.xMin) ? Placement.Right : Placement.Left;
            }

            switch (pl)
            {
                case Placement.Above: c = new Vector2(h.center.x, h.yMax + boxGap + bh * 0.5f); break;
                case Placement.Below: c = new Vector2(h.center.x, h.yMin - boxGap - bh * 0.5f); break;
                case Placement.Left: c = new Vector2(h.xMin - boxGap - w * 0.5f, h.center.y); break;
                case Placement.Right: c = new Vector2(h.xMax + boxGap + w * 0.5f, h.center.y); break;
                default: c = Vector2.zero; break;
            }
        }

        // กันกล่องหลุดจอ
        c.x = Mathf.Clamp(c.x, R.xMin + screenMargin + w * 0.5f, R.xMax - screenMargin - w * 0.5f);
        c.y = Mathf.Clamp(c.y, R.yMin + screenMargin + bh * 0.5f, R.yMax - screenMargin - bh * 0.5f);
        boxRt.anchoredPosition = c;
    }

    // หาสี่เหลี่ยมที่ครอบ targets ทั้งหมด (พิกัดเทียบกับ overlay)
    bool TryGetHole(Step s, out Rect hole)
    {
        hole = default;
        if (s.targets == null) return false;

        bool has = false;
        float x0 = 0, y0 = 0, x1 = 0, y1 = 0;

        foreach (var t in s.targets)
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            t.GetWorldCorners(corners);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = root.InverseTransformPoint(corners[i]);
                if (!has) { x0 = x1 = p.x; y0 = y1 = p.y; has = true; }
                else
                {
                    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                    y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
                }
            }
        }
        if (!has) return false;

        Rect R = root.rect;
        float pad = s.padding;
        x0 = Mathf.Max(R.xMin, x0 - pad); y0 = Mathf.Max(R.yMin, y0 - pad);
        x1 = Mathf.Min(R.xMax, x1 + pad); y1 = Mathf.Min(R.yMax, y1 + pad);

        hole = Rect.MinMaxRect(x0, y0, x1, y1);
        return true;
    }

    // ---------- สร้าง UI ด้วยโค้ด ----------
    bool BuildUI()
    {
        if (canvas == null) canvas = FindCanvas();
        if (canvas == null)
        {
            Debug.LogError("BattleTutorial: หา Canvas ไม่เจอ ลาก Canvas ใส่ช่อง Canvas", this);
            return false;
        }
        canvas = canvas.rootCanvas;

        // overlay เต็มจอ วาดทับทุกอย่าง (รวม tooltip ที่ตั้งไว้ 100)
        rootGo = new GameObject("TutorialOverlay", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        root = (RectTransform)rootGo.transform;
        root.SetParent(canvas.transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0.5f);

        var c = rootGo.GetComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 200;

        // จอมืด 4 ชิ้นล้อมรอบช่องส่องไฟ (ทุกชิ้นกันคลิกทะลุ)
        dimTop = NewImage("DimTop", root, dimColor, true);
        dimBottom = NewImage("DimBottom", root, dimColor, true);
        dimLeft = NewImage("DimLeft", root, dimColor, true);
        dimRight = NewImage("DimRight", root, dimColor, true);

        // ช่องส่องไฟ: โปร่งใสแต่กันคลิกทะลุไปโดนปุ่มสกิล
        holeBlock = NewImage("HoleBlock", root, new Color(0, 0, 0, 0), true);

        for (int i = 0; i < frame.Length; i++)
            frame[i] = NewImage("Frame" + i, root, frameColor, false);

        // กล่องข้อความ
        var boxGo = new GameObject("Box", typeof(RectTransform), typeof(Image),
                                   typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        boxGo.transform.SetParent(root, false);
        boxRt = (RectTransform)boxGo.transform;
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.pivot = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(boxWidth, 100f);

        var boxImg = boxGo.GetComponent<Image>();
        boxImg.color = boxColor;
        boxImg.raycastTarget = true;

        var vlg = boxGo.GetComponent<VerticalLayoutGroup>();
        int p = Mathf.RoundToInt(boxPadding);
        vlg.padding = new RectOffset(p, p, p, p);
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = boxGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        bodyText = NewText("Body", boxGo.transform, bodySize, TextAlignmentOptions.TopLeft);
        bodyText.color = bodyColor;
        hintText = NewText("Hint", boxGo.transform, hintSize, TextAlignmentOptions.Right);
        hintText.color = new Color(1f, 1f, 1f, 0.6f);

        // ปุ่ม Skip มุมขวาบน
        var skipGo = new GameObject("Skip", typeof(RectTransform), typeof(Image), typeof(Button));
        skipGo.transform.SetParent(root, false);
        skipRt = (RectTransform)skipGo.transform;
        skipRt.anchorMin = skipRt.anchorMax = skipRt.pivot = new Vector2(1f, 1f);
        skipRt.anchoredPosition = new Vector2(-screenMargin, -screenMargin);
        skipRt.sizeDelta = new Vector2(150f, 52f);

        var skipImg = skipGo.GetComponent<Image>();
        skipImg.color = boxColor;
        var skipBtn = skipGo.GetComponent<Button>();
        skipBtn.targetGraphic = skipImg;
        skipBtn.onClick.AddListener(Finish);

        var lbl = NewText("Label", skipGo.transform, hintSize + 2f, TextAlignmentOptions.Center);
        lbl.color = titleColor;
        lbl.text = skipLabel;
        var lrt = lbl.rectTransform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

        return true;
    }

    Image NewImage(string name, Transform parent, Color color, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = Vector2.zero;       // ตำแหน่ง = มุมซ้ายล่างของชิ้นนั้น
        return img;
    }

    TextMeshProUGUI NewText(string name, Transform parent, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null) t.font = pixelFont;
        t.fontSize = size;
        t.alignment = align;
        t.fontStyle = FontStyles.Normal;
        t.richText = true;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        return t;
    }

    static void SetRect(Image img, float x0, float y0, float x1, float y1)
    {
        if (img == null) return;
        float w = x1 - x0, h = y1 - y0;
        bool on = w > 0.5f && h > 0.5f;
        if (img.gameObject.activeSelf != on) img.gameObject.SetActive(on);
        if (!on) return;

        var rt = img.rectTransform;
        rt.anchoredPosition = new Vector2(x0, y0);
        rt.sizeDelta = new Vector2(w, h);
    }

    bool OverSkip()
    {
        if (skipRt == null) return false;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(skipRt, Input.mousePosition, cam);
    }

    Canvas FindCanvas()
    {
        var c = GetComponentInParent<Canvas>();
        if (c != null) return c.rootCanvas;
#if UNITY_2023_1_OR_NEWER
        c = FindFirstObjectByType<Canvas>();
#else
        c = FindObjectOfType<Canvas>();
#endif
        return c != null ? c.rootCanvas : null;
    }

    // ---------- ข้อความตั้งต้น (กรอกให้อัตโนมัติตอนใส่สคริปต์) ----------
    void Reset() { FillDefaults(); }

    [ContextMenu("Fill Default Steps")]
    void FillDefaults()
    {
#if UNITY_2023_1_OR_NEWER
        BattleUI ui = FindFirstObjectByType<BattleUI>();
#else
        BattleUI ui = FindObjectOfType<BattleUI>();
#endif
        if (ui == null) Debug.LogWarning("BattleTutorial: ไม่เจอ BattleUI ในซีน ข้อความถูกกรอกแต่ช่อง Targets ว่าง ต้องลากเอง", this);

        steps = new List<Step>
        {
            Make("BOSS",
                 "This is your opponent. Bring its HP down to 0 to win the fight.",
                 Placement.Below, ui != null ? Rects(ui.bossName, ui.bossHP) : null),

            Make("NEXT MOVE",
                 "The boss shows what it will do on its next turn, and how much damage it deals.\nUse it to plan ahead. If it says CHARGING, the following hit hurts a lot more!",
                 Placement.Below, ui != null ? Rects(ui.intentText) : null),

            Make("HP",
                 "Your health. If it reaches 0, you lose.",
                 Placement.Above, ui != null ? Rects(ui.playerHP) : null),

            Make("STAMINA (STM)",
                 "Attacks and Guard cost STM. Running low? Use Re_Stamina to get it back.",
                 Placement.Above, ui != null ? Rects(ui.playerStamina) : null),

            Make("ULTI",
                 "Fills up as you attack and when you get hit. When it's full, you can unleash your Ultimate.",
                 Placement.Above, ui != null ? Rects(ui.playerUlti) : null),

            Make("SKILLS",
                 "Pick one skill each turn, then the boss strikes back.\nHover over a button to see what it does.",
                 Placement.Above, ui != null ? Rects(ui.attackButton, ui.heavyButton, ui.restoreButton, ui.ultiButton, ui.guardButton) : null),

            Make("ITEMS",
                 "Use items you collected along the way. Most items use up your turn, and you can only use a few per fight.",
                 Placement.Above, ui != null ? Rects(ui.itemButton) : null),
        };
    }

    static Step Make(string title, string text, Placement placement, RectTransform[] targets)
    {
        return new Step { title = title, text = text, boxPlacement = placement, targets = targets ?? new RectTransform[0] };
    }

    static RectTransform[] Rects(params Component[] comps)
    {
        var list = new List<RectTransform>();
        foreach (var c in comps)
            if (c != null && c.transform is RectTransform rt) list.Add(rt);
        return list.ToArray();
    }
}