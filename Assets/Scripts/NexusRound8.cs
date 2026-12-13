using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 8 (video feedback from Gilson's iPhone): the arena read as flat
/// grey boxes, bots could appear as plain red capsules and the frame rate
/// sat near 30 FPS. This pass is procedural and cheap:
///  - generated facade/asphalt textures on the big flat surfaces,
///  - street lines, sidewalks and lamp posts (no extra lights/colliders),
///  - a simple humanoid soldier built for any bot whose model did not load
///    (never a plain capsule), with a discreet team-colour vest/armband,
///  - shadow casting trimmed on small/far props for frame rate.
/// Scans run once (map) or at 1 Hz (bots); per-frame work is only swinging
/// the fallback soldiers' limbs.
/// </summary>
public sealed class NexusRound8 : MonoBehaviour
{
    private bool mapDone;
    private float nextBotScan;
    private readonly List<Transform> swingArms = new List<Transform>();
    private readonly List<Transform> swingLegs = new List<Transform>();
    private readonly List<Vector3> lastBotPos = new List<Vector3>();
    private readonly List<Transform> botRoots = new List<Transform>();

    private static Material facadeMat;
    private static Material facadeMat2;
    private static Material asphaltMat;
    private static Material concreteMat;
    private static Material darkMetal;
    private static Material uniformMat;
    private static Material skinMat;
    private static Material vestAlly;
    private static Material vestEnemy;
    private static Material lampMat;
    private static Material lineMat;

    private void Start()
    {
        Invoke(nameof(DressMap), 0.6f);
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextBotScan)
        {
            nextBotScan = Time.unscaledTime + 1f;
            DressBots();
        }
        AnimateSoldiers();
    }

    // ---------- materials / textures ----------

    private static Material MakeMat(Color color, Texture2D tex, Vector2 tiling)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader) { name = "NEXUS_R8" };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            mat.mainTextureScale = tiling;
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
        return mat;
    }

    private static Texture2D FacadeTexture(Color wall, Color trim)
    {
        const int w = 128, h = 256;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            // subtle panel noise so walls stop reading as flat colour
            float n = 0.94f + 0.06f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
            Color c = wall * n;
            int col = x / 32, row = y / 42;
            int lx = x % 32, ly = y % 42;
            if (lx >= 7 && lx <= 24 && ly >= 10 && ly <= 32)
            {
                // window: some lit, most dark glass
                bool lit = ((col * 7 + row * 13) % 5) == 0;
                c = lit ? new Color(0.95f, 0.78f, 0.45f)
                        : new Color(0.10f, 0.16f, 0.22f);
                if (lx == 7 || lx == 24 || ly == 10 || ly == 32) c = trim;
            }
            if (ly == 0) c = trim * 0.8f; // floor band
            px[y * w + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D AsphaltTexture()
    {
        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float n = 0.82f + 0.30f * Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
            px[y * s + x] = new Color(0.16f, 0.165f, 0.175f) * n;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static void EnsureMaterials()
    {
        if (facadeMat != null) return;
        facadeMat = MakeMat(Color.white,
            FacadeTexture(new Color(0.62f, 0.58f, 0.52f), new Color(0.30f, 0.30f, 0.32f)),
            new Vector2(2f, 1.5f));
        facadeMat2 = MakeMat(Color.white,
            FacadeTexture(new Color(0.52f, 0.55f, 0.60f), new Color(0.24f, 0.26f, 0.30f)),
            new Vector2(3f, 2f));
        asphaltMat = MakeMat(Color.white, AsphaltTexture(), new Vector2(28f, 28f));
        concreteMat = MakeMat(new Color(0.55f, 0.55f, 0.54f), null, Vector2.one);
        darkMetal = MakeMat(new Color(0.13f, 0.14f, 0.15f), null, Vector2.one);
        uniformMat = MakeMat(new Color(0.23f, 0.27f, 0.22f), null, Vector2.one);
        skinMat = MakeMat(new Color(0.72f, 0.54f, 0.42f), null, Vector2.one);
        vestAlly = MakeMat(new Color(0.12f, 0.42f, 0.30f), null, Vector2.one);
        vestEnemy = MakeMat(new Color(0.45f, 0.16f, 0.12f), null, Vector2.one);
        lampMat = MakeMat(new Color(1f, 0.85f, 0.55f), null, Vector2.one);
        if (lampMat.HasProperty("_EmissionColor"))
        {
            lampMat.EnableKeyword("_EMISSION");
            lampMat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.45f) * 1.6f);
        }
        lineMat = MakeMat(new Color(0.85f, 0.82f, 0.70f), null, Vector2.one);
    }

    // ---------- map ----------

    private void DressMap()
    {
        if (mapDone) return;
        mapDone = true;
        EnsureMaterials();

        MeshRenderer[] renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int facades = 0, grounds = 0, trimmed = 0;
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer r = renderers[i];
            if (r == null) continue;
            Transform t = r.transform;
            if (t.GetComponentInParent<NexusBotAI>() != null) continue;
            if (t.GetComponentInParent<FPSPlayerController>() != null) continue;
            if (t.GetComponentInParent<FPSWeapon>() != null) continue;
            string n = t.name;
            if (n.StartsWith("Dressing_") || n.StartsWith("NEXUS_R8")) continue;

            Bounds b = r.bounds;
            Vector3 size = b.size;
            bool bigFlat = size.y > 3.2f && (size.x > 4f || size.z > 4f);
            bool ground = size.y < 0.8f && size.x > 18f && size.z > 18f;
            if (ground)
            {
                r.sharedMaterial = asphaltMat;
                grounds++;
            }
            else if (bigFlat)
            {
                // alternate two facade tones so the skyline varies
                r.sharedMaterial = ((facades & 1) == 0) ? facadeMat : facadeMat2;
                facades++;
            }
            // Frame rate: small or far props do not need to cast shadows.
            if (size.magnitude < 2.2f && r.shadowCastingMode != ShadowCastingMode.Off)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                trimmed++;
            }
        }

        BuildStreetDetail();
        Debug.Log("[NEXUS STRIKE] Round8 map: facades=" + facades +
                  " grounds=" + grounds + " shadowTrimmed=" + trimmed);
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos,
        Vector3 scale, Material mat, float yaw = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = true;
        return go;
    }

    private void BuildStreetDetail()
    {
        GameObject root = new GameObject("NEXUS_R8_Street");
        Transform p = root.transform;

        // Centre lines along both streets + crosswalk stripes near mid.
        for (int i = -9; i <= 9; i++)
        {
            if (i == 0) continue;
            Box(p, "NEXUS_R8_Line", new Vector3(i * 9f, 0.02f, 0f),
                new Vector3(4.5f, 0.02f, 0.28f), lineMat);
            Box(p, "NEXUS_R8_Line", new Vector3(0f, 0.02f, i * 9f),
                new Vector3(0.28f, 0.02f, 4.5f), lineMat);
        }
        for (int i = -3; i <= 3; i++)
        {
            Box(p, "NEXUS_R8_Cross", new Vector3(6f, 0.02f, i * 1.6f),
                new Vector3(2.6f, 0.02f, 0.8f), lineMat);
            Box(p, "NEXUS_R8_Cross", new Vector3(i * 1.6f, 0.02f, 6f),
                new Vector3(0.8f, 0.02f, 2.6f), lineMat);
        }
        // Sidewalk slabs flanking the main street.
        Box(p, "NEXUS_R8_Walk", new Vector3(0f, 0.06f, 9f),
            new Vector3(170f, 0.12f, 3f), concreteMat);
        Box(p, "NEXUS_R8_Walk", new Vector3(0f, 0.06f, -9f),
            new Vector3(170f, 0.12f, 3f), concreteMat);
        Box(p, "NEXUS_R8_Walk", new Vector3(9f, 0.06f, 0f),
            new Vector3(3f, 0.12f, 170f), concreteMat);
        Box(p, "NEXUS_R8_Walk", new Vector3(-9f, 0.06f, 0f),
            new Vector3(3f, 0.12f, 170f), concreteMat);

        // Lamp posts (emissive head only, no dynamic lights).
        float[] spots = { -60f, -36f, -18f, 18f, 36f, 60f };
        for (int i = 0; i < spots.Length; i++)
        {
            Lamp(p, new Vector3(spots[i], 0f, 8.2f), 180f);
            Lamp(p, new Vector3(spots[i], 0f, -8.2f), 0f);
            Lamp(p, new Vector3(8.2f, 0f, spots[i]), -90f);
            Lamp(p, new Vector3(-8.2f, 0f, spots[i]), 90f);
        }
    }

    private static void Lamp(Transform parent, Vector3 pos, float yaw)
    {
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "NEXUS_R8_Lamp";
        pole.transform.SetParent(parent, false);
        pole.transform.position = pos + Vector3.up * 2.6f;
        pole.transform.localScale = new Vector3(0.14f, 2.6f, 0.14f);
        Collider col = pole.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = pole.GetComponent<MeshRenderer>();
        r.sharedMaterial = darkMetal;
        r.shadowCastingMode = ShadowCastingMode.Off;

        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Box(parent, "NEXUS_R8_LampArm", pos + Vector3.up * 5.15f + dir * 0.7f,
            new Vector3(0.1f, 0.1f, 1.5f), darkMetal, yaw);
        Box(parent, "NEXUS_R8_LampHead", pos + Vector3.up * 5.05f + dir * 1.35f,
            new Vector3(0.34f, 0.12f, 0.6f), lampMat, yaw);
    }

    // ---------- bots ----------

    private void DressBots()
    {
        EnsureMaterials();
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null) continue;
            Transform root = bot.transform;
            if (root.Find("NEXUS_R8_Soldier") != null) continue;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool ally = NexusTeamMember.ResolveTeam(root.gameObject) == 0;

            if (renderers.Length >= 4)
            {
                // Real model loaded: just a discreet team armband.
                GameObject mark = new GameObject("NEXUS_R8_Soldier");
                mark.transform.SetParent(root, false);
                Box(mark.transform, "NEXUS_R8_Armband",
                    root.position + Vector3.up * 1.45f,
                    new Vector3(0.5f, 0.1f, 0.5f), ally ? vestAlly : vestEnemy)
                    .transform.localPosition = new Vector3(0f, 1.45f, 0f);
                continue;
            }

            // Model missing (plain capsule in the video): hide it and build
            // a simple humanoid soldier instead.
            for (int j = 0; j < renderers.Length; j++)
                if (renderers[j] != null) renderers[j].enabled = false;
            BuildSoldier(root, ally);
        }
    }

    private void BuildSoldier(Transform root, bool ally)
    {
        GameObject soldier = new GameObject("NEXUS_R8_Soldier");
        soldier.transform.SetParent(root, false);
        soldier.transform.localPosition = Vector3.zero;
        soldier.transform.localRotation = Quaternion.identity;
        Transform s = soldier.transform;
        Material vest = ally ? vestAlly : vestEnemy;

        // Legs (pivot at hip so they can swing), torso+vest, arms, head, gun.
        Transform legL = Limb(s, "LegL", new Vector3(-0.13f, 0.92f, 0f),
            new Vector3(0.17f, 0.92f, 0.20f), uniformMat);
        Transform legR = Limb(s, "LegR", new Vector3(0.13f, 0.92f, 0f),
            new Vector3(0.17f, 0.92f, 0.20f), uniformMat);
        Part(s, new Vector3(0f, 1.18f, 0f), new Vector3(0.46f, 0.55f, 0.28f), uniformMat);
        Part(s, new Vector3(0f, 1.22f, 0.02f), new Vector3(0.50f, 0.42f, 0.34f), vest);
        Transform armL = Limb(s, "ArmL", new Vector3(-0.31f, 1.42f, 0f),
            new Vector3(0.14f, 0.62f, 0.16f), uniformMat);
        Transform armR = Limb(s, "ArmR", new Vector3(0.31f, 1.42f, 0f),
            new Vector3(0.14f, 0.62f, 0.16f), uniformMat);
        armL.localRotation = Quaternion.Euler(-55f, 0f, 12f);
        armR.localRotation = Quaternion.Euler(-55f, 0f, -12f);
        Part(s, new Vector3(0f, 1.62f, 0f), new Vector3(0.26f, 0.30f, 0.26f), skinMat);
        Part(s, new Vector3(0f, 1.76f, -0.01f), new Vector3(0.32f, 0.14f, 0.34f), uniformMat); // helmet
        Part(s, new Vector3(0.10f, 1.28f, 0.42f), new Vector3(0.07f, 0.12f, 0.72f), darkMetal); // rifle

        botRoots.Add(root);
        lastBotPos.Add(root.position);
        swingArms.Add(armL); swingArms.Add(armR);
        swingLegs.Add(legL); swingLegs.Add(legR);
    }

    private static Transform Limb(Transform parent, string name, Vector3 pivot,
        Vector3 size, Material mat)
    {
        GameObject pivotGo = new GameObject(name);
        pivotGo.transform.SetParent(parent, false);
        pivotGo.transform.localPosition = pivot;
        Part(pivotGo.transform, new Vector3(0f, -size.y * 0.5f, 0f), size, mat);
        return pivotGo.transform;
    }

    private static void Part(Transform parent, Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "NEXUS_R8_Part";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.On;
    }

    private void AnimateSoldiers()
    {
        float t = Time.time * 7f;
        for (int i = 0; i < botRoots.Count; i++)
        {
            Transform root = botRoots[i];
            if (root == null) continue;
            float speed = (root.position - lastBotPos[i]).magnitude /
                          Mathf.Max(0.0001f, Time.deltaTime);
            lastBotPos[i] = root.position;
            float amp = Mathf.Clamp01(speed / 3f) * 32f;
            float swing = Mathf.Sin(t + i * 1.7f) * amp;
            int a = i * 2;
            if (a + 1 < swingLegs.Count && swingLegs[a] != null)
            {
                swingLegs[a].localRotation = Quaternion.Euler(swing, 0f, 0f);
                swingLegs[a + 1].localRotation = Quaternion.Euler(-swing, 0f, 0f);
            }
            // Arms stay on the rifle; only a small bob while moving.
            if (a + 1 < swingArms.Count && swingArms[a] != null)
            {
                float bob = Mathf.Sin(t * 2f + i) * amp * 0.08f;
                swingArms[a].localRotation = Quaternion.Euler(-55f + bob, 0f, 12f);
                swingArms[a + 1].localRotation = Quaternion.Euler(-55f + bob, 0f, -12f);
            }
        }
    }
}
