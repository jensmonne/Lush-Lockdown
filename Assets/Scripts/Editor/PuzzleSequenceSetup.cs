using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click wiring of the room's puzzles into the PuzzleSequenceManager of the open scene.
/// Menu: Tools > Lush Lockdown > Set Up Puzzle Sequence. Safe to run more than once; supports Undo.
/// Order: Circuit -> Simon Says -> Code Cracker. When the last one is solved, the vault opens (On Complete).
/// Reorder the list on the PuzzleSequenceManager afterwards if the room should flow differently.
/// </summary>
public static class PuzzleSequenceSetup
{
    private const string MonitorPrefabPath = "Assets/Prefabs/Monitor.prefab";
    private const string ReferencePanelPrefabPath = "Assets/Prefabs/ReferencePanel.prefab";

    [MenuItem("Tools/Lush Lockdown/Set Up Puzzle Sequence")]
    private static void SetUp()
    {
        var log = new StringBuilder("[PuzzleSequenceSetup] Done:\n");
        Undo.SetCurrentGroupName("Set Up Puzzle Sequence");
        int undoGroup = Undo.GetCurrentGroup();

        var manager = Object.FindAnyObjectByType<PuzzleSequenceManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            var go = new GameObject("PuzzleSequenceManager");
            Undo.RegisterCreatedObjectUndo(go, "Create PuzzleSequenceManager");
            manager = Undo.AddComponent<PuzzleSequenceManager>(go);
            log.AppendLine("- Created a PuzzleSequenceManager.");
        }

        var sequence = new List<Puzzle>();

        var circuit = Object.FindAnyObjectByType<CircuitManager>(FindObjectsInactive.Include);
        if (circuit != null) sequence.Add(Link(circuit, "Circuit", "circuit", log));
        else log.AppendLine("- WARNING: no CircuitManager in the scene, skipped.");

        var simon = Object.FindAnyObjectByType<SimonSaysMiniGame>(FindObjectsInactive.Include);
        if (simon != null) sequence.Add(Link(simon, "Simon Says", "simon_says", log));
        else log.AppendLine("- WARNING: no SimonSaysMiniGame in the scene, skipped.");

        var cracker = Object.FindAnyObjectByType<CodeCrackerScript>(FindObjectsInactive.Include);
        if (cracker != null)
        {
            sequence.Add(Link(cracker, "Code Cracker", null, log));
            EnsureCodeCrackerUI(cracker, log);
        }
        else log.AppendLine("- WARNING: no CodeCrackerScript in the scene, skipped.");

        var so = new SerializedObject(manager);
        var list = so.FindProperty("sequence");
        list.ClearArray();
        for (int i = 0; i < sequence.Count; i++)
        {
            list.InsertArrayElementAtIndex(i);
            list.GetArrayElementAtIndex(i).objectReferenceValue = sequence[i];
        }
        so.ApplyModifiedProperties();

        WireVaultAsEnding(manager, cracker, log);
        EnsureXRUIInput(log);

        var names = new List<string>();
        foreach (var p in sequence) names.Add(p.PuzzleName);
        log.AppendLine($"- Sequence: {string.Join(" -> ", names)}");

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Selection.activeObject = manager;
        Debug.Log(log.ToString(), manager);
    }

    /// World-space UI (the keypad) only reacts to controller rays through the XR UI Input Module.
    private static void EnsureXRUIInput(StringBuilder log)
    {
        var eventSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
        if (eventSystem == null)
        {
            var go = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            eventSystem = Undo.AddComponent<UnityEngine.EventSystems.EventSystem>(go);
            log.AppendLine("- Created an EventSystem.");
        }

        if (eventSystem.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>() != null) return;

        foreach (var module in eventSystem.GetComponents<UnityEngine.EventSystems.BaseInputModule>())
            Undo.DestroyObjectImmediate(module); // only one input module can be active
        Undo.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>(eventSystem.gameObject);
        log.AppendLine($"- Replaced the input module on '{eventSystem.name}' with an XR UI Input Module, so controller rays can press UI.");
    }

    /// The room ends with the vault opening: hook VaultDoor.OpenVault into the manager's On Complete.
    private static void WireVaultAsEnding(PuzzleSequenceManager manager, CodeCrackerScript cracker, StringBuilder log)
    {
        var vault = Object.FindAnyObjectByType<VaultDoor>(FindObjectsInactive.Include);
        if (vault == null)
        {
            log.AppendLine("- WARNING: no VaultDoor in the scene, so finishing the sequence opens nothing.");
            return;
        }

        if (cracker != null) SetRef(cracker, "vaultDoor", vault);

        for (int i = 0; i < manager.onComplete.GetPersistentEventCount(); i++)
        {
            if (manager.onComplete.GetPersistentTarget(i) == vault &&
                manager.onComplete.GetPersistentMethodName(i) == nameof(VaultDoor.OpenVault))
            {
                log.AppendLine($"- On Complete already opens '{vault.name}'.");
                return;
            }
        }

        Undo.RecordObject(manager, "Wire vault to On Complete");
        UnityEditor.Events.UnityEventTools.AddPersistentListener(manager.onComplete, vault.OpenVault);
        EditorUtility.SetDirty(manager);
        log.AppendLine($"- On Complete now opens the vault '{vault.name}'.");
    }

    /// Makes sure the component's GameObject has a Puzzle, names it and links the component's 'puzzle' field.
    private static Puzzle Link(MonoBehaviour component, string puzzleName, string hintPuzzleId, StringBuilder log)
    {
        var puzzle = component.GetComponent<Puzzle>();
        if (puzzle == null)
        {
            puzzle = Undo.AddComponent<Puzzle>(component.gameObject);
            log.AppendLine($"- Added a Puzzle to '{component.name}'.");
        }

        var puzzleSo = new SerializedObject(puzzle);
        var nameProp = puzzleSo.FindProperty("puzzleName");
        if (string.IsNullOrEmpty(nameProp.stringValue)) nameProp.stringValue = puzzleName;
        puzzleSo.ApplyModifiedProperties();

        var so = new SerializedObject(component);
        var puzzleProp = so.FindProperty("puzzle");
        if (puzzleProp != null) puzzleProp.objectReferenceValue = puzzle;

        // Every minigame defaults to the id "puzzle"; give each its own so hints/narration can tell them apart.
        var idProp = so.FindProperty("puzzleId");
        if (hintPuzzleId != null && idProp != null && (string.IsNullOrEmpty(idProp.stringValue) || idProp.stringValue == "puzzle"))
            idProp.stringValue = hintPuzzleId;

        so.ApplyModifiedProperties();
        return puzzle;
    }

    /// The code cracker needs a keypad (Monitor) and a panel that shows the code (ReferencePanel).
    private static void EnsureCodeCrackerUI(CodeCrackerScript cracker, StringBuilder log)
    {
        var keypad = Object.FindAnyObjectByType<CodeButtonManager>(FindObjectsInactive.Include);
        if (keypad == null) keypad = Spawn<CodeButtonManager>(MonitorPrefabPath, cracker, new Vector3(0f, 1f, 0f), log);
        SetRef(keypad, "codeCrackerScript", cracker);

        var display = Object.FindAnyObjectByType<CodeCrackerDisplay>(FindObjectsInactive.Include);
        if (display == null) display = Spawn<CodeCrackerDisplay>(ReferencePanelPrefabPath, cracker, new Vector3(1f, 1.5f, 0f), log);
        SetRef(display, "codeCrackerScript", cracker);

    }

    private static T Spawn<T>(string prefabPath, Component near, Vector3 offset, StringBuilder log) where T : Component
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            log.AppendLine($"- WARNING: {prefabPath} not found, could not add it.");
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, near.gameObject.scene);
        go.transform.position = near.transform.position + offset;
        Undo.RegisterCreatedObjectUndo(go, $"Add {prefab.name}");
        log.AppendLine($"- Added '{prefab.name}' next to '{near.name}'. Move it to where it belongs in the room.");
        return go.GetComponentInChildren<T>(true);
    }

    private static void SetRef(Object target, string field, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) return;
        prop.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
