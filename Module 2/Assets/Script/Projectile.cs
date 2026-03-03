using UnityEngine;

public class Projectile : MonoBehaviour
{
    public bool isPlayerBullet = false;
    public int damage = 10;
    public BulletColor bulletColor = BulletColor.Red;

    [SerializeField] string obstacleTag = "obstical";
    bool hasBounced = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleCollision(other.gameObject);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision(collision.gameObject);
    }

    void HandleCollision(GameObject other)
    {
        if (other == null) return;

        if (other.CompareTag("orb"))
        {
            if (isPlayerBullet)
            {
                var orb = other.GetComponent<Orb>() ?? other.GetComponentInParent<Orb>();
                if (orb != null)
                {
                    var ps = FindObjectOfType<PlayerShooting>();
                    if (ps != null)
                        ps.changeColor(orb.OrbColor);

                    Destroy(orb.gameObject);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        if (other.CompareTag(obstacleTag))
        {
            Destroy(gameObject);
            return;
        }

        var health = other.GetComponent<Health>();
        if (health == null)
            health = other.GetComponentInParent<Health>();

        if (health == null)
            return;

        var enemy = other.GetComponentInParent<EnemyController>();
        var player = other.GetComponentInParent<PlayerMovement>();

        bool targetIsEnemy = enemy != null;
        bool targetIsPlayer = player != null;

        if (isPlayerBullet && targetIsEnemy)
        {
            if (enemy.EnemyColor == bulletColor)
            {
                health.TakeDamage(damage);
                Destroy(gameObject);
            }
            else
            {
                OnColorMismatch(other);
            }
        }
        else if (!isPlayerBullet && targetIsPlayer)
        {
            health.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    void OnColorMismatch(GameObject target)
    {
        if (hasBounced)
        {
            Destroy(gameObject);
            return;
        }

        var rb = GetComponent<Rigidbody2D>();
        Vector2 incoming = Vector2.zero;
        if (rb != null)
            incoming = rb.linearVelocity;
        else
        {
            incoming = transform.up * 5f;
        }

        Vector2 reflected = -incoming;

        if (rb != null)
        {
            rb.linearVelocity = reflected;
        }
        else
        {
            transform.rotation = Quaternion.Euler(0f, 0f, transform.rotation.eulerAngles.z + 180f);
        }

        isPlayerBullet = false;
        hasBounced = true;

        try
        {
            var dir = reflected.normalized;
            transform.position = (Vector3)transform.position + (Vector3)(dir * 0.15f);

            var projCol = GetComponent<Collider2D>();
            var targetCol = target.GetComponent<Collider2D>() ?? target.GetComponentInParent<Collider2D>();
            if (projCol != null && targetCol != null)
            {
                Physics2D.IgnoreCollision(projCol, targetCol, true);
                StartCoroutine(ReenableCollision(projCol, targetCol, 0.15f));
            }
        }
        catch
        {
            
        }
    }

    System.Collections.IEnumerator ReenableCollision(Collider2D a, Collider2D b, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (a != null && b != null)
            Physics2D.IgnoreCollision(a, b, false);
    }
}
