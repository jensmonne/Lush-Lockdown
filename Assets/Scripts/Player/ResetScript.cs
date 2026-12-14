using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class ResetScript : MonoBehaviour
{
    [Header("Hazards")]
    [SerializeField] private WireHazard wireHazard;
    [SerializeField] private PoisonousFlower poisonousFlower;

    [Header("Puzzles")]
    [SerializeField] private CodeCrackerScript codeCrackerScript;
    [SerializeField] private SimonSaysMiniGame simonSaysMinigame;
    [SerializeField] private CircuitManager circuitManager;

    [Header("Other")]
    [SerializeField] private Volume volume;
    [SerializeField] private float fadeDuration = 2.0f;
    [SerializeField] private float blackExposure = -10f;
    [SerializeField] private PlayerSounds playerSounds;
    [SerializeField] private HealthScript healthScript;
    private ColorAdjustments _colorAdjustments;

    private int deathCount;

    private void Awake()
    {
        if (volume != null && volume.profile.TryGet(out _colorAdjustments))
        {
            _colorAdjustments.postExposure.overrideState = true;
            _colorAdjustments.postExposure.value = blackExposure;
        }
    }

    private void Start()
    {
        if (_colorAdjustments != null)
        {
            StartCoroutine(FadeFromBlack());
        }
    }

    public void Respawn()
    {
        deathCount++;
    
        if (_colorAdjustments != null && deathCount > 0)
        {
            healthScript.ResetHealth();
            playerSounds.RespawnSFX();
            StartCoroutine(FadeFromBlack());

        }
    }

    public IEnumerator FadeFromBlack()
    {
        float elapsed = 0f;
        float startExposure = _colorAdjustments.postExposure.value;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            _colorAdjustments.postExposure.value = Mathf.Lerp(startExposure, 0f, t);
            yield return null;
        }

        _colorAdjustments.postExposure.value = 0f;
    }

    public void ResetWire()
    {
        wireHazard.hitCounter = wireHazard.hitsBeforeDeath;
    }

    public void ResetFlower()
    {
        poisonousFlower._remainingTime = poisonousFlower.countdownDuration;
    }

    public void ResetCircuitBoard()
    {

    }

    public void ResetVaultCode()
    {
        codeCrackerScript.GenerateRandomCode();
    }

    public void ResetSimonSays()
    {

    }

    public void ResetAll()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}