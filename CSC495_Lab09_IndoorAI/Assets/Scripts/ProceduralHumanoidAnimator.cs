using UnityEngine;

/// <summary>
/// Placeholder locomotion animation for the primitive-built humanoids.
/// It measures how fast the character is actually moving and swings the
/// arms/legs: idle = still, walk = small swing, run = big swing.
/// When you swap in real Mixamo models (Lab 9 > Mixamo Character Setup),
/// this component disappears together with the placeholder body and the
/// Animator Controller (Speed parameter) takes over.
/// </summary>
public class ProceduralHumanoidAnimator : MonoBehaviour
{
    public Transform body;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;

    public float walkSwing = 35f;
    public float runSwing = 55f;
    public float runThreshold = 4.2f;

    private Vector3 lastPosition;
    private Vector3 bodyBase;
    private float speed;
    private float phase;

    private void Start()
    {
        lastPosition = transform.position;
        if (body != null) bodyBase = body.localPosition;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 delta = transform.position - lastPosition;
        delta.y = 0f;
        lastPosition = transform.position;

        float instant = delta.magnitude / dt;
        if (instant > 20f) instant = speed; // ignore teleports

        speed = Mathf.Lerp(speed, instant, 1f - Mathf.Exp(-12f * dt));

        float moving = Mathf.Clamp01(speed / 1.5f);
        float swing = moving * (speed > runThreshold ? runSwing : walkSwing);
        phase += speed * 2.6f * dt;
        float s = Mathf.Sin(phase) * swing;

        Rotate(leftLeg, s);
        Rotate(rightLeg, -s);
        Rotate(leftArm, -s);
        Rotate(rightArm, s);

        if (body != null)
            body.localPosition = bodyBase +
                Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * 0.04f * moving);
    }

    private static void Rotate(Transform t, float xDegrees)
    {
        if (t != null) t.localRotation = Quaternion.Euler(xDegrees, 0f, 0f);
    }
}
