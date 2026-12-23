using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(PlayerAwarenessController))]
public class EnemyAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private int attackDamage = 20;
    [SerializeField] private float attackRange = 1.5f;      // ustaw nieco wiêksze ni¿ stoppingDistance w EnemyMovement!
    [SerializeField] private float verticalTolerance = 1.2f; // nie atakuje, jeœli gracz jest wysoko nad nim
    [SerializeField] private float attackWindup = 0.25f;     // krótki zamach przed zadaniem obra¿eñ (mo¿na przerwaæ strza³em)
    [SerializeField] private float attackCooldown = 1.2f;

    [Header("Animation (opcjonalnie na przysz³oœæ)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTriggerName = "attack";

    private PlayerAwarenessController playerAwareness;
    private EnemyMovement enemyMovement;
    private EnemyHealth enemyHealth;
    private PlayerHealth playerHealth;

    private int attackTriggerHash;
    private float nextAttackTime;
    private bool isAttacking;
    private bool isGamePaused;

    private void Awake()
    {
        playerAwareness = GetComponent<PlayerAwarenessController>();
        enemyMovement = GetComponent<EnemyMovement>();
        enemyHealth = GetComponent<EnemyHealth>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        attackTriggerHash = !string.IsNullOrEmpty(attackTriggerName) ? Animator.StringToHash(attackTriggerName) : 0;

        playerHealth = FindObjectOfType<PlayerHealth>();
    }

    private void OnEnable()
    {
        pauseMenu.OnPauseChanged += HandlePauseChanged;
    }

    private void OnDisable()
    {
        pauseMenu.OnPauseChanged -= HandlePauseChanged;
        isAttacking = false;
    }

    private void HandlePauseChanged(bool paused)
    {
        isGamePaused = paused;
    }

    private void Update()
    {
        if (isGamePaused || isAttacking || Time.time < nextAttackTime)
        {
            return;
        }

        if (!CanAttack())
        {
            return;
        }

        if (IsPlayerInAttackRange())
        {
            StartCoroutine(AttackRoutine());
        }
    }

    private bool CanAttack()
    {
        if (playerHealth == null || playerHealth.IsDead)
        {
            return false;
        }

        if (enemyHealth != null && enemyHealth.IsDead)
        {
            return false;
        }

        if (enemyMovement != null && (enemyMovement.IsKnockedBack || enemyMovement.IsStunned || !enemyMovement.IsGrounded()))
        {
            return false;
        }

        return true;
    }

    private bool IsPlayerInAttackRange()
    {
        if (playerAwareness == null || !playerAwareness.awareOfPlayer)
        {
            return false;
        }

        bool closeHorizontally = playerAwareness.horizontalDistanceToPlayer <= attackRange;
        bool closeVertically = Mathf.Abs(playerAwareness.deltaToPlayer.y) <= verticalTolerance;
        return closeHorizontally && closeVertically;
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        TriggerAttackAnimation();

        float elapsed = 0f;
        while (elapsed < attackWindup)
        {
            // Przerwanie ataku, jeœli w trakcie zamachu zombie zginie lub dostanie knockback/stuna
            if (!CanAttack())
            {
                isAttacking = false;
                yield break;
            }

            if (!isGamePaused)
            {
                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        if (CanAttack() && IsPlayerInAttackRange())
        {
            playerHealth.TakeDamage(attackDamage);
        }

        nextAttackTime = Time.time + attackCooldown;
        isAttacking = false;
    }

    private void TriggerAttackAnimation()
    {
        if (animator == null || animator.runtimeAnimatorController == null || attackTriggerHash == 0)
        {
            return;
        }

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].nameHash == attackTriggerHash && parameters[i].type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(attackTriggerHash);
                return;
            }
        }
    }
}
