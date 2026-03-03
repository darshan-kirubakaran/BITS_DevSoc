using UnityEngine;

public class HealOrb : MonoBehaviour
{
    public int healAmount = 30;

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleTrigger(other.gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        HandleTrigger(other.gameObject);
    }

    void HandleTrigger(GameObject other)
    {
        if (other == null) return;
        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null) return;

        var health = player.GetComponent<Health>();
        if (health != null)
        {
            health.Heal(healAmount);
        }

        Destroy(gameObject);
    }
}
