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
    private float jumpCooldown;

    [SerializeField] private Camera aimCamera;
    [SerializeField] private Transform aimOrigin; 
    [SerializeField] private float verticalDeadZone = 1.0f; 
    [SerializeField] private bool faceMouseWhenAiming = false;
    [SerializeField] private bool lockMovementWhileAiming = true;

    public bool IsAiming { get; private set; }
    public float AimVertical { get; private set; } 
    public float AimAngle { get; private set; }
    public bool IsFacingRight => isFacingRight;

    private bool jump = false;
    public bool Jump => jump;
    private float nextJumpTime;

    private float coyoteTime = 0.1f;
    private float coyoteTimeCounter;

    private float jumpBufferTime = 0.1f;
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
            IsAiming = false;
            AimVertical = 0f;
            AimAngle = 0f;
            jumpBufferCounter = 0f;
            coyoteTimeCounter = 0f;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        rb2D = gameObject.GetComponent<Rigidbody2D>();
        if (aimCamera == null)
        {
            aimCamera = Camera.main;
        }
    }

    // Update is called once per frame
    void Update()
    {
        //if (isGamePaused)
        //{
        //    return;
        //}

        //horizontal = Input.GetAxisRaw("Horizontal");

        //if (Input.GetKey(KeyCode.LeftShift))
        //{
        //    isSprinting = true;
        //}
        //else
        //{
        //    isSprinting = false;
        //}

        //UpdateAiming();

        //if (!IsAiming || !faceMouseWhenAiming)
        //{
        //    if (horizontal > 0 && !isFacingRight)
        //    {
        //        isFacingRight = true;
        //        PlayerFlip();
        //    }
        //    else if (horizontal < 0 && isFacingRight)
        //    {
        //        isFacingRight = false;
        //        PlayerFlip();
        //    }
        //}

        //if (horizontal > 0 && !isFacingRight)
        //{
        //    isFacingRight = true;
        //    PlayerFlip();
        //}
        //else if(horizontal < 0 && isFacingRight)
        //{
        //    isFacingRight = false;
        //    PlayerFlip();
        //}


        //if (IsGrounded() && Time.time >= nextJumpTime && rb2D.velocity.y <= 0.05f)
        //{
        //    coyoteTimeCounter = coyoteTime;
        //}
        //else
        //{
        //    coyoteTimeCounter -= Time.deltaTime;
        //}

        //if ((Input.GetKeyDown(KeyCode.Space)))
        //{
        //    jumpBufferCounter = jumpBufferTime;
        //}
        //else
        //{
        //    jumpBufferCounter -= Time.deltaTime;
        //}

        //if (coyoteTimeCounter > 0f && jumpBufferCounter > 0f && Time.time >= nextJumpTime)
        //{
        //    jump = true;

        //}
        if (isGamePaused)
        {
            return;
        }

        float rawHorizontal = Input.GetAxisRaw("Horizontal");
        bool shiftHeld = Input.GetKey(KeyCode.LeftShift);
        bool grounded = IsGrounded();
        bool verticalStill = Mathf.Abs(rb2D.velocity.y) <= 0.05f;
        bool wantsToAim = Input.GetMouseButton(1);

        bool canStartOrKeepAiming = grounded && verticalStill && !jump;

        if (lockMovementWhileAiming)
        {
            if (!IsAiming)
            {
                IsAiming = wantsToAim && canStartOrKeepAiming && rawHorizontal == 0f && !shiftHeld;
            }
            else
            {
                IsAiming = wantsToAim && canStartOrKeepAiming;
            }
        }
        else
        {
            IsAiming = wantsToAim && canStartOrKeepAiming && rawHorizontal == 0f && !shiftHeld;
        }

        if (IsAiming)
        {
            horizontal = 0f;
            isSprinting = false;
            jump = false;
            jumpBufferCounter = 0f;
            UpdateAiming();
            return;
        }

        AimVertical = 0f;
        AimAngle = 0f;

        horizontal = rawHorizontal;
        isSprinting = shiftHeld && horizontal != 0f;

        if (!IsAiming || !faceMouseWhenAiming)
        {
            if (horizontal > 0f && !isFacingRight)
            {
                isFacingRight = true;
                PlayerFlip();
            }
            else if (horizontal < 0f && isFacingRight)
            {
                isFacingRight = false;
                PlayerFlip();
            }
        }

        if (grounded && Time.time >= nextJumpTime && rb2D.velocity.y <= 0.05f)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if (Input.GetKeyDown(KeyCode.Space))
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

        Debug.Log($"AIM | ppm={Input.GetMouseButton(1)} | grounded={IsGrounded()} | vy={rb2D.velocity.y:F3} | h={Input.GetAxisRaw("Horizontal")} | IsAiming={IsAiming}");
    }

    private void FixedUpdate()
    {
        //if (isGamePaused)
        //{
        //    return;
        //}

        //if (horizontal != 0)
        //{
        //    moveSpeed = horizontal * (isSprinting ? sprintSpeed : walkSpeed);
        //}
        //else if(horizontal == 0)
        //{
        //    moveSpeed = 0f;
        //}

        //    rb2D.velocity = new Vector2(moveSpeed, rb2D.velocity.y);

        //if (jump)
        //{
        //    rb2D.velocity = new Vector2(rb2D.velocity.x, jumpForce);
        //    nextJumpTime = Time.time + jumpCooldown;
        //    coyoteTimeCounter = 0f;
        //    jumpBufferCounter = 0f;
        //    jump = false;

        if (isGamePaused)
        {
            return;
        }

        if (IsAiming)
        {
            moveSpeed = 0f;
            rb2D.velocity = new Vector2(0f, rb2D.velocity.y);
            return;
        }

        if (horizontal != 0f)
        {
            moveSpeed = horizontal * (isSprinting ? sprintSpeed : walkSpeed);
        }
        else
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

    private void UpdateAiming()
    {

        //bool isGrounded = IsGrounded();
        //bool wantsToAim = Input.GetMouseButton(1); 


        //bool canAim = !isSprinting && isGrounded && !jump;
        //IsAiming = wantsToAim && canAim;

        //if (!IsAiming || aimCamera == null)
        //{
        //    AimVertical = 0f;
        //    AimAngle = 0f;
        //    return;
        //}

        //Vector3 origin = aimOrigin != null ? aimOrigin.position : transform.position;
        //Vector3 mouseScreen = Input.mousePosition;
        //mouseScreen.z = Mathf.Abs(aimCamera.transform.position.z - origin.z);

        //Vector3 mouseWorld = aimCamera.ScreenToWorldPoint(mouseScreen);
        //Vector2 delta = mouseWorld - origin;

        //if (faceMouseWhenAiming && Mathf.Abs(delta.x) > 0.05f)
        //{
        //    bool shouldFaceRight = delta.x > 0f;
        //    if (shouldFaceRight != isFacingRight)
        //    {
        //        isFacingRight = shouldFaceRight;
        //        PlayerFlip();
        //    }
        //}


        //float forwardX = isFacingRight ? delta.x : -delta.x;
        //AimAngle = Mathf.Atan2(delta.y, Mathf.Max(forwardX, 0.001f)) * Mathf.Rad2Deg;


        //if (delta.y > verticalDeadZone)
        //{
        //    AimVertical = 1f; 
        //}
        //else if (delta.y < -verticalDeadZone)
        //{
        //    AimVertical = -1f; 
        //}
        //else
        //{
        //    AimVertical = 0f; 
        //}

        if (aimCamera == null)
        {
            AimVertical = 0f;
            AimAngle = 0f;
            return;
        }

        Vector3 origin = aimOrigin != null ? aimOrigin.position : transform.position;
        Vector3 mouseScreen = Input.mousePosition;
        mouseScreen.z = Mathf.Abs(aimCamera.transform.position.z - origin.z);

        Vector3 mouseWorld = aimCamera.ScreenToWorldPoint(mouseScreen);
        Vector2 delta = mouseWorld - origin;

        if (faceMouseWhenAiming && Mathf.Abs(delta.x) > 0.05f)
        {
            bool shouldFaceRight = delta.x > 0f;
            if (shouldFaceRight != isFacingRight)
            {
                isFacingRight = shouldFaceRight;
                PlayerFlip();
            }
        }

        float forwardX = isFacingRight ? delta.x : -delta.x;
        AimAngle = Mathf.Atan2(delta.y, Mathf.Max(forwardX, 0.001f)) * Mathf.Rad2Deg;

        if (delta.y > verticalDeadZone)
        {
            AimVertical = 1f;
        }
        else if (delta.y < -verticalDeadZone)
        {
            AimVertical = -1f;
        }
        else
        {
            AimVertical = 0f;
        }

    }

}
