using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpForce = 10f;
    public float downwardForce = 1f;
    public float coyoteTime = 1f;
    public bool canCoyoteJump = false;
    public Rigidbody2D rb;

    private Coroutine coyote;

    [Header("Checks")]
    public LayerMask groundLayer;
    public float checkRange = 0.6f;
    public float wallCheckRange = 0.6f;
    public bool isGrounded;
    public bool huggingWall;
    public float huggingWallValue;

    [Header("Bottom Checks")]
    public Transform bottomDetector;
    public Transform leftDetector;
    public Transform rightDetector;

    private float horizontal;
    private Vector2 wallForce;
    private Vector2 input;

    void Awake()
    {
        if(rb == null) rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        horizontal = Input.GetAxisRaw("Horizontal");

        isGrounded = CheckGround();
        huggingWall = CheckWall();

        HugWall();

        if(Input.GetKeyDown(Settings.instance.jump))
        {
            Jump();
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(horizontal * moveSpeed, rb.linearVelocity.y);
    }

    public void Jump()
    {
        if(!isGrounded && !canCoyoteJump) return;

        Vector2 force = new Vector2(0, jumpForce);

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);

        rb.AddForce(force, ForceMode2D.Impulse);
        canCoyoteJump = false;
        if(coyote != null) 
        {
            StopCoroutine(coyote);
            coyote = null;
        }
    }

    void HugWall()
    {
        if(!huggingWall) return;

        if(horizontal == huggingWallValue || huggingWallValue == 2) horizontal = 0;

        if(downwardForce == 0 || rb.linearVelocity.y > 0) return;

        Vector2 force = new Vector2(0, downwardForce);
        rb.AddForce(force, ForceMode2D.Force);
    }

    bool CheckGround()
    {
        RaycastHit2D hit = Physics2D.Raycast(leftDetector.position, Vector2.down, checkRange, groundLayer);
        RaycastHit2D hit2 = Physics2D.Raycast(rightDetector.position, Vector2.down, checkRange, groundLayer);

        if(hit.collider != null || hit2.collider != null) 
        {
            canCoyoteJump = true;
            if(coyote != null) 
            {
                StopCoroutine(coyote);
                coyote = null;
            }
            return true;
        }

        if(coyote == null) coyote = StartCoroutine(CoyoteTimeCounter());
        return false;
    }

    bool CheckWall()
    {
        if(isGrounded) return false;

        RaycastHit2D hit = Physics2D.Raycast(bottomDetector.position, Vector2.right, checkRange, groundLayer);
        RaycastHit2D hit2 = Physics2D.Raycast(bottomDetector.position, Vector2.left, checkRange, groundLayer);

        if(hit.collider != null || hit2.collider != null) 
        {
            if(hit.collider != null && hit2.collider == null) huggingWallValue = 1;
            else if(hit.collider == null && hit2.collider != null) huggingWallValue = -1;
            else if(hit.collider == null && hit2.collider == null) huggingWallValue = 2;

            return true;
        }

        return false;
    }

    IEnumerator CoyoteTimeCounter()
    {
        yield return new WaitForSeconds(coyoteTime);
        canCoyoteJump = false;
        coyote = null;
    }
}