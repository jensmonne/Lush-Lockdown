using UnityEngine;
using System.Collections;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class HealthScript : MonoBehaviour
{
    [SerializeField] private PlayerSounds playerSounds;
    [SerializeField] private ResetScript resetScript;
    [SerializeField] private Volume volume;

    [SerializeField] private float flashDuration = 0.5f;
    private float deathPostExposure = -15f;

    private bool _isDead;

    public bool IsDead => _isDead;
    private Vignette _vignette;
    private ColorAdjustments _colorAdjustments;

    private LiftGammaGain liftGammaGain;
    private Coroutine flashRoutine;
    private Coroutine respawnRoutine;

    private static readonly Vector4 Neutral = new Vector4(1f, 1f, 1f, 0f);
    private static readonly Vector4 RedShift = new Vector4(1.35f, 0.7f, 0.7f, 0f);

    private void Awake()
    {
        if (volume == null) volume = GetComponent<Volume>();
        if (playerSounds == null) playerSounds = GetComponent<PlayerSounds>();

        if (volume == null || volume.profile == null) return;

        volume.profile.TryGet(out _vignette);
        volume.profile.TryGet(out _colorAdjustments);
        if (volume.profile.TryGet(out liftGammaGain))
        {
            liftGammaGain.lift.overrideState = true;
            liftGammaGain.gamma.overrideState = true;
            liftGammaGain.gain.overrideState = true;
            ResetColor();
        }
    }

    public void ResetHealth()
    {
        _isDead = false;

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (respawnRoutine != null)
        {
            StopCoroutine(respawnRoutine);
            respawnRoutine = null;
        }

        if (_vignette != null)
        {
            _vignette.intensity.Override(0f);
            _vignette.smoothness.Override(0.2f);
            _vignette.color.Override(Color.black);
        }

        if (_colorAdjustments != null)
        {
            _colorAdjustments.colorFilter.Override(Color.white);
            _colorAdjustments.postExposure.Override(0f);
        }

        ResetColor();
    }

    public void Death()
    {
        if (_isDead) return;
        _isDead = true;
        if (flashRoutine != null) StopCoroutine(flashRoutine); // don't let a hurt flash fade over the blackout
        if (playerSounds != null) playerSounds.DeathSFX();
        Debug.Log("Player died!");

        if (_vignette != null)
        {
            _vignette.color.Override(Color.black);
            _vignette.smoothness.Override(1f);
            _vignette.intensity.Override(1f);
        }

        if (_colorAdjustments != null)
        {
            _colorAdjustments.colorFilter.Override(Color.black);
            _colorAdjustments.postExposure.Override(deathPostExposure);
        }

        if (respawnRoutine != null) StopCoroutine(respawnRoutine);
        respawnRoutine = StartCoroutine(RespawnDelay());
    }

    private IEnumerator RespawnDelay()
    {
        yield return new WaitForSeconds(3f);
        resetScript.Respawn();
        respawnRoutine = null;
    }

    public void Hurt()
    {
        if (_isDead) return;
        if (playerSounds != null) playerSounds.HurtSFX();
        StartRedFlash();
    }

    private void StartRedFlash()
    {
        if (liftGammaGain == null) return;

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FadeFromRed());
    }

    private IEnumerator FadeFromRed()
    {
        SetRed();
        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flashDuration);

            liftGammaGain.lift.value = Vector4.Lerp(RedShift, Neutral, t);
            liftGammaGain.gamma.value = Vector4.Lerp(RedShift, Neutral, t);
            liftGammaGain.gain.value = Vector4.Lerp(RedShift, Neutral, t);

            yield return null;
        }

        ResetColor();
        flashRoutine = null;
    }

    private void SetRed()
    {
        liftGammaGain.lift.value = RedShift;
        liftGammaGain.gamma.value = RedShift;
        liftGammaGain.gain.value = RedShift;
    }

    private void ResetColor()
    {
        liftGammaGain.lift.value = Neutral;
        liftGammaGain.gamma.value = Neutral;
        liftGammaGain.gain.value = Neutral;
    }
}