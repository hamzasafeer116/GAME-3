using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// Builds the Lab 9 "Abandoned Research Facility" scene exactly as described
/// in the manual (Parts A-F): folders, floors, walls, doorways, props, lights,
/// NavMeshSurface + bake, Player (CharacterController), Enemy (NavMeshAgent),
/// four patrol waypoints and the three lab scripts, all wired together.
///
/// Menu:  Lab 9 > Build Indoor AI Scene (overwrites)
/// It also runs automatically the first time the project is opened.
/// </summary>
public static class Lab9LevelBuilder
{
    public const string ScenePath = "Assets/Scenes/IndoorAIDemo.unity";
    private const string NavMeshAssetPath = "Assets/Scenes/IndoorAIDemo_NavMesh.asset";
    private const string MaterialFolder = "Assets/Materials";

    // Parent groups (all static geometry lives under Environment so the
    // NavMeshSurface collects it; Player/Enemy/PatrolPoints stay outside).
    private static Transform floors;
    private static Transform walls;
    private static Transform props;
    private static Font signFont;

    // ------------------------------------------------------------------
    // Menu entry
    // ------------------------------------------------------------------
    [MenuItem("Lab 9/Build Indoor AI Scene (overwrites)")]
    public static void BuildFromMenu()
    {
        bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        if (exists && !EditorUtility.DisplayDialog(
                "Rebuild scene?",
                "This replaces " + ScenePath + " with a freshly generated level.\n" +
                "Any manual changes to that scene will be lost.",
                "Rebuild", "Cancel"))
        {
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    // ------------------------------------------------------------------
    // Main build
    // ------------------------------------------------------------------
    public static void Build()
    {
        EnsureFolders();
        signFont = LoadSignFont();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.32f, 0.34f, 0.40f);

        // ---- Top-level objects (manual Step 06) ----
        GameObject environment = new GameObject("Environment");
        GameObject patrolRoot = new GameObject("PatrolPoints");
        GameObject lighting = new GameObject("Lighting");

        floors = NewGroup("Floors", environment.transform);
        walls = NewGroup("Walls", environment.transform);
        props = NewGroup("Props", environment.transform);

        // ---- Materials (>= 3 treatments) ----
        Material floorA = Mat("M_Floor_RoomA", new Color(0.46f, 0.48f, 0.52f), 0.35f);
        Material floorB = Mat("M_Floor_RoomB", new Color(0.36f, 0.31f, 0.27f), 0.15f);
        Material floorC = Mat("M_Floor_RoomC", new Color(0.22f, 0.28f, 0.36f), 0.45f);
        Material floorHall = Mat("M_Floor", new Color(0.40f, 0.40f, 0.42f), 0.25f);
        Material wallsA = Mat("M_Walls_RoomA", new Color(0.72f, 0.80f, 0.86f), 0.1f);
        Material wallsB = Mat("M_Walls_RoomB", new Color(0.76f, 0.68f, 0.55f), 0.1f);
        Material wallsC = Mat("M_Walls_RoomC", new Color(0.45f, 0.62f, 0.68f), 0.1f);
        Material wallsHall = Mat("M_Walls", new Color(0.68f, 0.72f, 0.76f), 0.1f);
        Material propsMat = Mat("M_Props", new Color(0.55f, 0.36f, 0.20f), 0.2f);
        Material crateMat = Mat("M_Crate", new Color(0.70f, 0.52f, 0.28f), 0.1f);
        Material metalMat = Mat("M_Metal", new Color(0.18f, 0.20f, 0.23f), 0.6f);
        Material warnMat = Mat("M_Warning", new Color(0.85f, 0.15f, 0.12f), 0.3f);
        Material benchMat = Mat("M_Bench", new Color(0.18f, 0.30f, 0.55f), 0.2f);
        Material potMat = Mat("M_Pot", new Color(0.50f, 0.28f, 0.18f), 0.1f);
        Material leafMat = Mat("M_Leaf", new Color(0.20f, 0.55f, 0.25f), 0.1f);
        Material stripeMat = Mat("M_HazardStripe", new Color(0.95f, 0.80f, 0.10f), 0.2f);
        Material screenMat = Mat("M_Screen", new Color(0.05f, 0.25f, 0.30f), 0.8f,
                                 new Color(0.1f, 0.9f, 1.0f) * 1.2f);
        Material ledMat = Mat("M_LED", new Color(0.1f, 0.4f, 0.1f), 0.5f,
                              new Color(0.2f, 1.0f, 0.3f) * 1.5f);
        Material signMat = Mat("M_Sign", new Color(0.95f, 0.95f, 0.95f), 0.1f,
                               new Color(0.8f, 0.8f, 0.8f) * 0.4f);
        Material playerSuit = Mat("M_PlayerSuit", new Color(0.15f, 0.45f, 0.85f), 0.2f);
        Material enemySuit = Mat("M_EnemySuit", new Color(0.55f, 0.08f, 0.08f), 0.2f);
        Material skinMat = Mat("M_Skin", new Color(0.87f, 0.69f, 0.54f), 0.1f);
        Material trimMat = Mat("M_Trim", new Color(0.10f, 0.10f, 0.12f), 0.3f);

        // ---- Floors (Table 1) ----
        Floor("Floor_RoomA", new Vector3(-8f, -0.25f, 0f), new Vector3(10f, 0.5f, 10f), floorA);
        Floor("Floor_RoomB", new Vector3(8f, -0.25f, 0f), new Vector3(10f, 0.5f, 10f), floorB);
        Floor("Floor_RoomC", new Vector3(8f, -0.25f, 12f), new Vector3(10f, 0.5f, 10f), floorC);
        Floor("Floor_Corridor1", new Vector3(0f, -0.25f, 0f), new Vector3(6.2f, 0.5f, 3f), floorHall);
        Floor("Floor_Corridor2", new Vector3(8f, -0.25f, 6f), new Vector3(3f, 0.5f, 2.2f), floorHall);

        // ---- Walls (Table 2; "_L/_R" pairs leave the real doorways) ----
        Wall("A_West", -13f, 0f, 0.3f, 10f, wallsA);
        Wall("A_North", -8f, 5f, 10f, 0.3f, wallsA);
        Wall("A_South", -8f, -5f, 10f, 0.3f, wallsA);
        Wall("A_East_L", -3f, -3.25f, 0.3f, 3.5f, wallsA);
        Wall("A_East_R", -3f, 3.25f, 0.3f, 3.5f, wallsA);

        Wall("Hall1_North", 0f, 1.5f, 6f, 0.3f, wallsHall);
        Wall("Hall1_South", 0f, -1.5f, 6f, 0.3f, wallsHall);

        Wall("B_South", 8f, -5f, 10f, 0.3f, wallsB);
        Wall("B_East", 13f, 0f, 0.3f, 10f, wallsB);
        Wall("B_West_L", 3f, -3.25f, 0.3f, 3.5f, wallsB);
        Wall("B_West_R", 3f, 3.25f, 0.3f, 3.5f, wallsB);
        Wall("B_North_L", 4.75f, 5f, 3.5f, 0.3f, wallsB);
        Wall("B_North_R", 11.25f, 5f, 3.5f, 0.3f, wallsB);

        Wall("Hall2_West", 6.5f, 6f, 0.3f, 2f, wallsHall);
        Wall("Hall2_East", 9.5f, 6f, 0.3f, 2f, wallsHall);

        Wall("C_South_L", 4.75f, 7f, 3.5f, 0.3f, wallsC);
        Wall("C_South_R", 11.25f, 7f, 3.5f, 0.3f, wallsC);
        Wall("C_West", 3f, 12f, 0.3f, 10f, wallsC);
        Wall("C_East", 13f, 12f, 0.3f, 10f, wallsC);
        Wall("C_North", 8f, 17f, 10f, 0.3f, wallsC);

        // ---- Room A: reception ----
        Box("Reception_Desk", new Vector3(-11.2f, 0.55f, -0.5f), new Vector3(1.2f, 1.1f, 4.2f), propsMat);
        Box("Reception_Monitor", new Vector3(-11.2f, 1.4f, -1.5f), new Vector3(0.15f, 0.6f, 0.8f), screenMat, false);
        Box("Waiting_Bench", new Vector3(-9.5f, 0.3f, -4.3f), new Vector3(3f, 0.6f, 0.8f), benchMat);
        Box("Crate_A", new Vector3(-12.2f, 0.5f, 2.7f), new Vector3(1f, 1f, 1f), crateMat);
        Cylinder("Warning_Pillar_A", new Vector3(-12f, 0f, 4.2f), 0.35f, 1.6f, warnMat);
        Plant("Plant_1", new Vector3(-4.2f, 0f, 4.2f), potMat, leafMat);
        Plant("Plant_2", new Vector3(-4.2f, 0f, -4.2f), potMat, leafMat);
        Sign("Sign_Reception", "RECEPTION", new Vector3(-8.5f, 0.03f, 3.7f), signMat);

        // ---- Corridor 1: hazard stripes (no colliders, visual only) ----
        for (int i = -1; i <= 1; i++)
            Box("Hazard_Stripe_" + (i + 2), new Vector3(i * 1.6f, 0.01f, 0f),
                new Vector3(0.3f, 0.02f, 2.6f), stripeMat, false);

        // ---- Room B: storage ----
        Box("Shelf_South_1", new Vector3(7f, 1f, -4.3f), new Vector3(2.6f, 2f, 0.6f), propsMat);
        Box("Shelf_South_2", new Vector3(10.5f, 1f, -4.3f), new Vector3(3f, 2f, 0.6f), propsMat);
        Box("Shelf_East_1", new Vector3(12.3f, 1f, 2.2f), new Vector3(0.6f, 2f, 3.6f), propsMat);
        Box("Shelf_East_2", new Vector3(12.3f, 1f, -1.2f), new Vector3(0.6f, 2f, 3f), propsMat);
        Box("Crate_B1", new Vector3(4.2f, 0.5f, -3.8f), new Vector3(1f, 1f, 1f), crateMat);
        Box("Crate_B2", new Vector3(4.2f, 1.45f, -3.8f), new Vector3(0.9f, 0.9f, 0.9f), crateMat);
        Box("Crate_B3", new Vector3(4.2f, 0.4f, -2.6f), new Vector3(0.8f, 0.8f, 0.8f), crateMat);
        Cylinder("Barrel_B1", new Vector3(11f, 0f, 3.9f), 0.4f, 1f, warnMat);
        Cylinder("Barrel_B2", new Vector3(10.2f, 0f, 4.2f), 0.4f, 1f, metalMat);
        Box("Pallet_B", new Vector3(9.7f, 0.4f, 0.6f), new Vector3(2f, 0.8f, 2f), crateMat);
        Box("Pallet_Box_B", new Vector3(9.7f, 1.1f, 0.6f), new Vector3(1f, 0.6f, 1f), propsMat);
        Sign("Sign_Storage", "STORAGE", new Vector3(8f, 0.03f, -0.9f), signMat);

        // ---- Room C: control room ----
        Box("Console_Desk", new Vector3(8f, 0.5f, 16f), new Vector3(8f, 1f, 1.2f), metalMat);
        Box("Monitor_1", new Vector3(6f, 1.55f, 16.1f), new Vector3(1.6f, 0.9f, 0.1f), screenMat, false);
        Box("Monitor_2", new Vector3(8f, 1.55f, 16.1f), new Vector3(1.6f, 0.9f, 0.1f), screenMat, false);
        Box("Monitor_3", new Vector3(10f, 1.55f, 16.1f), new Vector3(1.6f, 0.9f, 0.1f), screenMat, false);
        for (int i = 0; i < 3; i++)
        {
            float z = 9.5f + i * 3f;
            Box("Server_Rack_" + (i + 1), new Vector3(4.1f, 1.25f, z), new Vector3(1f, 2.5f, 1.4f), metalMat);
            Box("Rack_Light_" + (i + 1), new Vector3(4.62f, 2.0f, z), new Vector3(0.05f, 0.12f, 0.9f), ledMat, false);
        }
        Box("Holo_Table", new Vector3(10.5f, 0.5f, 10f), new Vector3(2.6f, 1f, 1.3f), metalMat);
        Box("Holo_Display", new Vector3(10.5f, 1.03f, 10f), new Vector3(2.2f, 0.05f, 0.9f), screenMat, false);
        Cylinder("Warning_Pillar_C1", new Vector3(12f, 0f, 8f), 0.35f, 1.6f, warnMat);
        Cylinder("Warning_Pillar_C2", new Vector3(12.2f, 0f, 14f), 0.35f, 1.6f, warnMat);
        Sign("Sign_Control", "CONTROL ROOM", new Vector3(8.5f, 0.03f, 8.6f), signMat);

        // ---- Lights (manual Step 14; roof stays open) ----
        Light dir = NewLight("Directional Light", lighting.transform, LightType.Directional,
                             Vector3.zero, new Color(1f, 0.96f, 0.9f), 0.6f, 0f);
        dir.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        dir.shadows = LightShadows.Soft;
        NewLight("Light_RoomA", lighting.transform, LightType.Point, new Vector3(-8f, 3.2f, 0f),
                 new Color(1f, 0.95f, 0.85f), 1.4f, 14f);
        NewLight("Light_RoomB", lighting.transform, LightType.Point, new Vector3(8f, 3.2f, 0f),
                 new Color(1f, 0.75f, 0.45f), 1.4f, 14f);
        NewLight("Light_RoomC", lighting.transform, LightType.Point, new Vector3(8f, 3.2f, 12f),
                 new Color(0.6f, 0.8f, 1f), 1.5f, 14f);
        NewLight("Light_Corridor1", lighting.transform, LightType.Point, new Vector3(0f, 2.8f, 0f),
                 new Color(1f, 1f, 1f), 1.0f, 7f);
        NewLight("Light_Corridor2", lighting.transform, LightType.Point, new Vector3(8f, 2.8f, 6f),
                 new Color(1f, 1f, 1f), 1.0f, 6f);

        // ---- Patrol waypoints (Table 4) ----
        Transform wp1 = Waypoint("WP_01", patrolRoot.transform, new Vector3(-7f, 0f, -3f));
        Transform wp2 = Waypoint("WP_02", patrolRoot.transform, new Vector3(-7f, 0f, 3f));
        Transform wp3 = Waypoint("WP_03", patrolRoot.transform, new Vector3(7f, 0f, 3f));
        Transform wp4 = Waypoint("WP_04", patrolRoot.transform, new Vector3(9f, 0f, 13f));

        // ---- NavMesh (Part E) ----
        NavMeshSurface surface = environment.AddComponent<NavMeshSurface>();
        surface.agentTypeID = 0; // default Humanoid agent type
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        environment.AddComponent<RuntimeNavMeshFallback>();

        Physics.SyncTransforms();
        surface.BuildNavMesh();
        if (surface.navMeshData != null)
        {
            AssetDatabase.DeleteAsset(NavMeshAssetPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAssetPath);
        }
        else
        {
            Debug.LogWarning("Lab 9: NavMesh bake produced no data; it will be baked when you press Play.");
        }

        // ---- Player (Part D) ----
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(-10f, 0f, 0f);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 1f, 0f);
        IndoorPlayerController pc = player.AddComponent<IndoorPlayerController>();
        pc.walkSpeed = 3f;
        pc.runSpeed = 5.5f;
        pc.gravity = -18f;
        pc.turnSpeed = 12f;
        BuildHumanoid("PlayerModel", player.transform, playerSuit, skinMat, trimMat);

        // ---- Enemy (Part F) ----
        GameObject enemy = new GameObject("Enemy");
        enemy.transform.position = new Vector3(8f, 0f, -2f);
        NavMeshAgent agent = enemy.AddComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 2f;
        agent.baseOffset = 0f;
        agent.speed = 2f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.15f;
        EnemyPatrolChase ai = enemy.AddComponent<EnemyPatrolChase>();
        ai.player = player.transform;
        ai.patrolPoints = new Transform[] { wp1, wp2, wp3, wp4 };
        ai.detectionRadius = 6f;
        ai.loseRadius = 9f;
        ai.patrolSpeed = 2f;
        ai.chaseSpeed = 3.5f;
        ai.waypointTolerance = 0.35f;
        ai.chaseStoppingDistance = 1.2f;
        ai.repathInterval = 0.2f;
        BuildHumanoid("EnemyModel", enemy.transform, enemySuit, skinMat, trimMat);

        // ---- Real Mixamo characters (replace the placeholder bodies) ----
        // Player = Assets/Models/Player (Medea), Enemy = Assets/Models/Enemy (Parasite).
        // If the files are missing or invalid the placeholder humanoids stay.
        Lab9MixamoSetup.ApplyFromFolders(player, enemy, true);

        // ---- Camera ----
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f);
        cam.fieldOfView = 55f;
        IndoorFollowCamera follow = camGo.AddComponent<IndoorFollowCamera>();
        follow.target = player.transform;
        // Steeper than the manual's (0,12,-8) so walls hide the player less.
        follow.offset = new Vector3(0f, 14f, -6f);
        camGo.transform.position = player.transform.position + follow.offset;
        camGo.transform.LookAt(player.transform.position + Vector3.up * follow.lookHeight);

        // ---- Demo overlay ----
        GameObject manager = new GameObject("GameManager");
        AIDemoOverlay overlay = manager.AddComponent<AIDemoOverlay>();
        overlay.enemy = ai;
        overlay.player = player.transform;

        // ---- Sanity-check the NavMesh and log the result ----
        VerifyNavigation(new Transform[] { wp1, wp2, wp3, wp4 }, enemy.transform.position);

        // ---- Save ----
        EditorSceneManager.SaveScene(SceneManager_GetActive(), ScenePath);
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject = enemy;
        Debug.Log("Lab 9: scene built and saved to " + ScenePath +
                  ". Press Play, then use WASD / Left Shift.");
    }

    private static UnityEngine.SceneManagement.Scene SceneManager_GetActive()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    }

    // ------------------------------------------------------------------
    // Navigation check
    // ------------------------------------------------------------------
    private static void VerifyNavigation(Transform[] waypoints, Vector3 enemyStart)
    {
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(enemyStart, out hit, 1.5f, NavMesh.AllAreas))
        {
            Debug.LogWarning("Lab 9: enemy start is not on the NavMesh. Check the bake.");
            return;
        }

        bool allOk = true;
        NavMeshPath path = new NavMeshPath();
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector3 from = waypoints[i].position;
            Vector3 to = waypoints[(i + 1) % waypoints.Length].position;
            bool ok = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) &&
                      path.status == NavMeshPathStatus.PathComplete;
            if (!ok)
            {
                allOk = false;
                Debug.LogWarning("Lab 9: no complete NavMesh path " +
                                 waypoints[i].name + " -> " +
                                 waypoints[(i + 1) % waypoints.Length].name);
            }
        }
        if (allOk) Debug.Log("Lab 9: NavMesh check passed - all four waypoints are connected.");
    }

    // ------------------------------------------------------------------
    // Folder / material helpers
    // ------------------------------------------------------------------
    private static void EnsureFolders()
    {
        string[] top = { "Scenes", "Scripts", "Models", "Animations", "Materials",
                         "Prefabs", "Textures", "Evidence" };
        foreach (string f in top)
            if (!AssetDatabase.IsValidFolder("Assets/" + f))
                AssetDatabase.CreateFolder("Assets", f);
        if (!AssetDatabase.IsValidFolder("Assets/Models/Player"))
            AssetDatabase.CreateFolder("Assets/Models", "Player");
        if (!AssetDatabase.IsValidFolder("Assets/Models/Enemy"))
            AssetDatabase.CreateFolder("Assets/Models", "Enemy");
    }

    private static Shader PickShader()
    {
        Shader s = null;
        if (GraphicsSettings.currentRenderPipeline != null)
            s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        if (s == null) s = Shader.Find("Legacy Shaders/Diffuse");
        return s;
    }

    private static Material Mat(string name, Color color, float smoothness)
    {
        return Mat(name, color, smoothness, Color.black);
    }

    private static Material Mat(string name, Color color, float smoothness, Color emission)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(PickShader());
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0.001f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Font LoadSignFont()
    {
        try
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            return null;
        }
    }

    // ------------------------------------------------------------------
    // Geometry helpers
    // ------------------------------------------------------------------
    private static Transform NewGroup(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static GameObject Primitive(PrimitiveType type, string name, Transform parent,
                                        Vector3 position, Vector3 scale, Material mat,
                                        bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    private static void Floor(string name, Vector3 pos, Vector3 scale, Material mat)
    {
        Primitive(PrimitiveType.Cube, name, floors, pos, scale, mat, true);
    }

    private static void Wall(string name, float x, float z, float sx, float sz, Material mat)
    {
        Primitive(PrimitiveType.Cube, name, walls, new Vector3(x, 1.5f, z),
                  new Vector3(sx, 3f, sz), mat, true);
    }

    private static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat)
    {
        return Box(name, pos, scale, mat, true);
    }

    private static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat,
                                  bool collider)
    {
        return Primitive(PrimitiveType.Cube, name, props, pos, scale, mat, collider);
    }

    // basePos.y is the floor level; the cylinder stands on it.
    private static void Cylinder(string name, Vector3 basePos, float radius, float height,
                                 Material mat)
    {
        Primitive(PrimitiveType.Cylinder, name, props,
                  new Vector3(basePos.x, basePos.y + height * 0.5f, basePos.z),
                  new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat, true);
    }

    private static void Plant(string name, Vector3 basePos, Material pot, Material leaf)
    {
        Cylinder(name + "_Pot", basePos, 0.35f, 0.7f, pot);
        Primitive(PrimitiveType.Sphere, name + "_Leaves", props,
                  basePos + new Vector3(0f, 1.15f, 0f), new Vector3(0.9f, 0.9f, 0.9f),
                  leaf, false);
    }

    // Floor text readable from the top-down camera. Purely visual (no collider).
    private static void Sign(string name, string text, Vector3 pos, Material mat)
    {
        if (signFont == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(props, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = signFont;
        tm.fontSize = 100;
        tm.characterSize = 0.08f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 1f, 1f, 0.9f);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = signFont.material;
    }

    private static Transform Waypoint(string name, Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Texture2D icon = EditorGUIUtility.IconContent("sv_icon_dot3_pix16_gizmo").image as Texture2D;
        if (icon != null) EditorGUIUtility.SetIconForObject(go, icon);
        return go.transform;
    }

    private static Light NewLight(string name, Transform parent, LightType type,
                                  Vector3 pos, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = type;
        l.color = color;
        l.intensity = intensity;
        if (type != LightType.Directional) l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // ------------------------------------------------------------------
    // Placeholder humanoid (until real Mixamo models are assigned)
    // ------------------------------------------------------------------
    private static Transform Pivot(string name, Transform parent, Vector3 pos)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g.transform;
    }

    private static Transform Part(string name, PrimitiveType type, Transform parent,
                                  Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = Primitive(type, name, parent, pos, scale, mat, false);
        return go.transform;
    }

    private static void BuildHumanoid(string name, Transform parent,
                                      Material suit, Material skin, Material trim)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        Transform r = root.transform;

        Transform torso = Part("Torso", PrimitiveType.Cube, r,
                               new Vector3(0f, 1.15f, 0f), new Vector3(0.5f, 0.7f, 0.28f), suit);
        Part("Head", PrimitiveType.Sphere, r,
             new Vector3(0f, 1.72f, 0f), new Vector3(0.3f, 0.3f, 0.3f), skin);
        Part("Visor", PrimitiveType.Cube, r,
             new Vector3(0f, 1.74f, 0.13f), new Vector3(0.22f, 0.07f, 0.06f), trim);

        Transform leftArm = Pivot("LeftArm", r, new Vector3(-0.33f, 1.45f, 0f));
        Part("Mesh", PrimitiveType.Cube, leftArm,
             new Vector3(0f, -0.28f, 0f), new Vector3(0.13f, 0.6f, 0.13f), suit);
        Transform rightArm = Pivot("RightArm", r, new Vector3(0.33f, 1.45f, 0f));
        Part("Mesh", PrimitiveType.Cube, rightArm,
             new Vector3(0f, -0.28f, 0f), new Vector3(0.13f, 0.6f, 0.13f), suit);

        Transform leftLeg = Pivot("LeftLeg", r, new Vector3(-0.13f, 0.8f, 0f));
        Part("Mesh", PrimitiveType.Cube, leftLeg,
             new Vector3(0f, -0.4f, 0f), new Vector3(0.17f, 0.8f, 0.17f), trim);
        Transform rightLeg = Pivot("RightLeg", r, new Vector3(0.13f, 0.8f, 0f));
        Part("Mesh", PrimitiveType.Cube, rightLeg,
             new Vector3(0f, -0.4f, 0f), new Vector3(0.17f, 0.8f, 0.17f), trim);

        ProceduralHumanoidAnimator anim = root.AddComponent<ProceduralHumanoidAnimator>();
        anim.body = torso;
        anim.leftArm = leftArm;
        anim.rightArm = rightArm;
        anim.leftLeg = leftLeg;
        anim.rightLeg = rightLeg;
    }
}
