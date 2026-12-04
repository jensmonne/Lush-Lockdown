using UnityEngine;

public class VaultDoor : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float rotationAngle = -90f;
    [SerializeField] private VaultAudio vaultAudio;

    private Quaternion targetRotation;
    private bool isMoving;

    private void Awake()
    {
        targetRotation = transform.rotation;
    }

    private void Update()
    {
        if (!isMoving)
        {
            return;
        }

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );

        if (Quaternion.Angle(transform.rotation, targetRotation) < 0.01f)
        {
            transform.rotation = targetRotation;
            isMoving = false;
        }
    }

    public bool IsOpen { get; private set; }

    public void OpenVault()
    {
        if (IsOpen) return; // already open: don't replay the sound
        IsOpen = true;

        if (vaultAudio != null) vaultAudio.OpeningVault();
        SetTargetAngle(rotationAngle);
    }

    public void CloseVault()
    {
        IsOpen = false;
        SetTargetAngle(0f);
    }

    private void SetTargetAngle(float yAngle)
    {
        Vector3 currentEuler = transform.eulerAngles;
        targetRotation = Quaternion.Euler(currentEuler.x, yAngle, currentEuler.z);
        isMoving = true;
    }
}