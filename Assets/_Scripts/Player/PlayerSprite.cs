using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class PlayerSprite : MonoBehaviour
{
    public Player player;
    public SpriteRenderer rend;
    public Animator anim;
    public bool flipped;
    
    [Header("CoyoteJumpAnim")]
    public bool stopJump = true;
    public float coyoteJumpTime = 0.2f;
    private Coroutine coyoteJump;

    public void CheckState(float horizontal)
    {
        if(player.isGrounded) 
        {
            if(stopJump) anim.SetBool("Jump", false);
            anim.SetBool("Fall", false);
        }

        if(player.isGrounded && horizontal != 0) anim.SetBool("Walk", true);
        else anim.SetBool("Walk", false);

        if(!player.isGrounded && player.rb.linearVelocity.y != 0) anim.SetBool("Fall", true);
        else anim.SetBool("Fall", false);

        if(player.waterDetector.inWater) anim.SetBool("Fall", true);

        // if(!player.isGrounded && player.rb.linearVelocity.y > 0) anim.SetBool("Jump", true);
        // else anim.SetBool("Jump", false);
    }

    public void JumpSprite()
    {
        anim.SetBool("Jump", true);
        if(coyoteJump != null) StopCoroutine(coyoteJump);
        coyoteJump = StartCoroutine(CoyoteJump());
    }

    public void Flip()
    {
        transform.localScale = new Vector3(-transform.localScale.x, 1, 1);
        flipped = transform.localScale.x == -1;
    }

    public void DecideFlip(float horizontal)
    {
        if(horizontal == -1) GoLeft();
        else if(horizontal == 1) GoRight();
    }

    public void GoLeft()
    {
        if(flipped) return;

        transform.localScale = new Vector3(-1, 1, 1);
        flipped = true;
    }

    public void GoRight()
    {
        if(!flipped) return;

        transform.localScale = new Vector3(1, 1, 1);
        flipped = false;
    }

    IEnumerator CoyoteJump()
    {
        stopJump = false;
        yield return new WaitForSeconds(coyoteJumpTime);
        anim.SetBool("Jump", false);
        stopJump = true;
        coyoteJump = null;
    }
}