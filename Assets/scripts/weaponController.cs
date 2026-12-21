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
    [SerializeField] private int pellets;            
    [SerializeField] private float spreadAngle;       
    [SerializeField] private bool snapToThreeZones = true;
    [SerializeField] private float zoneUpAngle = 35f;
    [SerializeField] private float zoneDownAngle = -35f;   
    [SerializeField] private Animator animator;
    [SerializeField] private string shootTriggerName = "shoot";
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shootClip;
    [SerializeField] private GameObject hitImpactPrefab;

    private float nextFireTime;
    private bool isGamePaused;
    private int shootTriggerHash;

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
        if (isGamePaused || controller == null)
        {
            return;
        }

        Debug.Log($"LPM | paused={isGamePaused} | IsAiming={controller.IsAiming} | cooldownOK={Time.time >= nextFireTime}");

        if (controller.IsAiming && Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            Fire();
        }
    }

    private void Fire()
    {
        nextFireTime = Time.time + fireRate;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        float baseAngle = GetAimAngleForShot();        

        if (animator != null && !string.IsNullOrEmpty(shootTriggerName))
        {
            animator.SetTrigger(shootTriggerHash);
        }

        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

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

            Debug.Log($"FIRE | origin={origin} | dir={direction} | hit={(hit.collider != null ? hit.collider.name : "BRAK")}");

            Vector3 endPoint = hit.collider != null ? (Vector3)hit.point : origin + (Vector3)(direction * range);
            Debug.DrawLine(origin, endPoint, Color.yellow, 0.15f);

            if (hit.collider != null)
            {
                if (hitImpactPrefab != null)
                {
                    Instantiate(hitImpactPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                }

                // Podmieñ na w³asny interfejs/komponent zdrowia, np. IDamageable
                hit.collider.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            }
            Debug.Log($"FIRE | origin={origin} | dir={direction} | hit={(hit.collider != null ? hit.collider.name : "BRAK")}");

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
}
