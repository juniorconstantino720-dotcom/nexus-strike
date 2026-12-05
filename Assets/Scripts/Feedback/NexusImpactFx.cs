using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pooled bullet-impact spark. Replaces the per-hit GameObject/Material allocation with a
/// fixed pool so sustained fire does not cause GC spikes.
/// </summary>
public sealed class NexusImpactFx : MonoBehaviour
{
    private const float Lifetime = 0.16f;
    private const float Scale = 0.05f;

    private static NexusImpactFx instance;

    private readonly List<ActiveSpark> active = new List<ActiveSpark>(32);
    private readonly Stack<GameObject> pool = new Stack<GameObject>(32);
    private Material material;

    private struct ActiveSpark
    {
        public GameObject gameObject;
        public float disableAt;
    }

    public static void Spawn(Vector3 point, Vector3 normal)
    {
        Instance.SpawnInternal(point, normal);
    }

    private static NexusImpactFx Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("NexusImpactFx");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<NexusImpactFx>();
            }

            return instance;
        }
    }

    private void Awake()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            material = new Material(shader);
            material.color = new Color(1f, 0.72f, 0.3f, 1f);
        }
    }

    private void SpawnInternal(Vector3 point, Vector3 normal)
    {
        GameObject spark = pool.Count > 0 ? pool.Pop() : CreateSpark();
        spark.transform.SetPositionAndRotation(point + normal * 0.015f, Quaternion.LookRotation(normal));
        spark.SetActive(true);
        active.Add(new ActiveSpark
        {
            gameObject = spark,
            disableAt = Time.time + Lifetime
        });
    }

    private GameObject CreateSpark()
    {
        GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spark.name = "NEXUS_ImpactSpark";
        Collider collider = spark.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        spark.transform.SetParent(transform, true);
        spark.transform.localScale = Vector3.one * Scale;

        Renderer renderer = spark.GetComponent<Renderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;

        return spark;
    }

    private void Update()
    {
        float now = Time.time;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (now < active[i].disableAt)
                continue;

            GameObject spark = active[i].gameObject;
            active.RemoveAt(i);
            if (spark == null)
                continue;

            spark.SetActive(false);
            pool.Push(spark);
        }
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }
}
