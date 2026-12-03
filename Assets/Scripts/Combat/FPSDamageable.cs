using System.Collections.Generic;
using UnityEngine;

public class FPSDamageable : MonoBehaviour
{
    // Shared registry avoids a full-scene FindObjectsByType scan from every bot.
    // Entries are present only while the damageable component is active.
    private static readonly List<FPSDamageable> activeInstances = new List<FPSDamageable>(128);
    public static IReadOnlyList<FPSDamageable> ActiveInstances => activeInstances;

    public int health = 100;

    public event System.Action<int> Damaged;

    private void OnEnable()
    {
        if (!activeInstances.Contains(this))
            activeInstances.Add(this);
    }

    private void OnDisable()
    {
        activeInstances.Remove(this);
    }

    private void OnDestroy()
    {
        activeInstances.Remove(this);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || !gameObject.activeInHierarchy) return;

        Damaged?.Invoke(amount);

        NexusPlayerHealth playerHealth = GetComponent<NexusPlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(amount);
            health = playerHealth.CurrentHealth;
            return;
        }

        health = Mathf.Max(0, health - amount);
        if (health <= 0)
            gameObject.SetActive(false);
    }
}
