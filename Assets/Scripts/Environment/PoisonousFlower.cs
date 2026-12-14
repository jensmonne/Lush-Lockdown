using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PoisonousFlower : MonoBehaviour
{
    [Tooltip("Found in the scene if left empty.")]
    [SerializeField] private HealthScript healthScript;
    [SerializeField] private Volume volume;
    [SerializeField] public float countdownDuration = 5f;
    [SerializeField] private float recoveryDuration = 5f;
    [SerializeField] private string playerTag = "Player";

    [Header("Vignette Settings")]
    [SerializeField] private float startIntensity = 0f;
    [SerializeField] private float maxIntensity = 0.75f;

    private Vignette _vignette;
    private Collider _triggerCollider;
    private Coroutine _timerCoroutine;
    public float _remainingTime;
    private bool _isInside;
    private bool _isDead;

    private void Awake()
    {
        if (volume == null) volume = GetComponent<Volume>();
        if (healthScript == null) healthScript = FindAnyObjectByType<HealthScript>();
        if (_triggerCollider == null) _triggerCollider = GetComponent<Collider>();

        _remainingTime = countdownDuration;

        if (volume != null && volume.profile != null)
        {
            if (volume.profile.TryGet(out _vignette)) UpdateVignetteFromRemainingTime();
            else Debug.LogWarning("PoisonousFlower: no Vignette override on the Volume profile, so there is no poison effect.", this);
        }
    }

    public void ResetFlower()
    {
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        _isDead = false;
        _isInside = IsPlayerCurrentlyInside();
        _remainingTime = countdownDuration;
        UpdateVignetteFromRemainingTime();

        if (_isInside)
        {
            RestartTimerLoop();
        }
    }

    private bool IsPlayerCurrentlyInside()
    {
        if (_triggerCollider == null) _triggerCollider = GetComponent<Collider>();
        if (_triggerCollider == null) return false;

        Bounds bounds = _triggerCollider.bounds;
        Collider[] hits = Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].CompareTag(playerTag))
            {
                return true;
            }
        }

        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isDead || !other.CompareTag(playerTag)) return;

        _isInside = true;
        RestartTimerLoop();
    }

    private void OnTriggerExit(Collider other)
    {
        if (_isDead || !other.CompareTag(playerTag)) return;

        _isInside = false;
        RestartTimerLoop();
    }

    private void RestartTimerLoop()
    {
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
        }

        _timerCoroutine = StartCoroutine(FlowerLoop());
    }

    private IEnumerator FlowerLoop()
    {
        while (!_isDead)
        {
            if (_isInside)
            {
                _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);
                UpdateVignetteFromRemainingTime();

                if (_remainingTime <= 0f)
                {
                    _timerCoroutine = null;
                    _isDead = true;
                    if (healthScript != null) healthScript.Death();
                    yield break;
                }
            }
            else
            {
                float safeRecovery = Mathf.Max(0.01f, recoveryDuration);
                float recoveryRate = countdownDuration / safeRecovery;

                _remainingTime = Mathf.Min(countdownDuration, _remainingTime + recoveryRate * Time.deltaTime);
                UpdateVignetteFromRemainingTime();

                if (_remainingTime >= countdownDuration)
                {
                    _timerCoroutine = null;
                    yield break;
                }
            }

            yield return null;
        }
    }

    private void UpdateVignetteFromRemainingTime()
    {
        if (_vignette == null || countdownDuration <= 0f) return;

        float dangerProgress = 1f - Mathf.Clamp01(_remainingTime / countdownDuration);
        _vignette.intensity.value = Mathf.Lerp(startIntensity, maxIntensity, dangerProgress);
    }
}