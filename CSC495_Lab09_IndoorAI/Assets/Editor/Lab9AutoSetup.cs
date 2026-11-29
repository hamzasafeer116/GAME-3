using UnityEditor;
using UnityEngine;

/// <summary>
/// First-open helper:
///  1. Builds the Lab 9 scene automatically if it does not exist yet.
///  2. Makes sure the legacy Input Manager is enabled (the lab scripts use
///     Input.GetAxisRaw / KeyCode.LeftShift).
/// </summary>
[InitializeOnLoad]
public static class Lab9AutoSetup
{
    private const string SessionKey = "Lab9_AutoSetupDone";

    static Lab9AutoSetup()
    {
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Run;
            return;
        }
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Lab9LevelBuilder.ScenePath) == null)
            Lab9LevelBuilder.Build();

        if (!LegacyInputEnabled()) FixInputHandling();
    }

    private static bool LegacyInputEnabled()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return true;
#else
        return false;
#endif
    }

    [MenuItem("Lab 9/Check Input Settings")]
    public static void CheckInputMenu()
    {
        if (LegacyInputEnabled())
        {
            EditorUtility.DisplayDialog("Input settings",
                "Active Input Handling already includes the legacy Input Manager. Nothing to do.",
                "OK");
        }
        else
        {
            FixInputHandling();
        }
    }

    private static void FixInputHandling()
    {
        bool changed = false;
        try
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                SerializedObject so = new SerializedObject(assets[0]);
                SerializedProperty p = so.FindProperty("activeInputHandler");
                if (p != null)
                {
                    p.intValue = 2; // 0 = Input Manager (Old), 1 = Input System, 2 = Both
                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                    changed = true;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Lab 9: could not change Active Input Handling automatically: " + e.Message);
        }

        if (changed)
        {
            EditorUtility.DisplayDialog("Restart Unity",
                "Active Input Handling was set to \"Both\" so WASD / Left Shift work.\n\n" +
                "Please close and reopen the project once (File > Save, then restart the Editor) " +
                "before pressing Play.",
                "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Set input handling manually",
                "Please open Edit > Project Settings > Player > Other Settings and set\n" +
                "Active Input Handling = Both (or Input Manager (Old)), then restart Unity.",
                "OK");
        }
    }
}
