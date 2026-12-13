using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class NexusPlayerHealth : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int maxArmor = 100;
    [SerializeField, Range(0f, 1f)] private float armorAbsorption = 0.65f;
    [SerializeField] private float respawnDelay = 4f;
    [SerializeField] private float spawnProtectionDuration = 2f;

    private int currentHealth;
    private int currentArmor;
    private int bonusArmor;
    private CharacterController controller;
    private FPSPlayerController playerController;
    private NexusPlayerNoiseEmitter noiseEmitter;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool isDead;
    private float protectionUntil;
    private float respawnAt;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentArmor => currentArmor;
    public int MaxArmor => maxArmor + bonusArmor;
    public bool HasBonusArmor => bonusArmor > 0;
    public bool IsDead => isDead;
    public bool IsSpawnProtected => Time.time < protectionUntil;
    public float RespawnRemaining => isDead ? Mathf.Max(0f, respawnAt - Time.time) : 0f;

    public event Action<int, int> HealthChanged;
    public event Action<int, int> ArmorChanged;
    public event Action Died;
    public event Action Respawned;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerController = GetComponent<FPSPlayerController>();
        noiseEmitter = GetComponent<NexusPlayerNoiseEmitter>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        currentHealth = maxHealth;
        currentArmor = 0;
        ResolveRespawnPoint();
    }

    /// <summary>Uses a random Bot_Spawn_ marker when available so deathmatch respawns vary.</summary>
    private void ResolveRespawnPoint()
    {
        Transform[] markers = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        System.Collections.Generic.List<Transform> points = new System.Collections.Generic.List<Transform>();
        foreach (Transform marker in markers)
        {
            if (marker != null && marker.name.StartsWith("Bot_Spawn_"))
                points.Add(marker);
        }
        if (points.Count == 0)
            return;

        Transform chosen = points[UnityEngine.Random.Range(0, points.Count)];
        Vector3 position = chosen.position;
        if (Physics.Raycast(position + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            position.y = hit.point.y;

        spawnPosition = position;
        spawnRotation = chosen.rotation;
    }

    public bool AddArmor(int amount)
    {
        if (amount <= 0 || currentArmor >= MaxArmor) return false;
        currentArmor = Mathf.Min(MaxArmor, currentArmor + amount);
        ArmorChanged?.Invoke(currentArmor, MaxArmor);
        return true;
    }

    /// <summary>Round 7: second armor tier, 100 base + 50 bonus (150 cap).</summary>
    public bool AddBonusArmor()
    {
        if (bonusArmor > 0) return false;
        bonusArmor = 50;
        currentArmor = Mathf.Min(MaxArmor, currentArmor + 50);
        ArmorChanged?.Invoke(currentArmor, MaxArmor);
        return true;
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || isDead || IsSpawnProtected) return;

        int healthDamage = amount;
        if (currentArmor > 0)
        {
            int absorbed = Mathf.Min(currentArmor, Mathf.CeilToInt(amount * armorAbsorption));
            currentArmor -= absorbed;
            healthDamage = Mathf.Max(0, amount - absorbed);
            ArmorChanged?.Invoke(currentArmor, maxArmor);
        }

        currentHealth = Mathf.Max(0, currentHealth - healthDamage);
        HealthChanged?.Invoke(currentHealth, maxHealth);
        NexusGameAudio.PlayHurt();
        NexusGameFeel.Shake(0.35f);

        if (currentHealth <= 0)
            StartCoroutine(DeathAndRespawn());
    }

private IEnumerator DeathAndRespawn()
    {
        isDead = true;
        respawnAt = Time.time + respawnDelay;
        Died?.Invoke();
        NexusGameAudio.PlayDeath();
        NexusGameFeel.Shake(0.7f);
        NexusGameFeel.HitStop(0.09f, 0.15f);

        FPSDamageable damageable = GetComponent<FPSDamageable>();
        if (damageable != null) damageable.health = 0;

        if (playerController != null) playerController.enabled = false;
        if (noiseEmitter != null) noiseEmitter.enabled = false;
        if (controller != null) controller.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        ResolveRespawnPoint();
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        currentHealth = maxHealth;
        if (damageable != null) damageable.health = currentHealth;

        if (controller != null) controller.enabled = true;
        if (noiseEmitter != null) noiseEmitter.enabled = true;
        if (playerController != null) playerController.enabled = true;

        protectionUntil = Time.time + spawnProtectionDuration;
        isDead = false;
        HealthChanged?.Invoke(currentHealth, maxHealth);
        Respawned?.Invoke();
    }

}