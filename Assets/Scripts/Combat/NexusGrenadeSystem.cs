using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class NexusGrenadeSystem : MonoBehaviour
{
    public static NexusGrenadeSystem Instance { get; private set; }

    [SerializeField] private Camera aimCamera;
    [SerializeField] private int fragCount = 1;
    [SerializeField] private int flashCount = 1;
    [SerializeField] private int smokeCount = 1;
    [SerializeField] private float throwForce = 7.5f;

    private NexusGrenadeType selectedType = NexusGrenadeType.Frag;
    private LineRenderer trajectory;
    private float trajectoryAt;

    public NexusGrenadeType SelectedType => selectedType;
    public int SelectedCount => GetCount(selectedType);
    public string SelectedLabel => selectedType.ToString().ToUpperInvariant();

    private void Awake()
    {
        Instance = this;
        if (aimCamera == null)
        {
            FPSWeapon weapon = GetComponentInChildren<FPSWeapon>();
            if (weapon != null) aimCamera = weapon.aimCamera;
        }
        if (aimCamera == null) aimCamera = GetComponentInChildren<Camera>();
        if (aimCamera == null) aimCamera = Camera.main;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        NexusDeathmatchManager deathmatch = NexusDeathmatchManager.Instance;
        NexusSquadMatchController squad = FindAnyObjectByType<NexusSquadMatchController>();
        if ((deathmatch == null || !deathmatch.IsRunning) && (squad == null || !squad.IsActive))
            return;

        Keyboard keyboard = Keyboard.current;
        Touchscreen screen = Touchscreen.current;
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
            CycleType();
        if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
            ThrowSelected();
        if (NexusMobileControls.CycleGrenadePressed(screen))
            CycleType();
        if (NexusMobileControls.ThrowGrenadePressed(screen))
            ThrowSelected();
        UpdateTrajectoryPreview();
    }

    /// <summary>
    /// Round 7: dotted trajectory preview while a grenade is selected and
    /// the player is aiming (ADS) or holding G; simulated with the same
    /// throw velocity/gravity as the real grenade. Updated at 12 Hz.
    /// </summary>
    private void UpdateTrajectoryPreview()
    {
        bool aiming = false;
        FPSPlayerController pc = GetComponent<FPSPlayerController>();
        if (pc != null) aiming = pc.IsAiming;
        Keyboard kb = Keyboard.current;
        bool holding = kb != null && kb.gKey.isPressed;
        bool show = aimCamera != null && SelectedCount > 0 && (aiming || holding);
        if (!show)
        {
            if (trajectory != null) trajectory.enabled = false;
            return;
        }
        if (Time.unscaledTime < trajectoryAt) return;
        trajectoryAt = Time.unscaledTime + 0.08f;
        if (trajectory == null)
        {
            GameObject obj = new GameObject("NEXUS_Grenade_Trajectory");
            trajectory = obj.AddComponent<LineRenderer>();
            trajectory.useWorldSpace = true;
            trajectory.startWidth = 0.015f;
            trajectory.endWidth = 0.015f;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                Material material = new Material(shader);
                material.color = new Color(1f, 0.85f, 0.30f, 0.45f);
                trajectory.material = material;
            }
        }
        const int points = 26;
        trajectory.positionCount = points;
        Vector3 pos = aimCamera.transform.position + aimCamera.transform.forward * 1.1f;
        Vector3 vel = aimCamera.transform.forward * throwForce + Vector3.up * 2.2f;
        float dt = 0.09f;
        for (int i = 0; i < points; i++)
        {
            trajectory.SetPosition(i, pos);
            vel += Physics.gravity * dt;
            pos += vel * dt;
        }
        trajectory.enabled = true;
    }

    public int GetCount(NexusGrenadeType type)
    {
        switch (type)
        {
            case NexusGrenadeType.Frag: return fragCount;
            case NexusGrenadeType.Flash: return flashCount;
            default: return smokeCount;
        }
    }

    public bool AddGrenade(NexusGrenadeType type, int amount = 1)
    {
        if (amount <= 0) return false;
        switch (type)
        {
            case NexusGrenadeType.Frag:
                if (fragCount + amount > 3) return false;
                fragCount += amount;
                return true;
            case NexusGrenadeType.Flash:
                if (flashCount + amount > 3) return false;
                flashCount += amount;
                return true;
            case NexusGrenadeType.Smoke:
                if (smokeCount + amount > 3) return false;
                smokeCount += amount;
                return true;
            default:
                return false;
        }
    }

    public void CycleType()
    {
        selectedType = (NexusGrenadeType)(((int)selectedType + 1) % 3);
        NexusStandoffHUD.ShowBanner(SelectedLabel + "  x" + SelectedCount, 0.7f);
    }

    /// <summary>Bot frag throw toward a point (tactical bots, phase 5).</summary>
    public static void ThrowFrom(Vector3 origin, Vector3 targetPoint, int team)
    {
        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "NEXUS_Bot_FRAG_Grenade";
        grenade.transform.position = origin;
        grenade.transform.localScale = Vector3.one * 0.18f;
        Renderer renderer = grenade.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (renderer != null && shader != null)
        {
            Material material = new Material(shader);
            material.color = new Color(0.18f, 0.22f, 0.17f);
            renderer.material = material;
        }
        Rigidbody body = grenade.AddComponent<Rigidbody>();
        body.mass = 0.35f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Vector3 toTarget = targetPoint - origin;
        float distance = toTarget.magnitude;
        Vector3 velocity = toTarget.normalized * Mathf.Max(6f, distance * 0.85f) +
            Vector3.up * Mathf.Max(2.5f, distance * 0.32f);
        body.AddForce(velocity, ForceMode.VelocityChange);
        NexusThrownGrenade thrown = grenade.AddComponent<NexusThrownGrenade>();
        thrown.Configure(NexusGrenadeType.Frag, team);
    }

    public bool ThrowSelected()
    {
        if (aimCamera == null || SelectedCount <= 0)
        {
            NexusStandoffHUD.ShowBanner("SEM " + SelectedLabel, 0.6f);
            return false;
        }

        switch (selectedType)
        {
            case NexusGrenadeType.Frag: fragCount--; break;
            case NexusGrenadeType.Flash: flashCount--; break;
            case NexusGrenadeType.Smoke: smokeCount--; break;
        }

        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "NEXUS_" + SelectedLabel + "_Grenade";
        grenade.transform.position = aimCamera.transform.position + aimCamera.transform.forward * 0.55f;
        grenade.transform.localScale = Vector3.one * 0.18f;

        Renderer renderer = grenade.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (renderer != null && shader != null)
        {
            Material material = new Material(shader);
            material.color = selectedType == NexusGrenadeType.Frag
                ? new Color(0.18f, 0.22f, 0.17f)
                : selectedType == NexusGrenadeType.Flash
                    ? new Color(0.72f, 0.78f, 0.78f)
                    : new Color(0.34f, 0.39f, 0.42f);
            renderer.material = material;
        }

        Rigidbody body = grenade.AddComponent<Rigidbody>();
        body.mass = 0.35f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.AddForce(aimCamera.transform.forward * throwForce + Vector3.up * 2.2f, ForceMode.VelocityChange);

        NexusThrownGrenade thrown = grenade.AddComponent<NexusThrownGrenade>();
        thrown.Configure(selectedType, NexusTeamMember.ResolveTeam(gameObject));
        NexusNoiseSystem.Emit(transform.position, 8f, transform, "grenade_throw");
        NexusStandoffHUD.ShowBanner(SelectedLabel + " ARREMESSADA", 0.7f);
        return true;
    }
}

public enum NexusGrenadeType
{
    Frag,
    Flash,
    Smoke
}

public sealed class NexusThrownGrenade : MonoBehaviour
{
    private NexusGrenadeType type;
    private int ownerTeam;
    private bool detonated;

    public void Configure(NexusGrenadeType grenadeType, int team)
    {
        type = grenadeType;
        ownerTeam = team;
        StartCoroutine(DetonateAfter(type == NexusGrenadeType.Frag ? 2.5f : 1.65f));
    }

    private IEnumerator DetonateAfter(float fuse)
    {
        yield return new WaitForSeconds(fuse);
        Detonate();
    }

    private void Detonate()
    {
        if (detonated) return;
        detonated = true;

        Vector3 position = transform.position;
        switch (type)
        {
            case NexusGrenadeType.Frag:
                Explode(position);
                NexusStandoffHUD.ShowBanner("FRAG DETONADA", 0.65f);
                break;
            case NexusGrenadeType.Flash:
                Flash(position);
                NexusStandoffHUD.ShowBanner("FLASH!", 0.65f);
                break;
            case NexusGrenadeType.Smoke:
                CreateSmoke(position);
                NexusStandoffHUD.ShowBanner("SMOKE ATIVA", 0.65f);
                break;
        }

        Destroy(gameObject);
    }

    private void Explode(Vector3 position)
    {
        const float radius = 5.5f;
        const int maximumDamage = 100;
        Collider[] hits = Physics.OverlapSphere(position, radius, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        HashSet<FPSDamageable> damaged = new HashSet<FPSDamageable>();

        foreach (Collider hit in hits)
        {
            FPSDamageable target = hit.GetComponentInParent<FPSDamageable>();
            if (target == null || target.health <= 0 || !damaged.Add(target))
                continue;

            int targetTeam = NexusTeamMember.ResolveTeam(target.gameObject);
            if (ownerTeam >= 0 && targetTeam == ownerTeam)
                continue;

            Vector3 targetPoint = hit.ClosestPoint(position);
            Vector3 blastDelta = targetPoint - position;
            float distance = blastDelta.magnitude;
            if (distance > 0.01f && Physics.Raycast(position, blastDelta / distance,
                out RaycastHit obstruction, distance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) &&
                obstruction.collider.GetComponentInParent<FPSDamageable>() != target)
                continue;

            float factor = Mathf.Clamp01(1f - distance / radius);
            int amount = Mathf.Max(1, Mathf.RoundToInt(maximumDamage * factor));
            int healthBefore = target.health;
            target.TakeDamage(amount);
            if (healthBefore > 0 && target.health <= 0 && ownerTeam == 0)
            {
                NexusDeathmatchManager manager = NexusDeathmatchManager.Instance;
                NexusSquadMatchController squad = FindAnyObjectByType<NexusSquadMatchController>();
                if (manager != null && manager.IsRunning)
                    NexusDeathmatchManager.ReportPlayerKill("FRAG", false);
                else if (squad != null && squad.IsActive)
                {
                    NexusMatchEconomy.Instance?.RewardKill();
                    NexusAccountProgression.AddXP(50);
                    NexusStandoffHUD.AddKill("VOCE", "INIMIGO", "FRAG", false);
                }
            }
        }

        CreateBurst(position, radius, new Color(1f, 0.43f, 0.12f, 0.75f), 0.28f);
    }

    private void Flash(Vector3 position)
    {
        const float radius = 10f;
        Collider[] hits = Physics.OverlapSphere(position, radius, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            NexusBotAI bot = hit.GetComponentInParent<NexusBotAI>();
            if (bot == null) continue;

            int targetTeam = NexusTeamMember.ResolveTeam(bot.gameObject);
            if (ownerTeam >= 0 && targetTeam == ownerTeam) continue;

            Vector3 targetPoint = hit.ClosestPoint(position);
            Vector3 flashDelta = targetPoint - position;
            float distance = flashDelta.magnitude;
            if (distance > 0.01f && Physics.Raycast(position, flashDelta / distance,
                out RaycastHit obstruction, distance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) &&
                obstruction.collider.GetComponentInParent<NexusBotAI>() != bot)
                continue;

            float duration = Mathf.Lerp(3.5f, 1.2f, Mathf.Clamp01(distance / radius));
            bot.ApplyFlash(duration);
        }

        // Round 7: flash also blinds the local player who looks at it,
        // including their own grenade (no friendly exemption).
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 toFlash = position - cam.transform.position;
            float dist = toFlash.magnitude;
            if (dist <= radius && dist > 0.01f)
            {
                float facing = Vector3.Dot(cam.transform.forward, toFlash / dist);
                bool blocked = Physics.Raycast(cam.transform.position,
                    toFlash / dist, dist, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);
                if (!blocked && facing > 0.15f)
                {
                    float duration = Mathf.Lerp(3.2f, 0.7f,
                        Mathf.Clamp01(dist / radius)) * Mathf.Clamp01(facing + 0.25f);
                    NexusRound7.FlashPlayer(duration);
                }
            }
        }

        CreateBurst(position, 3.5f, new Color(0.92f, 0.98f, 1f, 0.9f), 0.18f);
    }

    private void CreateSmoke(Vector3 position)
    {
        // 322: nuvem de puffs pequenos e transparentes de verdade;
        // a esfera unica 9x4.5 sem blend virava ovo branco gigante.
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        Material material = null;
        if (shader != null)
        {
            material = new Material(shader);
            Color tint = new Color(0.62f, 0.66f, 0.68f, 0.16f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend"))
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend"))
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
        }
        GameObject cloud = new GameObject("NEXUS_Smoke_Cloud");
        cloud.transform.position = position;
        for (int i = 0; i < 16; i++)
        {
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "NEXUS_Smoke_Puff";
            puff.transform.SetParent(cloud.transform, false);
            float ang = i * 2.39996f;
            float rad = 0.4f + (i % 5) * 0.55f;
            puff.transform.localPosition = new Vector3(
                Mathf.Cos(ang) * rad, 0.7f + (i % 4) * 0.55f,
                Mathf.Sin(ang) * rad);
            float s = 1.5f + (i % 3) * 0.5f;
            puff.transform.localScale = new Vector3(s, s * 0.75f, s);
            Collider col = puff.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer renderer = puff.GetComponent<Renderer>();
            if (renderer != null)
            {
                if (material != null) renderer.sharedMaterial = material;
                renderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
        Destroy(cloud, 9f);
    }

    private static void CreateBurst(Vector3 position, float radius, Color color, float lifetime)
    {
        GameObject burst = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        burst.name = "NEXUS_Grenade_Burst";
        burst.transform.position = position;
        burst.transform.localScale = Vector3.one * 0.25f;
        Collider collider = burst.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = burst.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (renderer != null && shader != null)
        {
            Material material = new Material(shader);
            material.color = color;
            renderer.material = material;
        }
        burst.transform.localScale = Vector3.one * Mathf.Max(0.25f, radius * 0.45f);
        Destroy(burst, lifetime);
    }
}
