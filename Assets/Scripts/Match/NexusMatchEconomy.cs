using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NexusMatchEconomy : MonoBehaviour
{
    public static NexusMatchEconomy Instance { get; private set; }

    [SerializeField] private int startingCredits = 800;
    [SerializeField] private int creditsPerKill = 300;
    [SerializeField] private int armorCost = 650;
    [SerializeField] private int ammoCost = 250;
    [SerializeField] private int rifleCost = 500;
    [SerializeField] private int sniperCost = 1200;
    [SerializeField] private int smgCost = 700;
    [SerializeField] private int shotgunCost = 900;
    [SerializeField] private int fragCost = 300;
    [SerializeField] private int flashCost = 200;
    [SerializeField] private int smokeCost = 300;
    [SerializeField] private int lossBonus = 500;
    [SerializeField] private int winBonus = 800;

    private int credits;
    private int lastResultBonus;

    public int Credits => credits;
    public event Action<int> CreditsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        credits = startingCredits;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ResetForMatch()
    {
        credits = startingCredits;
        CreditsChanged?.Invoke(credits);
    }

    /// <summary>Grants a loss bonus so the next round stays playable (CS-style anti-snowball).</summary>
    public void ApplyRoundResult(bool won)
    {
        lastResultBonus = won ? winBonus : lossBonus;
        AddCredits(lastResultBonus);
    }

    public int LastResultBonus => lastResultBonus;

    public void AddCredits(int amount)
    {
        if (amount <= 0) return;
        credits = Mathf.Min(99999, credits + amount);
        CreditsChanged?.Invoke(credits);
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || credits < amount) return false;
        credits -= amount;
        CreditsChanged?.Invoke(credits);
        return true;
    }

    public void RewardKill()
    {
        AddCredits(creditsPerKill);
    }

    public void AwardMatchResult(bool won)
    {
        AddCredits(won ? 3250 : 1400);
    }

    public bool PurchaseArmor()
    {
        NexusPlayerHealth health = FindAnyObjectByType<NexusPlayerHealth>();
        if (health == null) return false;
        // Round 7: tier 1 fills to 100 ($650), tier 2 adds +50 bonus ($400).
        if (health.CurrentArmor < 100)
        {
            if (!TrySpend(armorCost)) return false;
            health.AddArmor(100);
            return true;
        }
        if (!health.HasBonusArmor)
        {
            if (!TrySpend(400)) return false;
            return health.AddBonusArmor();
        }
        if (health.CurrentArmor >= health.MaxArmor || !TrySpend(armorCost))
            return false;
        health.AddArmor(health.MaxArmor);
        return true;
    }

    public bool PurchaseAmmo()
    {
        FPSWeapon weapon = FindAnyObjectByType<FPSWeapon>();
        if (weapon == null || !weapon.enabled || weapon.reserveAmmo >= 180 || !TrySpend(ammoCost))
            return false;

        weapon.reserveAmmo = Mathf.Min(180, weapon.reserveAmmo + weapon.magazineSize * 2);
        return true;
    }

    /// <summary>Buys and instantly equips a weapon. Slots: 0 rifle, 2 sniper, 4 SMG, 5 shotgun.</summary>
    public bool PurchaseWeapon(int slot)
    {
        NexusWeaponSystem system = FindAnyObjectByType<NexusWeaponSystem>();
        if (system == null)
            return false;

        int cost = slot == 0 ? rifleCost : slot == 2 ? sniperCost :
            slot == 4 ? smgCost : slot == 5 ? shotgunCost : -1;
        if (cost < 0 || !system.CanEquipSlot(slot) || !TrySpend(cost))
            return false;

        system.EquipBoughtWeapon(slot);
        return true;
    }

    public bool PurchaseGrenade(NexusGrenadeType type)
    {
        NexusGrenadeSystem grenades = FindAnyObjectByType<NexusGrenadeSystem>();
        if (grenades == null) return false;
        if (type != NexusGrenadeType.Frag && type != NexusGrenadeType.Flash &&
            type != NexusGrenadeType.Smoke)
            return false;
        if (grenades.GetCount(type) >= 3)
            return false;

        int cost = type == NexusGrenadeType.Frag ? fragCost :
            type == NexusGrenadeType.Flash ? flashCost : smokeCost;
        if (!TrySpend(cost)) return false;
        if (grenades.AddGrenade(type, 1)) return true;

        // Keep the economy atomic if inventory validation ever rejects the item.
        AddCredits(cost);
        return false;
    }
}
