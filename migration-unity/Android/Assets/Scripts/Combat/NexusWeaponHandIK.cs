using UnityEngine;

[ExecuteAlways]
public class NexusWeaponHandIK : MonoBehaviour
{
    public Transform upperArm; public Transform forearm; public Transform hand; public Transform handTarget; public Transform elbowHint;
    [Range(0f,1f)] public float weight = 1f;
    void LateUpdate()
    {
        if (upperArm == null || forearm == null || hand == null || handTarget == null || weight <= 0f) return;
        Vector3 root = upperArm.position; Vector3 target = handTarget.position;
        float a = Vector3.Distance(root, forearm.position); float b = Vector3.Distance(forearm.position, hand.position);
        Vector3 delta = target - root; float d = Mathf.Clamp(delta.magnitude, 0.001f, a + b - 0.001f); Vector3 dir = delta.normalized;
        Vector3 hint = elbowHint != null ? elbowHint.position : root + transform.right - transform.forward;
        Vector3 normal = Vector3.Cross(dir, hint - root).normalized; if (normal.sqrMagnitude < 0.001f) normal = Vector3.up;
        Vector3 bend = Vector3.Cross(normal, dir).normalized;
        float cos = Mathf.Clamp((a*a + d*d - b*b)/(2f*a*d), -1f, 1f); float sin = Mathf.Sqrt(Mathf.Max(0f, 1f-cos*cos));
        Vector3 elbow = root + dir*(cos*a) + bend*(sin*a);
        Quaternion upperDelta = Quaternion.FromToRotation(forearm.position-root, elbow-root); upperArm.rotation = Quaternion.Slerp(upperArm.rotation, upperDelta*upperArm.rotation, weight);
        Quaternion foreDelta = Quaternion.FromToRotation(hand.position-forearm.position, target-forearm.position); forearm.rotation = Quaternion.Slerp(forearm.rotation, foreDelta*forearm.rotation, weight);
        hand.rotation = Quaternion.Slerp(hand.rotation, handTarget.rotation, weight);
    }
}
