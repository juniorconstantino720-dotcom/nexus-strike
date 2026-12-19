using UnityEngine;

/// <summary>
/// Round 6: puts previously unused heavy assets already in the repo to work.
/// Industrial props (RPG_FPS_game_assets_industrial) were imported but never
/// referenced by the only build scene, so they never shipped. Prefab copies
/// live under Resources/NexusAssets (internal mesh/material GUIDs preserved),
/// and this dressing pass places them as perimeter skyline and mid-map cover.
/// Everything is auto-fitted by renderer bounds, grounded at y=0 and given a
/// box collider, so unknown pack scale/origin cannot break gameplay. If a
/// prefab fails to load, that prop is skipped and the game runs as before.
/// </summary>
public static class NexusAssetDressing
{
    private static bool applied;

    private struct Placement
    {
        public string Resource;
        public Vector3 Position;
        public float Yaw;
        public float TargetHeight;
        public Placement(string resource, float x, float z, float yaw, float height)
        {
            Resource = resource;
            Position = new Vector3(x, 0f, z);
            Yaw = yaw;
            TargetHeight = height;
        }
    }

    public static void Apply()
    {
        if (applied)
            return;
        applied = true;

        GameObject root = new GameObject("NEXUS_AssetDressing");
        // Perimeter industrial skyline (arena limit is +/-99): containers,
        // tanks and dumpsters read as a Standoff-style industrial yard.
        Placement[] placements =
        {
            new Placement("Container", -72f, 84f, 0f, 2.6f),
            new Placement("Container", -58f, 84f, 0f, 2.6f),
            new Placement("Container", 64f, 84f, 180f, 2.6f),
            new Placement("Container", 84f, -40f, 90f, 2.6f),
            new Placement("Container", -84f, 30f, -90f, 2.6f),
            new Placement("OilTank", 78f, 78f, 0f, 6f),
            new Placement("OilTank", -80f, -78f, 0f, 6f),
            new Placement("Dumpster", 40f, 86f, 180f, 1.4f),
            new Placement("Dumpster", -40f, -86f, 0f, 1.4f),
            new Placement("Generator", 86f, 10f, -90f, 1.6f),
            new Placement("Generator", -86f, -20f, 90f, 1.6f),
            // Mid-map cover that also breaks long sight lines.
            new Placement("Container", 26f, -18f, 25f, 2.6f),
            new Placement("Container", -28f, 20f, -20f, 2.6f),
            new Placement("WoodenBox", 14f, 14f, 15f, 1.2f),
            new Placement("WoodenBox", -16f, -12f, -30f, 1.2f),
            new Placement("WoodenBox", 0f, 34f, 0f, 1.2f),
            new Placement("Barrel", 18f, -30f, 0f, 0.95f),
            new Placement("Barrel", 19.2f, -29f, 40f, 0.95f),
            new Placement("Barrel", -22f, 32f, 0f, 0.95f),
            new Placement("RoadBlock", 0f, -36f, 0f, 1.1f),
            new Placement("RoadBlock", 34f, 6f, 90f, 1.1f),
            new Placement("RoadBlock", -34f, -6f, 90f, 1.1f),
            // 347: segunda fileira alta fecha o horizonte (print 346:
            // ceu e chao vazios atras dos predios). So perimetro.
            new Placement("OilTank", -45f, 92f, 0f, 9f),
            new Placement("OilTank", 30f, -92f, 0f, 8f),
            new Placement("Container", -20f, 90f, 0f, 5.2f),
            new Placement("Container", 12f, 90f, 0f, 5.2f),
            new Placement("Container", -12f, -90f, 180f, 5.2f),
            new Placement("Container", 48f, -90f, 180f, 5.2f),
            new Placement("Container", 90f, 25f, 90f, 5.2f),
            new Placement("Container", -90f, -25f, -90f, 5.2f),
            new Placement("Generator", 88f, -55f, -90f, 3.2f),
            new Placement("Generator", -88f, 55f, 90f, 3.2f),
        };

        int placed = 0;
        for (int i = 0; i < placements.Length; i++)
        {
            if (Place(root.transform, placements[i]))
                placed++;
        }
        Debug.Log("[NEXUS STRIKE] Asset dressing: " + placed + "/" + placements.Length + " props placed.");
    }

    private static bool Place(Transform parent, Placement placement)
    {
        GameObject prefab = Resources.Load<GameObject>("NexusAssets/" + placement.Resource);
        if (prefab == null)
            return false;

        GameObject wrapper = new GameObject("Dressing_" + placement.Resource);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = placement.Position;
        wrapper.transform.rotation = Quaternion.Euler(0f, placement.Yaw, 0f);

        GameObject model = Object.Instantiate(prefab, wrapper.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Object.Destroy(wrapper);
            return false;
        }

        Bounds bounds = CombinedBounds(renderers);
        float height = Mathf.Max(0.01f, bounds.size.y);
        float scale = placement.TargetHeight / height;
        model.transform.localScale = Vector3.one * scale;

        // Recompute after scaling, then ground the prop and center it on the
        // wrapper so pack origin conventions do not matter.
        bounds = CombinedBounds(renderers);
        Vector3 offset = wrapper.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.position += offset;

        bounds = CombinedBounds(renderers);
        BoxCollider collider = wrapper.AddComponent<BoxCollider>();
        collider.center = wrapper.transform.InverseTransformPoint(bounds.center);
        collider.size = bounds.size;
        return true;
    }

    private static Bounds CombinedBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
}
