using UnityEngine;

/// <summary>
/// Optional debug-only tactical awareness geometry around the local player.
/// This is visual feedback only; bot sight and hearing are calculated by their
/// own gameplay systems and do not depend on these renderers.
/// </summary>
[DisallowMultipleComponent]
public class NexusAwarenessGeometry : MonoBehaviour
{
    [Header("Tactical Range")]
    [Min(1f)] public float awarenessRadius = 14f;
    [Min(0.5f)] public float innerRadius = 6f;
    [Range(20f, 160f)] public float fieldOfView = 100f;
    [Range(16, 96)] public int circleSegments = 64;
    [Range(8, 48)] public int arcSegments = 24;

    [Header("Debug Visualization")]
    [SerializeField] private bool showDebugGeometry = false;

    [Header("Visual Style")]
    public float lineWidth = 0.025f;
    public float groundOffset = 0.055f;
    public Color rangeColor = new Color(0.10f, 0.78f, 1f, 0.72f);
    public Color innerColor = new Color(0.10f, 0.95f, 0.72f, 0.48f);
    public Color fieldColor = new Color(1f, 0.72f, 0.16f, 0.9f);

    private LineRenderer outerRing;
    private LineRenderer innerRing;
    private LineRenderer fieldArc;
    private LineRenderer leftBoundary;
    private LineRenderer rightBoundary;

    private void Awake()
    {
        // The ground rings and FOV rays are diagnostics, not player-facing art.
        // Also hide any legacy children serialized by an older version.
        if (!showDebugGeometry)
        {
            HideLegacyDebugLines();
            return;
        }

        outerRing = CreateLine("Awareness_Range_Ring", rangeColor, true);
        innerRing = CreateLine("Awareness_Inner_Ring", innerColor, true);
        fieldArc = CreateLine("Awareness_Field_Arc", fieldColor, false);
        leftBoundary = CreateLine("Awareness_Field_Left", fieldColor, false);
        rightBoundary = CreateLine("Awareness_Field_Right", fieldColor, false);
        RefreshGeometry();
    }

    private void OnValidate()
    {
        awarenessRadius = Mathf.Max(1f, awarenessRadius);
        innerRadius = Mathf.Clamp(innerRadius, 0.5f, awarenessRadius - 0.1f);
        circleSegments = Mathf.Clamp(circleSegments, 16, 96);
        arcSegments = Mathf.Clamp(arcSegments, 8, 48);

        if (!showDebugGeometry)
        {
            if (Application.isPlaying)
                HideLegacyDebugLines();
            return;
        }

        if (Application.isPlaying && outerRing != null)
            RefreshGeometry();
    }

    private void HideLegacyDebugLines()
    {
        LineRenderer[] existing = GetComponentsInChildren<LineRenderer>(true);
        for (int i = 0; i < existing.Length; i++)
        {
            LineRenderer line = existing[i];
            if (line == null || !line.gameObject.name.StartsWith("Awareness_"))
                continue;

            line.enabled = false;
            line.positionCount = 0;
        }
    }

    private LineRenderer CreateLine(string objectName, Color color, bool loop)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(transform, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = loop;
        line.positionCount = 0;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.numCapVertices = 2;
        line.numCornerVertices = 2;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = color;
        line.endColor = color;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private void RefreshGeometry()
    {
        if (outerRing == null) return;
        SetCircle(outerRing, awarenessRadius);
        SetCircle(innerRing, innerRadius);

        float halfFov = fieldOfView * 0.5f;
        fieldArc.positionCount = arcSegments + 1;
        for (int i = 0; i <= arcSegments; i++)
        {
            float angle = Mathf.Lerp(-halfFov, halfFov, i / (float)arcSegments) * Mathf.Deg2Rad;
            fieldArc.SetPosition(i, new Vector3(Mathf.Sin(angle) * awarenessRadius, groundOffset, Mathf.Cos(angle) * awarenessRadius));
        }

        Vector3 left = new Vector3(-Mathf.Sin(halfFov * Mathf.Deg2Rad) * awarenessRadius, groundOffset, Mathf.Cos(halfFov * Mathf.Deg2Rad) * awarenessRadius);
        Vector3 right = new Vector3(Mathf.Sin(halfFov * Mathf.Deg2Rad) * awarenessRadius, groundOffset, Mathf.Cos(halfFov * Mathf.Deg2Rad) * awarenessRadius);
        leftBoundary.positionCount = 2;
        leftBoundary.SetPosition(0, new Vector3(0f, groundOffset, 0f));
        leftBoundary.SetPosition(1, left);
        rightBoundary.positionCount = 2;
        rightBoundary.SetPosition(0, new Vector3(0f, groundOffset, 0f));
        rightBoundary.SetPosition(1, right);

        ApplyWidthAndColor(outerRing, rangeColor);
        ApplyWidthAndColor(innerRing, innerColor);
        ApplyWidthAndColor(fieldArc, fieldColor);
        ApplyWidthAndColor(leftBoundary, fieldColor);
        ApplyWidthAndColor(rightBoundary, fieldColor);
    }

    private void SetCircle(LineRenderer line, float radius)
    {
        line.positionCount = circleSegments;
        for (int i = 0; i < circleSegments; i++)
        {
            float angle = (i / (float)circleSegments) * Mathf.PI * 2f;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, groundOffset, Mathf.Sin(angle) * radius));
        }
    }

    private void ApplyWidthAndColor(LineRenderer line, Color color)
    {
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.startColor = color;
        line.endColor = color;
    }
}
