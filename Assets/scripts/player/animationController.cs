using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

public class animScriptController : MonoBehaviour
{

    Animator animator;

    [SerializeField] private characterController controller;
    [SerializeField] private float aimBlendSmooth = 12f;

    int isWalkingHash;
    int isRunningHash;
    int isGroundedHash;
    int isJumpingHash;
    int isFallingHash;
    int isAimingHash;
    int aimVerticalHash;
    private float move;
    private float currentAimVertical;

    private void Awake()
    {
        if (controller == null)
        {
            controller = GetComponent<characterController>();
        }
    }

    void Start()
    {
        animator = GetComponent<Animator>();
        isWalkingHash = Animator.StringToHash("isWalking");
        isRunningHash = Animator.StringToHash("isRunning");
        isGroundedHash = Animator.StringToHash("isGrounded");
        isJumpingHash = Animator.StringToHash("isJumping");
        isFallingHash = Animator.StringToHash("isFalling");
        isAimingHash = Animator.StringToHash("isAiming");
        aimVerticalHash = Animator.StringToHash("aimVertical");
    }

    void Update()
    {
        if (controller == null || animator == null)
        {
            return;
        }

        // ZMIANA: trzyma stan celowania i blokuje parametry ruchu równie¿ podczas IsShotLocked
        bool isAiming = controller.IsAiming || controller.IsShotLocked;
        bool isFalling = animator.GetBool(isFallingHash);
        bool isGrounded = controller.IsGrounded();
        bool isJumping = !controller.IsShotLocked && controller.Jump; // ZMIANA: zabezpieczenie parametru skoku w trakcie prze³adowania
        bool jumpPressed = animator.GetBool(isJumpingHash);
        move = isAiming ? 0f : Input.GetAxisRaw("Horizontal");
        bool onGround = animator.GetBool(isGroundedHash);
        bool isRunning = animator.GetBool(isRunningHash);
        bool isWalking = animator.GetBool(isWalkingHash);
        bool runPressed = !isAiming && Input.GetKey(KeyCode.LeftShift);

        if (!isWalking && move != 0f)
        {
            animator.SetBool(isWalkingHash, true);
        }

        if (isWalking && move == 0f)
        {
            animator.SetBool(isWalkingHash, false);
        }

        if (!isRunning && (runPressed && move != 0f))
        {
            animator.SetBool(isRunningHash, true);
        }

        if (isRunning && (!runPressed || move == 0f))
        {
            animator.SetBool(isRunningHash, false);
        }

        if (isGrounded && !onGround)
        {
            animator.SetBool(isGroundedHash, true);
            animator.SetBool(isJumpingHash, false);
        }

        if (!isGrounded && onGround)
        {
            animator.SetBool(isGroundedHash, false);
        }

        if (isJumping && !jumpPressed)
        {
            animator.SetBool(isJumpingHash, true);
            animator.SetBool(isGroundedHash, false);
        }

        if (!isJumping && jumpPressed)
        {
            animator.SetBool(isJumpingHash, false);
        }

        if (!isGrounded && !isJumping && !isFalling)
        {
            animator.SetBool(isFallingHash, true);
        }

        if ((isGrounded || isJumping) && isFalling)
        {
            animator.SetBool(isFallingHash, false);
        }

        animator.SetBool(isAimingHash, isAiming);

        float targetAimVertical = isAiming ? controller.AimVertical : 0f;
        currentAimVertical = Mathf.Lerp(currentAimVertical, targetAimVertical, Time.deltaTime * aimBlendSmooth);
        animator.SetFloat(aimVerticalHash, currentAimVertical);
    }
}
