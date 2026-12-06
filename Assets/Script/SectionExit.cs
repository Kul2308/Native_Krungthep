using UnityEngine;

public class SectionExit : MonoBehaviour
{
    [Tooltip("ลำดับช่วงที่จะไป (ตรงกับลำดับใน SectionManager)")]
    public int targetSection;

    [Tooltip("จุดที่ผู้เล่นจะไปโผล่ในช่วงใหม่")]
    public Transform spawnPoint;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (SectionManager.Instance == null)
        {
            Debug.LogWarning("SectionExit: ไม่พบ SectionManager ใน scene", this);
            return;
        }

        SectionManager.Instance.GoTo(targetSection, spawnPoint, other.transform);
    }
}