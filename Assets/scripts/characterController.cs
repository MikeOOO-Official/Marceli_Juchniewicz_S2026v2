using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class characterController : MonoBehaviour
{

    private Rigidbody2D rb2D;

    private float moveSpeed = 0f;

    [SerializeField]
    private float walkSpeed;
    [SerializeField]
    private float sprintSpeed;
    [SerializeField]
    private float jumpForce;
    [SerializeField] 
    private float jumpCooldown = 0.1f;

    private bool jump = false;
    public bool Jump => jump;
    private float nextJumpTime;

    private float coyoteTime = 0.2f;
    private float coyoteTimeCounter;

    private float jumpBufferTime = 0.2f;
    private float jumpBufferCounter;

    public Vector2 boxSize;
    public float castDistance;
    public LayerMask groundLayer;

    private float horizontal;
    private bool isSprinting;      
    private bool isFacingRight = true;

    private bool isGamePaused;


    private void OnEnable()
    {
        pauseMenu.OnPauseChanged += HandlePauseChanged;
    }

    private void OnDisable()
    {
        pauseMenu.OnPauseChanged -= HandlePauseChanged;
    }

    private void HandlePauseChanged(bool paused)
    {
        isGamePaused = paused;

        if (paused)
        {
            horizontal = 0f;
            moveSpeed = 0f;
            isSprinting = false;
            jump = false;
            jumpBufferCounter = 0f;
            coyoteTimeCounter = 0f;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        rb2D = gameObject.GetComponent<Rigidbody2D>();    
    }

    // Update is called once per frame
    void Update()
    {
        if (isGamePaused)
        {
            return;
        }

        horizontal = Input.GetAxisRaw("Horizontal");

        if(horizontal > 0 && !isFacingRight)
        {
            isFacingRight = true;
            PlayerFlip();
        }
        else if(horizontal < 0 && isFacingRight)
        {
            isFacingRight = false;
            PlayerFlip();
        }

        if(Input.GetKey(KeyCode.LeftShift))
        {
            isSprinting = true;
        }
        else
        {
            isSprinting = false;
        }

        if (IsGrounded() && Time.time >= nextJumpTime && rb2D.velocity.y <= 0.05f)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if ((Input.GetKeyDown(KeyCode.Space)))
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        if (coyoteTimeCounter > 0f && jumpBufferCounter > 0f && Time.time >= nextJumpTime)
        {
            jump = true;

        }

        

    }

    private void FixedUpdate()
    {
        if (isGamePaused)
        {
            return;
        }

        if (horizontal != 0)
        {
            moveSpeed = horizontal * (isSprinting ? sprintSpeed : walkSpeed);
        }
        else if(horizontal == 0)
        {
            moveSpeed = 0f;
        }

            rb2D.velocity = new Vector2(moveSpeed, rb2D.velocity.y);

        if (jump)
        {
            rb2D.velocity = new Vector2(rb2D.velocity.x, jumpForce);
            nextJumpTime = Time.time + jumpCooldown;
            coyoteTimeCounter = 0f;
            jumpBufferCounter = 0f;
            jump = false;
        }




    }
    public bool IsGrounded()
    {
        if(Physics2D.BoxCast(transform.position, boxSize, 0f, -transform.up, castDistance, groundLayer))
        {
            
            return true;
        }
        else
        {
           
            return false;
        }

    }
    private void PlayerFlip()
    {
        transform.rotation = Quaternion.Euler(0f, isFacingRight ? 0f : 180f, 0f);
        
    }

    
    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position-transform.up * castDistance, boxSize);
    }

}
