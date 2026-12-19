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
    // CONGELADA 337 (base jogavel): nao e mais instanciada; essencial
    // absorvido nos donos (Visuals/AssetDressing/Competitive/BotSpawner/
    // LobbyCharacter/WeaponSystem). Nada deletado.
    public const bool Frozen337 = true;
    private bool mapDone;
    private float nextBotScan;
    private readonly List<Transform> swingArms = new List<Transform>();
    private readonly List<Transform> swingLegs = new List<Transform>();
    private readonly List<Vector3> lastBotPos = new List<Vector3>();
    private readonly List<Transform> botRoots = new List<Transform>();

    private static Material facadeMat;
    private static Material facadeMat2;
    private static Material facadeMat3;
    private static Material facadeMat4;
    private static Material pantsMat;
    private static Material bootMat;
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
        if (Frozen337) { enabled = false; return; } // 337
        Invoke(nameof(DressMap), 0.6f);
    }

    private void Update()
    {
        if (Frozen337) return; // 337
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

    // Round 9 (prints build 273): facades read as a uniform yellow-window
    // grid. Now per-building seed: fewer lit windows (warm/cool), some
    // windows missing/shuttered, pilasters, cornice and a darker base band.
    private static Texture2D FacadeTexture(Color wall, Color trim, int seed)
    {
        const int w = 160, h = 256;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float n = 0.92f + 0.10f * Mathf.PerlinNoise(
                x * 0.06f + seed * 13.7f, y * 0.06f + seed * 7.1f);
            Color c = wall * n;
            int col = x / 40, row = y / 42;
            int lx = x % 40, ly = y % 42;
            int hash = (col * 31 + row * 17 + seed * 43) % 23;
            bool hasWindow = hash != 0 && hash != 5; // some bays are blank wall
            if (hasWindow && lx >= 10 && lx <= 29 && ly >= 9 && ly <= 31)
            {
                bool lit = hash == 3 || hash == 11; // ~2 of 23 windows lit
                bool cool = hash == 11;
                c = lit
                    ? (cool ? new Color(0.75f, 0.85f, 0.95f)
                            : new Color(0.92f, 0.72f, 0.38f))
                    : new Color(0.30f + 0.04f * (hash % 3), 0.48f, 0.66f);
                if (lx == 10 || lx == 29 || ly == 9 || ly == 31 || lx == 19)
                    c = trim; // frame + centre mullion
                if (hash == 7 && lx > 19) c = trim * 1.15f; // shutter half
            }
            if (lx <= 2) c = wall * 0.82f;          // pilaster shadow
            if (ly == 0) c = trim * 0.75f;          // floor band
            if (y > h - 10) c = trim * 0.9f;        // cornice at tile top
            if (y < 14) c = wall * 0.72f;           // darker base band
            px[y * w + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 4;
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
            // Round 9: lighter asphalt (was near-black in prints) with
            // aggregate speckle and soft repair patches.
            float n = 0.86f + 0.26f * Mathf.PerlinNoise(x * 0.30f, y * 0.30f);
            float patch = Mathf.PerlinNoise(x * 0.03f + 9f, y * 0.03f + 4f);
            Color c = new Color(0.40f, 0.405f, 0.42f) * n;
            if (patch > 0.68f) c *= 0.82f;
            int hash = (x * 73 + y * 149) % 29;
            if (hash == 0) c *= 1.35f;       // light aggregate
            else if (hash == 1) c *= 0.70f;  // dark aggregate
            px[y * s + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 4;
        return tex;
    }

    private static Texture2D ConcreteTexture()
    {
        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float n = 0.90f + 0.16f * Mathf.PerlinNoise(x * 0.22f, y * 0.22f);
            Color c = new Color(0.58f, 0.57f, 0.54f) * n;
            if (x % 32 == 0 || y % 32 == 0) c *= 0.72f; // slab joints
            px[y * s + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 4;
        return tex;
    }

    private static void EnsureMaterials()
    {
        if (facadeMat != null) return;
        facadeMat = MakeMat(Color.white,
            FacadeTexture(new Color(0.80f, 0.76f, 0.68f), new Color(0.32f, 0.31f, 0.30f), 1),
            new Vector2(2f, 1.5f));
        facadeMat2 = MakeMat(Color.white,
            FacadeTexture(new Color(0.70f, 0.73f, 0.78f), new Color(0.25f, 0.27f, 0.31f), 2),
            new Vector2(3f, 2f));
        facadeMat3 = MakeMat(Color.white,
            FacadeTexture(new Color(0.76f, 0.64f, 0.55f), new Color(0.30f, 0.24f, 0.21f), 3),
            new Vector2(2.5f, 1.8f));
        facadeMat4 = MakeMat(Color.white,
            FacadeTexture(new Color(0.65f, 0.70f, 0.66f), new Color(0.23f, 0.27f, 0.24f), 4),
            new Vector2(3.5f, 2.2f));
        asphaltMat = MakeMat(Color.white, AsphaltTexture(), new Vector2(28f, 28f));
        concreteMat = MakeMat(Color.white, ConcreteTexture(), new Vector2(10f, 10f));
        pantsMat = MakeMat(new Color(0.30f, 0.32f, 0.28f), null, Vector2.one);
        bootMat = MakeMat(new Color(0.10f, 0.09f, 0.08f), null, Vector2.one);
        darkMetal = MakeMat(new Color(0.13f, 0.14f, 0.15f), null, Vector2.one);
        uniformMat = MakeMat(new Color(0.34f, 0.40f, 0.32f), null, Vector2.one);
        skinMat = MakeMat(new Color(0.72f, 0.54f, 0.42f), null, Vector2.one);
        vestAlly = MakeMat(new Color(0.12f, 0.42f, 0.30f), null, Vector2.one);
        vestEnemy = MakeMat(new Color(0.38f, 0.20f, 0.14f), null, Vector2.one); // Round 9: muted, was flat bright red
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
                // Round 9: rotate four facade tones/seeds by position hash
                int pick = Mathf.Abs(Mathf.RoundToInt(b.center.x * 0.37f +
                             b.center.z * 0.73f)) % 4;
                r.sharedMaterial = pick == 0 ? facadeMat
                    : pick == 1 ? facadeMat2
                    : pick == 2 ? facadeMat3 : facadeMat4;
                facades++;
            }
            // Frame rate: small or far props do not need to cast shadows.
            if (size.magnitude < 3.2f && r.shadowCastingMode != ShadowCastingMode.Off)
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
            Lamp(p, new Vector3(spots[i], 0f, 13.5f), 180f);
            Lamp(p, new Vector3(spots[i], 0f, -13.5f), 0f);
            Lamp(p, new Vector3(13.5f, 0f, spots[i]), -90f);
            Lamp(p, new Vector3(-13.5f, 0f, spots[i]), 90f);
        }
        // Round 9 FPS: street detail shares materials; batch it static.
        StaticBatchingUtility.Combine(root);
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
        // Round 9: narrower torso, darker pants/boots, pouches, visor and
        // backpack so bots stop reading as a flat red block (prints).
        Transform legL = Limb(s, "LegL", new Vector3(-0.12f, 0.92f, 0f),
            new Vector3(0.16f, 0.92f, 0.19f), pantsMat);
        Transform legR = Limb(s, "LegR", new Vector3(0.12f, 0.92f, 0f),
            new Vector3(0.16f, 0.92f, 0.19f), pantsMat);
        Part(legL, new Vector3(0f, -0.88f, 0.04f), new Vector3(0.17f, 0.10f, 0.28f), bootMat);
        Part(legR, new Vector3(0f, -0.88f, 0.04f), new Vector3(0.17f, 0.10f, 0.28f), bootMat);
        Part(s, new Vector3(0f, 0.96f, 0f), new Vector3(0.36f, 0.16f, 0.24f), pantsMat); // hips/belt
        Part(s, new Vector3(0f, 1.20f, 0f), new Vector3(0.42f, 0.52f, 0.26f), uniformMat);
        Part(s, new Vector3(0f, 1.24f, 0.03f), new Vector3(0.44f, 0.38f, 0.30f), vest);
        Part(s, new Vector3(-0.12f, 1.12f, 0.20f), new Vector3(0.13f, 0.16f, 0.06f), pantsMat); // pouches
        Part(s, new Vector3(0.12f, 1.12f, 0.20f), new Vector3(0.13f, 0.16f, 0.06f), pantsMat);
        Part(s, new Vector3(0f, 1.28f, -0.22f), new Vector3(0.34f, 0.42f, 0.14f), pantsMat); // backpack
        Transform armL = Limb(s, "ArmL", new Vector3(-0.28f, 1.42f, 0f),
            new Vector3(0.13f, 0.60f, 0.15f), uniformMat);
        Transform armR = Limb(s, "ArmR", new Vector3(0.28f, 1.42f, 0f),
            new Vector3(0.13f, 0.60f, 0.15f), uniformMat);
        armL.localRotation = Quaternion.Euler(-55f, 0f, 12f);
        armR.localRotation = Quaternion.Euler(-55f, 0f, -12f);
        Part(s, new Vector3(0f, 1.62f, 0f), new Vector3(0.24f, 0.28f, 0.24f), skinMat);
        Part(s, new Vector3(0f, 1.64f, 0.12f), new Vector3(0.22f, 0.07f, 0.03f), darkMetal); // visor
        Part(s, new Vector3(0f, 1.77f, -0.01f), new Vector3(0.30f, 0.13f, 0.32f), uniformMat); // helmet
        Part(s, new Vector3(0f, 1.72f, 0.15f), new Vector3(0.30f, 0.03f, 0.10f), uniformMat); // brim
        Part(s, new Vector3(0.10f, 1.28f, 0.42f), new Vector3(0.07f, 0.12f, 0.72f), darkMetal); // rifle
        Part(s, new Vector3(0.10f, 1.36f, 0.30f), new Vector3(0.05f, 0.07f, 0.10f), darkMetal); // sight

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
