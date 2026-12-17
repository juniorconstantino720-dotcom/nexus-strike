using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Short-range knife attack used by the fourth loadout slot.</summary>
[DisallowMultipleComponent]
public sealed class NexusMeleeWeapon : MonoBehaviour
{
    public Camera aimCamera;
    public int damage = 55;
    public float range = 2.2f;
    public float cooldown = 0.55f;

    private float nextAttack;
    private Vector3 restPosition;
    private float lungeUntil;

    private void Awake()
    {
        if (aimCamera == null) aimCamera = GetComponentInParent<Camera>();
        if (aimCamera == null) aimCamera = Camera.main;
        restPosition = transform.localPosition;
    }

    private void OnDisable()
    {
        // 309: sem isto o lunge deixava o viewmodel deslocado e a
        // proxima arma entrava com salto (piscada na troca).
        transform.localPosition = restPosition;
        lungeUntil = 0f;
    }

    private void Update()
    {
        transform.localPosition = Vector3.Lerp(transform.localPosition,
            Time.time < lungeUntil ? restPosition + Vector3.forward * 0.22f : restPosition,
            18f * Time.deltaTime);

        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        Touchscreen screen = Touchscreen.current;
        bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame && !Application.isMobilePlatform) ||
                       (pad != null && pad.rightTrigger.ReadValue() > 0.5f) ||
                       NexusMobileControls.FireHeld(screen);
        if (pressed && Time.time >= nextAttack)
            Attack();
    }

    public void Attack()
    {
        if (aimCamera == null || Time.time < nextAttack) return;
        nextAttack = Time.time + Mathf.Max(0.2f, cooldown);
        lungeUntil = Time.time + 0.12f;
        NexusNoiseSystem.Emit(transform.position, 2f, transform, "knife");
        NexusGameAudio.PlayEmpty(transform.position); // whoosh do swing

        Vector3 origin = aimCamera.transform.position;
        Vector3 direction = aimCamera.transform.forward;
        if (!Physics.Raycast(origin, direction, out RaycastHit hit, range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        FPSDamageable target = hit.collider.GetComponentInParent<FPSDamageable>();
        if (target == null || target.health <= 0) return;

        int ownerTeam = NexusTeamMember.ResolveTeam(transform.root.gameObject);
        int targetTeam = NexusTeamMember.ResolveTeam(target.gameObject);
        if (ownerTeam >= 0 && targetTeam == ownerTeam) return;

        int before = target.health;
        // Backstab: pelas costas dobra o dano (padrao FPS tatico).
        bool backstab = Vector3.Dot(target.transform.forward, direction) > 0.45f;
        target.TakeDamage(backstab ? damage * 2 : damage);
        if (target.health < before)
        {
            NexusImpactFx.Spawn(hit.point, hit.normal);
            NexusGameAudio.PlayFlesh(hit.point);
            NexusGameFeel.Shake(0.12f);
            NexusGameAudio.PlayHitmarker(backstab);
            if (Application.isMobilePlatform)
            NexusStandoffHUD.AddKillMarker(false);
            if (before > 0 && target.health <= 0)
            {
                NexusDeathmatchManager manager = NexusDeathmatchManager.Instance;
                NexusSquadMatchController squad = FindAnyObjectByType<NexusSquadMatchController>();
                if (manager != null && manager.IsRunning)
                    NexusDeathmatchManager.ReportPlayerKill("FACA", false);
                else if (squad != null && squad.IsActive)
                {
                    NexusMatchEconomy.Instance?.RewardKill();
                    NexusAccountProgression.AddXP(50);
                    NexusStandoffHUD.AddKill("VOCE", "INIMIGO", "FACA", false);
                }
            }
        }
    }
}
