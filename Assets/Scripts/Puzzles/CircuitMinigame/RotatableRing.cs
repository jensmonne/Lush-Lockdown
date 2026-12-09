using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Older grab-to-rotate ring (XRGrabInteractable). The circuit puzzle now uses TwistRing; this one is kept for the test prefabs.
/// </summary>
public class RotatableRing : MonoBehaviour
{
    [SerializeField] private float CurrentAngle;
    [FormerlySerializedAs("TargetSnapAngel")]
    [SerializeField] private float TargetSnapAngle;
    [SerializeField] private List<PortDirection> RingPorts = new List<PortDirection>();
    [SerializeField] private bool isBeingHeld;

    public bool IsCorrectAligned { get; set; } = false;
    public event Action OnRingRotated;

    [Header("VR Grab Rotation")]
    [SerializeField] private float grabStartStepAngle = 90f; 
    [SerializeField] private float dragRotationSpeed = 120f;

    [Header("Winning Setting")]
    [Tooltip("The angle at which this ring counts as correctly aligned.")]
    [SerializeField] private float targetCorrectAngle = 90f; 
    [Header("Grid Snap Point")]
    [SerializeField] private Vector3 snapPointLocalPosition;
    [SerializeField] private float zOffset = -0.05f;
    private bool hasSnapPoint = false;

    [Header("Power Highlight")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color poweredColor = new Color(0.2f, 1f, 0.85f);
    [SerializeField] private float emissionIntensity = 2f;

    [Header("Debug")]
    [Tooltip("Logs to the Console when the ring is grabbed, released and snapped.")]
    [SerializeField] private bool logDebug = false;

    private Renderer[] cachedRenderers;
    private MaterialPropertyBlock propBlock;
    private bool isPowered;

    private XRGrabInteractable grabInteractable;
    private IXRSelectInteractor activeInteractor;
    private Vector3 lastInteractorEuler;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        cachedRenderers = GetComponentsInChildren<Renderer>();
        propBlock = new MaterialPropertyBlock();
        SetPowered(false);
    }

    private void OnEnable()
    {
        if (grabInteractable == null)
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
        }

        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(HandleSelectEntered);
            grabInteractable.selectExited.AddListener(HandleSelectExited);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(HandleSelectEntered);
            grabInteractable.selectExited.RemoveListener(HandleSelectExited);
        }
    }

    private void Update()
    {
        if (!isBeingHeld || activeInteractor == null) return;

        Vector3 currentInteractorEuler = activeInteractor.transform.eulerAngles;
        float deltaZ = Mathf.DeltaAngle(lastInteractorEuler.z, currentInteractorEuler.z);
        lastInteractorEuler = currentInteractorEuler;

        if (Mathf.Abs(deltaZ) > 0.01f)
        {
            RotateRing(deltaZ * (dragRotationSpeed / 90f));
        }
    }

    public void SetPowered(bool powered)
    {
        isPowered = powered;
        if (cachedRenderers == null || cachedRenderers.Length == 0) return;

        Color targetColor = powered ? poweredColor : normalColor;

        foreach (Renderer rend in cachedRenderers)
        {
            if (rend == null) continue;
            rend.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", targetColor);
            propBlock.SetColor("_BaseColor", targetColor);
            propBlock.SetColor("_EmissionColor", powered ? poweredColor * emissionIntensity : Color.black);
            rend.SetPropertyBlock(propBlock);
        }
    }

    public void SetSnapPoint(Vector3 localGridPosition)
    {
        snapPointLocalPosition = new Vector3(localGridPosition.x, localGridPosition.y, zOffset);
        hasSnapPoint = true;
        transform.localPosition = snapPointLocalPosition;
    }

    private void HandleSelectEntered(SelectEnterEventArgs args)
    {
        activeInteractor = args.interactorObject;
        if (activeInteractor != null)
        {
            lastInteractorEuler = activeInteractor.transform.eulerAngles;
        }
        OnGrabStart();
    }

    private void HandleSelectExited(SelectExitEventArgs args)
    {
        activeInteractor = null;
        OnGrabEnd();
    }

    public void OnGrabStart()
    {
        isBeingHeld = true;
        if (logDebug) Debug.Log("Ring is grabbed and starts rotating.", this);

        if (Mathf.Abs(grabStartStepAngle) > 0.01f)
        {
            RotateRing(grabStartStepAngle);
        }
    }

    public void OnGrabEnd()
    {
        isBeingHeld = false;
        if (logDebug) Debug.Log("Ring released; now snapping to the nearest 90 degrees.", this);

        SnapAndCheck();
    }

    public void RotateRing(float deltaAngle)
    {
        CurrentAngle += deltaAngle;
        transform.localRotation = Quaternion.Euler(0f, 0f, CurrentAngle);

        if (hasSnapPoint)
        {
            transform.localPosition = snapPointLocalPosition;
        }
    }

    public void SnapAndCheck()
    {
        StopAllCoroutines();
        StartCoroutine(SnapNextFrameRoutine());
    }

    private IEnumerator SnapNextFrameRoutine()
    {
        yield return null;

        CurrentAngle = transform.localEulerAngles.z;
        TargetSnapAngle = Mathf.Round(CurrentAngle / 90f) * 90f;
        CurrentAngle = (TargetSnapAngle % 360f + 360f) % 360f;

        transform.localRotation = Quaternion.Euler(0f, 0f, CurrentAngle);

        if (hasSnapPoint)
        {
            transform.localPosition = snapPointLocalPosition;
        }

        float normalizedTarget = (targetCorrectAngle % 360f + 360f) % 360f;
        IsCorrectAligned = Mathf.Approximately(CurrentAngle, normalizedTarget);

        OnRingRotated?.Invoke();

        if (logDebug) Debug.Log($"Ring spun to {CurrentAngle}° at snap point {transform.localPosition} | Correctly aligned: {IsCorrectAligned}", this);
    }
    public void SnapToNearest90()
    {
        SnapAndCheck();
    }
    public void SetRotationStep(int step)
    {
        step = ((step % 4) + 4) % 4;
        transform.localRotation = Quaternion.Euler(0f, 0f, step * 90f);
    }
    public List<PortDirection> GetPortDirections()
    {
        // A new list for the rotated ports.
        List<PortDirection> rotatedPorts = new List<PortDirection>();

        // Calculate how many 90-degree steps the ring has rotated (0, 1, 2, or 3).
        int rotationSteps = Mathf.RoundToInt((CurrentAngle % 360f + 360f) % 360f / 90f);

        foreach (PortDirection originalPort in RingPorts)
        {
            // Add the rotation steps to the original port and wrap it to stay within 0–3 (North, East, South, West).
            int newPortIndex = ((int)originalPort + rotationSteps) % 4;
            rotatedPorts.Add((PortDirection)newPortIndex);
        }

        return rotatedPorts;
    }
}