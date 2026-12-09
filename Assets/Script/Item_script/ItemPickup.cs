using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public ItemData item;
    public int amount = 1;
    public string uniqueId;       // ตั้งไม่ซ้ำกันทุกชิ้น เช่น "mrt_m150_01"

    void Start()
    {
        if (Inventory.HasCollected(uniqueId)) Destroy(gameObject);
    }

    public void Collect()
    {
        Inventory.Add(item, amount);
        Inventory.MarkCollected(uniqueId);
        ItemToast.Show(item, amount);
        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) Collect();
    }
}