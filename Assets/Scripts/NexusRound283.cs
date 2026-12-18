using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 283 (Gilson tested 282): the camo soldier from 281 regressed to
/// the flat blocky humanoid. Cause: bots whose real model is absent fall
/// back to the Round 8 cube soldier (green uniform, red vest). This layer
/// replaces that fallback visual with a detailed camo soldier (procedural
/// camo texture, rounded limbs, helmet/visor/vest/backpack/rifle, animated
/// legs/arms), guarantees the viewmodel is visible, and keeps 60 FPS.
/// Additive only: never deactivates player/camera/bot GameObjects, no
/// haptics (removed in 282, stays removed).
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound283 : MonoBehaviour
{
    // CONGELADA na consolidacao 332: nao e instanciada desde a 285
    // (recriava procedural sobreposto). Nao reativar sem passar pelo
    // NexusBootstrap. Asset/codigo mantidos, nada deletado.
    public const bool Frozen332 = true;

    private readonly List<Transform> roots = new List<Transform>();
    private readonly List<Vector3> lastPos = new List<Vector3>();
    private readonly List<Transform> legs = new List<Transform>();
    private readonly List<Transform> arms = new List<Transform>();
    private Material camoMat;
    private Material camoDarkMat;
    private Material vestMat;
    private Material skinMat;
    private Material bootMat;
    private Material gunMat;
    private Material allyMat;
    private Material enemyMat;
    private float nextScanAt;

    private void Start()
    {
        Application.targetFrameRate = 60;
        Texture2D camo = CamoTexture();
        camoMat = MakeMat(Color.white, camo);
        camoDarkMat = MakeMat(new Color(0.72f, 0.74f, 0.68f), camo);
        vestMat = MakeMat(new Color(0.20f, 0.23f, 0.19f), null);
        skinMat = MakeMat(new Color(0.74f, 0.56f, 0.44f), null);
        bootMat = MakeMat(new Color(0.10f, 0.10f, 0.10f), null);
        gunMat = MakeMat(new Color(0.13f, 0.14f, 0.15f), null);
        allyMat = MakeMat(new Color(0.15f, 0.55f, 0.95f), null);
        enemyMat = MakeMat(new Color(0.85f, 0.25f, 0.18f), null);
        Scan();
    }

    private void Update()
    {
        Animate();
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 0.5f;
        Scan();
    }

    private void Scan()
    {
        DressBots();
        EnsureViewmodel();
    }

    private static Material MakeMat(Color color, Texture2D tex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", tex);
        }
        return mat;
    }

    // Procedural woodland camo: layered soft blotches, generated once.
    private static Texture2D CamoTexture()
    {
        const int s = 256;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Color baseCol = new Color(0.36f, 0.40f, 0.30f);
        Color[] cols =
        {
            new Color(0.24f, 0.30f, 0.20f),
            new Color(0.45f, 0.42f, 0.30f),
            new Color(0.16f, 0.20f, 0.15f),
            new Color(0.52f, 0.50f, 0.38f)
        };
        System.Random rng = new System.Random(283);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                tex.SetPixel(x, y, baseCol);
        for (int i = 0; i < 900; i++)
        {
            int cx = rng.Next(s);
            int cy = rng.Next(s);
            int r = rng.Next(6, 26);
            Color c = cols[rng.Next(cols.Length)];
            for (int y = -r; y <= r; y++)
            {
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > r * r)
                        continue;
                    int px = (cx + x + s) % s;
                    int py = (cy + y + s) % s;
                    tex.SetPixel(px, py, c);
                }
            }
        }
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply();
        return tex;
    }

    private void DressBots()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null)
                continue;
            Transform root = bots[i].transform;
            if (root.Find("NEXUS_R283_Soldier") != null)
                continue;
            bool ally = NexusTeamMember.ResolveTeam(root.gameObject) == 0;
            // Hide the flat Round 8 cube soldier (the regression visual);
            // keep a real loaded model if it has many renderers and no R8.
            Transform r8 = root.Find("NEXUS_R8_Soldier");
            if (r8 != null)
            {
                Renderer[] old = r8.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < old.Length; j++)
                    if (old[j] != null)
                        old[j].enabled = false;
            }
            else
            {
                Renderer[] existing = root.GetComponentsInChildren<Renderer>(true);
                int visible = 0;
                for (int j = 0; j < existing.Length; j++)
                    if (existing[j] != null && existing[j].enabled)
                        visible++;
                if (visible >= 6)
                    continue; // real camo model present, leave it alone
                for (int j = 0; j < existing.Length; j++)
                    if (existing[j] != null)
                        existing[j].enabled = false;
            }
            BuildSoldier(root, ally);
        }
    }

    private void BuildSoldier(Transform root, bool ally)
    {
        GameObject soldier = new GameObject("NEXUS_R283_Soldier");
        soldier.transform.SetParent(root, false);
        Transform s = soldier.transform;
        Material team = ally ? allyMat : enemyMat;

        Transform legL = Limb(s, "LegL", new Vector3(-0.11f, 0.92f, 0f), 0.085f, 0.88f, camoDarkMat);
        Transform legR = Limb(s, "LegR", new Vector3(0.11f, 0.92f, 0f), 0.085f, 0.88f, camoDarkMat);
        Part(legL, PrimitiveType.Cube, new Vector3(0f, -0.90f, 0.05f), new Vector3(0.15f, 0.09f, 0.27f), bootMat);
        Part(legR, PrimitiveType.Cube, new Vector3(0f, -0.90f, 0.05f), new Vector3(0.15f, 0.09f, 0.27f), bootMat);
        Part(s, PrimitiveType.Capsule, new Vector3(0f, 1.22f, 0f), new Vector3(0.40f, 0.34f, 0.26f), camoMat);
        Part(s, PrimitiveType.Cube, new Vector3(0f, 1.24f, 0.02f), new Vector3(0.42f, 0.38f, 0.30f), vestMat);
        Part(s, PrimitiveType.Cube, new Vector3(0f, 1.40f, 0.17f), new Vector3(0.30f, 0.07f, 0.04f), team);
        Part(s, PrimitiveType.Cube, new Vector3(-0.11f, 1.10f, 0.19f), new Vector3(0.12f, 0.15f, 0.06f), vestMat);
        Part(s, PrimitiveType.Cube, new Vector3(0.11f, 1.10f, 0.19f), new Vector3(0.12f, 0.15f, 0.06f), vestMat);
        Part(s, PrimitiveType.Cube, new Vector3(0f, 1.28f, -0.21f), new Vector3(0.32f, 0.40f, 0.14f), camoDarkMat);
        Transform armL = Limb(s, "ArmL", new Vector3(-0.27f, 1.44f, 0f), 0.065f, 0.56f, camoMat);
        Transform armR = Limb(s, "ArmR", new Vector3(0.27f, 1.44f, 0f), 0.065f, 0.56f, camoMat);
        armL.localRotation = Quaternion.Euler(-58f, 0f, 14f);
        armR.localRotation = Quaternion.Euler(-58f, 0f, -14f);
        Part(s, PrimitiveType.Sphere, new Vector3(0f, 1.63f, 0f), new Vector3(0.23f, 0.27f, 0.24f), skinMat);
        Part(s, PrimitiveType.Sphere, new Vector3(0f, 1.70f, -0.01f), new Vector3(0.29f, 0.22f, 0.31f), camoMat);
        Part(s, PrimitiveType.Cube, new Vector3(0f, 1.64f, 0.12f), new Vector3(0.21f, 0.06f, 0.03f), gunMat);
        Part(s, PrimitiveType.Cube, new Vector3(0.09f, 1.30f, 0.40f), new Vector3(0.06f, 0.11f, 0.70f), gunMat);
        Part(s, PrimitiveType.Cube, new Vector3(0.09f, 1.38f, 0.28f), new Vector3(0.04f, 0.06f, 0.10f), gunMat);
        Part(s, PrimitiveType.Cube, new Vector3(0.09f, 1.18f, 0.34f), new Vector3(0.05f, 0.14f, 0.07f), gunMat);

        roots.Add(root);
        lastPos.Add(root.position);
        legs.Add(legL); legs.Add(legR);
        arms.Add(armL); arms.Add(armR);
    }

    private Transform Limb(Transform parent, string name, Vector3 pivot,
        float radius, float length, Material mat)
    {
        GameObject pivotGo = new GameObject(name);
        pivotGo.transform.SetParent(parent, false);
        pivotGo.transform.localPosition = pivot;
        Part(pivotGo.transform, PrimitiveType.Capsule,
            new Vector3(0f, -length * 0.5f, 0f),
            new Vector3(radius * 2f, length * 0.5f, radius * 2f), mat);
        return pivotGo.transform;
    }

    private static void Part(Transform parent, PrimitiveType type,
        Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = "NEXUS_R283_Part";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        Collider col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    private void Animate()
    {
        float t = Time.time * 7.5f;
        for (int i = 0; i < roots.Count; i++)
        {
            Transform root = roots[i];
            if (root == null)
                continue;
            float speed = (root.position - lastPos[i]).magnitude /
                          Mathf.Max(0.0001f, Time.deltaTime);
            lastPos[i] = root.position;
            float amp = Mathf.Clamp01(speed / 3f) * 34f;
            float swing = Mathf.Sin(t + i * 1.7f) * amp;
            int a = i * 2;
            if (a + 1 < legs.Count && legs[a] != null && legs[a + 1] != null)
            {
                legs[a].localRotation = Quaternion.Euler(swing, 0f, 0f);
                legs[a + 1].localRotation = Quaternion.Euler(-swing, 0f, 0f);
            }
            if (a + 1 < arms.Count && arms[a] != null && arms[a + 1] != null)
            {
                float bob = Mathf.Sin(t * 2f + i) * amp * 0.08f;
                arms[a].localRotation = Quaternion.Euler(-58f + bob, 0f, 14f);
                arms[a + 1].localRotation = Quaternion.Euler(-58f + bob, 0f, -14f);
            }
        }
    }

    // Pistol (and every weapon) must be visible in hand: re-enable
    // viewmodel renderers and normalize a broken scale/pose.
    private static void EnsureViewmodel()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Transform[] all = cam.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || !t.name.StartsWith("NEXUS_Weapon_"))
                continue;
            if (!t.gameObject.activeInHierarchy)
                continue;
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                if (renderers[j] == null)
                    continue;
                renderers[j].enabled = true;
                renderers[j].shadowCastingMode = ShadowCastingMode.Off;
            }
            Vector3 sc = t.localScale;
            if (sc.x < 0.05f || sc.x > 4f || float.IsNaN(sc.x))
                t.localScale = Vector3.one;
        }
    }
}
