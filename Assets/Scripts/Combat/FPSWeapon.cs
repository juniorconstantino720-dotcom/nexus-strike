using UnityEngine;
using UnityEngine.InputSystem;

public class FPSWeapon : MonoBehaviour
{
    public Camera aimCamera;
    public int magazineSize = 30;
    public int ammo = 30;
    public int damage = 34;
    public float fireRate = 0.12f;
    public float range = 100f;
    private float nextShot;
    private float reloadUntil;
    private bool reloading;

    public event System.Action ShotFired;
    public event System.Action HitConfirmed;
    public string displayName = "RIFLE";

    void Awake()
    {
        if (aimCamera == null) aimCamera = GetComponentInParent<Camera>();
        if (aimCamera == null) aimCamera = Camera.main;
        ammo = magazineSize;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        bool reload = (keyboard != null && keyboard.rKey.wasPressedThisFrame) ||
                      (pad != null && pad.buttonWest.wasPressedThisFrame) ||
                      (Touchscreen.current != null && TouchReloadPressed(Touchscreen.current));
        if (reload && !reloading && ammo < magazineSize)
        {
            reloading = true;
            NexusNoiseSystem.Emit(transform.position, 5f, transform, "reload");
            reloadUntil = Time.time + 1.35f;
        }
        if (reloading && Time.time >= reloadUntil)
        {
            ammo = magazineSize;
            reloading = false;
        }

        bool fire = (mouse != null && mouse.leftButton.isPressed) ||
                    (pad != null && pad.rightTrigger.ReadValue() > 0.35f) ||
                    (Touchscreen.current != null && TouchFireHeld(Touchscreen.current));
        if (fire && !reloading && ammo > 0 && Time.time >= nextShot)
        {
            nextShot = Time.time + fireRate;
            ammo--;
            NexusNoiseSystem.Emit(transform.position, 58f, transform, "gunshot");
            ShotFired?.Invoke();
            if (aimCamera != null && Physics.Raycast(aimCamera.transform.position, aimCamera.transform.forward, out RaycastHit hit, range))
            {
                FPSDamageable target = hit.collider.GetComponentInParent<FPSDamageable>();
                if (target != null)
                {
                    bool headshot = hit.point.y >= target.transform.position.y + 1.35f ||
                                    hit.collider.name.ToLower().Contains("head");
                    int applied = headshot ? damage * 2 : damage;
                    target.TakeDamage(applied);
                    HitConfirmed?.Invoke();
                    NexusStandoffHUD.AddKillMarker(headshot);
                    if (target.health <= 0)
                        NexusDeathmatchManager.ReportPlayerKill(displayName, headshot);
                }
            }
        }
    }

    bool TouchFireHeld(Touchscreen screen)
    {
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed) continue;
            Vector2 p = touch.position.ReadValue();
            if (p.x > Screen.width * 0.76f && p.y > Screen.height * 0.32f && p.y < Screen.height * 0.72f)
                return true;
        }
        return false;
    }

    bool TouchReloadPressed(Touchscreen screen)
    {
        foreach (var touch in screen.touches)
        {
            if (!touch.press.wasPressedThisFrame) continue;
            Vector2 p = touch.position.ReadValue();
            if (p.x > Screen.width * 0.78f && p.y > Screen.height * 0.78f) return true;
        }
        return false;
    }
}