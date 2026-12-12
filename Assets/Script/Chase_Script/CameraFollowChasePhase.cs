using UnityEngine;

public class CameraFollowChasePhase : MonoBehaviour
{
    public Transform player;

    [Header("Chase Camera Settings")]
    [Tooltip("ยิ่งค่ามาก ลุงซิ่งจะยิ่งอยู่ค่อนไปทางซ้ายของจอ (แนะนำ 4 - 5)")]
    public float offsetX = 4.5f;
    public bool lockY = true;

    private float startX;
    private float startY;
    private float startZ;

    void Start()
    {
        startX = transform.position.x;
        startY = transform.position.y;
        startZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (player == null) return;

        float targetX = Mathf.Max(startX, player.position.x + offsetX);
        float targetY = lockY ? startY : player.position.y;

        transform.position = new Vector3(targetX, targetY, startZ);
    }
}