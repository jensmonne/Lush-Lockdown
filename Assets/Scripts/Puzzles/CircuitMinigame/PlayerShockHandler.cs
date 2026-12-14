using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

/// <summary>
/// Shocks the player when the circuit puzzle goes wrong: controller vibration, damage,
/// and the HealthScript's hurt/death effects.
/// </summary>
public class PlayerShockHandler : MonoBehaviour
{
    [Header("UML Attributes - VR Controllers")]
    [Tooltip("Optional. Haptic Impulse Player on XR Origin > Camera Offset > Left Controller. With both empty, PlayerHaptics is used.")]
    [SerializeField] private HapticImpulsePlayer leftController;
    [Tooltip("Optional. Haptic Impulse Player on XR Origin > Camera Offset > Right Controller. With both empty, PlayerHaptics is used.")]
    [SerializeField] private HapticImpulsePlayer rightController;

    [Header("UML Attributes - Shock & Damage")]
    [SerializeField] private float shockIntensity = 0.8f;
    [SerializeField] private float shockDuration = 0.5f;
    [SerializeField] private int playerHealth = 100;
    [SerializeField] private float shockCooldown = 1.0f;

    [Header("Player")]
    [Tooltip("Optional. Plays the hurt flash/sound on every shock and the death effect at 0 health. Found in the scene if left empty.")]
    [SerializeField] private HealthScript healthScript;

    private float lastShockTime = -999f;
    private int startHealth;

    public int PlayerHealth => playerHealth;

    private void Awake()
    {
        if (healthScript == null) healthScript = FindAnyObjectByType<HealthScript>();
        if (healthScript != null) healthScript.Revived += ResetHealth;
        startHealth = playerHealth;
    }

    private void OnDestroy()
    {
        if (healthScript != null) healthScript.Revived -= ResetHealth;
    }

    // After a respawn the player is back at full health.
    private void ResetHealth() => playerHealth = startHealth;

    public void ApplyShockFeedback()
    {
        if (leftController == null && rightController == null)
        {
            PlayerHaptics.Pulse(HapticHand.Both, shockIntensity, shockDuration);
            return;
        }

        TriggerHaptic(leftController);
        TriggerHaptic(rightController);
    }

    public void TakeDamageAndShock(int damage)
    {
        if (playerHealth <= 0) return;
        if (Time.time - lastShockTime < shockCooldown) return;
        lastShockTime = Time.time;

        playerHealth = Mathf.Max(0, playerHealth - damage);
        ApplyShockFeedback();

        if (playerHealth > 0)
        {
            if (healthScript != null) healthScript.Hurt();
            return;
        }

        if (healthScript != null) healthScript.Death();
    }

    private void TriggerHaptic(HapticImpulsePlayer controller)
    {
        if (controller != null) controller.SendHapticImpulse(shockIntensity, shockDuration);
    }
}