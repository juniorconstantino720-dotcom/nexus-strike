using UnityEngine;

public class FPSDamageable : MonoBehaviour
{
    public int health = 100;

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
