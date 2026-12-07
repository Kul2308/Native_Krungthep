using UnityEngine;

public class CameraFollowExploration : MonoBehaviour
{
    public Transform player;        
    public float startFollowX = 0f; 
    public float endFollowX = 20f;

    float startY;
    float startZ;

    void Start()
    {
        startY = transform.position.y;
        startZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (player != null)
        {
            float clampedX = Mathf.Clamp(player.position.x, startFollowX, endFollowX);
            transform.position = new Vector3(clampedX, startY, startZ);
        }
    }
}