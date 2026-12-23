using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerAwarenessController))]
public class EnemyMovement : MonoBehaviour
{
    [SerializeField] private float enemySpeed = 2.5f;
    [SerializeField] private float stoppingDistance = 1.2f;
    [SerializeField] private float flipDeadZone = 0.1f;

    [Header("Ground Check")]
    [SerializeField] private Vector2 groundBoxSize = new Vector2(0.8f, 0.15f);
    [SerializeField] private float groundCastDistance = 0.9f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Knockback & Stun")] // ZMIANA: dopisano ustawienie czasu stuna
    [SerializeField] private float knockbackDuration = 0.25f;
    [SerializeField] private float knockbackUpwardVelocity = 1.5f;
    [SerializeField] private float maxKnockbackSpeed = 8f;
    [SerializeField] private float stunDuration = 0.4f; // ZMIANA: czas og³uszenia po zakoñczeniu odrzutu

    private Rigidbody2D enemyRB2D;
    private PlayerAwarenessController playerAwareness;
    private float moveDirectionX;
    private bool isFacingRight = true;
    private float knockbackTimer;
    private float stunTimer; // ZMIANA: licznik czasu stuna

    public bool IsKnockedBack => knockbackTimer > 0f;
    public bool IsStunned => knockbackTimer <= 0f && stunTimer > 0f; // ZMIANA: przyda siê póŸniej np. pod animacjê lub blokadê ataku

    private void Awake()
    {
        enemyRB2D = GetComponent<Rigidbody2D>();
        playerAwareness = GetComponent<PlayerAwarenessController>();
    }

    private void FixedUpdate()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        if (!IsGrounded())
        {
            moveDirectionX = 0f;
            return;
        }

        // ZMIANA: po knockbacku i wyl¹dowaniu wróg stoi w miejscu przez stunDuration
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            moveDirectionX = 0f;
            SetVelocity();
            return;
        }

        UpdateTargetDirection();
        UpdateFacing();
        SetVelocity();
    }

    public void ApplyKnockback(Vector2 hitDirection, float force)
    {
        if (enemyRB2D == null || force <= 0f)
        {
            return;
        }

        float dirX = Mathf.Abs(hitDirection.x) > 0.01f
            ? Mathf.Sign(hitDirection.x)
            : (isFacingRight ? -1f : 1f);

        float baseVelX = knockbackTimer > 0f ? enemyRB2D.velocity.x : 0f;
        float newVelX = Mathf.Clamp(baseVelX + dirX * force, -maxKnockbackSpeed, maxKnockbackSpeed);

        // ZMIANA: zastêpuje star¹ linijkê z newVelY
        float upwardScale = Mathf.Clamp01(Mathf.Abs(newVelX) / maxKnockbackSpeed);
        float newVelY = Mathf.Max(enemyRB2D.velocity.y, knockbackUpwardVelocity * upwardScale);

        enemyRB2D.velocity = new Vector2(newVelX, newVelY);
        knockbackTimer = knockbackDuration;
        stunTimer = Mathf.Max(stunTimer, stunDuration);
    }

    public bool IsGrounded()
    {
        return Physics2D.BoxCast(transform.position, groundBoxSize, 0f, Vector2.down, groundCastDistance, groundLayer);
    }

    private void UpdateTargetDirection()
    {
        if (playerAwareness == null || !playerAwareness.awareOfPlayer)
        {
            moveDirectionX = 0f;
            return;
        }

        if (playerAwareness.horizontalDistanceToPlayer <= stoppingDistance)
        {
            moveDirectionX = 0f;
            return;
        }

        float deltaX = playerAwareness.deltaToPlayer.x;
        if (Mathf.Abs(deltaX) > flipDeadZone)
        {
            moveDirectionX = Mathf.Sign(deltaX);
        }
        else
        {
            moveDirectionX = 0f;
        }
    }

    private void UpdateFacing()
    {
        if (playerAwareness == null || !playerAwareness.awareOfPlayer)
        {
            return;
        }

        float deltaX = playerAwareness.deltaToPlayer.x;
        if (deltaX > flipDeadZone && !isFacingRight)
        {
            isFacingRight = true;
            Flip();
        }
        else if (deltaX < -flipDeadZone && isFacingRight)
        {
            isFacingRight = false;
            Flip();
        }
    }

    private void Flip()
    {
        transform.rotation = Quaternion.Euler(0f, isFacingRight ? 0f : 180f, 0f);
    }

    private void SetVelocity()
    {
        enemyRB2D.velocity = new Vector2(moveDirectionX * enemySpeed, enemyRB2D.velocity.y);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position + Vector3.down * groundCastDistance, groundBoxSize);
    }
}
