using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Demo helper (not part of the graded AI logic): shows the enemy state and
/// distance on screen, draws the detection (yellow) and lose (red) radius on
/// the floor, and flashes ALERT! while chasing. Press G to hide/show the rings.
/// Useful for the demo video. It only READS from EnemyPatrolChase.
/// </summary>
public class AIDemoOverlay : MonoBehaviour
{
    public EnemyPatrolChase enemy;
    public Transform player;
    public bool showRings = true;
    public KeyCode toggleRingsKey = KeyCode.G;

    private NavMeshAgent agent;
    private LineRenderer detectRing;
    private LineRenderer loseRing;
    private GUIStyle boxStyle;
    private GUIStyle labelStyle;
    private GUIStyle alertStyle;

    private void Start()
    {
        if (enemy == null) return;
        agent = enemy.GetComponent<NavMeshAgent>();
        detectRing = MakeRing("DetectionRing", enemy.detectionRadius,
                              new Color(1f, 0.9f, 0.1f));
        loseRing = MakeRing("LoseRing", enemy.loseRadius,
                            new Color(1f, 0.25f, 0.2f));
        ApplyRingVisibility();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleRingsKey))
        {
            showRings = !showRings;
            ApplyRingVisibility();
        }
    }

    private void ApplyRingVisibility()
    {
        if (detectRing != null) detectRing.gameObject.SetActive(showRings);
        if (loseRing != null) loseRing.gameObject.SetActive(showRings);
    }

    private LineRenderer MakeRing(string ringName, float radius, Color color)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return null;

        GameObject go = new GameObject(ringName);
        go.transform.SetParent(enemy.transform, false);
        go.transform.localPosition = new Vector3(0f, 0.06f, 0f);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        const int points = 72;
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float a = (float)i / points * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f,
                                          Mathf.Sin(a) * radius));
        }
        lr.widthMultiplier = 0.07f;
        lr.material = new Material(shader);
        lr.startColor = color;
        lr.endColor = color;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    private void OnGUI()
    {
        if (enemy == null) return;

        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box);
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontSize = 14;
            alertStyle = new GUIStyle(GUI.skin.label);
            alertStyle.fontSize = 36;
            alertStyle.fontStyle = FontStyle.Bold;
            alertStyle.alignment = TextAnchor.MiddleCenter;
        }

        bool chasing = agent != null && agent.speed > enemy.patrolSpeed + 0.01f;
        float distance = player != null
            ? Vector3.Distance(enemy.transform.position, player.position) : -1f;

        GUI.Box(new Rect(10f, 10f, 340f, 118f), GUIContent.none, boxStyle);

        GUI.color = Color.white;
        GUI.Label(new Rect(20f, 14f, 330f, 22f),
                  "Lab 9 - Intelligent Enemy AI", labelStyle);
        GUI.Label(new Rect(20f, 34f, 330f, 22f),
                  "Move: WASD / Arrows   Run: Left Shift", labelStyle);
        GUI.Label(new Rect(20f, 54f, 330f, 22f),
                  "Show/hide radius rings: G", labelStyle);

        GUI.color = chasing ? new Color(1f, 0.35f, 0.3f) : new Color(0.5f, 1f, 0.5f);
        GUI.Label(new Rect(20f, 74f, 330f, 22f),
                  "Enemy state: " + (chasing ? "CHASE" : "PATROL"), labelStyle);

        GUI.color = Color.white;
        GUI.Label(new Rect(20f, 94f, 330f, 22f),
                  "Distance: " + distance.ToString("0.0") + " m  (detect " +
                  enemy.detectionRadius + " / lose " + enemy.loseRadius + ")",
                  labelStyle);

        if (chasing && Mathf.Repeat(Time.time, 0.8f) < 0.55f)
        {
            GUI.color = new Color(1f, 0.25f, 0.2f);
            GUI.Label(new Rect(0f, 20f, Screen.width, 60f), "ALERT!", alertStyle);
            GUI.color = Color.white;
        }
    }
}
