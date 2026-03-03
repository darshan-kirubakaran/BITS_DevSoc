using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] int maxHealth = 100;
    [SerializeField] int currentHealth = 0;
    [SerializeField] bool destroyOnZero = true;

    void Awake()
    {
        if (currentHealth <= 0)
            currentHealth = maxHealth;
    }

    void Start()
    {
        var player = GetComponent<PlayerMovement>();
        if (player != null)
        {
            var hb = FindObjectOfType<HealthBar>();
            if (hb != null)
            {
                hb.SetMExHealth(maxHealth);
                hb.SetHealth(currentHealth);
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0)
            return;

        currentHealth -= amount;

        var player = GetComponent<PlayerMovement>();
        if (player != null)
        {
            var hb = FindObjectOfType<HealthBar>();
            if (hb != null)
                hb.SetHealth(currentHealth);
        }

        if (currentHealth <= 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (amount <= 0)
            return;

        currentHealth += amount;
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        var player = GetComponent<PlayerMovement>();
        if (player != null)
        {
            var hb = FindObjectOfType<HealthBar>();
            if (hb != null)
                hb.SetHealth(currentHealth);
        }
    }

    void Die()
    {
        var player = GetComponent<PlayerMovement>();
        if (player != null)
        {
            var ui = FindObjectOfType<UIManager>();
            if (ui != null)
                ui.ShowEnd();
        }

        if (destroyOnZero)
            Destroy(gameObject);
    }

    public int GetCurrentHealth() => currentHealth;
    public int GetMaxHealth() => maxHealth;
}
