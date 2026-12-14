using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Standing near the flower poisons the player: the vignette closes in over countdownDuration seconds,
/// then the player dies. Stepping away lets the timer recover over recoveryDuration seconds.
/// </summary>
public class PoisonousFlower : MonoBehaviour
{
    [Tooltip("Found in the scene if left empty.")]
    [SerializeField] private HealthScript healthScript;
    [SerializeField] private Volume volume;
    [SerializeField] private float countdownDuration = 5f;
    [SerializeField] private float recoveryDuration = 5f;
    [SerializeField] private string playerTag = "Player";

    [Header("Vignette Settings")]
    [SerializeField] private float startIntensity = 0f;
    [SerializeField] private float maxIntensity = 0.75f;

    private Vignette _vignette;
    private Coroutine _timerCoroutine;
    private float _remainingTime;
    private bool _isInside;
    private bool _isDead;

    private void Awake()
    {
        if (volume == null) volume = GetComponent<Volume>();
        if (healthScript == null) healthScript = FindAnyObjectByType<HealthScript>();
        if (healthScript != null) healthScript.Revived += ResetFlower;

        _remainingTime = countdownDuration;

        if (volume != null && volume.profile != null)
        {
            if (volume.profile.TryGet(out _vignette)) UpdateVignetteFromRemainingTime();
            else Debug.LogWarning("[PoisonousFlower] No Vignette override on the Volume profile, so there is no poison effect.", this);
        }
    }

    private void OnDestroy()
    {
        if (healthScript != null) healthScript.Revived -= ResetFlower;
    }

    // After a respawn the player starts fresh: full timer, no poison vignette.
    private void ResetFlower()
    {
        if (_timerCoroutine != null) StopCoroutine(_timerCoroutine);
        _timerCoroutine = null;
        _isDead = false;
        _isInside = false;
        _remainingTime = countdownDuration;
        UpdateVignetteFromRemainingTime();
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