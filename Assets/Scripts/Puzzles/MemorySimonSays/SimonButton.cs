using System;
using System.Collections;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[NoAutoStaticsCleanup]
public class SimonButton : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private SimonColour colour;
    [SerializeField] private XRBaseInteractable interactable;
    [SerializeField] private Transform cap;
    [SerializeField] private Renderer glow;
    [SerializeField] private AudioSource sfx;

    [Header("Feel")]
    [SerializeField] private float pressDepth = 0.04f;   // metres the cap sinks (local -Y)
    [SerializeField] private float pressHoldMs = 400f;   // how long a player press stays lit
    [SerializeField] private float litIntensity = 2f;

    [Header("Sequence playback")]
    [SerializeField] private bool showSequenceOnButton = false; // false = buttons stay dark while the game plays the sequence
    [SerializeField] private bool lightOnPlayerPress = true;    // feedback when the player presses the button

    [Header("Debug")]
    [SerializeField] private bool debugLog = true; // turn off once it works

    public event Action<SimonColour> OnPressed;
    public SimonColour Colour => colour;

    // Different shaders name their main colour differently, so we drive all of them.
    private static readonly int[] MainColourIds =
    {
        Shader.PropertyToID("_BaseColor"), // URP / HDRP
        Shader.PropertyToID("_Color")      // Built-in
    };
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private Material mat;
    private Color[] baseColours;
    private Color glowColour;
    private Vector3 restPosition;
    private Coroutine flashRoutine;

    private void Awake()
    {
        if (interactable == null) interactable = GetComponent<XRBaseInteractable>();
        if (cap == null) cap = transform;                       // quick-test setup: the cube is the cap
        if (glow == null) glow = cap.GetComponent<Renderer>();  // ...and the glow
        restPosition = cap.localPosition;

        if (glow == null)
        {
            Debug.LogError("SimonButton: no Renderer found. Assign 'glow'.", this);
            return;
        }

        mat = glow.material; // instance, so buttons don't share glow

        baseColours = new Color[MainColourIds.Length];
        for (int i = 0; i < MainColourIds.Length; i++)
        {
            if (mat.HasProperty(MainColourIds[i])) baseColours[i] = mat.GetColor(MainColourIds[i]);
        }

        // Each button glows in its own colour, a little brighter than its resting colour.
        Color rest = mat.HasProperty(MainColourIds[0]) ? baseColours[0] : baseColours[1];
        Color.RGBToHSV(rest, out float h, out float s, out _);
        glowColour = Color.HSVToRGB(h, Mathf.Max(s, 0.6f), 1f); // same hue, full brightness

        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags &= ~MaterialGlobalIlluminationFlags.EmissiveIsBlack;

        if (debugLog)
        {
            Debug.Log($"SimonButton {colour}: material '{mat.name}', shader '{mat.shader.name}', " +
                      $"emission={mat.HasProperty(EmissionId)}", this);
        }
        SetLit(false);
    }

    private void OnEnable()
    {
        if (interactable != null) interactable.selectEntered.AddListener(HandleSelect);
    }

    private void OnDisable()
    {
        if (interactable != null) interactable.selectEntered.RemoveListener(HandleSelect);
    }

    private void OnDestroy()
    {
        if (mat != null) Destroy(mat);
    }

    public void SetInteractable(bool on)
    {
        if (interactable != null) interactable.enabled = on;
    }

    // Called by the game script during sequence playback.
    // Ignored unless 'showSequenceOnButton' is ticked, so the sequence only shows on your canvas.
    public void Flash(float ms, bool playSound = true)
    {
        if (!showSequenceOnButton) return;
        PlayFlash(ms, playSound);
    }

    // Right-click the component header in Play mode -> "Test flash".
    [ContextMenu("Test flash")]
    private void TestFlash()
    {
        PlayFlash(1000f);
    }

    // Light up, push the cap down and play the tone for the given time.
    private void PlayFlash(float ms, bool playSound = true)
    {
        if (debugLog) Debug.Log($"SimonButton {colour}: flash {ms} ms", this);
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(ms / 1000f, playSound));
    }

    private IEnumerator FlashRoutine(float seconds, bool playSound)
    {
        SetLit(true);
        cap.localPosition = restPosition + Vector3.down * pressDepth;
        if (playSound && sfx != null) sfx.Play();

        yield return new WaitForSeconds(seconds);

        SetLit(false);
        cap.localPosition = restPosition;
        flashRoutine = null;
    }

    private void SetLit(bool on)
    {
        if (mat == null) return;

        for (int i = 0; i < MainColourIds.Length; i++)
        {
            if (!mat.HasProperty(MainColourIds[i])) continue;
            mat.SetColor(MainColourIds[i], on ? glowColour : baseColours[i]);
        }
        if (mat.HasProperty(EmissionId))
        {
            mat.SetColor(EmissionId, on ? glowColour * litIntensity : Color.black);
        }
    }

    private void HandleSelect(SelectEnterEventArgs args)
    {
        if (debugLog) Debug.Log($"SimonButton {colour}: selected", this);
        OnPressed?.Invoke(colour);
        if (lightOnPlayerPress) PlayFlash(pressHoldMs);
    }
}