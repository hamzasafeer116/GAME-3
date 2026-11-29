using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Automates manual Part C and Steps 21-29 / 31 / 33 / 45 / 46 for the two
/// Mixamo characters:
///   * sets Humanoid rigs and "Copy From Other Avatar" for the clip files,
///   * turns on Loop Time for the locomotion clips (and bakes root motion
///     into the pose so the clips play "in place"),
///   * creates PlayerAnimator / EnemyAnimator (Idle/Walk/Run + float Speed,
///     transitions from Table 3, no exit time),
///   * replaces the placeholder body under the Player / Enemy root with the
///     Mixamo model, assigns the controller and disables Apply Root Motion.
///
/// It runs automatically when the scene is built (Lab9LevelBuilder), so the
/// project is "open -> Play". It can also be used by hand:
///   Lab 9 > Apply Mixamo Characters (auto)   - one click, current scene
///   Lab 9 > Mixamo Character Setup...        - manual window
/// </summary>
public class Lab9MixamoSetup : EditorWindow
{
    public const string PlayerFolder = "Assets/Models/Player";
    public const string EnemyFolder = "Assets/Models/Enemy";

    private class Slot
    {
        public GameObject model;
        public Object idle;
        public Object walk;
        public Object run;
    }

    private readonly Slot player = new Slot();
    private readonly Slot enemy = new Slot();

    // ------------------------------------------------------------------
    // Menu entries
    // ------------------------------------------------------------------
    [MenuItem("Lab 9/Apply Mixamo Characters (auto)")]
    public static void ApplyAutoMenu()
    {
        GameObject p = GameObject.Find("Player");
        GameObject e = GameObject.Find("Enemy");
        if (p == null || e == null)
        {
            EditorUtility.DisplayDialog("Open the Lab 9 scene first",
                "No 'Player' / 'Enemy' object found in the open scene.\n" +
                "Open Assets/Scenes/IndoorAIDemo.unity (or Lab 9 > Build Indoor AI Scene).", "OK");
            return;
        }

        bool ok = ApplyFromFolders(p, e, false);
        if (ok) EditorSceneManager.SaveScene(p.scene);
    }

    [MenuItem("Lab 9/Mixamo Character Setup...")]
    public static void Open()
    {
        Lab9MixamoSetup w = GetWindow<Lab9MixamoSetup>("Mixamo Setup");
        w.minSize = new Vector2(430f, 520f);
    }

    // ------------------------------------------------------------------
    // Public entry used by the scene builder
    // ------------------------------------------------------------------
    /// <summary>
    /// Detects the files in Assets/Models/Player and Assets/Models/Enemy and
    /// applies them to the given Player / Enemy root objects.
    /// Returns true only if both characters were applied.
    /// </summary>
    public static bool ApplyFromFolders(GameObject playerRoot, GameObject enemyRoot, bool silent)
    {
        AssetDatabase.Refresh();

        Slot ps = new Slot();
        Slot es = new Slot();
        AutoDetect(PlayerFolder, ps);
        AutoDetect(EnemyFolder, es);

        bool a = Apply(playerRoot, ps, "PlayerAnimator", silent);
        bool b = Apply(enemyRoot, es, "EnemyAnimator", silent);
        return a && b;
    }

    // ------------------------------------------------------------------
    // Manual window
    // ------------------------------------------------------------------
    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "1) Download two Mixamo characters (FBX for Unity, With Skin) and their " +
            "Idle / Walking / Running clips (FBX, Without Skin, In Place).\n" +
            "2) Drop player files into Assets/Models/Player and enemy files into " +
            "Assets/Models/Enemy.\n" +
            "3) Press Auto-detect (it matches 'idle', 'walk', 'run' in the file names), " +
            "check the fields, then Apply. Open the Lab 9 scene first.",
            MessageType.Info);

        DrawSlot("PLAYER", player, PlayerFolder, "Player", "PlayerAnimator");
        EditorGUILayout.Space(10f);
        DrawSlot("ENEMY", enemy, EnemyFolder, "Enemy", "EnemyAnimator");
    }

    private void DrawSlot(string title, Slot s, string folder, string rootName,
                          string controllerName)
    {
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        s.model = (GameObject)EditorGUILayout.ObjectField(
            "Character model (with skin)", s.model, typeof(GameObject), false);
        s.idle = EditorGUILayout.ObjectField("Idle clip (FBX/clip)", s.idle, typeof(Object), false);
        s.walk = EditorGUILayout.ObjectField("Walk clip (FBX/clip)", s.walk, typeof(Object), false);
        s.run = EditorGUILayout.ObjectField("Run clip (FBX/clip)", s.run, typeof(Object), false);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Auto-detect from " + folder))
            AutoDetect(folder, s);
        if (GUILayout.Button("Apply to scene object '" + rootName + "'"))
            Apply(GameObject.Find(rootName), s, controllerName, false);
        EditorGUILayout.EndHorizontal();
    }

    // ------------------------------------------------------------------
    private static void AutoDetect(string folder, Slot s)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            Debug.LogWarning("Lab 9: folder not found: " + folder);
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Model", new string[] { folder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            Object obj = AssetDatabase.LoadAssetAtPath<Object>(path);

            if (n.Contains("idle")) s.idle = obj;
            else if (n.Contains("run") || n.Contains("sprint")) s.run = obj;
            else if (n.Contains("walk")) s.walk = obj;
            else if (s.model == null) s.model = obj as GameObject;
        }
    }

    // ------------------------------------------------------------------
    private static void Fail(string title, string message, bool silent)
    {
        if (silent) Debug.LogWarning("Lab 9 (" + title + "): " + message);
        else EditorUtility.DisplayDialog(title, message, "OK");
    }

    private static bool Apply(GameObject root, Slot s, string controllerName, bool silent)
    {
        if (root == null)
        {
            Fail("Object not found",
                "Open the Lab 9 scene first: the Player / Enemy object was not found in the scene.",
                silent);
            return false;
        }
        if (s.model == null || s.idle == null || s.walk == null || s.run == null)
        {
            Fail("Missing assets",
                "Could not find the character model and the Idle, Walk and Run clips for '" +
                root.name + "'. Check the files in Assets/Models/" + root.name + ".", silent);
            return false;
        }

        // 1) Humanoid rig on the character model (Steps 21-22)
        string modelPath = AssetDatabase.GetAssetPath(s.model);
        ModelImporter modelImporter = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (modelImporter == null)
        {
            Fail("Not a model", "The character must be an FBX/model asset.", silent);
            return false;
        }
        if (modelImporter.animationType != ModelImporterAnimationType.Human ||
            modelImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            modelImporter.animationType = ModelImporterAnimationType.Human;
            modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            modelImporter.SaveAndReimport();
        }

        Avatar avatar = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            Avatar a = o as Avatar;
            if (a != null) { avatar = a; break; }
        }
        if (avatar == null || !avatar.isValid)
        {
            Fail("Invalid Avatar",
                "The Humanoid Avatar of '" + s.model.name + "' is invalid.\n" +
                "Select the FBX > Rig > Configure and fix the bone mapping, then try again.", silent);
            return false;
        }

        // 2) Clip files: Humanoid, copy avatar, loop, in place (Steps 23-24)
        ConfigureClipFile(AssetDatabase.GetAssetPath(s.idle), modelPath, avatar);
        ConfigureClipFile(AssetDatabase.GetAssetPath(s.walk), modelPath, avatar);
        ConfigureClipFile(AssetDatabase.GetAssetPath(s.run), modelPath, avatar);

        AnimationClip idleClip = GetClip(s.idle);
        AnimationClip walkClip = GetClip(s.walk);
        AnimationClip runClip = GetClip(s.run);
        if (idleClip == null || walkClip == null || runClip == null)
        {
            Fail("Clip not found",
                "Could not find an AnimationClip inside one of the clip files.", silent);
            return false;
        }

        // 3) Animator Controller with Speed parameter (Steps 25-28)
        AnimatorController controller = BuildController(controllerName, idleClip, walkClip, runClip);

        // 4) Replace the placeholder body (Steps 31, 33, 45, 46)
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        GameObject instance = PrefabUtility.InstantiatePrefab(s.model, root.transform) as GameObject;
        if (instance == null)
        {
            Fail("Failed", "Could not instantiate the model.", silent);
            return false;
        }
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;

        Animator animator = instance.GetComponent<Animator>();
        if (animator == null) animator = instance.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false; // Step 29

        EditorSceneManager.MarkSceneDirty(root.scene);

        if (silent)
        {
            Debug.Log("Lab 9: '" + s.model.name + "' set as the " + root.name +
                      " model (Idle/Walk/Run via " + controllerName + ").");
        }
        else
        {
            Selection.activeGameObject = instance;
            EditorUtility.DisplayDialog("Done",
                "'" + s.model.name + "' is now the " + root.name + " model.\n\n" +
                "If the feet float/sink or the size is wrong, adjust only the child model's " +
                "local Position Y / Rotation / Scale. Save the scene (Ctrl+S).", "OK");
        }
        return true;
    }

    // ------------------------------------------------------------------
    private static void ConfigureClipFile(string path, string modelPath, Avatar avatar)
    {
        ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return;

        imp.animationType = ModelImporterAnimationType.Human;
        if (path != modelPath)
        {
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = avatar;
        }

        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = true;
            clips[i].loopPose = true;

            // Bake root motion into the pose so the clip plays in place even
            // if the file was not exported "In Place".
            clips[i].lockRootRotation = true;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = true;
            clips[i].keepOriginalOrientation = true;
            clips[i].keepOriginalPositionY = true;
            clips[i].keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
    }

    // Mixamo files can contain an empty "Take 001" next to the real
    // "mixamo.com" clip, so pick the longest real clip in the file.
    private static AnimationClip GetClip(Object source)
    {
        if (source == null) return null;
        AnimationClip direct = source as AnimationClip;
        if (direct != null) return direct;

        string path = AssetDatabase.GetAssetPath(source);
        AnimationClip best = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip c = o as AnimationClip;
            if (c == null || c.name.StartsWith("__preview__")) continue;
            if (best == null || c.length > best.length) best = c;
        }
        return best;
    }

    private static AnimatorController BuildController(string name, AnimationClip idleClip,
                                                      AnimationClip walkClip, AnimationClip runClip)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            AssetDatabase.CreateFolder("Assets", "Animations");

        string path = "Assets/Animations/" + name + ".controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        idle.motion = idleClip;
        AnimatorState walk = sm.AddState("Walk");
        walk.motion = walkClip;
        AnimatorState run = sm.AddState("Run");
        run.motion = runClip;
        sm.defaultState = idle;

        // Table 3 thresholds. The direct Idle<->Run transitions are listed
        // first so a sudden jump (Shift while standing, or the enemy
        // spotting the player) goes straight to Run / Idle.
        AddTransition(idle, run, AnimatorConditionMode.Greater, 0.75f);
        AddTransition(idle, walk, AnimatorConditionMode.Greater, 0.1f);
        AddTransition(walk, idle, AnimatorConditionMode.Less, 0.1f);
        AddTransition(walk, run, AnimatorConditionMode.Greater, 0.75f);
        AddTransition(run, idle, AnimatorConditionMode.Less, 0.1f);
        AddTransition(run, walk, AnimatorConditionMode.Less, 0.75f);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void AddTransition(AnimatorState from, AnimatorState to,
                                      AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.15f;
        t.AddCondition(mode, threshold, "Speed");
    }
}
