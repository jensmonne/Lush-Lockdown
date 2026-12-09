using UnityEngine;

[CreateAssetMenu(menuName = "Narration/Hint Settings")]
public class HintSettings : ScriptableObject
{
    public HintStep[] steps = new HintStep[0];

    public int Count => steps != null ? steps.Length : 0;
}
