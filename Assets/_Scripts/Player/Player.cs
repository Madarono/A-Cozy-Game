using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class Player : MonoBehaviour
{
    public PlayerSprite playerSprite;
    public WaterDetector waterDetector;

    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpForce = 10f;
    public float downwardForce = 1f;
    public Rigidbody2D rb;
    
    [Header("Water")]
    public float bobbingForce = 1f;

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
        playerSprite.DecideFlip(horizontal);

        isGrounded = CheckGround();
        huggingWall = CheckWall();

        HugWall();

        if(Input.GetKeyDown(Settings.instance.jump))
        {
            Jump();
        }

        playerSprite.CheckState(horizontal);

                
        if(waterDetector.inWater)
        {
            rb.AddForce(Vector2.up * bobbingForce, ForceMode2D.Impulse);
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(horizontal * moveSpeed, rb.linearVelocity.y);
    }

    public void Jump()
    {
        if(!isGrounded) return;

        Vector2 force = new Vector2(0, jumpForce);

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);

        rb.AddForce(force, ForceMode2D.Impulse);

        playerSprite.JumpSprite();
    }

    void HugWall()
    {
        if(!huggingWall) return;

        if(horizontal == huggingWallValue || huggingWallValue == 2) horizontal = 0;

        if(downwardForce == 0) return;

        Vector2 force = new Vector2(0, downwardForce);
        rb.AddForce(force, ForceMode2D.Force);
    }

    bool CheckGround()
    {
        RaycastHit2D hit = Physics2D.Raycast(leftDetector.position, Vector2.down, checkRange, groundLayer);
        RaycastHit2D hit2 = Physics2D.Raycast(rightDetector.position, Vector2.down, checkRange, groundLayer);

        if(hit.collider != null || hit2.collider != null)
        {
            return true;
        }

        return false;
    }

    bool CheckWall()
    {
        // if(isGrounded) return false;

        RaycastHit2D hit = Physics2D.Raycast(bottomDetector.position, Vector2.right, wallCheckRange, groundLayer);
        RaycastHit2D hit2 = Physics2D.Raycast(bottomDetector.position, Vector2.left, wallCheckRange, groundLayer);

        if(hit.collider != null || hit2.collider != null) 
        {
            if(hit.collider != null && hit2.collider == null) huggingWallValue = 1;
            else if(hit.collider == null && hit2.collider != null) huggingWallValue = -1;
            else if(hit.collider == null && hit2.collider == null) huggingWallValue = 2;

            return true;
        }

        return false;
    }
}