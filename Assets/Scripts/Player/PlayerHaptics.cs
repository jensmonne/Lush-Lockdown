using System.Collections;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public enum HapticHand { Left, Right, Both }

/// <summary>
/// Controller vibration for game events, callable from any script:
///   PlayerHaptics.Tap();                     // light click, e.g. a button press
///   PlayerHaptics.Error();                   // wrong answer
///   PlayerHaptics.Success();                 // puzzle solved
///   PlayerHaptics.Shock();                   // hurt by electricity
///   PlayerHaptics.Pulse(HapticHand.Left, 0.5f, 0.2f);
///   PlayerHaptics.Pulse(args.interactorObject, 0.5f, 0.1f);   // the hand that did the interaction
///
/// Put it on the XR Origin to tune it in the Inspector. Without one in the scene, the first call
/// creates it and finds the controllers' Haptic Impulse Players itself, so no setup is required.
/// Hover/grab feedback is already done by XRI's Simple Haptic Feedback on the interactors.
/// </summary>
[AutoStaticsCleanup]
public partial class PlayerHaptics : MonoBehaviour
{
    [Tooltip("Haptic Impulse Player on XR Origin > Camera Offset > Left Controller. Found automatically if empty.")]
    [SerializeField] private HapticImpulsePlayer leftController;
    [Tooltip("Haptic Impulse Player on XR Origin > Camera Offset > Right Controller. Found automatically if empty.")]
    [SerializeField] private HapticImpulsePlayer rightController;

    [Tooltip("Scales every vibration. 0 turns haptics off (comfort setting).")]
    [Range(0f, 1f)]
    [SerializeField] private float strength = 1f;

    private static PlayerHaptics instance;

    private static PlayerHaptics Instance
    {
        get
        {
            if (instance != null) return instance;

            instance = FindAnyObjectByType<PlayerHaptics>();
            if (instance == null) instance = new GameObject("[PlayerHaptics]").AddComponent<PlayerHaptics>();
            instance.FindControllers();
            return instance;
        }
    }

    public static float Strength
    {
        get => Instance.strength;
        set => Instance.strength = Mathf.Clamp01(value);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("[PlayerHaptics] There is more than one in the scene, this one is ignored.", this);
            return;
        }
        instance = this;
        FindControllers();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---------- Presets: use these for consistent feel across the game ----------

    /// <summary>A light click, e.g. pressing a keypad button.</summary>
    public static void Tap(HapticHand hand = HapticHand.Both) => Pulse(hand, 0.25f, 0.05f);

    /// <summary>Two short firm buzzes: a wrong answer.</summary>
    public static void Error(HapticHand hand = HapticHand.Both) => Pattern(hand, 0.6f, 0.08f, 2, 0.08f);

    /// <summary>Two soft rising pulses: a puzzle solved.</summary>
    public static void Success(HapticHand hand = HapticHand.Both)
    {
        Pulse(hand, 0.3f, 0.08f);
        Instance.StartCoroutine(Instance.Delayed(0.15f, () => Pulse(hand, 0.6f, 0.12f)));
    }

    /// <summary>A strong rattling burst: an electric shock.</summary>
    public static void Shock(HapticHand hand = HapticHand.Both) => Pattern(hand, 1f, 0.06f, 4, 0.04f);

    // ---------- Building blocks ----------

    /// <summary>One vibration. Amplitude 0-1, duration in seconds.</summary>
    public static void Pulse(HapticHand hand, float amplitude, float duration)
    {
        var haptics = Instance;
        float scaled = Mathf.Clamp01(amplitude) * haptics.strength;
        if (scaled <= 0f || duration <= 0f) return;

        if (hand != HapticHand.Right) Send(haptics.leftController, scaled, duration);
        if (hand != HapticHand.Left) Send(haptics.rightController, scaled, duration);
    }

    /// <summary>One vibration on the controller that owns this interactor (falls back to both hands).</summary>
    public static void Pulse(IXRInteractor interactor, float amplitude, float duration)
    {
        Pulse(HandOf(interactor), amplitude, duration);
    }

    /// <summary>A row of pulses: count pulses of pulseDuration, with gap seconds between them.</summary>
    public static void Pattern(HapticHand hand, float amplitude, float pulseDuration, int count, float gap)
    {
        if (count <= 0) return;
        Instance.StartCoroutine(Instance.PatternRoutine(hand, amplitude, pulseDuration, count, gap));
    }

    /// <summary>Which hand an interactor belongs to, e.g. from SelectEnterEventArgs.interactorObject.</summary>
    public static HapticHand HandOf(IXRInteractor interactor)
    {
        if (interactor is Component c)
        {
            var player = c.GetComponentInParent<HapticImpulsePlayer>();
            if (player != null && player == Instance.leftController) return HapticHand.Left;
            if (player != null && player == Instance.rightController) return HapticHand.Right;
        }
        if (interactor != null)
        {
            if (interactor.handedness == InteractorHandedness.Left) return HapticHand.Left;
            if (interactor.handedness == InteractorHandedness.Right) return HapticHand.Right;
        }
        return HapticHand.Both;
    }

    // ---------- Internals ----------

    private IEnumerator PatternRoutine(HapticHand hand, float amplitude, float pulseDuration, int count, float gap)
    {
        for (int i = 0; i < count; i++)
        {
            Pulse(hand, amplitude, pulseDuration);
            yield return new WaitForSeconds(pulseDuration + gap);
        }
    }

    private IEnumerator Delayed(float seconds, System.Action action)
    {
        yield return new WaitForSeconds(seconds);
        action();
    }

    private static void Send(HapticImpulsePlayer controller, float amplitude, float duration)
    {
        if (controller != null) controller.SendHapticImpulse(amplitude, duration);
    }

    // The XR rig has one Haptic Impulse Player per controller; tell them apart by the controller's name.
    private void FindControllers()
    {
        if (leftController != null && rightController != null) return;

        foreach (var player in FindObjectsByType<HapticImpulsePlayer>(FindObjectsInactive.Include))
        {
            string controllerName = player.name.ToLowerInvariant();
            if (leftController == null && controllerName.Contains("left")) leftController = player;
            else if (rightController == null && controllerName.Contains("right")) rightController = player;
        }

        if (leftController == null || rightController == null)
            Debug.LogWarning("[PlayerHaptics] Could not find both controllers' Haptic Impulse Players. Assign them on the PlayerHaptics component.", this);
    }
}
