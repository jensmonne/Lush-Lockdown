using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shows the whole Simon Says sequence as a row of coloured UI Images
// on your own World Space canvas. Colours only, no text.
public class SimonDisplay : MonoBehaviour
{
    [SerializeField] private SimonSequence sequence;
    [SerializeField] private RectTransform container; // empty object on your canvas
    [SerializeField] private Image imagePrefab;       // simple UI Image prefab

    [Header("Layout (used when the container has no Layout Group)")]
    [SerializeField] private float imageSize = 100f;
    [SerializeField] private float spacing = 20f;

    private readonly List<Image> images = new List<Image>();
    private readonly List<Color> shown = new List<Color>();

    private void Update()
    {
        if (sequence == null || container == null || imagePrefab == null) return;

        var current = new List<Color>(sequence.Length);
        for (int i = 0; i < sequence.Length; i++)
            current.Add(ToColor(sequence.ColourAt(i)));

        if (SameAsShown(current)) return;

        shown.Clear();
        shown.AddRange(current);

        while (images.Count < current.Count)
            images.Add(Instantiate(imagePrefab, container));

        bool manualLayout = container.GetComponent<LayoutGroup>() == null;
        float step = imageSize + spacing;
        float startX = -(current.Count - 1) * step * 0.5f; // centre the row

        for (int i = 0; i < images.Count; i++)
        {
            bool used = i < current.Count;
            images[i].gameObject.SetActive(used);
            if (!used) continue;

            images[i].color = current[i];

            if (manualLayout)
            {
                var rt = images[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(imageSize, imageSize);
                rt.anchoredPosition = new Vector2(startX + i * step, 0f);
            }
        }
    }

    private bool SameAsShown(List<Color> current)
    {
        if (current.Count != shown.Count) return false;
        for (int i = 0; i < current.Count; i++)
            if (current[i] != shown[i]) return false;
        return true;
    }

    private static Color ToColor(object value)
    {
        if (value is Color color) return color;

        switch (value.ToString().ToLowerInvariant())
        {
            case "red": return Color.red;
            case "green": return Color.green;
            case "blue": return Color.blue;
            case "yellow": return Color.yellow;
            case "orange": return new Color(1f, 0.5f, 0f);
            case "purple": return new Color(0.6f, 0.2f, 0.8f);
            case "white": return Color.white;
            default: return Color.gray;
        }
    }
}