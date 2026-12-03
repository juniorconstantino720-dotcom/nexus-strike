using System.Collections.Generic;
using UnityEngine;

public class FPSDamageable : MonoBehaviour
{
    // Active combatants are registered once instead of being rediscovered with
    // FindObjectsByType every time each bot searches for a target.
    private static readonly HashSet<FPSDamageable> activeInstances = new HashSet<FPSDamageable>();
    public static IEnumerable<FPSDamageable> ActiveInstances => activeInstances;

    public int health = 100;

    private void OnEnable()
    {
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

    public event System.Action<int> Damaged;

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
