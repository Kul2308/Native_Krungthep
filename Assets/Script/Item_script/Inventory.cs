using System;
using System.Collections.Generic;
using UnityEngine;

public static class Inventory
{
    const string SaveKey = "inventory_save_v1";

    static readonly Dictionary<ItemData, int> items = new Dictionary<ItemData, int>();
    static readonly HashSet<string> collectedIds = new HashSet<string>();   // ของ/NPC/บอสที่จัดการไปแล้ว

    [Serializable]
    class SaveData
    {
        public List<string> ids = new List<string>();
        public List<int> counts = new List<int>();
        public List<string> collected = new List<string>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        items.Clear();
        collectedIds.Clear();
        Load();
    }

    // ---------- นับ ----------
    public static int TotalCount
    {
        get { int n = 0; foreach (var kv in items) n += kv.Value; return n; }
    }

    // จำนวนที่ใช้ในการต่อสู้ได้ (ไม่นับของเควส)
    public static int UsableCount
    {
        get { int n = 0; foreach (var kv in items) if (kv.Key.CanUseInBattle) n += kv.Value; return n; }
    }

    // ---------- เพิ่ม/ลบ ----------
    // คืนจำนวนที่ใส่ได้จริง (0 = กระเป๋าเต็มชนิดนี้)
    public static int Add(ItemData item, int count = 1)
    {
        if (item == null || count <= 0) return 0;
        items.TryGetValue(item, out int have);

        int cap = item.maxStack > 0 ? item.maxStack : int.MaxValue;
        int added = Mathf.Min(count, Mathf.Max(0, cap - have));
        if (added <= 0) return 0;

        items[item] = have + added;
        Save();
        return added;
    }

    public static bool Remove(ItemData item)
    {
        if (item == null || !items.TryGetValue(item, out int have) || have <= 0) return false;
        if (have == 1) items.Remove(item); else items[item] = have - 1;
        Save();
        return true;
    }

    // รายการเรียงคงที่: ของใช้ได้ก่อน แล้วเรียงตามชื่อ (ของเควสอยู่ท้าย)
    public static List<KeyValuePair<ItemData, int>> All(bool battleUsableOnly = false)
    {
        var list = new List<KeyValuePair<ItemData, int>>();
        foreach (var kv in items)
        {
            if (battleUsableOnly && !kv.Key.CanUseInBattle) continue;
            list.Add(kv);
        }
        list.Sort((a, b) =>
        {
            int ua = a.Key.CanUseInBattle ? 0 : 1;
            int ub = b.Key.CanUseInBattle ? 0 : 1;
            if (ua != ub) return ua.CompareTo(ub);
            return string.Compare(a.Key.itemName, b.Key.itemName, StringComparison.OrdinalIgnoreCase);
        });
        return list;
    }

    // ---------- แพ้แล้วเล่นซ้ำ: คืนของให้เท่าก่อนเริ่มสู้ ----------
    public static Dictionary<ItemData, int> Snapshot() => new Dictionary<ItemData, int>(items);

    public static void Restore(Dictionary<ItemData, int> snap)
    {
        items.Clear();
        foreach (var kv in snap) items[kv.Key] = kv.Value;
        Save();
    }

    // ---------- ของ/NPC/บอสที่จัดการไปแล้ว ----------
    public static bool HasCollected(string id) => !string.IsNullOrEmpty(id) && collectedIds.Contains(id);

    public static void MarkCollected(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (collectedIds.Add(id)) Save();
    }

    // ---------- เซฟ/โหลด (PlayerPrefs) ----------
    static void Save()
    {
        var data = new SaveData();
        foreach (var kv in items)
        {
            if (kv.Key == null) continue;
            data.ids.Add(kv.Key.name);
            data.counts.Add(kv.Value);
        }
        data.collected.AddRange(collectedIds);

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    static void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;

        SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
        if (data == null) return;

        var db = new Dictionary<string, ItemData>();
        foreach (var asset in Resources.LoadAll<ItemData>("Items")) db[asset.name] = asset;

        for (int i = 0; i < data.ids.Count && i < data.counts.Count; i++)
        {
            if (db.TryGetValue(data.ids[i], out ItemData found)) items[found] = data.counts[i];
            else Debug.LogWarning($"Inventory: item '{data.ids[i]}' not found in Resources/Items, skipped.");
        }
        foreach (var c in data.collected) collectedIds.Add(c);
    }

    // เรียกตอนกด "New Game"
    public static void ClearAll()
    {
        items.Clear();
        collectedIds.Clear();
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Clear Inventory Save")]
    static void EditorClear()
    {
        ClearAll();
        Debug.Log("Inventory save cleared.");
    }
#endif
}