using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LowburnFlashLightURP : MonoBehaviour
{
    [SerializeField] private Light targetLight;
    [SerializeField] private float peakIntensity = 4.5f;
    [SerializeField] private float holdTime = 0.0f;
    [SerializeField] private float fadeTime = 0.10f;
    [SerializeField] private int steps = 4;

    private float _timer = -1f;

    private void Awake()
    {
        if (targetLight == null) targetLight = GetComponent<Light>();
        SetOff();
    }

    public void Trigger()
    {
        if (targetLight == null) return;
        _timer = 0f;
        targetLight.enabled = true;
        targetLight.intensity = peakIntensity;
    }

    private void Update()
    {
        if (_timer < 0f || targetLight == null) return;

        _timer += Time.deltaTime;
        if (_timer <= holdTime)
        {
            targetLight.intensity = peakIntensity;
            return;
        }

        float k = 1f - (_timer - holdTime) / Mathf.Max(fadeTime, 0.0001f);
        if (k <= 0f)
        {
            SetOff();
            return;
        }

        float s = Mathf.Max(steps, 1);
        float stepped = Mathf.Ceil(k * s) / s;
        targetLight.intensity = peakIntensity * stepped;
    }

    private void SetOff()
    {
        _timer = -1f;
        if (targetLight != null)
        {
            targetLight.intensity = 0f;
            targetLight.enabled = false;
        }
    }
}
