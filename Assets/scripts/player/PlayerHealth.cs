using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float invulnerabilityDuration = 0.4f;

    [Header("Hit Flash")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.45f;
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Death & Game Over")]
    [SerializeField] private Animator animator;
    [SerializeField] private pauseMenu menu;
    [SerializeField] private string hurtTriggerName = "hurt";
    [SerializeField] private string deathTriggerName = "death";
    [SerializeField] private string isDeadBoolName = "isDead";
    [SerializeField] private string deathStateName = "death";
    [SerializeField] private float deathFallbackDuration = 1.5f; // czas do Game Over, zanim dodasz klip animacji œmierci

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<int, int> OnHealthChanged;
    public event Action OnPlayerDied;
    public event Action OnDeathSequenceFinished;

    private characterController playerController;
    private weaponController weapon;
    private animScriptController animController;
    private Rigidbody2D rb2D;

    // ZMIANA: struktury i listy do mrugania przez Emission na wszystkich materia³ach modelu
    private struct MaterialFlashData
    {
        public Material material;
        public Color originalEmission;
        public bool hadEmissionKeyword;
    }

    private struct SpriteFlashData
    {
        public SpriteRenderer spriteRenderer;
        public Color originalColor;
    }

    private readonly List<MaterialFlashData> meshMaterials = new List<MaterialFlashData>();
    private readonly List<SpriteFlashData> spriteRenderers = new List<SpriteFlashData>();
    private Coroutine flashCoroutine;

    private int hurtTriggerHash;
    private int deathTriggerHash;
    private int isDeadBoolHash;

    private float invulnerabilityTimer;
    private bool isGamePaused;
    private bool gameOverTriggered;

    // ZMIANA: ID w³aœciwoœci Emission zamiast _BaseColor/_Color
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (menu == null)
        {
            menu = FindObjectOfType<pauseMenu>();
        }

        CurrentHealth = Mathf.Max(1, maxHealth);

        playerController = GetComponent<characterController>();
        weapon = GetComponentInChildren<weaponController>(true);
        animController = GetComponent<animScriptController>();
        rb2D = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        hurtTriggerHash = !string.IsNullOrEmpty(hurtTriggerName) ? Animator.StringToHash(hurtTriggerName) : 0;
        deathTriggerHash = !string.IsNullOrEmpty(deathTriggerName) ? Animator.StringToHash(deathTriggerName) : 0;
        isDeadBoolHash = !string.IsNullOrEmpty(isDeadBoolName) ? Animator.StringToHash(isDeadBoolName) : 0;

        CacheRenderers();
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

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
    }

    private void Update()
    {
        if (isGamePaused)
        {
            return;
        }

        if (invulnerabilityTimer > 0f)
        {
            invulnerabilityTimer -= Time.deltaTime;
        }
    }

    private void FixedUpdate()
    {
        // Po œmierci zatrzymujemy œlizg poziomy, ale zostawiamy grawitacjê (gdyby gracz zgin¹³ w powietrzu)
        if (IsDead && rb2D != null)
        {
            rb2D.velocity = new Vector2(0f, rb2D.velocity.y);
        }
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || isGamePaused || amount <= 0 || invulnerabilityTimer > 0f)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        invulnerabilityTimer = invulnerabilityDuration;

        TriggerHitFlash();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
        {
            Die();
        }
        else if (HasAnimatorParameter(hurtTriggerHash, AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger(hurtTriggerHash);
        }
    }

    private void Die()
    {
        IsDead = true;

        if (playerController != null) playerController.enabled = false;
        if (weapon != null) weapon.enabled = false;
        if (animController != null) animController.enabled = false;

        if (rb2D != null)
        {
            rb2D.velocity = new Vector2(0f, rb2D.velocity.y);
        }

        ResetMovementAnimParameters();
        TriggerDeathAnimation();

        OnPlayerDied?.Invoke();
        StartCoroutine(WaitForDeathAnimationRoutine());
    }

    private IEnumerator WaitForDeathAnimationRoutine()
    {
        bool enteredDeathState = false;
        float elapsed = 0f;

        while (!gameOverTriggered)
        {
            if (isGamePaused)
            {
                yield return null;
                continue;
            }

            elapsed += Time.deltaTime;

            if (animator != null && animator.runtimeAnimatorController != null && !string.IsNullOrEmpty(deathStateName))
            {
                AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
                bool inDeathNow = current.IsName(deathStateName);

                if (inDeathNow)
                {
                    enteredDeathState = true;

                    // Stan œmierci zazwyczaj nie wraca do Idle — koñczymy, gdy klip dojdzie do 100%
                    if (!animator.IsInTransition(0) && current.normalizedTime >= 1f)
                    {
                        break;
                    }
                }
                else if (enteredDeathState)
                {
                    break;
                }
            }

            // Bezpiecznik: odpala Game Over równie¿ teraz, zanim dodasz klip animacji œmierci
            if (!enteredDeathState && elapsed >= deathFallbackDuration)
            {
                break;
            }

            yield return null;
        }

        NotifyDeathSequenceFinished();
    }

    // Mo¿esz te¿ wywo³aæ tê metodê z Animation Eventu na koñcu klipu œmierci
    public void NotifyDeathSequenceFinished()
    {
        if (gameOverTriggered)
        {
            return;
        }

        gameOverTriggered = true;
        OnDeathSequenceFinished?.Invoke();

        if (menu != null)
        {
            menu.ShowFailScreen();
        }
    }

    private void ResetMovementAnimParameters()
    {
        SetBoolIfExists("isWalking", false);
        SetBoolIfExists("isRunning", false);
        SetBoolIfExists("isAiming", false);
        SetBoolIfExists("isJumping", false);
        SetBoolIfExists("isFalling", false);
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

    private void SetBoolIfExists(string paramName, bool value)
    {
        int hash = Animator.StringToHash(paramName);
        if (HasAnimatorParameter(hash, AnimatorControllerParameterType.Bool))
        {
            animator.SetBool(hash, value);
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

    // ZMIANA: zbieranie wszystkich materia³ów MeshRenderer/SkinnedMeshRenderer oraz SpriteRenderer
    private void CacheRenderers()
    {
        meshMaterials.Clear();
        spriteRenderers.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            if (r is SpriteRenderer sr)
            {
                spriteRenderers.Add(new SpriteFlashData
                {
                    spriteRenderer = sr,
                    originalColor = sr.color
                });
                continue;
            }

            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
            {
                continue;
            }

            Material[] mats = r.materials;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null || !mat.HasProperty(EmissionColorId))
                {
                    continue;
                }

                bool hadKeyword = mat.IsKeywordEnabled("_EMISSION");
                Color origEmission = hadKeyword ? mat.GetColor(EmissionColorId) : Color.black;

                meshMaterials.Add(new MaterialFlashData
                {
                    material = mat,
                    originalEmission = origEmission,
                    hadEmissionKeyword = hadKeyword
                });
            }
        }
    }

    // ZMIANA: sprawdzenie nowych list materia³ów i sprite'ów
    private void TriggerHitFlash()
    {
        if ((meshMaterials.Count == 0 && spriteRenderers.Count == 0) || flashDuration <= 0f)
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
            if (!isGamePaused)
            {
                float t = elapsed / flashDuration;
                float currentBlend = Mathf.Lerp(flashStrength, 0f, t);
                ApplyFlashBlend(currentBlend);
                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        ApplyFlashBlend(0f);
        flashCoroutine = null;
    }

    // ZMIANA: aplikowanie b³ysku przez _EmissionColor dla modeli 3D oraz kolor dla SpriteRenderer
    private void ApplyFlashBlend(float blend)
    {
        for (int i = 0; i < spriteRenderers.Count; i++)
        {
            SpriteFlashData data = spriteRenderers[i];
            if (data.spriteRenderer != null)
            {
                data.spriteRenderer.color = Color.Lerp(data.originalColor, flashColor, blend);
            }
        }

        for (int i = 0; i < meshMaterials.Count; i++)
        {
            MaterialFlashData data = meshMaterials[i];
            if (data.material == null) continue;

            if (blend > 0.001f)
            {
                data.material.EnableKeyword("_EMISSION");
                data.material.SetColor(EmissionColorId, data.originalEmission + flashColor * blend);
            }
            else
            {
                data.material.SetColor(EmissionColorId, data.originalEmission);
                if (!data.hadEmissionKeyword)
                {
                    data.material.DisableKeyword("_EMISSION");
                }
            }
        }
    }
}
