using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Four-slot tactical loadout: rifle, pistol, sniper and knife.
/// Keyboard 1-4, mouse wheel, gamepad d-pad and mobile switch control are supported.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusWeaponSystem : MonoBehaviour
{
    [System.Serializable]
    public struct Profile
    {
        public string name;
        public int damage;
        public int magazine;
        public float fireRate;
        public float range;
        public float noise;
    }

    [SerializeField] private Profile[] profiles = new Profile[6]
    {
        new Profile { name = "RIFLE", damage = 34, magazine = 30, fireRate = 0.11f, range = 120f, noise = 58f },
        new Profile { name = "PISTOLA", damage = 40, magazine = 15, fireRate = 0.22f, range = 60f, noise = 36f },
        new Profile { name = "SNIPER", damage = 100, magazine = 5, fireRate = 1.15f, range = 250f, noise = 72f },
        new Profile { name = "FACA", damage = 55, magazine = 1, fireRate = 0.55f, range = 2.2f, noise = 2f },
        new Profile { name = "SMG", damage = 22, magazine = 32, fireRate = 0.07f, range = 70f, noise = 44f },
        new Profile { name = "SHOTGUN", damage = 13, magazine = 6, fireRate = 0.85f, range = 35f, noise = 66f }
    };

    private FPSWeapon weapon;
    private NexusMeleeWeapon melee;
    private GameObject akmVisual;
    private GameObject pistolVisual;
    private GameObject sniperVisual;
    private GameObject knifeVisual;
    private GameObject smgVisual;
    private GameObject shotgunVisual;
    private float inspectUntil;
    private float inspectStartedAt;
    private Transform inspectTarget;
    private Vector3 inspectBasePosition;
    private Quaternion inspectBaseRotation;
    private static readonly string[] SkinNames = { "PADRAO", "VERDE", "DOURADO", "VERMELHO", "AZUL", "CARBONO", "AREIA", "GELO", "ROXO" };
    private static readonly string[] StickerNames = { "NENHUM", "ESTRELA", "RAIO", "CAVEIRA", "BANDEIRA" };
    private static readonly Color[] StickerColors =
    {
        Color.clear, new Color(0.95f, 0.80f, 0.15f), new Color(0.15f, 0.85f, 0.95f),
        new Color(0.92f, 0.92f, 0.90f), new Color(0.15f, 0.70f, 0.30f)
    };
    private static readonly string[] CharmNames = { "NENHUM", "DADO", "MOEDA", "CRISTAL", "PINGENTE" };
    private static readonly Color[] CharmColors =
    {
        Color.clear, new Color(0.85f, 0.20f, 0.20f), new Color(0.85f, 0.65f, 0.15f),
        new Color(0.35f, 0.80f, 0.95f), new Color(0.60f, 0.30f, 0.85f)
    };
    private static int stickerIndex;
    private static int charmIndex;
    private static readonly Color[] SkinColors =
    {
        new Color(0.20f, 0.23f, 0.24f),
        new Color(0.16f, 0.45f, 0.30f),
        new Color(0.62f, 0.48f, 0.16f),
        new Color(0.55f, 0.15f, 0.15f),
        new Color(0.14f, 0.30f, 0.60f),
        new Color(0.06f, 0.06f, 0.07f),
        new Color(0.62f, 0.52f, 0.34f),
        new Color(0.65f, 0.85f, 0.92f),
        new Color(0.42f, 0.18f, 0.62f)
    };

    // Round 7: skin rarities (local cosmetics only).
    private static readonly string[] SkinRarities =
        { "COMUM", "RARA", "LENDARIA", "EPICA", "RARA", "EPICA", "COMUM", "EPICA", "LENDARIA" };
    private static int skinIndex;
    private int previousIndex = 1;
    private static bool rifleUpgraded;
    private int index;
    private float nextSwitch;
    private readonly int[] loadedBySlot = { 30, 15, 5, 0, 32, 6 };
    private readonly int[] reserveBySlot = { 90, 45, 15, 0, 96, 24 };

    public string CurrentName => profiles != null && profiles.Length > 0
        ? profiles[Mathf.Clamp(index, 0, profiles.Length - 1)].name
        : "RIFLE";
    public bool IsMelee => index == 3;
    public bool IsSniperEquipped => index == 2;
    public static string CurrentStickerName => StickerNames[stickerIndex];
    public static string CurrentCharmName => CharmNames[charmIndex];
    public int CurrentIndex => index;
    public static string CurrentSkinName => SkinNames[skinIndex];
    public static string CurrentSkinRarity => SkinRarities[skinIndex];
    public static int CurrentSkinKills =>
        PlayerPrefs.GetInt("NEXUS_STATTRAK_" + skinIndex, 0);


    // ---- Round 9: cosmetic catalog for Arsenal preview + local store.
    // Ownership is local (PlayerPrefs); index 0 of each kind is always owned.
    public static int SkinCount => SkinNames.Length;
    public static int StickerCount => StickerNames.Length;
    public static int CharmCount => CharmNames.Length;
    public static int CurrentSkinIndex => skinIndex;
    public static int CurrentStickerIndex => stickerIndex;
    public static int CurrentCharmIndex => charmIndex;

    public static string SkinNameAt(int i) =>
        SkinNames[Mathf.Clamp(i, 0, SkinNames.Length - 1)];
    public static string SkinRarityAt(int i) =>
        SkinRarities[Mathf.Clamp(i, 0, SkinRarities.Length - 1)];
    public static Color SkinColorAt(int i) =>
        SkinColors[Mathf.Clamp(i, 0, SkinColors.Length - 1)];
    public static string StickerNameAt(int i) =>
        StickerNames[Mathf.Clamp(i, 0, StickerNames.Length - 1)];
    public static Color StickerColorAt(int i) =>
        StickerColors[Mathf.Clamp(i, 0, StickerColors.Length - 1)];
    public static string CharmNameAt(int i) =>
        CharmNames[Mathf.Clamp(i, 0, CharmNames.Length - 1)];
    public static Color CharmColorAt(int i) =>
        CharmColors[Mathf.Clamp(i, 0, CharmColors.Length - 1)];

    public static int SkinPriceAt(int i)
    {
        string rarity = SkinRarityAt(i);
        if (rarity == "LENDARIA") return 2500;
        if (rarity == "EPICA") return 1500;
        if (rarity == "RARA") return 800;
        return 400;
    }
    public static int StickerPriceAt(int i) => i <= 0 ? 0 : 300 + i * 100;
    public static int CharmPriceAt(int i) => i <= 0 ? 0 : 350 + i * 100;

    public static bool IsSkinOwned(int i) =>
        i <= 0 || PlayerPrefs.GetInt("NEXUS_OWN_SKIN_" + i, 0) == 1;
    public static bool IsStickerOwned(int i) =>
        i <= 0 || PlayerPrefs.GetInt("NEXUS_OWN_STICKER_" + i, 0) == 1;
    public static bool IsCharmOwned(int i) =>
        i <= 0 || PlayerPrefs.GetInt("NEXUS_OWN_CHARM_" + i, 0) == 1;

    public static void UnlockSkin(int i)
    {
        PlayerPrefs.SetInt("NEXUS_OWN_SKIN_" + i, 1);
        PlayerPrefs.Save();
    }
    public static void UnlockSticker(int i)
    {
        PlayerPrefs.SetInt("NEXUS_OWN_STICKER_" + i, 1);
        PlayerPrefs.Save();
    }
    public static void UnlockCharm(int i)
    {
        PlayerPrefs.SetInt("NEXUS_OWN_CHARM_" + i, 1);
        PlayerPrefs.Save();
    }

    public static void EquipSkin(int i)
    {
        skinIndex = Mathf.Clamp(i, 0, SkinNames.Length - 1);
        PlayerPrefs.SetInt("NEXUS_WEAPON_SKIN", skinIndex);
        PlayerPrefs.Save();
        RefreshAllSkins();
    }
    public static void EquipSticker(int i)
    {
        stickerIndex = Mathf.Clamp(i, 0, StickerNames.Length - 1);
        PlayerPrefs.SetInt("NEXUS_STICKER", stickerIndex);
        PlayerPrefs.Save();
        RefreshAllSkins();
    }
    public static void EquipCharm(int i)
    {
        charmIndex = Mathf.Clamp(i, 0, CharmNames.Length - 1);
        PlayerPrefs.SetInt("NEXUS_CHARM", charmIndex);
        PlayerPrefs.Save();
        RefreshAllSkins();
    }

    /// <summary>Round 7: StatTrak-style local kill counter per skin.</summary>
    public static void RegisterSkinKill()
    {
        PlayerPrefs.SetInt("NEXUS_STATTRAK_" + skinIndex, CurrentSkinKills + 1);
        PlayerPrefs.Save();
    }

    private void Awake()
    {
        weapon = GetComponent<FPSWeapon>();
        if (weapon == null)
            weapon = FindObjectOfType<FPSWeapon>();

        melee = GetComponent<NexusMeleeWeapon>();
        if (melee == null)
            melee = gameObject.AddComponent<NexusMeleeWeapon>();

        akmVisual = FindChild(transform, "NEXUS_Weapon_AKM");
        pistolVisual = FindChild(transform, "NEXUS_Weapon_Pistol");
        sniperVisual = FindChild(transform, "NEXUS_Weapon_Sniper");
        knifeVisual = FindChild(transform, "NEXUS_Weapon_Knife");
        smgVisual = FindChild(transform, "NEXUS_Weapon_SMG");
        shotgunVisual = FindChild(transform, "NEXUS_Weapon_Shotgun");
        if (sniperVisual == null) sniperVisual = CreateSniperVisual();
        if (knifeVisual == null) knifeVisual = CreateKnifeVisual();
        if (smgVisual == null) smgVisual = CreateSmgVisual();
        if (shotgunVisual == null) shotgunVisual = CreateShotgunVisual();
        stickerIndex = Mathf.Clamp(PlayerPrefs.GetInt("NEXUS_STICKER", 0), 0, StickerNames.Length - 1);
        charmIndex = Mathf.Clamp(PlayerPrefs.GetInt("NEXUS_CHARM", 0), 0, CharmNames.Length - 1);
        skinIndex = Mathf.Clamp(PlayerPrefs.GetInt("NEXUS_WEAPON_SKIN", 0), 0, SkinNames.Length - 1);
        // Round 9 grandfathering: whatever was equipped before the store
        // existed stays owned.
        if (skinIndex > 0) UnlockSkin(skinIndex);
        if (stickerIndex > 0) UnlockSticker(stickerIndex);
        if (charmIndex > 0) UnlockCharm(charmIndex);
        // Tactical-shooter rule (CS/Standoff style): every round starts with the pistol.
        Apply(1);
        ApplySkin();
        UpgradeRifleVisual(akmVisual);
        TryUseRealPistolVisual();
    }


    /// <summary>
    /// Round 6: the 4K Pistol 2 model was in the repo but never referenced.
    /// A Resources copy now replaces the scene pistol visual when it loads;
    /// auto-fit by bounds keeps unknown pack scale/origin from breaking the
    /// viewmodel, and any failure leaves the previous visual untouched.
    /// </summary>
    private void TryUseRealPistolVisual()
    {
        GameObject prefab = Resources.Load<GameObject>("NexusAssets/Pistol2");
        if (prefab == null)
            return;
        if (pistolVisual == null)
        {
            pistolVisual = new GameObject("NEXUS_Weapon_Pistol");
            pistolVisual.transform.SetParent(transform, false);
        }

        GameObject model = Instantiate(prefab, pistolVisual.transform, false);
        model.name = "Pistol2_RealModel";
        Collider[] colliders = model.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Destroy(model);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        if (longest < 0.001f)
        {
            Destroy(model);
            return;
        }

        // Point the longest axis (the barrel) down +Z like the other visuals.
        if (bounds.size.x >= bounds.size.y && bounds.size.x >= bounds.size.z)
            model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        else if (bounds.size.y > bounds.size.z)
            model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        float scale = 0.30f / longest;
        model.transform.localScale = Vector3.one * scale;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        model.transform.position += pistolVisual.transform.position - bounds.center;

        // Hide the previous scene pistol parts now that the real model is in.
        Renderer[] existing = pistolVisual.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < existing.Length; i++)
        {
            bool isNew = false;
            for (int j = 0; j < renderers.Length; j++)
                if (existing[i] == renderers[j]) { isNew = true; break; }
            if (!isNew)
                existing[i].enabled = false;
        }
    }

    private static GameObject FindChild(Transform root, string targetName)
    {
        if (root == null) return null;
        foreach (Transform child in root)
        {
            if (child.name == targetName) return child.gameObject;
            GameObject nested = FindChild(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }

    private GameObject CreateSniperVisual()
    {
        GameObject root = new GameObject("NEXUS_Weapon_Sniper");
        root.transform.SetParent(transform, false);
        MakePart(root.transform, "Stock", new Vector3(0f, -0.015f, -0.10f),
            new Vector3(0.10f, 0.095f, 0.36f), new Color(0.12f, 0.14f, 0.15f));
        MakePart(root.transform, "Receiver", new Vector3(0f, 0f, 0.16f),
            new Vector3(0.105f, 0.105f, 0.34f), new Color(0.20f, 0.23f, 0.24f));
        MakePart(root.transform, "LongBarrel", new Vector3(0f, 0.005f, 0.57f),
            new Vector3(0.045f, 0.045f, 0.68f), new Color(0.10f, 0.12f, 0.13f));
        MakePart(root.transform, "Scope", new Vector3(0f, 0.115f, 0.16f),
            new Vector3(0.075f, 0.075f, 0.30f), new Color(0.045f, 0.055f, 0.06f));
        MakePart(root.transform, "ScopeLens", new Vector3(0f, 0.115f, 0.32f),
            new Vector3(0.082f, 0.082f, 0.025f), new Color(0.05f, 0.30f, 0.34f));
        return root;
    }

    private GameObject CreateKnifeVisual()
    {
        GameObject root = new GameObject("NEXUS_Weapon_Knife");
        root.transform.SetParent(transform, false);
        MakePart(root.transform, "KnifeHandle", new Vector3(0f, -0.005f, 0.08f),
            new Vector3(0.055f, 0.055f, 0.22f), new Color(0.08f, 0.10f, 0.11f));
        MakePart(root.transform, "KnifeGuard", new Vector3(0f, 0f, 0.20f),
            new Vector3(0.14f, 0.035f, 0.045f), new Color(0.22f, 0.25f, 0.26f));
        MakePart(root.transform, "KnifeBlade", new Vector3(0f, 0.005f, 0.39f),
            new Vector3(0.045f, 0.025f, 0.34f), new Color(0.70f, 0.76f, 0.78f));
        return root;
    }

    private static void MakePart(Transform parent, string partName, Vector3 position,
        Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = part.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (renderer != null && shader != null)
        {
            Material material = new Material(shader);
            material.color = color;
            renderer.material = material;
        }
    }

    private void Update()
    {
        if (profiles == null || profiles.Length == 0) return;
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        Touchscreen screen = Touchscreen.current;

        int wanted = -1;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) wanted = 0;
            if (kb.digit2Key.wasPressedThisFrame) wanted = 1;
            if (kb.digit3Key.wasPressedThisFrame) wanted = 2;
            if (kb.digit4Key.wasPressedThisFrame) wanted = 3;
            if (kb.digit5Key.wasPressedThisFrame) wanted = 4;
            if (kb.digit6Key.wasPressedThisFrame) wanted = 5;
        }
        if (mouse != null && !Application.isMobilePlatform)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.1f) wanted = (index + profiles.Length - 1) % profiles.Length;
            if (scroll < -0.1f) wanted = (index + 1) % profiles.Length;
        }
        if (pad != null)
        {
            if (pad.dpad.right.wasPressedThisFrame) wanted = (index + 1) % profiles.Length;
            if (pad.dpad.left.wasPressedThisFrame) wanted = (index + profiles.Length - 1) % profiles.Length;
        }
        if (kb != null && kb.vKey.wasPressedThisFrame)
            CycleSkin();
        if (kb != null && kb.qKey.wasPressedThisFrame)
            QuickSwitch();
        if (pad != null && pad.buttonNorth.wasPressedThisFrame)
            QuickSwitch();
        if (kb != null && kb.iKey.wasPressedThisFrame)
            StartInspect();
        UpdateInspect();
        if (NexusMobileControls.SwitchWeaponPressed(screen))
            wanted = (index + 1) % profiles.Length;

        if (wanted >= 0 && wanted < profiles.Length && wanted != index && Time.time >= nextSwitch)
            Apply(wanted);
    }

    /// <summary>Round 7: quick-switch back to the previous weapon (Q).</summary>
    public void QuickSwitch()
    {
        if (profiles != null && previousIndex != index &&
            previousIndex >= 0 && previousIndex < profiles.Length &&
            Time.time >= nextSwitch)
            Apply(previousIndex);
    }

    public void NextWeapon()
    {
        if (profiles != null && profiles.Length > 1 && Time.time >= nextSwitch)
            Apply((index + 1) % profiles.Length);
    }

    public void SelectWeapon(int slot)
    {
        if (profiles != null && slot >= 0 && slot < profiles.Length && Time.time >= nextSwitch)
            Apply(slot);
    }

    public bool CanEquipSlot(int slot)
    {
        return profiles != null && slot >= 0 && slot < profiles.Length;
    }

    /// <summary>Instantly equips a slot, used when a weapon is bought mid-round.</summary>
    public void EquipBoughtWeapon(int slot)
    {
        if (profiles != null && slot >= 0 && slot < profiles.Length)
            Apply(slot);
    }

    private void Apply(int i)
    {
        if (profiles == null || profiles.Length == 0) return;
        if (weapon != null && index >= 0 && index != 3 && index < loadedBySlot.Length)
        {
            loadedBySlot[index] = weapon.ammo;
            reserveBySlot[index] = weapon.reserveAmmo;
        }

        if (i != index) previousIndex = index;
        index = Mathf.Clamp(i, 0, profiles.Length - 1);

        // 309 anti-flicker: liga a nova ANTES de desligar a antiga
        // (nunca um frame sem viewmodel) e so alterna o que muda.
        GameObject[] allVisuals = { akmVisual, pistolVisual, sniperVisual,
            knifeVisual, smgVisual, shotgunVisual };
        if (index >= 0 && index < allVisuals.Length &&
            allVisuals[index] != null && !allVisuals[index].activeSelf)
            allVisuals[index].SetActive(true);
        for (int v = 0; v < allVisuals.Length; v++)
            if (v != index && allVisuals[v] != null &&
                allVisuals[v].activeSelf)
                allVisuals[v].SetActive(false);
        inspectUntil = 0f;
        RestoreInspectTarget();
        // Round 10: viewmodel sempre visivel (pistola/sniper invisiveis
        // nos prints) - pose/escala normalizadas e renderers ligados.
        GameObject activeVisual = ActiveVisual();
        if (activeVisual != null)
        {
            activeVisual.transform.localPosition = Vector3.zero;
            activeVisual.transform.localScale = Vector3.one;
            // 309: nao religar renderers a cada troca (flash de 1 frame
            // + alocacao). Renderers ja nascem ligados no attach.
        }

        bool meleeSelected = index == 3;
        if (weapon != null)
        {
            weapon.enabled = !meleeSelected;
            if (!meleeSelected)
            {
                Profile profile = profiles[index];
                weapon.displayName = profile.name;
                weapon.damage = profile.damage;
                weapon.magazineSize = Mathf.Max(1, profile.magazine);
                weapon.ammo = Mathf.Clamp(loadedBySlot[index], 0, weapon.magazineSize);
                weapon.reserveAmmo = Mathf.Max(0, reserveBySlot[index]);
                weapon.fireRate = profile.fireRate;
                weapon.range = profile.range;
                // Category handling: rifle sprays, pistol/sniper are
                // semi-auto with distinct reload/spread/falloff profiles.
                if (index == 0)
                    weapon.ConfigureHandling(true, 1.9f, 0.35f, 0.05f, 1.05f, 0.30f, 20f, 60f, 0.55f);
                else if (index == 1)
                    weapon.ConfigureHandling(false, 1.3f, 0.28f, 0.04f, 0.80f, 0.18f, 12f, 40f, 0.45f);
                else if (index == 4)
                    weapon.ConfigureHandling(true, 1.5f, 0.55f, 0.22f, 0.55f, 0.35f, 8f, 32f, 0.35f);
                else if (index == 5)
                    weapon.ConfigureHandling(false, 2.4f, 2.60f, 1.40f, 2.20f, 0.40f, 4f, 18f, 0.15f);
                else
                    weapon.ConfigureHandling(false, 2.6f, 1.60f, 0.01f, 2.40f, 0.10f, 80f, 220f, 0.90f);
                weapon.pelletCount = index == 5 ? 8 : 1;
                weapon.shotNoise = profile.noise;
                weapon.ResetShotHandling();
            }
        }
        if (melee != null)
        {
            melee.damage = profiles[index].damage;
            melee.range = profiles[index].range;
            melee.enabled = meleeSelected;
        }

        nextSwitch = Time.time + 0.25f;
        NexusStandoffHUD.ShowBanner(profiles[index].name, 0.7f);
        // 309: ApplySkin fora da troca (so muda em EquipSkin/CycleSkin);
        // varrer 6 visuais + property blocks a cada troca piscava.
    }

    private static void UpgradeRifleVisual(GameObject root)
    {
        if (rifleUpgraded || root == null)
            return;
        rifleUpgraded = true;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            return;

        Material polymer = new Material(shader);
        polymer.color = new Color(0.075f, 0.090f, 0.098f);
        Material metal = new Material(shader);
        metal.color = new Color(0.20f, 0.23f, 0.24f);
        Material accent = new Material(shader);
        accent.color = new Color(0.055f, 0.24f, 0.25f);

        Renderer[] existing = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < existing.Length; i++)
            existing[i].material = (i % 3 == 0) ? metal : polymer;

        MakeDetail(root.transform, "DETAIL_Rail", new Vector3(0f, 0.09f, 0.30f),
            new Vector3(0.115f, 0.022f, 0.52f), metal);
        MakeDetail(root.transform, "DETAIL_Scope", new Vector3(0f, 0.16f, 0.24f),
            new Vector3(0.085f, 0.07f, 0.24f), metal);
        MakeDetail(root.transform, "DETAIL_ScopeLens", new Vector3(0f, 0.16f, 0.37f),
            new Vector3(0.075f, 0.055f, 0.018f), accent);
        MakeDetail(root.transform, "DETAIL_Magazine", new Vector3(0f, -0.17f, 0.12f),
            new Vector3(0.075f, 0.22f, 0.09f), polymer);
        MakeDetail(root.transform, "DETAIL_Muzzle", new Vector3(0f, 0.01f, 0.66f),
            new Vector3(0.055f, 0.055f, 0.12f), metal);
        MakeDetail(root.transform, "DETAIL_Grip", new Vector3(0f, -0.13f, -0.02f),
            new Vector3(0.07f, 0.16f, 0.08f), metal);

        MakeGlove(root.transform, "DETAIL_GloveLeft", new Vector3(0.20f, -0.24f, 0.18f), metal);
        MakeGlove(root.transform, "DETAIL_GloveRight", new Vector3(-0.18f, -0.26f, -0.04f), metal);
    }

    private static void MakeDetail(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.material = material;
    }

    private static void MakeGlove(Transform parent, string name, Vector3 position, Material material)
    {
        GameObject glove = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        glove.name = name;
        glove.transform.SetParent(parent, false);
        glove.transform.localPosition = position;
        glove.transform.localRotation = Quaternion.Euler(0f, 0f, 55f);
        glove.transform.localScale = new Vector3(0.14f, 0.24f, 0.14f);
        Collider collider = glove.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = glove.GetComponent<Renderer>();
        if (renderer != null) renderer.material = material;
    }

    public static void CycleSkin()
    {
        for (int step = 0; step < SkinNames.Length; step++)
        {
            skinIndex = (skinIndex + 1) % SkinNames.Length;
            if (IsSkinOwned(skinIndex)) break;
        }
        PlayerPrefs.SetInt("NEXUS_WEAPON_SKIN", skinIndex);
        PlayerPrefs.Save();
        NexusWeaponSystem[] systems = FindObjectsOfType<NexusWeaponSystem>();
        for (int i = 0; i < systems.Length; i++)
            systems[i].ApplySkin();
        NexusStandoffHUD.ShowBanner("SKIN: " + SkinNames[skinIndex] + " [" +
            SkinRarities[skinIndex] + "] KILLS " + CurrentSkinKills, 1.2f);
    }


    private GameObject CreateSmgVisual()
    {
        // Compact procedural SMG: short receiver, folding stock, long mag,
        // suppressor-ready short barrel and top rail. Original primitives.
        GameObject root = new GameObject("NEXUS_Weapon_SMG");
        root.transform.SetParent(transform, false);
        Color body = new Color(0.13f, 0.15f, 0.16f);
        Color dark = new Color(0.07f, 0.08f, 0.09f);
        MakePart(root.transform, "Receiver", new Vector3(0f, 0f, 0.10f),
            new Vector3(0.095f, 0.11f, 0.34f), body);
        MakePart(root.transform, "Handguard", new Vector3(0f, -0.01f, 0.33f),
            new Vector3(0.085f, 0.085f, 0.20f), dark);
        MakePart(root.transform, "ShortBarrel", new Vector3(0f, 0.01f, 0.50f),
            new Vector3(0.04f, 0.04f, 0.16f), dark);
        MakePart(root.transform, "Stock", new Vector3(0f, -0.02f, -0.16f),
            new Vector3(0.07f, 0.09f, 0.20f), dark);
        MakePart(root.transform, "LongMagazine", new Vector3(0f, -0.18f, 0.14f),
            new Vector3(0.065f, 0.26f, 0.085f), body);
        MakePart(root.transform, "Grip", new Vector3(0f, -0.13f, -0.04f),
            new Vector3(0.065f, 0.16f, 0.075f), dark);
        MakePart(root.transform, "TopRail", new Vector3(0f, 0.075f, 0.16f),
            new Vector3(0.05f, 0.03f, 0.36f), dark);
        MakePart(root.transform, "RedDot", new Vector3(0f, 0.12f, 0.20f),
            new Vector3(0.06f, 0.07f, 0.09f), dark);
        return root;
    }

    private GameObject CreateShotgunVisual()
    {
        // Pump shotgun: long tube, wooden-style pump, shell tube underneath.
        GameObject root = new GameObject("NEXUS_Weapon_Shotgun");
        root.transform.SetParent(transform, false);
        Color body = new Color(0.16f, 0.17f, 0.18f);
        Color wood = new Color(0.42f, 0.27f, 0.14f);
        Color dark = new Color(0.08f, 0.09f, 0.10f);
        MakePart(root.transform, "Receiver", new Vector3(0f, 0f, 0.02f),
            new Vector3(0.11f, 0.12f, 0.30f), body);
        MakePart(root.transform, "Stock", new Vector3(0f, -0.04f, -0.24f),
            new Vector3(0.09f, 0.13f, 0.26f), wood);
        MakePart(root.transform, "Barrel", new Vector3(0f, 0.035f, 0.48f),
            new Vector3(0.05f, 0.05f, 0.64f), dark);
        MakePart(root.transform, "ShellTube", new Vector3(0f, -0.035f, 0.44f),
            new Vector3(0.045f, 0.045f, 0.56f), body);
        MakePart(root.transform, "Pump", new Vector3(0f, -0.02f, 0.34f),
            new Vector3(0.095f, 0.09f, 0.22f), wood);
        MakePart(root.transform, "Grip", new Vector3(0f, -0.14f, -0.06f),
            new Vector3(0.07f, 0.16f, 0.08f), dark);
        MakePart(root.transform, "BeadSight", new Vector3(0f, 0.075f, 0.76f),
            new Vector3(0.02f, 0.03f, 0.02f), new Color(0.85f, 0.65f, 0.15f));
        return root;
    }

    private GameObject ActiveVisual()
    {
        switch (index)
        {
            case 0: return akmVisual;
            case 1: return pistolVisual;
            case 2: return sniperVisual;
            case 3: return knifeVisual;
            case 4: return smgVisual;
            case 5: return shotgunVisual;
            default: return null;
        }
    }

    /// <summary>Procedural weapon inspect: raise, tilt and roll the viewmodel.</summary>
    public void StartInspect()
    {
        GameObject visual = ActiveVisual();
        if (visual == null || Time.time < inspectUntil)
            return;
        inspectTarget = visual.transform;
        inspectBasePosition = inspectTarget.localPosition;
        inspectBaseRotation = inspectTarget.localRotation;
        inspectStartedAt = Time.time;
        inspectUntil = Time.time + 1.8f;
        NexusGameAudio.PlayEmpty(transform.position);
    }

    private void RestoreInspectTarget()
    {
        if (inspectTarget == null)
            return;
        inspectTarget.localPosition = inspectBasePosition;
        inspectTarget.localRotation = inspectBaseRotation;
        inspectTarget = null;
    }

    private void UpdateInspect()
    {
        if (inspectTarget == null)
            return;
        if (Time.time >= inspectUntil || !inspectTarget.gameObject.activeInHierarchy)
        {
            RestoreInspectTarget();
            return;
        }
        float t = Mathf.Clamp01((Time.time - inspectStartedAt) / 1.8f);
        float envelope = Mathf.Sin(t * Mathf.PI);
        inspectTarget.localPosition = inspectBasePosition +
            new Vector3(-0.06f, 0.05f, -0.04f) * envelope;
        inspectTarget.localRotation = inspectBaseRotation *
            Quaternion.Euler(-12f * envelope, 38f * envelope, 14f * envelope);
    }

    public static void CycleSticker()
    {
        for (int step = 0; step < StickerNames.Length; step++)
        {
            stickerIndex = (stickerIndex + 1) % StickerNames.Length;
            if (IsStickerOwned(stickerIndex)) break;
        }
        PlayerPrefs.SetInt("NEXUS_STICKER", stickerIndex);
        PlayerPrefs.Save();
        RefreshAllSkins();
        NexusStandoffHUD.ShowBanner("ADESIVO: " + StickerNames[stickerIndex], 1.2f);
    }

    public static void CycleCharm()
    {
        for (int step = 0; step < CharmNames.Length; step++)
        {
            charmIndex = (charmIndex + 1) % CharmNames.Length;
            if (IsCharmOwned(charmIndex)) break;
        }
        PlayerPrefs.SetInt("NEXUS_CHARM", charmIndex);
        PlayerPrefs.Save();
        RefreshAllSkins();
        NexusStandoffHUD.ShowBanner("AMULETO: " + CharmNames[charmIndex], 1.2f);
    }

    private static void RefreshAllSkins()
    {
        NexusWeaponSystem[] systems = FindObjectsOfType<NexusWeaponSystem>();
        for (int i = 0; i < systems.Length; i++)
            systems[i].ApplySkin();
    }

    // Sticker plate + hanging charm, created once per visual on demand.
    private void ApplyCosmetics(GameObject visual)
    {
        if (visual == null)
            return;
        Transform sticker = visual.transform.Find("DETAIL_Sticker");
        if (sticker == null)
        {
            MakePart(visual.transform, "DETAIL_Sticker", new Vector3(0.058f, 0.01f, 0.16f),
                new Vector3(0.006f, 0.07f, 0.11f), Color.white);
            sticker = visual.transform.Find("DETAIL_Sticker");
        }
        if (sticker != null)
        {
            sticker.gameObject.SetActive(stickerIndex > 0);
            Renderer r = sticker.GetComponent<Renderer>();
            if (r != null && r.material != null)
                r.material.color = StickerColors[stickerIndex];
        }
        Transform charm = visual.transform.Find("DETAIL_Charm");
        if (charm == null)
        {
            MakePart(visual.transform, "DETAIL_Charm", new Vector3(0.05f, -0.16f, 0.30f),
                new Vector3(0.045f, 0.06f, 0.045f), Color.white);
            charm = visual.transform.Find("DETAIL_Charm");
        }
        if (charm != null)
        {
            charm.gameObject.SetActive(charmIndex > 0);
            Renderer r = charm.GetComponent<Renderer>();
            if (r != null && r.material != null)
                r.material.color = CharmColors[charmIndex];
        }
    }

    private void ApplySkin()
    {
        GameObject[] visuals = { akmVisual, pistolVisual, sniperVisual, knifeVisual, smgVisual, shotgunVisual };
        for (int v = 0; v < visuals.Length; v++)
        {
            if (visuals[v] == null)
                continue;
            ApplyCosmetics(visuals[v]);
            Renderer[] renderers = visuals[v].GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                if (renderers[r].name.StartsWith("DETAIL_", System.StringComparison.Ordinal))
                    continue;
                // Rodada 304 anti-flicker: nunca clonar material
                // (renderers[r].material) a cada troca de arma, e
                // nunca tingir os modelos Meshy (arma+maos texturizadas
                // ficavam da cor da skin e piscavam na troca).
                bool meshy = false;
                Transform node = renderers[r].transform;
                while (node != null && node != visuals[v].transform)
                {
                    if (node.name.StartsWith("NEXUS_Meshy_",
                            System.StringComparison.Ordinal))
                    { meshy = true; break; }
                    node = node.parent;
                }
                if (meshy)
                    continue;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderers[r].GetPropertyBlock(block);
                Color tint = skinIndex == 0 ? Color.white : SkinColors[skinIndex];
                block.SetColor("_BaseColor", tint);
                block.SetColor("_Color", tint);
                renderers[r].SetPropertyBlock(block);
            }
        }
    }
}
