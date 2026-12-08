using UnityEngine;

public class Obstacle : MonoBehaviour
{
    [Header("Visual Feedback on Hit")]
    public bool knockOverOnHit = true;
    public float knockSpeed = 5f;
    public float rotateSpeed = 360f;

    [Header("Cleanup Settings")]
    public float destroyOffset = 2f;

    private bool hasBeenHit = false;
    private Collider2D col;
    private Camera mainCam;

    void Start()
    {
        col = GetComponent<Collider2D>();
        mainCam = Camera.main;
    }

    void Update()
    {
        if (hasBeenHit && knockOverOnHit)
        {
            transform.position += new Vector3(knockSpeed * Time.deltaTime, 2f * Time.deltaTime, 0f);
            transform.Rotate(0f, 0f, -rotateSpeed * Time.deltaTime);
        }

        if (mainCam != null)
        {
            float camLeftEdge = mainCam.transform.position.x - (mainCam.orthographicSize * mainCam.aspect);
            if (transform.position.x < camLeftEdge - destroyOffset)
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasBeenHit) return;

        if (other.CompareTag("Player"))
        {
            // เช็กว่าตัวลุงกำลังกะพริบอมตะอยู่หรือไม่ ถ้าใช่ให้วิ่งทะลุผ่านไปเลย
            LungZingChasePhase player = other.GetComponent<LungZingChasePhase>();
            if (player != null)
            {
                if (player.IsInvincible) return;
                player.TriggerHitInvincibility();
            }

            hasBeenHit = true;
            if (col != null) col.enabled = false;

            Debug.Log("ชนสิ่งกีดขวาง: " + gameObject.name);

            // TODO: เพิ่มโค้ดนับจำนวนครั้งที่ชน (ครบ 3 ครั้ง) และลดเลือดตรงนี้ทีหลัง

            Destroy(gameObject, 1.5f);
        }
    }
}