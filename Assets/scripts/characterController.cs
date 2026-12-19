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

    private bool jump = false;

    public Vector2 boxSize;
    public float castDistance;
    public LayerMask groundLayer;

    private float horizontal;
    private bool isSprinting;      
    private bool isFacingRight = true;
    


    // Start is called before the first frame update
    void Start()
    {
        rb2D = gameObject.GetComponent<Rigidbody2D>();    
    }

    // Update is called once per frame
    void Update()
    {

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

        if(Input.GetKeyDown(KeyCode.Space) && IsGrounded())
        {
            jump = true;
        }

        

    }

    private void FixedUpdate()
    {

        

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
            jump = false;
        }



    }
    public bool IsGrounded()
    {
        if(Physics2D.BoxCast(transform.position, boxSize, 0, -transform.up, castDistance, groundLayer))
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
