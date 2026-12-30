// Bob.cs: makes boats rise, fall and lean on the waves. Two periods are laid over each other so that it does not look like a loop.
// Put it on the root of the floating thing. Its height at Start is the middle of the motion.
using UnityEngine;

namespace HD2DKit
{

public class Bob : MonoBehaviour
{
    public float amp = 0.05f, period = 3.2f, roll = 1.6f, phase;
    Vector3 basePos; Quaternion baseRot;

    void Start() { basePos = transform.position; baseRot = transform.rotation; }

    void Update()
    {
        float t = Time.time * 6.2832f / period + phase;
        float y = Mathf.Sin(t) * 0.7f + Mathf.Sin(t * 1.7f + 1.3f) * 0.3f;
        transform.position = basePos + new Vector3(0f, y * amp, 0f);
        transform.rotation = baseRot * Quaternion.Euler(Mathf.Sin(t - 0.8f) * roll * 0.5f, 0f, Mathf.Sin(t * 0.8f - 0.6f) * roll);
    }
}
}
