using System.Collections.Generic;
using UnityEngine;

public static class Inventory
{
    static readonly Dictionary<ItemData, int> items = new Dictionary<ItemData, int>();
    static readonly HashSet<string> collectedIds = new HashSet<string>();   // ของในฉากที่เก็บไปแล้ว

    // กันค่าค้างตอนกด Play ซ้ำใน Editor (กรณีปิด Domain Reload)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { items.Clear(); collectedIds.Clear(); }

    public static int TotalCount
    {
        get { int n = 0; foreach (var kv in items) n += kv.Value; return n; }
    }

    public static void Add(ItemData item, int count = 1)
    {
        if (item == null || count <= 0) return;
        items.TryGetValue(item, out int have);
        items[item] = have + count;
    }

    public static bool Remove(ItemData item)
    {
        if (item == null || !items.TryGetValue(item, out int have) || have <= 0) return false;
        if (have == 1) items.Remove(item); else items[item] = have - 1;
        return true;
    }

    public static List<KeyValuePair<ItemData, int>> All()
        => new List<KeyValuePair<ItemData, int>>(items);

    // ใช้ตอนแพ้แล้วเล่นซ้ำ: คืนของให้เท่าก่อนเริ่มสู้
    public static Dictionary<ItemData, int> Snapshot() => new Dictionary<ItemData, int>(items);
    public static void Restore(Dictionary<ItemData, int> snap)
    {
        items.Clear();
        foreach (var kv in snap) items[kv.Key] = kv.Value;
    }

    public static bool HasCollected(string id) => !string.IsNullOrEmpty(id) && collectedIds.Contains(id);
    public static void MarkCollected(string id) { if (!string.IsNullOrEmpty(id)) collectedIds.Add(id); }
}