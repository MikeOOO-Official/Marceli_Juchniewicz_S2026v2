using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class weaponController : MonoBehaviour
{
    [SerializeField] private characterController controller;
    [SerializeField] private Transform firePoint;
    [SerializeField] private LayerMask hitMask;
    [SerializeField] private float fireRate;
    [SerializeField] private float range;
    [SerializeField] private int damage;
    [SerializeField] private float fullDamageDistance = 0.4f;
    [SerializeField, Range(0f, 1f)] private float minDamageMultiplier = 0.2f;
    [SerializeField, Min(1f)] private float damageFalloffPower = 2.0f;
    [SerializeField] private float knockbackForcePerPellet = 1.5f;
    [SerializeField] private float fullKnockbackDistance = 2f;
    [SerializeField, Range(0f, 1f)] private float minKnockbackMultiplier = 0.15f;
    [SerializeField, Min(1f)] private float knockbackFalloffPower = 2.5f;
    [SerializeField] private int pellets;
    [SerializeField] private float spreadAngle;
    [SerializeField] private bool snapToThreeZones = true;
    [SerializeField] private float zoneUpAngle = 35f;
    [SerializeField] private float zoneDownAngle = -35f;
    [SerializeField] private Animator animator;
    [SerializeField] private string shootTriggerName = "shoot";
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private Transform muzzleFlashRoot;
    [SerializeField] private LowburnFlashLightURP muzzleFlashLight;
    [SerializeField] private bool alignMuzzleFlashToShotDirection = false;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shootClip;
    [SerializeField] private GameObject hitImpactPrefab;
    [SerializeField] private BulletTracer tracerPrefab;
    [SerializeField, Range(0f, 1f)] private float tracerChance = 1f;
    [SerializeField] private float hitImpactLifetime = 1.5f;
    [SerializeField] private float hitImpactSurfaceOffset = 0.02f;
    [SerializeField] private bool debugLogs = false;
    [SerializeField] private float fallbackLockDuration = 2.2f;
    [SerializeField] private string aimStateName = "AimTree";
    [SerializeField] private string shootStateName = "shoot";   
    [SerializeField] private string reloadStateName = "reload"; 

    public bool IsShotLocked { get; private set; }
    private float lockReleaseTime;
    private bool hasEnteredShotSequence; 

    private Transform muzzleFlashParent;
    private Vector3 muzzleFlashLocalPos;
    private Quaternion muzzleFlashLocalRot;

    private float nextFireTime;
    private bool isGamePaused;
    private int shootTriggerHash;
    private ParticleSystem[] muzzleFlashSystems;

    private void Awake()
    {
        if (controller == null)
        {
            controller = GetComponentInParent<characterController>();
        }

        if (animator == null && controller != null)
        {
            animator = controller.GetComponent<Animator>();
        }

        shootTriggerHash = Animator.StringToHash(shootTriggerName);
        CacheMuzzleFlashComponents();

        if (muzzleFlashRoot != null)
        {
            muzzleFlashParent = muzzleFlashRoot.parent;
            muzzleFlashLocalPos = muzzleFlashRoot.localPosition;
            muzzleFlashLocalRot = muzzleFlashRoot.localRotation;
            muzzleFlashRoot.SetParent(null, true);
        }
    }

    private void OnValidate()
    {
        CacheMuzzleFlashComponents();
    }

    private void OnEnable()
    {
        pauseMenu.OnPauseChanged += HandlePauseChanged;
    }

    private void OnDisable()
    {
        pauseMenu.OnPauseChanged -= HandlePauseChanged;
    }

    private void OnDestroy()
    {
        if (muzzleFlashRoot != null && muzzleFlashParent != null)
        {
            Destroy(muzzleFlashRoot.gameObject);
        }
    }

    private void HandlePauseChanged(bool paused)
    {
        isGamePaused = paused;
    }

    private void Update()
    {
        if (isGamePaused || controller == null)
        {
            return;
        }

        
        if (IsShotLocked)
        {
            if (IsInShotOrReloadState())
            {
                hasEnteredShotSequence = true;
            }
            else if (hasEnteredShotSequence || Time.time >= lockReleaseTime)
            {
                if (debugLogs && !hasEnteredShotSequence)
                {
                    Debug.Log("Odblokowano przez fallbackLockDuration (Animator nie wszed³ w stan shoot/reload).");
                }
                OnShotSequenceFinished();
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (controller.IsAiming && !IsShotLocked && Time.time >= nextFireTime && IsAnimatorReadyToShoot())
            {
                Fire();
            }
        }
    }

    private void Fire()
    {
        IsShotLocked = true;
        hasEnteredShotSequence = false; 
        lockReleaseTime = Time.time + fallbackLockDuration;
        nextFireTime = Time.time + fireRate;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        float baseAngle = GetAimAngleForShot();

        if (animator != null && !string.IsNullOrEmpty(shootTriggerName))
        {
            animator.SetTrigger(shootTriggerHash);
        }

        float facingAngleDeg = controller.IsFacingRight ? baseAngle : (180f - baseAngle);
        TriggerMuzzleFlash(facingAngleDeg);

        if (audioSource != null && shootClip != null)
        {
            audioSource.PlayOneShot(shootClip);
        }

        for (int i = 0; i < pellets; i++)
        {
            float spread = pellets > 1 || spreadAngle > 0f
                ? Random.Range(-spreadAngle * 0.5f, spreadAngle * 0.5f)
                : 0f;
            float finalAngleDeg = controller.IsFacingRight ? (baseAngle + spread) : (180f - (baseAngle + spread));
            float rad = finalAngleDeg * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

            RaycastHit2D hit = Physics2D.Raycast(origin, direction, range, hitMask);

            if (debugLogs)
            {
                Debug.Log($"FIRE | origin={origin} | dir={direction} | hit={(hit.collider != null ? hit.collider.name : "BRAK")}");
            }

            Vector3 endPoint = hit.collider != null
                ? new Vector3(hit.point.x, hit.point.y, origin.z)
                : origin + (Vector3)(direction * range);

            if (debugLogs)
            {
                Debug.DrawLine(origin, endPoint, Color.yellow, 0.15f);
            }

            if (hit.collider != null)
            {
                SpawnHitImpact(endPoint, hit.normal);

                int finalDamage = CalculateDamage(hit.distance);
                EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();

                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(finalDamage);
                }
                else
                {
                    hit.collider.SendMessage("TakeDamage", finalDamage, SendMessageOptions.DontRequireReceiver);
                }

                // Odrzut tylko jeœli przeciwnik nadal ¿yje
                if (enemyHealth == null || !enemyHealth.IsDead)
                {
                    EnemyMovement enemy = hit.collider.GetComponentInParent<EnemyMovement>();
                    if (enemy != null)
                    {
                        float knockbackForce = CalculateKnockbackForce(hit.distance);
                        enemy.ApplyKnockback(direction, knockbackForce);
                    }
                }
            }
        }
    }

    private void CacheMuzzleFlashComponents()
    {
        Transform root = muzzleFlashRoot != null
            ? muzzleFlashRoot
            : (muzzleFlash != null ? muzzleFlash.transform : null);

        if (root != null)
        {
            muzzleFlashSystems = root.GetComponentsInChildren<ParticleSystem>(true);
            if (muzzleFlashLight == null)
            {
                muzzleFlashLight = root.GetComponentInChildren<LowburnFlashLightURP>(true);
            }
        }
        else if (muzzleFlash != null)
        {
            muzzleFlashSystems = new[] { muzzleFlash };
            if (muzzleFlashLight == null)
            {
                muzzleFlashLight = muzzleFlash.GetComponentInChildren<LowburnFlashLightURP>(true);
            }
        }
        else
        {
            muzzleFlashSystems = null;
        }
    }

    private void TriggerMuzzleFlash(float shotAngleDeg)
    {
        Transform root = muzzleFlashRoot != null
            ? muzzleFlashRoot
            : (muzzleFlash != null ? muzzleFlash.transform : null);

        if (muzzleFlashRoot != null && muzzleFlashParent != null)
        {
            muzzleFlashRoot.position = muzzleFlashParent.TransformPoint(muzzleFlashLocalPos);
            muzzleFlashRoot.rotation = muzzleFlashParent.rotation * muzzleFlashLocalRot;
        }

        if (root != null && alignMuzzleFlashToShotDirection)
        {
            float rad = shotAngleDeg * Mathf.Deg2Rad;
            Vector3 shotDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            root.rotation = Quaternion.LookRotation(shotDir, Vector3.up);
        }

        if (muzzleFlashSystems != null && muzzleFlashSystems.Length > 0)
        {
            for (int i = 0; i < muzzleFlashSystems.Length; i++)
            {
                ParticleSystem ps = muzzleFlashSystems[i];
                if (ps == null)
                {
                    continue;
                }

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(true);
            }
        }
        else if (muzzleFlash != null)
        {
            muzzleFlash.Play(true);
        }

        if (muzzleFlashLight != null)
        {
            muzzleFlashLight.Trigger();
        }
    }

    private float GetAimAngleForShot()
    {
        if (!snapToThreeZones)
        {
            return controller.AimAngle;
        }

        if (controller.AimVertical > 0.5f) return zoneUpAngle;
        if (controller.AimVertical < -0.5f) return zoneDownAngle;
        return 0f;
    }

    private void SpawnTracer(Vector3 start, Vector3 end)
    {
        if (tracerPrefab == null) return;

        BulletTracer tracer = Instantiate(tracerPrefab, start, Quaternion.identity);
        tracer.Init(start, end);
    }

    private void SpawnHitImpact(Vector3 point, Vector3 normal)
    {
        if (hitImpactPrefab == null) return;

        Vector3 safeNormal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
        Vector3 spawnPos = point + safeNormal * hitImpactSurfaceOffset;
        Quaternion spawnRot = Quaternion.LookRotation(safeNormal);
        GameObject impact = Instantiate(hitImpactPrefab, spawnPos, spawnRot);
        Destroy(impact, hitImpactLifetime);
    }

    private bool IsAnimatorReadyToShoot()
    {
        if (animator == null || string.IsNullOrEmpty(aimStateName))
        {
            return true;
        }

        if (animator.IsInTransition(0))
        {
            if (debugLogs)
            {
                Debug.Log("Strza³ zablokowany: Animator jest w trakcie przejœcia (IsInTransition).");
            }
            return false;
        }

        bool isInAimState = animator.GetCurrentAnimatorStateInfo(0).IsName(aimStateName);

        if (!isInAimState && debugLogs)
        {
            Debug.Log($"Strza³ zablokowany: Animator nie jest w stanie '{aimStateName}'. SprawdŸ dok³adn¹ nazwê klocka w oknie Animator.");
        }

        return isInAimState;
    }

    
    private bool IsInShotOrReloadState()
    {
        if (animator == null)
        {
            return false;
        }

        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        if (current.IsName(shootStateName) || current.IsName(reloadStateName))
        {
            return true;
        }

        if (animator.IsInTransition(0))
        {
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
            if (next.IsName(shootStateName) || next.IsName(reloadStateName))
            {
                return true;
            }
        }

        return false;
    }

    public void OnShotSequenceFinished()
    {
        IsShotLocked = false;
        hasEnteredShotSequence = false; 

        if (animator != null && !string.IsNullOrEmpty(shootTriggerName))
        {
            animator.ResetTrigger(shootTriggerHash);
        }

        if (debugLogs)
        {
            Debug.Log("Odblokowano po prze³adowaniu!");
        }
    }

    private float CalculateKnockbackForce(float hitDistance)
    {
        if (range <= fullKnockbackDistance)
        {
            return knockbackForcePerPellet;
        }

        float t = Mathf.InverseLerp(fullKnockbackDistance, range, hitDistance);
        float curve = Mathf.Pow(1f - t, knockbackFalloffPower);
        float multiplier = Mathf.Lerp(minKnockbackMultiplier, 1f, curve);
        return knockbackForcePerPellet * multiplier;
    }

    private int CalculateDamage(float hitDistance)
    {
        if (range <= fullDamageDistance)
        {
            return damage;
        }

        float t = Mathf.InverseLerp(fullDamageDistance, range, hitDistance);
        float curve = Mathf.Pow(1f - t, damageFalloffPower);
        float multiplier = Mathf.Lerp(minDamageMultiplier, 1f, curve);

        int scaledDamage = Mathf.RoundToInt(damage * multiplier);
        return minDamageMultiplier > 0f ? Mathf.Max(1, scaledDamage) : scaledDamage;
    }

}
