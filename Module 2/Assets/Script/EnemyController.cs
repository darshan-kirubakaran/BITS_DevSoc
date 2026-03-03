using UnityEngine;

public enum EnemyType
{
    Melee,
    Ranged
}

public class EnemyController : MonoBehaviour
{
    [SerializeField] EnemyType enemyType = EnemyType.Melee;

    [Header("Target")]
    [SerializeField] Transform playerTarget;

    [Header("Movement")]
    [SerializeField] float speed = 3f;

    [Header("Avoidance")]
    [SerializeField] float separationRadius = 0.8f;
    [SerializeField] float separationStrength = 0.6f;

    [Header("Behavior")]
    [SerializeField] float targetOffsetRadius = 1.2f;
    [SerializeField] float offsetChangeInterval = 1.5f;

    [Header("Spawn")]
    [SerializeField] Vector3 initialScale = new Vector3(1f, 1f, 1f);

    [Header("Melee")]
    [SerializeField] float attackRange = 1.2f;
    [SerializeField] float meleeKnockback = 6f;
    [SerializeField] int meleeDamage = 18;
    [SerializeField] float meleeAttackCooldown = 1.0f;

    [Header("Ranged")]
    [SerializeField] float shootRange = 8f;
    [SerializeField] float projectileSpeed = 10f;
    [SerializeField] Transform firePoint;
    [SerializeField] GameObject projectilePrefab;
    [SerializeField] int projectileDamage = 10;
    [SerializeField] GameObject gunObject;

    [Header("Shooting")]
    [SerializeField] float fireCooldown = 1f;
    [SerializeField] float fireCooldownJitter = 0.5f;

    [Header("Enemy Color (affects enemy and its bullets)")]
    [SerializeField] BulletColor enemyColor = BulletColor.Red;

    public BulletColor EnemyColor => enemyColor;

    float nextFireTime = 0f;
    Vector2 targetOffset = Vector2.zero;
    float nextOffsetChangeTime = 0f;
    Rigidbody2D rb2d;
    float lastMeleeAttackTime = -999f;

    static readonly Color[] BulletColorValues =
    {
        new Color(1f, 0f, 0f, 1f), // Red
        new Color(0f, 0f, 1f, 1f), // Blue
        new Color(0f, 1f, 0f, 1f)  // Green
    };


    void Start()
    {
        if (playerTarget == null)
        {
            var p = FindObjectOfType<PlayerMovement>();
            if (p != null)
                playerTarget = p.transform;
        }

        transform.localScale = initialScale;

        ApplyColorToObject(gameObject, BulletColorValues[(int)enemyColor]);

        nextFireTime = Time.time + Random.Range(0f, fireCooldown);

        rb2d = GetComponent<Rigidbody2D>();

        nextOffsetChangeTime = Time.time + Random.Range(0f, offsetChangeInterval);
        PickNewOffset();

        UpdateGunVisibility();
    }

    public void Initialize(BulletColor color, EnemyType type)
    {
        enemyColor = color;
        enemyType = type;

        ApplyColorToObject(gameObject, BulletColorValues[(int)enemyColor]);

        nextFireTime = Time.time + Random.Range(0f, fireCooldown);

        nextOffsetChangeTime = Time.time + Random.Range(0f, offsetChangeInterval);
        PickNewOffset();

        UpdateGunVisibility();
    }

    void UpdateGunVisibility()
    {
        if (gunObject != null)
            gunObject.SetActive(enemyType == EnemyType.Ranged);
    }

    public void SetGunObject(GameObject g)
    {
        gunObject = g;
        UpdateGunVisibility();
    }

    void PickNewOffset()
    {
        var ang = Random.value * Mathf.PI * 2f;
        var r = Random.value * targetOffsetRadius;
        targetOffset = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
    }

    void Update()
    {
        if (playerTarget == null)
            return;

        Vector3 toPlayer = playerTarget.position - transform.position;
        float dist = toPlayer.magnitude;

        if (Time.time >= nextOffsetChangeTime)
        {
            PickNewOffset();
            nextOffsetChangeTime = Time.time + Random.Range(0.8f * offsetChangeInterval, 1.2f * offsetChangeInterval);
        }

        Vector2 separation = Vector2.zero;
        var hits = Physics2D.OverlapCircleAll(transform.position, separationRadius);
        foreach (var h in hits)
        {
            if (h == null) continue;
            if (h.gameObject == gameObject) continue;
            var other = h.GetComponentInParent<EnemyController>();
            if (other == null) continue;
            Vector2 diff = (Vector2)transform.position - (Vector2)h.transform.position;
            float d = diff.magnitude;
            if (d > 0.0001f)
                separation += diff.normalized / d;
        }
        if (separation.sqrMagnitude > 0.0001f)
            separation = separation.normalized * separationStrength;

        Vector2 desiredTarget = (Vector2)playerTarget.position + targetOffset;

        if (enemyType == EnemyType.Melee)
        {
            if (dist > attackRange)
            {
                Vector2 moveTarget = desiredTarget + separation;
                if (rb2d != null)
                {
                    Vector2 newPos = Vector2.MoveTowards(rb2d.position, moveTarget, speed * Time.deltaTime);
                    rb2d.MovePosition(newPos);
                }
                else
                {
                    transform.position = Vector3.MoveTowards(transform.position, (Vector3)moveTarget, speed * Time.deltaTime);
                }
            }
            else
            {
                Attack();
            }
        }
        else
        {
            if (dist > shootRange)
            {
                Vector2 moveTarget = desiredTarget + separation;
                if (rb2d != null)
                {
                    Vector2 newPos = Vector2.MoveTowards(rb2d.position, moveTarget, speed * Time.deltaTime);
                    rb2d.MovePosition(newPos);
                }
                else
                {
                    transform.position = Vector3.MoveTowards(transform.position, (Vector3)moveTarget, speed * Time.deltaTime);
                }
            }
            else
            {
                if (Time.time >= nextFireTime)
                {
                    Shoot();
                    float jitter = Random.Range(-fireCooldownJitter, fireCooldownJitter);
                    nextFireTime = Time.time + Mathf.Max(0.05f, fireCooldown + jitter);
                }
            }
        }

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    void Attack()
    {
        if (Time.time < lastMeleeAttackTime + meleeAttackCooldown)
            return;
        Transform targetTransform = playerTarget;
        if (targetTransform == null)
        {
            var p = FindObjectOfType<PlayerMovement>();
            if (p != null)
                targetTransform = p.transform;
        }

        if (targetTransform == null)
            return;

        var health = targetTransform.GetComponent<Health>();
        if (health != null)
        {
            health.TakeDamage(meleeDamage);

            var prb = targetTransform.GetComponent<Rigidbody2D>();
            if (prb != null && meleeKnockback > 0f)
            {
                Vector2 dir = ((Vector2)targetTransform.position - (Vector2)transform.position).normalized;
                prb.AddForce(dir * meleeKnockback, ForceMode2D.Impulse);
            }

            lastMeleeAttackTime = Time.time;
        }
    }

    void Shoot()
    {
        var proj = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);

        var rb2d = proj.GetComponent<Rigidbody2D>();
        if (rb2d != null)
        {
            rb2d.linearVelocity = firePoint.up * projectileSpeed;
        }

        var p = proj.GetComponent<Projectile>();
        if (p != null)
        {
            p.isPlayerBullet = false;
            p.damage = projectileDamage;
        }
        return;
    }

    void ApplyColorToObject(GameObject obj, Color color)
    {
        if (obj == null)
            return;

        var sr = obj.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = color;

            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 10;
        }
    }

    public void SetSize(Vector3 scale)
    {
        initialScale = scale;
        transform.localScale = scale;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, shootRange);
    }
}
