
using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");

        // Walking animation
        animator.SetBool("IsMoving", moveX != 0);

        // Face the moving direction
        if (moveX > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (moveX < 0)
        {
            spriteRenderer.flipX = true;
        }
    }
}
