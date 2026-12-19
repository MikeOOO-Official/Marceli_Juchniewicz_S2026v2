using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class characterController : MonoBehaviour
{

    private Rigidbody2D rb2D;
    

    [SerializeField]
    private float moveSpeed;
    [SerializeField]
    private float sprintSpeed;
    [SerializeField]
    private float jumpForce;

    private float horizontal;

    private bool isSprinting;
    private bool isJumping = false;
    private float moveHorizontal;
    private float moveVertical;


    // Start is called before the first frame update
    void Start()
    {
        rb2D = gameObject.GetComponent<Rigidbody2D>();

        
       
    }

    // Update is called once per frame
    void Update()
    {

        horizontal = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space))
        {
            isJumping = true;
        }

        if(Input.GetKey(KeyCode.LeftShift))
        {
            isSprinting = true;
        }
        else
        {
            isSprinting = false;
        }

    }

    private void FixedUpdate()
    {
        if (horizontal != 0 && !isSprinting)
        {
           rb2D.velocity = new Vector2(horizontal * moveSpeed * Time.deltaTime, rb2D.velocity.y);
        }


        if(isJumping)
        {
            rb2D.velocity = new Vector2(rb2D.velocity.x, jumpForce *  Time.deltaTime);

            isJumping = false;
        }

        if(isSprinting && horizontal != 0)
        {
            rb2D.velocity = new Vector2(horizontal * sprintSpeed * Time.deltaTime, rb2D.velocity.y);

        }

        


    }
}
