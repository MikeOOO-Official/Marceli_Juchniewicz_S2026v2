using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float deathDestroyDelay = 2.5f;

    [Header("Hit Flash")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.45f; // delikatnoœæ mrugniêcia (0.3 - 0.5 = subtelne)
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Animations (opcjonalnie na przysz³oœæ)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string hurtTriggerName = "hurt";
    [SerializeField] private string deathTriggerName = "death";
    [SerializeField] private string isDeadBoolName = "isDead";

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    private EnemyMovement enemyMovement;
    private PlayerAwarenessController playerAwareness;
    private Rigidbody2D rb2D;
    private Collider2D[] colliders;

    // Dane do delikatnego mrugania (obs³uguje URP 3D MeshRenderer/SkinnedMeshRenderer oraz SpriteRenderer)
    private Renderer[] renderers;
    private Color[] originalColors;
    private int[] colorPropertyIds;
    private MaterialPropertyBlock propBlock;
    private Coroutine flashCoroutine;

    private int hurtTriggerHash;
    private int deathTriggerHash;
    private int isDeadBoolHash;
    private int lastHurtAnimFrame = -1;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        CurrentHealth = Mathf.Max(1, maxHealth);

        enemyMovement = GetComponent<EnemyMovement>();
        playerAwareness = GetComponent<PlayerAwarenessController>();
        rb2D = GetComponent<Rigidbody2D>();
        colliders = GetComponentsInChildren<Collider2D>(true);

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        hurtTriggerHash = !string.IsNullOrEmpty(hurtTriggerName) ? Animator.StringToHash(hurtTriggerName) : 0;
        deathTriggerHash = !string.IsNullOrEmpty(deathTriggerName) ? Animator.StringToHash(deathTriggerName) : 0;
        isDeadBoolHash = !string.IsNullOrEmpty(isDeadBoolName) ? Animator.StringToHash(isDeadBoolName) : 0;

        CacheRenderers();
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        TriggerHitFlash();

        if (CurrentHealth <= 0)
        {
            Die();
        }
        else
        {
            TriggerHurtAnimation();
        }
    }

    private void Die()
    {
        IsDead = true;

        if (enemyMovement != null)
        {
            enemyMovement.enabled = false;
        }

        if (playerAwareness != null)
        {
            playerAwareness.enabled = false;
        }

        // Wy³¹czamy fizykê i kolizje, ¿eby martwy przeciwnik nie blokowa³ gracza ani pocisków i nie spad³ pod mapê
        if (rb2D != null)
        {
            rb2D.velocity = Vector2.zero;
            rb2D.simulated = false;
        }

        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = false;
                }
            }
        }

        TriggerDeathAnimation();
        Destroy(gameObject, deathDestroyDelay);
    }

    private void TriggerHurtAnimation()
    {
        // Zabezpieczenie pod strzelbê: odpala animacjê hurt maksymalnie raz w tej samej klatce
        if (Time.frameCount == lastHurtAnimFrame)
        {
            return;
        }

        if (HasAnimatorParameter(hurtTriggerHash, AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger(hurtTriggerHash);
            lastHurtAnimFrame = Time.frameCount;
        }
    }

    private void TriggerDeathAnimation()
    {
        if (HasAnimatorParameter(isDeadBoolHash, AnimatorControllerParameterType.Bool))
        {
            animator.SetBool(isDeadBoolHash, true);
        }

        if (HasAnimatorParameter(deathTriggerHash, AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger(deathTriggerHash);
        }
    }

    private bool HasAnimatorParameter(int paramHash, AnimatorControllerParameterType type)
    {
        if (animator == null || animator.runtimeAnimatorController == null || paramHash == 0)
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].nameHash == paramHash && parameters[i].type == type)
            {
                return true;
            }
        }

        return false;
    }

    private void CacheRenderers()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        originalColors = new Color[renderers.Length];
        colorPropertyIds = new int[renderers.Length];
        propBlock = new MaterialPropertyBlock();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            if (r is SpriteRenderer sr)
            {
                originalColors[i] = sr.color;
                colorPropertyIds[i] = 0;
            }
            else if (r.sharedMaterial != null)
            {
                if (r.sharedMaterial.HasProperty(BaseColorId))
                {
                    colorPropertyIds[i] = BaseColorId;
                    originalColors[i] = r.sharedMaterial.GetColor(BaseColorId);
                }
                else if (r.sharedMaterial.HasProperty(ColorId))
                {
                    colorPropertyIds[i] = ColorId;
                    originalColors[i] = r.sharedMaterial.GetColor(ColorId);
                }
            }
        }
    }

    private void TriggerHitFlash()
    {
        if (renderers == null || renderers.Length == 0 || flashDuration <= 0f)
        {
            return;
        }

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }

        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        float elapsed = 0f;
        while (elapsed < flashDuration)
        {
            float t = elapsed / flashDuration;
            float currentBlend = Mathf.Lerp(flashStrength, 0f, t);
            ApplyFlashBlend(currentBlend);

            elapsed += Time.deltaTime;
            yield return null;
        }

        ApplyFlashBlend(0f);
        flashCoroutine = null;
    }

    private void ApplyFlashBlend(float blend)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            Color blended = Color.Lerp(originalColors[i], flashColor, blend);

            if (r is SpriteRenderer sr)
            {
                sr.color = blended;
            }
            else if (colorPropertyIds[i] != 0)
            {
                r.GetPropertyBlock(propBlock);
                propBlock.SetColor(colorPropertyIds[i], blended);
                r.SetPropertyBlock(propBlock);
            }
        }
    }
}
