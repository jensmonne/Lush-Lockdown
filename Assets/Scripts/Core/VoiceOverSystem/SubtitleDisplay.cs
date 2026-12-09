using TMPro;
using UnityEngine;

/// <summary>
/// Subtitles that float in front of the player's face and follow it smoothly.
/// </summary>
public class SubtitleDisplay : MonoBehaviour
{
    [SerializeField] private GameObject panel;      // child object holding the background + text
    [SerializeField] private TMP_Text label;
    [Tooltip("The VR camera. Uses the Main Camera if left empty.")]
    [SerializeField] private Transform head;
    [SerializeField] private float distance = 1.8f;
    [SerializeField] private float followSpeed = 3f;

    private void Awake()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        Hide();
    }

    public void Show(string text)
    {
        if (label != null) label.text = text;
        if (panel != null) panel.SetActive(true);
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void LateUpdate()
    {
        if (head == null) return;

        // Glide toward a spot in front of the player's face, then face away from the head so the text reads correctly.
        Vector3 target = head.position + head.forward * distance;
        transform.position = Vector3.Lerp(transform.position, target, followSpeed * Time.deltaTime);

        Vector3 lookDirection = transform.position - head.position;
        if (lookDirection.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(lookDirection);
    }
}
