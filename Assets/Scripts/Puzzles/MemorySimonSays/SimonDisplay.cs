using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Debug helper: shows the current Simon Says sequence and whether the puzzle is solved.
// Scene view: a label above this object (Gizmos must be on).
// Game view: text in the top-left corner (not visible inside a headset).
public class SimonDebugOverlay : MonoBehaviour
{
    [SerializeField] private SimonSequence sequence;
    [SerializeField] private MiniGame game; // drag the SimonSaysMiniGame object here
    [SerializeField] private Vector3 labelOffset = new Vector3(0f, 0.5f, 0f);


    private string Describe()
    {
        if (sequence == null) return "no SimonSequence assigned";
        if (sequence.Length == 0) return "(empty)";

        var sb = new StringBuilder();
        for (int i = 0; i < sequence.Length; i++)
        {
            if (i > 0) sb.Append("  >  ");
            sb.Append(sequence.ColourAt(i));
        }
        return sb.ToString();
    }

    private string Status()
    {
        if (game == null) return "";

        string roundText = "";
        if (game is SimonSaysMiniGame simon)
            roundText = $"Round {simon.Round}/{simon.TargetRounds}   ";

        return $"   |   {roundText}Solved: {game.IsSolved}   Attempts: {game.Attempts}";
    }

    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        GUI.Label(new Rect(10, 10, 1400, 40), "Simon Says: " + Describe() + Status(), style);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        Handles.Label(transform.position + labelOffset, "Simon Says: " + Describe() + Status());
    }
#endif
}