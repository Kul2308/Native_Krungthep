using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public ItemData item;
    public int amount = 1;
    public string uniqueId;       // ตั้งไม่ซ้ำกันทุกชิ้น เช่น "mrt_m150_01"

    private bool collected;

    void Start()
    {
        if (Inventory.HasCollected(uniqueId)) Destroy(gameObject);
    }

    public void Collect()
    {
        if (collected || item == null || Inventory.HasCollected(uniqueId)) return;

        int added = Inventory.Add(item, amount);
        if (added <= 0)
        {
            // กระเป๋าเต็มชนิดนี้: ของยังอยู่ที่เดิม
            ItemToast.Show("Can't carry any more " + item.itemName, item.icon);
            return;
        }

        collected = true;
        Inventory.MarkCollected(uniqueId);
        ItemToast.Show(item, added);
        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) Collect();
    }
}
