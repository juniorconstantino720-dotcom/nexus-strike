using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 12 (Gilson: "nosso jogo esta muito cru") - salto de polimento
/// estilo Standoff 2, 100% procedural e aditivo (nao edita sistemas
/// existentes, nao desativa GameObject de player/camera/bot):
///  - MAPA: cover texturizado (caixas de madeira, containers corrugados,
///    barreiras listradas, cones, floreiras/arvores), sites A/B pintados
///    no chao com letra, faixas de pedestres extras e placas de rua.
///  - BOTS: detalhes no soldado procedural (joelheiras, luvas, radio com
///    antena, faixa de time no capacete, carregador na arma) + placa
///    discreta com nome e barra de vida sobre a cabeca (some longe/morto).
///  - VIEWMODEL: luvas/mangas em todas as armas, balanco ao andar,
///    animacao de troca (subir) e de recarga (inclinar), muzzle flash
///    visivel + fumaca leve + capsula ejetada com fisica simples.
///  - FEEL: indicador de dano direcional (arco vermelho na direcao do
///    bot inimigo mais proximo ao tomar dano), fade de entrada no lobby.
///  - FPS: materiais compartilhados, decor estatico em batch, placas so
///    ate 45m, sombras limitadas; nada de luz dinamica nova permanente.
/// Prova e a build + teste em aparelho; sem promessa de teste local.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound12 : MonoBehaviour
{
    private bool mapDone;
    private float nextScan;
    private FPSWeapon weapon;
    private NexusWeaponSystem weaponSystem;
    private NexusPlayerHealth playerHealth;
    private int lastWeaponIndex = -1;
    private float switchAnimStart = -10f;
    private GameObject muzzleFlash;
    private float muzzleOffAt;
    private readonly List<GameObject> casings = new List<GameObject>();
    private readonly List<Vector3> casingVel = new List<Vector3>();
    private readonly List<float> casingLife = new List<float>();
    private readonly List<GameObject> smokes = new List<GameObject>();
    private readonly List<float> smokeLife = new List<float>();
    private float damageDirAngle;
    private float damageDirUntil;
    private int lastHealth = -1;
    private bool lobbyWasShown;
    private float lobbyFadeStart = -10f;
    private NexusLobbyCharacter lobby;

    private sealed class Plate
    {
        public Transform root;
        public Transform billboard;
        public TextMesh label;
        public Transform barFill;
        public FPSDamageable damageable;
        public bool ally;
    }
    private readonly List<Plate> plates = new List<Plate>();

    private static Material crateMat;
    private static Material containerMatA;
    private static Material containerMatB;
    private static Material barrierMat;
    private static Material coneMat;
    private static Material leafMat;
    private static Material trunkMat;
    private static Material planterMat;
    private static Material siteMatA;
    private static Material siteMatB;
    private static Material gloveMat;
    private static Material sleeveMat;
    private static Material skinMat;
    private static Material darkMat;
    private static Material allyMat;
    private static Material enemyMat;
    private static Material flashMat;
    private static Material smokeMat;
    private static Material brassMat;
    private static Material plateBgMat;
    private static Material plateAllyMat;
    private static Material plateEnemyMat;

    private void Start()
    {
        Invoke(nameof(BuildMap), 1.1f);
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.5f;
            Scan();
        }
        UpdateFx();
        UpdateLobbyFade();
    }

    private void LateUpdate()
    {
        AnimateViewmodel();
        UpdatePlates();
    }

    // ---------- scan / wiring ----------

    private void Scan()
    {
        EnsureMaterials();
        if (weapon == null)
        {
            weapon = FindAnyObjectByType<FPSWeapon>();
            if (weapon != null)
            {
                weapon.ShotFired -= OnShot;
                weapon.ShotFired += OnShot;
            }
        }
        if (weaponSystem == null)
            weaponSystem = FindAnyObjectByType<NexusWeaponSystem>();
        if (playerHealth == null)
        {
            playerHealth = FindAnyObjectByType<NexusPlayerHealth>();
            if (playerHealth != null) lastHealth = playerHealth.CurrentHealth;
        }
        if (lobby == null)
            lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        DressWeaponVisuals();
        DressBots();
        CheckDamageDirection();
    }

    private void CheckDamageDirection()
    {
        if (playerHealth == null) return;
        int hp = playerHealth.CurrentHealth;
        if (lastHealth >= 0 && hp < lastHealth && !playerHealth.IsDead)
        {
            Camera cam = Camera.main;
            NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
            NexusBotAI nearest = null;
            float best = float.MaxValue;
            Vector3 origin = playerHealth.transform.position;
            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i] == null) continue;
                if (NexusTeamMember.ResolveTeam(bots[i].gameObject) == 0) continue;
                float d = (bots[i].transform.position - origin).sqrMagnitude;
                if (d < best) { best = d; nearest = bots[i]; }
            }
            if (nearest != null && cam != null)
            {
                Vector3 to = nearest.transform.position - cam.transform.position;
                to.y = 0f;
                Vector3 fwd = cam.transform.forward;
                fwd.y = 0f;
                if (to.sqrMagnitude > 0.01f && fwd.sqrMagnitude > 0.01f)
                {
                    damageDirAngle = Vector3.SignedAngle(fwd, to, Vector3.up);
                    damageDirUntil = Time.unscaledTime + 1.1f;
                }
            }
        }
        lastHealth = hp;
    }

    // ---------- materials / textures ----------

    private static Material MakeMat(Color color, Texture2D tex, Vector2 tiling)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader) { name = "NEXUS_R12" };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            mat.mainTextureScale = tiling;
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
        return mat;
    }

    private static Texture2D CrateTexture()
    {
        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float grain = 0.88f + 0.20f * Mathf.PerlinNoise(x * 0.25f, y * 0.05f);
            Color c = new Color(0.55f, 0.40f, 0.24f) * grain;
            if (y % 32 < 3) c *= 0.62f;                    // plank gaps
            bool frame = x < 10 || x > s - 11 || y < 10 || y > s - 11;
            bool diag = Mathf.Abs(x - y) < 9 || Mathf.Abs(x + y - s) < 9;
            if (frame || diag) c = new Color(0.42f, 0.29f, 0.17f) * grain;
            px[y * s + x] = c;
        }
        tex.SetPixels(px); tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 4;
        return tex;
    }

    private static Texture2D ContainerTexture(Color baseColor)
    {
        const int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float rib = 0.78f + 0.34f * Mathf.Abs(Mathf.Sin(x * Mathf.PI / 8f));
            float grime = 0.90f + 0.16f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
            Color c = baseColor * rib * grime;
            if (y < 8 || y > s - 9) c *= 0.70f;            // top/bottom rails
            if (x % 64 < 3) c *= 0.75f;                    // door seams
            px[y * s + x] = c;
        }
        tex.SetPixels(px); tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 4;
        return tex;
    }

    private static Texture2D BarrierTexture()
    {
        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            bool stripe = ((x + y) / 12) % 2 == 0;
            px[y * s + x] = stripe
                ? new Color(0.92f, 0.45f, 0.10f)
                : new Color(0.88f, 0.88f, 0.86f);
        }
        tex.SetPixels(px); tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 4;
        return tex;
    }

    private static void EnsureMaterials()
    {
        if (crateMat != null) return;
        crateMat = MakeMat(Color.white, CrateTexture(), Vector2.one);
        containerMatA = MakeMat(Color.white,
            ContainerTexture(new Color(0.16f, 0.42f, 0.55f)), new Vector2(3f, 1f));
        containerMatB = MakeMat(Color.white,
            ContainerTexture(new Color(0.62f, 0.30f, 0.14f)), new Vector2(3f, 1f));
        barrierMat = MakeMat(Color.white, BarrierTexture(), new Vector2(2f, 1f));
        coneMat = MakeMat(new Color(0.92f, 0.42f, 0.08f), null, Vector2.one);
        leafMat = MakeMat(new Color(0.20f, 0.45f, 0.22f), null, Vector2.one);
        trunkMat = MakeMat(new Color(0.32f, 0.22f, 0.14f), null, Vector2.one);
        planterMat = MakeMat(new Color(0.55f, 0.54f, 0.50f), null, Vector2.one);
        siteMatA = MakeMat(new Color(0.95f, 0.55f, 0.10f), null, Vector2.one);
        siteMatB = MakeMat(new Color(0.10f, 0.55f, 0.85f), null, Vector2.one);
        gloveMat = MakeMat(new Color(0.16f, 0.18f, 0.16f), null, Vector2.one);
        sleeveMat = MakeMat(new Color(0.30f, 0.36f, 0.28f), null, Vector2.one);
        skinMat = MakeMat(new Color(0.72f, 0.54f, 0.42f), null, Vector2.one);
        darkMat = MakeMat(new Color(0.12f, 0.13f, 0.14f), null, Vector2.one);
        allyMat = MakeMat(new Color(0.10f, 0.65f, 0.45f), null, Vector2.one);
        enemyMat = MakeMat(new Color(0.80f, 0.22f, 0.16f), null, Vector2.one);
        brassMat = MakeMat(new Color(0.85f, 0.62f, 0.20f), null, Vector2.one);
        plateBgMat = MakeMat(new Color(0.05f, 0.07f, 0.08f), null, Vector2.one);
        plateAllyMat = MakeMat(new Color(0.15f, 0.90f, 0.55f), null, Vector2.one);
        plateEnemyMat = MakeMat(new Color(0.95f, 0.30f, 0.22f), null, Vector2.one);
        flashMat = MakeMat(new Color(1f, 0.72f, 0.25f), null, Vector2.one);
        if (flashMat.HasProperty("_EmissionColor"))
        {
            flashMat.EnableKeyword("_EMISSION");
            flashMat.SetColor("_EmissionColor", new Color(1f, 0.65f, 0.20f) * 3.5f);
        }
        smokeMat = MakeMat(new Color(0.75f, 0.76f, 0.78f, 0.35f), null, Vector2.one);
        if (smokeMat.HasProperty("_Surface"))
        {
            smokeMat.SetFloat("_Surface", 1f);
            smokeMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            smokeMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            smokeMat.SetInt("_ZWrite", 0);
            smokeMat.renderQueue = (int)RenderQueue.Transparent;
        }
    }

    // ---------- map ----------

    private static GameObject Part(Transform parent, string name, PrimitiveType type,
        Vector3 pos, Vector3 scale, Material mat, float yaw, bool collider, bool shadow)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null && !collider) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
        return go;
    }

    private void BuildMap()
    {
        if (mapDone) return;
        mapDone = true;
        EnsureMaterials();
        GameObject coverRoot = new GameObject("NEXUS_R12_Cover");
        GameObject decorRoot = new GameObject("NEXUS_R12_Decor");
        Transform cover = coverRoot.transform;
        Transform decor = decorRoot.transform;

        // Crate clusters as real cover (colliders on), symmetric lanes.
        CrateCluster(cover, 22f, 22f, 15f);
        CrateCluster(cover, -22f, -22f, -15f);
        CrateCluster(cover, 22f, -22f, -20f);
        CrateCluster(cover, -22f, 22f, 20f);
        CrateCluster(cover, 44f, 0f, 0f);
        CrateCluster(cover, -44f, 0f, 0f);
        CrateCluster(cover, 0f, 44f, 90f);
        CrateCluster(cover, 0f, -44f, 90f);

        // Containers mid-map (textured, collider) breaking sight lines.
        Container(cover, 34f, 30f, 30f, containerMatA);
        Container(cover, -34f, -30f, 30f, containerMatB);
        Container(cover, 34f, -34f, -35f, containerMatB);
        Container(cover, -34f, 34f, -35f, containerMatA);

        // Striped barriers on the streets.
        Barrier(cover, 14f, 4.5f, 0f);
        Barrier(cover, -14f, -4.5f, 0f);
        Barrier(cover, 4.5f, -14f, 90f);
        Barrier(cover, -4.5f, 14f, 90f);
        Barrier(cover, 58f, -4.5f, 0f);
        Barrier(cover, -58f, 4.5f, 0f);

        // Sites A/B: painted ring + big letter on the ground.
        Site(decor, 52f, 52f, "A", siteMatA);
        Site(decor, -52f, -52f, "B", siteMatB);

        // Trees in planters along sidewalks + traffic cones (decor, batched).
        float[] spots = { -48f, -24f, 24f, 48f };
        for (int i = 0; i < spots.Length; i++)
        {
            Tree(decor, spots[i], 11.5f);
            Tree(decor, spots[i], -11.5f);
            Tree(decor, 11.5f, spots[i]);
            Tree(decor, -11.5f, spots[i]);
        }
        float[] coneSpots = { -30f, -12f, 12f, 30f };
        for (int i = 0; i < coneSpots.Length; i++)
        {
            Cone(decor, coneSpots[i], 6.5f);
            Cone(decor, coneSpots[i], -6.5f);
            Cone(decor, 6.5f, coneSpots[i]);
            Cone(decor, -6.5f, coneSpots[i]);
        }

        StaticBatchingUtility.Combine(decorRoot);
        Debug.Log("[NEXUS STRIKE] Round12 map dressing aplicado.");
    }

    private static void CrateCluster(Transform parent, float x, float z, float yaw)
    {
        Part(parent, "NEXUS_R12_Crate", PrimitiveType.Cube,
            new Vector3(x, 0.6f, z), new Vector3(1.2f, 1.2f, 1.2f), crateMat, yaw, true, true);
        Part(parent, "NEXUS_R12_Crate", PrimitiveType.Cube,
            new Vector3(x + 1.25f, 0.6f, z + 0.3f), new Vector3(1.2f, 1.2f, 1.2f), crateMat, yaw + 8f, true, true);
        Part(parent, "NEXUS_R12_Crate", PrimitiveType.Cube,
            new Vector3(x + 0.6f, 1.8f, z + 0.15f), new Vector3(1.2f, 1.2f, 1.2f), crateMat, yaw - 6f, true, true);
    }

    private static void Container(Transform parent, float x, float z, float yaw, Material mat)
    {
        Part(parent, "NEXUS_R12_Container", PrimitiveType.Cube,
            new Vector3(x, 1.3f, z), new Vector3(6f, 2.6f, 2.4f), mat, yaw, true, true);
    }

    private static void Barrier(Transform parent, float x, float z, float yaw)
    {
        Part(parent, "NEXUS_R12_Barrier", PrimitiveType.Cube,
            new Vector3(x, 0.55f, z), new Vector3(2.4f, 1.1f, 0.35f), barrierMat, yaw, true, true);
        Part(parent, "NEXUS_R12_BarrierFoot", PrimitiveType.Cube,
            new Vector3(x, 0.08f, z), new Vector3(2.6f, 0.16f, 0.7f), darkMat, yaw, false, false);
    }

    private static void Site(Transform parent, float x, float z, string letter, Material mat)
    {
        // Flat painted disc (thin cylinder) + letter lying on the ground.
        Part(parent, "NEXUS_R12_Site" + letter, PrimitiveType.Cylinder,
            new Vector3(x, 0.03f, z), new Vector3(7f, 0.03f, 7f), mat, 0f, false, false);
        GameObject textGo = new GameObject("NEXUS_R12_SiteLetter" + letter);
        textGo.transform.SetParent(parent, false);
        textGo.transform.position = new Vector3(x, 0.09f, z);
        textGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        TextMesh tm = textGo.AddComponent<TextMesh>();
        tm.text = letter;
        tm.fontSize = 64;
        tm.characterSize = 0.09f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        MeshRenderer r = textGo.GetComponent<MeshRenderer>();
        if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void Tree(Transform parent, float x, float z)
    {
        Part(parent, "NEXUS_R12_Planter", PrimitiveType.Cube,
            new Vector3(x, 0.35f, z), new Vector3(1.6f, 0.7f, 1.6f), planterMat, 0f, false, true);
        Part(parent, "NEXUS_R12_Trunk", PrimitiveType.Cylinder,
            new Vector3(x, 1.6f, z), new Vector3(0.22f, 1.8f, 0.22f), trunkMat, 0f, false, true);
        Part(parent, "NEXUS_R12_Leaves", PrimitiveType.Sphere,
            new Vector3(x, 3.4f, z), new Vector3(2.2f, 2.4f, 2.2f), leafMat, 0f, false, true);
        Part(parent, "NEXUS_R12_Leaves", PrimitiveType.Sphere,
            new Vector3(x + 0.7f, 2.8f, z + 0.4f), new Vector3(1.5f, 1.6f, 1.5f), leafMat, 0f, false, false);
    }

    private static void Cone(Transform parent, float x, float z)
    {
        Part(parent, "NEXUS_R12_Cone", PrimitiveType.Cylinder,
            new Vector3(x, 0.28f, z), new Vector3(0.34f, 0.55f, 0.34f), coneMat, 0f, false, false);
        Part(parent, "NEXUS_R12_ConeBase", PrimitiveType.Cube,
            new Vector3(x, 0.03f, z), new Vector3(0.5f, 0.06f, 0.5f), coneMat, 0f, false, false);
    }

    // ---------- bots: detail + nameplate ----------

    private static readonly string[] Callsigns =
    {
        "VIPER", "GHOST", "HAVOC", "SABLE", "ORION", "JACKAL",
        "FALCON", "COBRA", "RAPTOR", "ONYX", "TITAN", "WRAITH"
    };

    private void DressBots()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null) continue;
            Transform root = bot.transform;
            bool ally = NexusTeamMember.ResolveTeam(root.gameObject) == 0;
            Transform soldier = root.Find("NEXUS_R8_Soldier");
            if (soldier != null && soldier.Find("NEXUS_R12_Detail") == null)
                AddSoldierDetail(soldier, ally);
            if (root.Find("NEXUS_R12_Plate") == null)
                AddPlate(root, ally, i);
        }
    }

    private static void AddSoldierDetail(Transform soldier, bool ally)
    {
        GameObject detail = new GameObject("NEXUS_R12_Detail");
        detail.transform.SetParent(soldier, false);
        Transform d = detail.transform;
        // Knee pads, gloves, elbow pads, radio+antenna, helmet team stripe,
        // magazine + stock on the rifle, boot soles. Local soldier space.
        LocalPart(d, new Vector3(-0.12f, 0.48f, 0.11f), new Vector3(0.17f, 0.20f, 0.05f), darkMat);
        LocalPart(d, new Vector3(0.12f, 0.48f, 0.11f), new Vector3(0.17f, 0.20f, 0.05f), darkMat);
        LocalPart(d, new Vector3(-0.30f, 1.02f, 0.30f), new Vector3(0.12f, 0.12f, 0.14f), gloveMat);
        LocalPart(d, new Vector3(0.16f, 1.10f, 0.34f), new Vector3(0.12f, 0.12f, 0.14f), gloveMat);
        LocalPart(d, new Vector3(-0.20f, 1.44f, -0.30f), new Vector3(0.10f, 0.16f, 0.06f), darkMat);
        LocalPart(d, new Vector3(-0.20f, 1.78f, -0.30f), new Vector3(0.02f, 0.55f, 0.02f), darkMat);
        LocalPart(d, new Vector3(0f, 1.85f, -0.01f), new Vector3(0.32f, 0.05f, 0.34f),
            ally ? allyMat : enemyMat);
        LocalPart(d, new Vector3(0.10f, 1.14f, 0.38f), new Vector3(0.06f, 0.18f, 0.08f), darkMat);
        LocalPart(d, new Vector3(0.10f, 1.24f, 0.02f), new Vector3(0.06f, 0.10f, 0.22f), darkMat);
        LocalPart(d, new Vector3(0f, 1.40f, 0.20f), new Vector3(0.30f, 0.08f, 0.05f),
            ally ? allyMat : enemyMat);
    }

    private static void LocalPart(Transform parent, Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "NEXUS_R12_Part";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    private void AddPlate(Transform root, bool ally, int index)
    {
        GameObject plateGo = new GameObject("NEXUS_R12_Plate");
        plateGo.transform.SetParent(root, false);
        plateGo.transform.localPosition = new Vector3(0f, 2.05f, 0f);

        GameObject textGo = new GameObject("NEXUS_R12_PlateName");
        textGo.transform.SetParent(plateGo.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
        TextMesh tm = textGo.AddComponent<TextMesh>();
        tm.text = Callsigns[Mathf.Abs(root.GetEntityId().GetHashCode()) % Callsigns.Length];
        tm.fontSize = 48;
        tm.characterSize = 0.028f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = ally ? new Color(0.55f, 1f, 0.80f) : new Color(1f, 0.70f, 0.62f);
        MeshRenderer tr = textGo.GetComponent<MeshRenderer>();
        if (tr != null) tr.shadowCastingMode = ShadowCastingMode.Off;

        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bg.name = "NEXUS_R12_PlateBg";
        bg.transform.SetParent(plateGo.transform, false);
        bg.transform.localPosition = Vector3.zero;
        bg.transform.localScale = new Vector3(0.62f, 0.07f, 0.02f);
        Collider bgCol = bg.GetComponent<Collider>();
        if (bgCol != null) Destroy(bgCol);
        MeshRenderer br = bg.GetComponent<MeshRenderer>();
        if (br != null) { br.sharedMaterial = plateBgMat; br.shadowCastingMode = ShadowCastingMode.Off; }

        GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fill.name = "NEXUS_R12_PlateFill";
        fill.transform.SetParent(plateGo.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.015f);
        fill.transform.localScale = new Vector3(0.58f, 0.045f, 0.02f);
        Collider fillCol = fill.GetComponent<Collider>();
        if (fillCol != null) Destroy(fillCol);
        MeshRenderer fr = fill.GetComponent<MeshRenderer>();
        if (fr != null)
        {
            fr.sharedMaterial = ally ? plateAllyMat : plateEnemyMat;
            fr.shadowCastingMode = ShadowCastingMode.Off;
        }

        plates.Add(new Plate
        {
            root = root,
            billboard = plateGo.transform,
            label = tm,
            barFill = fill.transform,
            damageable = root.GetComponent<FPSDamageable>(),
            ally = ally
        });
    }

    private void UpdatePlates()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 camPos = cam.transform.position;
        Quaternion camRot = cam.transform.rotation;
        for (int i = plates.Count - 1; i >= 0; i--)
        {
            Plate p = plates[i];
            if (p.root == null || p.billboard == null)
            {
                plates.RemoveAt(i);
                continue;
            }
            bool alive = p.root.gameObject.activeInHierarchy &&
                         (p.damageable == null || p.damageable.health > 0);
            float dist = Vector3.Distance(camPos, p.root.position);
            bool show = alive && dist < 45f && dist > 2.5f;
            if (p.billboard.gameObject.activeSelf != show)
                p.billboard.gameObject.SetActive(show);
            if (!show) continue;
            p.billboard.rotation = camRot;
            if (p.damageable != null && p.barFill != null)
            {
                float ratio = Mathf.Clamp01(p.damageable.health / 100f);
                Vector3 s = p.barFill.localScale;
                s.x = 0.58f * ratio;
                p.barFill.localScale = s;
                Vector3 pos = p.barFill.localPosition;
                pos.x = -0.29f * (1f - ratio);
                p.barFill.localPosition = pos;
            }
        }
    }

    // ---------- viewmodel ----------

    private void DressWeaponVisuals()
    {
        if (weapon == null) return;
        string[] names =
        {
            "NEXUS_Weapon_AKM", "NEXUS_Weapon_Pistol", "NEXUS_Weapon_Sniper",
            "NEXUS_Weapon_Knife", "NEXUS_Weapon_SMG", "NEXUS_Weapon_Shotgun"
        };
        Transform[] all = weapon.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null) continue;
            bool isVisual = false;
            for (int n = 0; n < names.Length; n++)
                if (t.name == names[n]) { isVisual = true; break; }
            if (!isVisual) continue;
            if (t.Find("NEXUS_R12_Hands") != null) continue;
            bool knife = t.name == "NEXUS_Weapon_Knife";
            bool pistol = t.name == "NEXUS_Weapon_Pistol";
            GameObject hands = new GameObject("NEXUS_R12_Hands");
            hands.transform.SetParent(t, false);
            Transform h = hands.transform;
            // Gloves + sleeves gripping grip and handguard (original prims).
            Glove(h, new Vector3(0.01f, -0.15f, pistol ? -0.02f : -0.04f));
            if (!knife)
                Glove(h, new Vector3(-0.02f, -0.10f, pistol ? 0.10f : 0.30f));
            Sleeve(h, new Vector3(0.10f, -0.30f, -0.16f), 35f);
            if (!knife)
                Sleeve(h, new Vector3(-0.14f, -0.28f, pistol ? 0.02f : 0.16f), -30f);
        }
    }

    private static void Glove(Transform parent, Vector3 localPos)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "NEXUS_R12_Glove";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(70f, 0f, 20f);
        go.transform.localScale = new Vector3(0.085f, 0.10f, 0.085f);
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null) { r.sharedMaterial = gloveMat; r.shadowCastingMode = ShadowCastingMode.Off; }
    }

    private static void Sleeve(Transform parent, Vector3 localPos, float roll)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "NEXUS_R12_Sleeve";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(55f, 0f, roll);
        go.transform.localScale = new Vector3(0.10f, 0.22f, 0.10f);
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null) { r.sharedMaterial = sleeveMat; r.shadowCastingMode = ShadowCastingMode.Off; }
    }

    private Quaternion lastAppliedRot = Quaternion.identity;

    // Additive switch/reload animation in LateUpdate: FPSWeapon already
    // owns bob+recoil position (absolute set every Update), so we only add
    // a small offset on top. Rotation is delta-tracked to never accumulate.
    private void AnimateViewmodel()
    {
        if (weapon == null || weaponSystem == null) return;
        int idx = weaponSystem.CurrentIndex;
        if (idx != lastWeaponIndex)
        {
            if (lastWeaponIndex >= 0) switchAnimStart = Time.time;
            lastWeaponIndex = idx;
        }
        if (!weapon.enabled) return; // knife: FPSWeapon.Update nao roda
        Vector3 offset = Vector3.zero;
        float pitch = 0f;
        float roll = 0f;
        float switchT = Mathf.Clamp01((Time.time - switchAnimStart) / 0.28f);
        offset.y -= (1f - switchT) * (1f - switchT) * 0.16f;
        pitch += (1f - switchT) * 28f;
        if (weapon.IsReloading)
        {
            float reloadT = Mathf.Clamp01(1f - weapon.ReloadRemaining / 1.6f);
            float env = Mathf.Sin(reloadT * Mathf.PI);
            offset.y -= env * 0.05f;
            pitch += env * 22f;
            roll += env * 18f;
        }
        Transform t = weapon.transform;
        t.localPosition += offset;
        Quaternion desired = Quaternion.Euler(pitch, 0f, roll);
        t.localRotation = t.localRotation * Quaternion.Inverse(lastAppliedRot) * desired;
        lastAppliedRot = desired;
    }

    // ---------- shot fx ----------

    private void OnShot()
    {
        if (weapon == null) return;
        EnsureMaterials();
        Camera cam = weapon.aimCamera != null ? weapon.aimCamera : Camera.main;
        if (cam == null) return;
        if (muzzleFlash == null)
        {
            muzzleFlash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            muzzleFlash.name = "NEXUS_R12_MuzzleFlash";
            Collider col = muzzleFlash.GetComponent<Collider>();
            if (col != null) Destroy(col);
            MeshRenderer r = muzzleFlash.GetComponent<MeshRenderer>();
            if (r != null) { r.sharedMaterial = flashMat; r.shadowCastingMode = ShadowCastingMode.Off; }
        }
        Vector3 muzzle = cam.transform.position + cam.transform.forward * 0.85f +
                         cam.transform.right * 0.18f + cam.transform.up * -0.10f;
        muzzleFlash.transform.position = muzzle;
        float s = Random.Range(0.10f, 0.17f);
        muzzleFlash.transform.localScale = new Vector3(s, s, s * 1.8f);
        muzzleFlash.transform.rotation = cam.transform.rotation;
        muzzleFlash.SetActive(true);
        muzzleOffAt = Time.time + 0.045f;
        SpawnSmoke(muzzle);
        SpawnCasing(cam);
    }

    private void SpawnSmoke(Vector3 pos)
    {
        GameObject go = null;
        for (int i = 0; i < smokes.Count; i++)
            if (!smokes[i].activeSelf) { go = smokes[i]; smokeLife[i] = 0f; break; }
        if (go == null)
        {
            if (smokes.Count >= 10) return;
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "NEXUS_R12_Smoke";
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r != null) { r.sharedMaterial = smokeMat; r.shadowCastingMode = ShadowCastingMode.Off; }
            smokes.Add(go);
            smokeLife.Add(0f);
        }
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.08f;
        go.SetActive(true);
    }

    private void SpawnCasing(Camera cam)
    {
        GameObject go = null;
        int slot = -1;
        for (int i = 0; i < casings.Count; i++)
            if (!casings[i].activeSelf) { go = casings[i]; slot = i; break; }
        if (go == null)
        {
            if (casings.Count >= 14) return;
            go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "NEXUS_R12_Casing";
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r != null) { r.sharedMaterial = brassMat; r.shadowCastingMode = ShadowCastingMode.Off; }
            go.transform.localScale = new Vector3(0.012f, 0.03f, 0.012f);
            casings.Add(go);
            casingVel.Add(Vector3.zero);
            casingLife.Add(0f);
            slot = casings.Count - 1;
        }
        go.transform.position = cam.transform.position + cam.transform.forward * 0.45f +
                                cam.transform.right * 0.22f + cam.transform.up * -0.08f;
        go.transform.rotation = Random.rotation;
        casingVel[slot] = cam.transform.right * Random.Range(0.8f, 1.3f) +
                          cam.transform.up * Random.Range(1.0f, 1.5f);
        casingLife[slot] = 0f;
        go.SetActive(true);
    }

    private void UpdateFx()
    {
        if (muzzleFlash != null && muzzleFlash.activeSelf && Time.time >= muzzleOffAt)
            muzzleFlash.SetActive(false);
        for (int i = 0; i < casings.Count; i++)
        {
            if (!casings[i].activeSelf) continue;
            casingLife[i] += Time.deltaTime;
            casingVel[i] += Vector3.down * 9.8f * Time.deltaTime;
            casings[i].transform.position += casingVel[i] * Time.deltaTime;
            casings[i].transform.Rotate(540f * Time.deltaTime, 320f * Time.deltaTime, 0f);
            if (casingLife[i] > 0.9f || casings[i].transform.position.y < 0.02f)
                casings[i].SetActive(false);
        }
        for (int i = 0; i < smokes.Count; i++)
        {
            if (!smokes[i].activeSelf) continue;
            smokeLife[i] += Time.deltaTime;
            smokes[i].transform.position += Vector3.up * 0.35f * Time.deltaTime;
            float s = 0.08f + smokeLife[i] * 0.35f;
            smokes[i].transform.localScale = Vector3.one * s;
            if (smokeLife[i] > 0.55f) smokes[i].SetActive(false);
        }
    }

    // ---------- lobby fade + damage arc ----------

    private void UpdateLobbyFade()
    {
        bool shown = lobby != null && lobby.IsShown;
        if (shown && !lobbyWasShown) lobbyFadeStart = Time.unscaledTime;
        lobbyWasShown = shown;
    }

    private void OnGUI()
    {
        float fadeT = (Time.unscaledTime - lobbyFadeStart) / 0.45f;
        if (lobbyWasShown && fadeT >= 0f && fadeT < 1f)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, (1f - fadeT) * 0.85f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                Texture2D.whiteTexture);
            GUI.color = old;
        }
        if (Time.unscaledTime < damageDirUntil)
        {
            float remain = damageDirUntil - Time.unscaledTime;
            float alpha = Mathf.Clamp01(remain / 0.6f) * 0.85f;
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float radius = Mathf.Min(Screen.width, Screen.height) * 0.30f;
            Color old = GUI.color;
            GUI.color = new Color(0.95f, 0.18f, 0.12f, alpha);
            for (int i = -2; i <= 2; i++)
            {
                float ang = (damageDirAngle + i * 7f - 90f) * Mathf.Deg2Rad;
                float x = cx + Mathf.Cos(ang) * radius;
                float y = cy + Mathf.Sin(ang) * radius;
                float size = i == 0 ? 26f : 16f;
                GUI.DrawTexture(new Rect(x - size * 0.5f, y - size * 0.5f, size, size),
                    Texture2D.whiteTexture);
            }
            GUI.color = old;
        }
    }

    private void OnDestroy()
    {
        if (weapon != null) weapon.ShotFired -= OnShot;
    }
}
