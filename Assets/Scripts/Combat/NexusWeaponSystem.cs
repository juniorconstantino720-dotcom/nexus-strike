using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three weapon slots with distinct damage, cadence, range, magazine size and first-person
/// models. Supports keyboard, gamepad and the mobile weapon-switch touch control.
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

    [SerializeField] private Profile[] profiles = new Profile[3]
    {
        new Profile { name = "AKM", damage = 34, magazine = 30, fireRate = 0.11f, range = 120f, noise = 58f },
        new Profile { name = "AKM AUTO", damage = 22, magazine = 40, fireRate = 0.075f, range = 70f, noise = 42f },
        new Profile { name = "PISTOL 2", damage = 40, magazine = 15, fireRate = 0.22f, range = 60f, noise = 36f }
    };

    private FPSWeapon weapon;
    private GameObject akmVisual;
    private GameObject pistolVisual;
    private int index;
    private float nextSwitch;

    public string CurrentName => profiles != null && profiles.Length > 0
        ? profiles[Mathf.Clamp(index, 0, profiles.Length - 1)].name
        : "RIFLE";

    private void Awake()
    {
        weapon = GetComponent<FPSWeapon>();
        if (weapon == null)
            weapon = FindObjectOfType<FPSWeapon>();

        akmVisual = FindChild(transform, "NEXUS_Weapon_AKM");
        pistolVisual = FindChild(transform, "NEXUS_Weapon_Pistol");
        Apply(0);
    }

    private static GameObject FindChild(Transform root, string targetName)
    {
        if (root == null)
            return null;

        foreach (Transform child in root)
        {
            if (child.name == targetName)
                return child.gameObject;

            GameObject nested = FindChild(child, targetName);
            if (nested != null)
                return nested;
        }

        return null;
    }

    private void Update()
    {
        if (profiles == null || profiles.Length == 0)
            return;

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

        if (NexusMobileControls.SwitchWeaponPressed(screen))
            wanted = (index + 1) % profiles.Length;

        if (wanted >= 0 && wanted < profiles.Length && wanted != index && Time.time >= nextSwitch)
            Apply(wanted);
    }

    public void NextWeapon()
    {
        if (profiles != null && profiles.Length > 1 && Time.time >= nextSwitch)
            Apply((index + 1) % profiles.Length);
    }

    private void Apply(int i)
    {
        if (profiles == null || profiles.Length == 0 || weapon == null)
            return;

        index = Mathf.Clamp(i, 0, profiles.Length - 1);
        if (akmVisual != null)
            akmVisual.SetActive(index != 2);
        if (pistolVisual != null)
            pistolVisual.SetActive(index == 2);

        Profile profile = profiles[index];
        weapon.displayName = profile.name;
        weapon.damage = profile.damage;
        weapon.magazineSize = Mathf.Max(1, profile.magazine);
        weapon.ammo = Mathf.Clamp(weapon.ammo, 0, weapon.magazineSize);
        weapon.fireRate = profile.fireRate;
        weapon.range = profile.range;
        nextSwitch = Time.time + 0.25f;
        NexusStandoffHUD.ShowBanner(profile.name, 0.7f);
    }
}
