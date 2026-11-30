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
    private CharacterController controller;
    private FPSPlayerController playerController;
    private NexusPlayerNoiseEmitter noiseEmitter;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool isDead;
    private float protectionUntil;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentArmor => currentArmor;
    public int MaxArmor => maxArmor;
    public bool IsDead => isDead;
    public bool IsSpawnProtected => Time.time < protectionUntil;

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
    }

    public bool AddArmor(int amount)
    {
        if (amount <= 0 || currentArmor >= maxArmor) return false;
        currentArmor = Mathf.Min(maxArmor, currentArmor + amount);
        ArmorChanged?.Invoke(currentArmor, maxArmor);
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

        if (currentHealth <= 0)
            StartCoroutine(DeathAndRespawn());
    }

private IEnumerator DeathAndRespawn()
    {
        isDead = true;
        Died?.Invoke();

        if (playerController != null) playerController.enabled = false;
        if (noiseEmitter != null) noiseEmitter.enabled = false;
        if (controller != null) controller.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        currentHealth = maxHealth;
        FPSDamageable damageable = GetComponent<FPSDamageable>();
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