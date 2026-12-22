using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(LineRenderer))]
public class BulletTracer : MonoBehaviour
{
    [Header("Timing & Length")]
    [SerializeField] private float lifetime = 0.06f;
    [SerializeField] private float startOffset = 0.3f;
    [SerializeField] private float maxLength = 3.2f;
    [SerializeField, Range(0f, 0.6f)] private float lengthRandomness = 0.35f;
    [SerializeField, Range(0f, 0.9f)] private float tailTravel = 0.45f;

    [Header("Subtle Look")]
    [SerializeField] private float startWidth = 0.025f;
    [SerializeField] private float endWidth = 0.008f;
    [SerializeField] private Color tracerColor = new Color(1f, 0.9f, 0.7f, 1f);
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.45f;

    private LineRenderer line;
    private Vector3 originPos;
    private Vector3 targetPos;
    private float elapsed;

    private Gradient gradient;
    private GradientColorKey[] colorKeys;
    private GradientAlphaKey[] alphaKeys;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 3; // 3 wierzcho³ki, ¿eby œrodek gradientu (0.15) by³ faktycznie renderowany
        line.useWorldSpace = true;

        gradient = new Gradient();
        colorKeys = new GradientColorKey[2];
        alphaKeys = new GradientAlphaKey[3];
    }

    public void Init(Vector3 start, Vector3 end)
    {
        Vector3 delta = end - start;
        float fullDist = delta.magnitude;

        if (fullDist <= startOffset)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 dir = delta / fullDist;
        float randomMax = maxLength * Random.Range(1f - lengthRandomness, 1f);
        float visualDist = Mathf.Min(fullDist, randomMax);

        originPos = start + dir * Mathf.Min(startOffset, visualDist * 0.35f);
        targetPos = start + dir * visualDist;
        elapsed = 0f;

        UpdatePositions(originPos);
        ApplyAlpha(1f);
        line.startWidth = startWidth;
        line.endWidth = endWidth;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);

        Vector3 currentStart = Vector3.Lerp(originPos, targetPos, t * tailTravel);
        UpdatePositions(currentStart);

        float lifeAlpha = 1f - t;
        ApplyAlpha(lifeAlpha);
        line.startWidth = startWidth * lifeAlpha;
        line.endWidth = endWidth * lifeAlpha;

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void UpdatePositions(Vector3 currentStart)
    {
        line.SetPosition(0, currentStart);
        line.SetPosition(1, Vector3.Lerp(currentStart, targetPos, 0.15f));
        line.SetPosition(2, targetPos);
    }

    private void ApplyAlpha(float lifeAlpha)
    {
        colorKeys[0] = new GradientColorKey(tracerColor, 0f);
        colorKeys[1] = new GradientColorKey(tracerColor, 1f);

        float peak = maxAlpha * lifeAlpha;
        alphaKeys[0] = new GradientAlphaKey(0f, 0f);
        alphaKeys[1] = new GradientAlphaKey(peak, 0.15f);
        alphaKeys[2] = new GradientAlphaKey(0f, 1f);

        gradient.SetKeys(colorKeys, alphaKeys);
        line.colorGradient = gradient;
    }
}