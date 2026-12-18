using UnityEngine;
using UnityEngine.InputSystem;

public class FPSWeapon : MonoBehaviour
{
    [Header("Weapon")]
    public Camera aimCamera;
    public int magazineSize = 30;
    public int ammo = 30;
    public int reserveAmmo = 90;
    public int damage = 34;
    public float fireRate = 0.12f;
    public float range = 120f;
    public string displayName = "RIFLE";

    [Header("Handling")]
    [SerializeField] private float reloadDuration = 1.45f;
    [SerializeField] private float hipSpread = 0.22f;
    [SerializeField] private float aimSpread = 0.045f;
    [SerializeField] private float movingSpread = 0.18f;
    [SerializeField] private float recoilPitch = 1.15f;
    [SerializeField] private float recoilYaw = 0.28f;
    [SerializeField] private float spreadPerShot = 0.035f;
    [SerializeField] private float maxSpreadBloom = 0.22f;
    [SerializeField] private float spreadRecovery = 0.42f;

    private float nextShot;
    private float reloadUntil;
    private float tracerOffAt;
    private float muzzleOffAt;
    private float weaponKick;
    private float bobPhase;
    private float spreadBloom;
    private float nextDryFireClickAt;
    private bool automatic = true;
    private bool prevFireHeld;
    private float falloffStart = 20f;
    private float falloffEnd = 60f;
    private float minDamageFactor = 0.55f;
    private int burstShots;
    [HideInInspector] public int pelletCount = 1;
    [HideInInspector] public float shotNoise = 58f;
    private float lastShotAt = -10f;

    /// <summary>Per-category handling, set by NexusWeaponSystem on equip.</summary>
    public void ConfigureHandling(bool isAutomatic, float reloadSeconds,
        float hip, float aim, float recoilUp, float recoilSide,
        float falloffFrom, float falloffTo, float minFactor)
    {
        automatic = isAutomatic;
        reloadDuration = Mathf.Clamp(reloadSeconds, 0.35f, 8f);
        hipSpread = Mathf.Clamp(hip, 0f, 8f);
        aimSpread = Mathf.Clamp(aim, 0f, hipSpread);
        recoilPitch = Mathf.Clamp(recoilUp, 0f, 5f);
        recoilYaw = Mathf.Clamp(recoilSide, 0f, 2f);
        falloffStart = Mathf.Max(1f, falloffFrom);
        falloffEnd = Mathf.Max(falloffStart + 1f, falloffTo);
        minDamageFactor = Mathf.Clamp(minFactor, 0.1f, 1f);
        burstShots = 0;
        prevFireHeld = true; // require a fresh trigger press after swapping
    }
    private NexusSquadMatchController cachedSquad;
    private bool reloading;
    private Vector3 restLocalPosition;
    private FPSPlayerController playerController;
    private LineRenderer tracer;
    private Light muzzleLight;
    private Material tracerMaterial;

    public event System.Action ShotFired;
    public event System.Action HitConfirmed;
    public bool IsReloading => reloading;
    public float SpreadBloom => spreadBloom; // 314 crosshair dinamico

    public void ResetShotHandling()
    {
        // A weapon swap should not carry the previous weapon's recoil bloom.
        spreadBloom = 0f;
        weaponKick = 0f;
        transform.localPosition = restLocalPosition;
    }
    public float ReloadRemaining => reloading ? Mathf.Max(0f, reloadUntil - Time.time) : 0f;

private void OnValidate()
{
    magazineSize = Mathf.Clamp(magazineSize, 1, 200);
    ammo = Mathf.Clamp(ammo, 0, magazineSize);
    reserveAmmo = Mathf.Clamp(reserveAmmo, 0, 1000);
    damage = Mathf.Clamp(damage, 1, 250);
    fireRate = Mathf.Clamp(fireRate, 0.055f, 2f);
    range = Mathf.Clamp(range, 5f, 500f);
    reloadDuration = Mathf.Clamp(reloadDuration, 0.35f, 8f);
    hipSpread = Mathf.Clamp(hipSpread, 0f, 8f);
    aimSpread = Mathf.Clamp(aimSpread, 0f, hipSpread);
    movingSpread = Mathf.Clamp(movingSpread, 0f, 8f);
    recoilPitch = Mathf.Clamp(recoilPitch, 0f, 5f);
    recoilYaw = Mathf.Clamp(recoilYaw, 0f, 2f);
    spreadPerShot = Mathf.Clamp(spreadPerShot, 0f, 0.5f);
    maxSpreadBloom = Mathf.Clamp(maxSpreadBloom, 0f, 3f);
    spreadRecovery = Mathf.Clamp(spreadRecovery, 0.05f, 5f);
}

private void Awake()
{
    if (aimCamera == null)
        aimCamera = GetComponentInParent<Camera>();
    if (aimCamera == null)
        aimCamera = Camera.main;

    ResolvePlayerController();

    restLocalPosition = transform.localPosition;
    // Round 8: gun was barely visible in video. Normalise a too
    // low/far authored pose to a mobile-FPS hip pose.
    if (restLocalPosition.y < -0.34f || restLocalPosition.z < 0.18f ||
        restLocalPosition.z > 0.85f || Mathf.Abs(restLocalPosition.x) > 0.45f)
        restLocalPosition = new Vector3(0.21f, -0.19f, 0.42f);
    transform.localPosition = restLocalPosition;
    Renderer[] viewRenderers = GetComponentsInChildren<Renderer>(true);
    for (int i = 0; i < viewRenderers.Length; i++)
    {
        viewRenderers[i].enabled = true;
        viewRenderers[i].shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    if (aimCamera != null && aimCamera.nearClipPlane > 0.08f)
        aimCamera.nearClipPlane = 0.05f;
    magazineSize = Mathf.Max(1, magazineSize);
    ammo = Mathf.Clamp(ammo, 0, magazineSize);
    CreateVisualEffects();
}

private void ResolvePlayerController()
{
    if (playerController != null)
        return;

    if (aimCamera != null)
        playerController = aimCamera.GetComponentInParent<FPSPlayerController>();
    if (playerController == null)
        playerController = GetComponentInParent<FPSPlayerController>();
    if (playerController == null)
        playerController = FindObjectOfType<FPSPlayerController>();
}


    
    private void Update()
    {
        ResolvePlayerController();
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        Touchscreen screen = Touchscreen.current;

        bool reloadPressed = (keyboard != null && keyboard.rKey.wasPressedThisFrame) ||
                             (pad != null && pad.buttonWest.wasPressedThisFrame) ||
                             NexusMobileControls.ReloadPressed(screen);
        if (reloadPressed)
            BeginReload();

        if (reloading && Time.time >= reloadUntil)
        {
            int needed = magazineSize - ammo;
            int loaded = Mathf.Min(needed, reserveAmmo);
            ammo += loaded;
            reserveAmmo -= loaded;
            reloading = false;
            NexusStandoffHUD.ShowBanner("RECARGADO", 0.55f);
            NexusGameAudio.PlayReloadEnd(transform.position);
        }

        bool fireHeld = (mouse != null && mouse.leftButton.isPressed && !Application.isMobilePlatform) ||
                        (pad != null && pad.rightTrigger.ReadValue() > 0.35f) ||
                        NexusMobileControls.FireHeld(screen);

        // Tactical rule: pistol/sniper are semi-automatic, one press per shot.
        bool triggerPressed = automatic ? fireHeld : (fireHeld && !prevFireHeld);
        prevFireHeld = fireHeld;
        if (triggerPressed && !reloading && ammo > 0 && Time.time >= nextShot)
            FireShot();
        else if (fireHeld && !reloading && ammo <= 0 && reserveAmmo <= 0 &&
                 Time.time >= nextDryFireClickAt)
        {
            // Empty click: clear feedback that the magazine and reserve are
            // dry instead of a silent dead trigger.
            nextDryFireClickAt = Time.time + 0.28f;
            NexusGameAudio.PlayEmpty(transform.position);
        }

        if (ammo <= 0 && !reloading)
            BeginReload();

        weaponKick = Mathf.MoveTowards(weaponKick, 0f, 0.48f * Time.deltaTime);
        spreadBloom = Mathf.MoveTowards(spreadBloom, 0f, spreadRecovery * Time.deltaTime);
        CharacterController cc = GetComponentInParent<CharacterController>();
        float speed = cc != null
            ? new Vector2(cc.velocity.x, cc.velocity.z).magnitude : 0f;
        bobPhase += Time.deltaTime * (4f + speed * 1.6f);
        float bobAmp = Mathf.Clamp01(speed / 4f) * 0.012f;
        Vector3 bob = new Vector3(Mathf.Sin(bobPhase) * bobAmp,
            -Mathf.Abs(Mathf.Cos(bobPhase)) * bobAmp, 0f);
        transform.localPosition = restLocalPosition + bob -
            Vector3.forward * weaponKick;

        if (tracer != null && tracer.enabled && Time.time >= tracerOffAt)
            tracer.enabled = false;
        if (muzzleLight != null && muzzleLight.enabled && Time.time >= muzzleOffAt)
            muzzleLight.enabled = false;
    }

    public void BeginReload()
    {
        if (reloading || ammo >= magazineSize || reserveAmmo <= 0)
            return;

        reloading = true;
        reloadUntil = Time.time + reloadDuration;
        NexusNoiseSystem.Emit(transform.position, 5f, transform, "reload");
        NexusStandoffHUD.ShowBanner("RECARREGANDO", reloadDuration);
        NexusGameAudio.PlayReloadStart(transform.position);
    }

    
    private void FireShot()
    {
        ResolvePlayerController();
        if (aimCamera == null)
            return;

        nextShot = Time.time + Mathf.Max(0.055f, fireRate);
        ammo--;
        if (ammo == 5)
            NexusStandoffHUD.ShowBanner("POUCA MUNICAO", 0.8f);
        burstShots = Time.time - lastShotAt <= 0.35f ? burstShots + 1 : 0;
        lastShotAt = Time.time;
        bool silenced = PlayerPrefs.GetInt("NEXUS_SILENCER", 0) == 1;
        NexusNoiseSystem.Emit(transform.position, silenced ? shotNoise * 0.35f : shotNoise, transform, "gunshot");
        ShotFired?.Invoke();
        NexusCompetitive.RegisterShot(false);
        NexusGameAudio.PlayShot(transform.position, silenced ? 0.4f : 0.85f);
        NexusGameFeel.Shake(0.16f);

        bool aiming = playerController != null && playerController.IsAiming;
        float spread = (aiming ? aimSpread : hipSpread) + spreadBloom;
        if (playerController != null && playerController.IsMoving)
        {
            float movementMultiplier = playerController.IsCrouching ? 0.35f :
                (playerController.IsSilentWalking ? 0.6f :
                (playerController.IsSprinting ? 1.5f : 1f));
            spread += movingSpread * movementMultiplier;
        }
        if (playerController != null && !playerController.IsGrounded)
            spread += movingSpread * 2.2f;
        spreadBloom = Mathf.Min(maxSpreadBloom, spreadBloom + spreadPerShot);
        int pellets = Mathf.Clamp(pelletCount, 1, 12);
        for (int pellet = 0; pellet < pellets; pellet++)
        {
            // Deterministic, learnable spray: first shot is centred, then a
            // fixed pattern the player can pull against (no dice roll).
            float patternScale = burstShots == 0 ? 0.15f : 1f;
            float px = Mathf.Sin((burstShots + pellet * 3) * 1.7f) * spread * patternScale;
            float py = Mathf.Cos((burstShots + pellet * 5) * 1.3f) * spread * patternScale;
            Quaternion spreadRotation = Quaternion.Euler(-py, px, 0f);
            Vector3 direction = spreadRotation * aimCamera.transform.forward;
            Vector3 origin = aimCamera.transform.position + direction * 0.28f;
            Vector3 endPoint = origin + direction * range;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                FPSDamageable target = hit.collider.GetComponentInParent<FPSDamageable>();
                bool fleshHit = false;
                if (target != null && target.health > 0)
                {
                    int ownerTeam = NexusTeamMember.ResolveTeam(transform.root.gameObject);
                    int targetTeam = NexusTeamMember.ResolveTeam(target.gameObject);
                    bool friendly = ownerTeam >= 0 && targetTeam == ownerTeam;

                    if (!friendly)
                    {
                        int healthBefore = target.health;
                        bool headshot = hit.point.y >= target.transform.position.y + 1.42f ||
                                        hit.collider.name.ToLowerInvariant().Contains("head");
                        // Body-region damage + distance falloff (tactical TTK):
                        // head x2, torso x1, legs x0.75, fading past falloffStart.
                        float regionFactor = headshot ? 2f :
                            (hit.point.y < target.transform.position.y + 0.75f ? 0.75f : 1f);
                        float falloff = Mathf.Lerp(1f, minDamageFactor,
                            Mathf.InverseLerp(falloffStart, falloffEnd, hit.distance));
                        int appliedDamage = Mathf.Max(1,
                            Mathf.RoundToInt(damage * regionFactor * falloff));
                        target.TakeDamage(appliedDamage);
                        // Round 7: floating damage number + body region.
                        NexusRound7.DamageNumber(hit.point, appliedDamage,
                            headshot ? "CABECA" : (regionFactor < 1f ? "PERNA" : "TORSO"),
                            headshot);

                        if (target.health < healthBefore)
                        {
                            fleshHit = true;
                            HitConfirmed?.Invoke();
                            NexusStandoffHUD.AddKillMarker(headshot);
                            // Audible hit confirmation on every landed shot; the
                            // lethal shot keeps its distinct kill sound below.
                            if (target.health > 0)
                                NexusGameAudio.PlayHitmarker(headshot);
                            NexusGameFeel.Shake(0.05f);

                            if (healthBefore > 0 && target.health <= 0 && targetTeam != ownerTeam)
                            {
                                NexusGameAudio.PlayKill();
                                if (NexusAccountProgression.RegisterKill(headshot))
                                    NexusStandoffHUD.ShowBanner("MISSAO DIARIA COMPLETA +200 XP", 2f);
                                NexusGameFeel.HitStop(0.06f, 0.12f);
                                NexusDeathmatchManager manager = NexusDeathmatchManager.Instance;
                                if (cachedSquad == null)
                                    cachedSquad = FindObjectOfType<NexusSquadMatchController>();
                                NexusSquadMatchController squad = cachedSquad;
                                if (manager != null && manager.IsRunning)
                                    NexusDeathmatchManager.ReportPlayerKill(displayName, headshot);
                                else if (squad != null && squad.IsActive)
                                {
                                    NexusMatchEconomy.Instance?.RewardKill();
                                    NexusAccountProgression.AddXP(50);
                                    NexusStandoffHUD.AddKill("VOCE", "INIMIGO", displayName, headshot);
                                    NexusStandoffHUD.AddKillMarker(headshot);
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Round 7 wallbang: one thin wall, 45% damage through it.
                    Vector3 wbEnd;
                    if (TryWallbang(origin, direction, hit, out wbEnd))
                    {
                        fleshHit = true;
                        endPoint = wbEnd;
                    }
                }
                CreateImpact(hit, fleshHit);
            }

            ShowTracer(origin, endPoint);
        }
        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            muzzleOffAt = Time.time + 0.035f;
        }

        if (playerController != null)
        {
            float aimMultiplier = aiming ? 0.72f : 1f;
            // Learnable spray pattern instead of pure randomness: vertical
            // climb grows through the burst, horizontal sway follows a
            // fixed curve the player can pull against.
            float burstFactor = 1f + Mathf.Min(burstShots, 14) * 0.055f;
            float sway = Mathf.Sin(burstShots * 0.85f) * recoilYaw;
            playerController.ApplyWeaponRecoil(
                recoilPitch * aimMultiplier * burstFactor,
                sway * aimMultiplier);
        }

        weaponKick = 0.065f;
    }

    /// <summary>
    /// Round 7: bullet penetrates a single thin obstacle (cover/crate/wall
    /// edge up to ~2m of material) and hits the first enemy behind it with
    /// 45% damage. Thick geometry still blocks fully.
    /// </summary>
    private bool TryWallbang(Vector3 origin, Vector3 direction,
        RaycastHit wallHit, out Vector3 endPoint)
    {
        endPoint = wallHit.point;
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        int ownerTeam = NexusTeamMember.ResolveTeam(transform.root.gameObject);
        int blockers = 0;
        for (int i = 0; i < hits.Length; i++)
        {
            FPSDamageable target = hits[i].collider.GetComponentInParent<FPSDamageable>();
            if (target == null)
            {
                blockers++;
                if (blockers > 1) return false;
                continue;
            }
            if (target.health <= 0) continue;
            int targetTeam = NexusTeamMember.ResolveTeam(target.gameObject);
            if (blockers == 0 || (ownerTeam >= 0 && targetTeam == ownerTeam))
                return false;
            if (hits[i].distance - wallHit.distance > 2.2f)
                return false;
            bool headshot = hits[i].point.y >= target.transform.position.y + 1.42f;
            float regionFactor = headshot ? 2f :
                (hits[i].point.y < target.transform.position.y + 0.75f ? 0.75f : 1f);
            int applied = Mathf.Max(1,
                Mathf.RoundToInt(damage * regionFactor * 0.45f));
            int healthBefore = target.health;
            target.TakeDamage(applied);
            if (target.health >= healthBefore) return false;
            endPoint = hits[i].point;
            NexusRound7.DamageNumber(hits[i].point, applied,
                headshot ? "CABECA" : (regionFactor < 1f ? "PERNA" : "TORSO"),
                headshot, true);
            HitConfirmed?.Invoke();
            NexusStandoffHUD.AddKillMarker(headshot);
            if (target.health > 0)
                NexusGameAudio.PlayHitmarker(headshot);
            if (healthBefore > 0 && target.health <= 0)
            {
                NexusGameAudio.PlayKill();
                NexusAccountProgression.RegisterKill(headshot);
                NexusDeathmatchManager manager = NexusDeathmatchManager.Instance;
                if (cachedSquad == null)
                    cachedSquad = FindObjectOfType<NexusSquadMatchController>();
                if (manager != null && manager.IsRunning)
                    NexusDeathmatchManager.ReportPlayerKill(displayName, headshot);
                else if (cachedSquad != null && cachedSquad.IsActive)
                {
                    NexusMatchEconomy.Instance?.RewardKill();
                    NexusAccountProgression.AddXP(50);
                    NexusStandoffHUD.AddKill("VOCE", "INIMIGO", displayName, headshot);
                }
            }
            return true;
        }
        return false;
    }

    private void CreateVisualEffects()
    {
        GameObject tracerObject = new GameObject("NEXUS_BulletTracer");
        tracerObject.transform.SetParent(transform, false);
        tracer = tracerObject.AddComponent<LineRenderer>();
        tracer.useWorldSpace = true;
        tracer.positionCount = 2;
        tracer.startWidth = 0.025f;
        tracer.endWidth = 0.006f;
        tracer.numCapVertices = 2;
        tracer.enabled = false;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null)
        {
            tracerMaterial = new Material(shader);
            tracerMaterial.color = new Color(1f, 0.82f, 0.34f, 0.9f);
            tracer.material = tracerMaterial;
        }

        GameObject flashObject = new GameObject("NEXUS_MuzzleFlashLight");
        flashObject.transform.SetParent(transform, false);
        flashObject.transform.localPosition = new Vector3(0.05f, 0.035f, 0.72f);
        muzzleLight = flashObject.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.color = new Color(1f, 0.68f, 0.28f);
        muzzleLight.intensity = 2.4f;
        muzzleLight.range = 2.1f;
        muzzleLight.enabled = false;
    }

    private void ShowTracer(Vector3 start, Vector3 end)
    {
        if (tracer == null)
            return;

        tracer.SetPosition(0, start);
        tracer.SetPosition(1, end);
        tracer.enabled = true;
        tracerOffAt = Time.time + 0.045f;
    }

    private static void CreateImpact(RaycastHit hit, bool flesh)
    {
        NexusImpactFx.Spawn(hit.point, hit.normal);
        if (flesh)
            NexusGameAudio.PlayFlesh(hit.point);
        else
            NexusGameAudio.PlayImpact(hit.point);
    }

    private void OnDestroy()
    {
        if (tracerMaterial != null)
            Destroy(tracerMaterial);
    }
}
