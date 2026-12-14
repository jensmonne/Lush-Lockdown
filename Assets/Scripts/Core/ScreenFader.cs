using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fades the player's view to/from black and shows a message in front of their eyes.
/// Builds itself at runtime as a small world-space canvas on the camera, so it needs no scene setup.
/// Used by the GameLoop for the start fade-in, respawns and the end screen.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    private const float Distance = 0.3f;        // metres in front of the eyes: close enough to cover the whole view
    private const float CanvasSize = 1000f;     // canvas units; scaled so it is ~3 m wide at Distance
    private const float CanvasScale = 0.003f;
    private const float MessageDistance = 1.5f; // text is read comfortably at arm's length+, not right at the eyes
    private const float MessageScale = 0.002f;

    private CanvasGroup blackGroup;
    private CanvasGroup messageGroup;
    private TextMeshProUGUI message;
    private Coroutine fadeRoutine;

    public bool IsBlack => blackGroup != null && blackGroup.alpha >= 0.999f;

    /// <summary>Create a fader on the given camera (the XR Main Camera).</summary>
    public static ScreenFader Create(Camera cam)
    {
        var go = new GameObject("[ScreenFader]", typeof(RectTransform));
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, Distance);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * CanvasScale;

        var fader = go.AddComponent<ScreenFader>();
        fader.Build();
        return fader;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 32000;                       // on top of every other canvas
        ((RectTransform)transform).sizeDelta = new Vector2(CanvasSize, CanvasSize);

        // Full-view black panel.
        var black = CreateChild("Black");
        black.AddComponent<Image>().color = Color.black;
        blackGroup = black.AddComponent<CanvasGroup>();
        blackGroup.blocksRaycasts = false;
        blackGroup.alpha = 0f;

        // Message text on its own canvas further away (also on the camera), drawn above the black panel.
        var messageCanvas = new GameObject("[ScreenFader Message]", typeof(RectTransform));
        messageCanvas.transform.SetParent(transform.parent, false);
        messageCanvas.transform.localPosition = new Vector3(0f, 0f, MessageDistance);
        messageCanvas.transform.localRotation = Quaternion.identity;
        messageCanvas.transform.localScale = Vector3.one * MessageScale;
        var textCanvas = messageCanvas.AddComponent<Canvas>();
        textCanvas.renderMode = RenderMode.WorldSpace;
        textCanvas.sortingOrder = 32001;
        ((RectTransform)messageCanvas.transform).sizeDelta = new Vector2(500f, 250f);

        var text = new GameObject("Message", typeof(RectTransform));
        text.transform.SetParent(messageCanvas.transform, false);
        var textRect = (RectTransform)text.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        message = text.AddComponent<TextMeshProUGUI>();
        message.alignment = TextAlignmentOptions.Center;
        message.fontSize = 60f;
        message.color = Color.white;
        message.raycastTarget = false;
        messageGroup = text.AddComponent<CanvasGroup>();
        messageGroup.alpha = 0f;
    }

    private GameObject CreateChild(string childName)
    {
        var go = new GameObject(childName, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return go;
    }

    /// <summary>Jump straight to black (or clear), e.g. so the scene starts black and fades in.</summary>
    public void SetBlack(bool black)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        blackGroup.alpha = black ? 1f : 0f;
    }

    /// <summary>Fade to black (true) or back to the scene (false). Yield on it to wait until done.</summary>
    public Coroutine Fade(bool toBlack, float seconds)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(blackGroup, toBlack ? 1f : 0f, seconds));
        return fadeRoutine;
    }

    /// <summary>Show a message (it fades in), or pass null to fade it out.</summary>
    public void ShowMessage(string text, float fadeSeconds = 0.5f)
    {
        if (!string.IsNullOrEmpty(text)) message.text = text;
        StartCoroutine(FadeRoutine(messageGroup, string.IsNullOrEmpty(text) ? 0f : 1f, fadeSeconds));
    }

    private static IEnumerator FadeRoutine(CanvasGroup group, float target, float seconds)
    {
        float start = group.alpha;
        float t = 0f;
        while (t < 1f && seconds > 0f)
        {
            t += Time.unscaledDeltaTime / seconds;
            group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(t));
            yield return null;
        }
        group.alpha = target;
    }
}
