using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public ItemData item;
    public int amount = 1;
    public string uniqueId;       // ตั้งไม่ซ้ำกันทุกชิ้น เช่น "mrt_m150_01" (กันเกิดซ้ำตอนกลับมาซีนนี้)

    void Start()
    {
        if (Inventory.HasCollected(uniqueId)) Destroy(gameObject);
    }

    // เรียกจากสคริปต์เดินสำรวจของคุณก็ได้ (เช่นตอนกดปุ่มเก็บ)
    public void Collect()
    {
        Inventory.Add(item, amount);
        Inventory.MarkCollected(uniqueId);
        Destroy(gameObject);
    }

    // เก็บอัตโนมัติเมื่อผู้เล่นเดินชน (2D ต้องมี Collider2D ติ๊ก Is Trigger และตัวผู้เล่นมี Tag "Player")
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) Collect();
    }
}