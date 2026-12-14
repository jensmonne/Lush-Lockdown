using System.Reflection;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEngine;

/// <summary>
/// Makes Play mode work on a Linux Editor, where OpenXR has no runtime:
///  - Skips XR startup ("Initialize XR on Startup", Standalone), which otherwise throws
///    "DllNotFoundException: UnityOpenXR".
///  - Turns on the XR Interaction Simulator, so the rig can be driven with mouse and keyboard.
///
/// Both are changed in memory only, while Play mode runs, and restored afterwards. Nothing is saved, so the
/// committed settings stay right for Windows teammates on Quest Link (real headset, no simulator) and for builds
/// (the simulator is set to "Editor only" anyway and never ends up in a build).
/// </summary>
[InitializeOnLoad]
public static class LinuxPlayModeXR
{
    private const string ChangedKey = "LushLockdown.LinuxPlayModeXR.Changed";
    private const string SimulatorSettingsPath = "Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset";
    private const string SimulatorField = "m_AutomaticallyInstantiateSimulatorPrefab";

    static LinuxPlayModeXR()
    {
        if (Application.platform != RuntimePlatform.LinuxEditor) return;

        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        // Recovers if the Editor reloaded scripts while in Play mode and missed the restore.
        if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) Apply();
        else if (state == PlayModeStateChange.EnteredEditMode) Restore();
    }

    private static void Apply()
    {
        if (SessionState.GetBool(ChangedKey, false)) return;

        var xr = StandaloneXRSettings();
        bool xrWasOn = xr != null && xr.InitManagerOnStart;
        if (xrWasOn) xr.InitManagerOnStart = false;

        bool simWasOff = GetSimulatorEnabled() == false;
        if (simWasOff) SetSimulatorEnabled(true);

        SessionState.SetBool(ChangedKey + ".xr", xrWasOn);
        SessionState.SetBool(ChangedKey + ".sim", simWasOff);
        SessionState.SetBool(ChangedKey, true);

        Debug.Log("[LinuxPlayModeXR] Linux Editor: OpenXR startup skipped and XR Interaction Simulator on for this Play session.");
    }

    private static void Restore()
    {
        if (!SessionState.GetBool(ChangedKey, false)) return;

        if (SessionState.GetBool(ChangedKey + ".xr", false))
        {
            var xr = StandaloneXRSettings();
            if (xr != null) xr.InitManagerOnStart = true;
        }
        if (SessionState.GetBool(ChangedKey + ".sim", false)) SetSimulatorEnabled(false);

        SessionState.SetBool(ChangedKey, false);
    }

    private static UnityEngine.XR.Management.XRGeneralSettings StandaloneXRSettings() =>
        XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);

    // The simulator setting is internal to XRI, so it's set through its serialized field
    // (in memory only: the asset is not marked dirty, so it is never saved).
    private static bool? GetSimulatorEnabled()
    {
        var (settings, field) = SimulatorSetting();
        return settings != null ? (bool)field.GetValue(settings) : (bool?)null;
    }

    private static void SetSimulatorEnabled(bool on)
    {
        var (settings, field) = SimulatorSetting();
        if (settings != null) field.SetValue(settings, on);
    }

    private static (Object settings, FieldInfo field) SimulatorSetting()
    {
        var settings = AssetDatabase.LoadMainAssetAtPath(SimulatorSettingsPath);
        var field = settings != null
            ? settings.GetType().GetField(SimulatorField, BindingFlags.Instance | BindingFlags.NonPublic)
            : null;
        if (field == null) return (null, null);
        return (settings, field);
    }
}
