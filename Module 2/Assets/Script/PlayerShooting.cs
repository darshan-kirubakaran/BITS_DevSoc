using UnityEngine;

public enum BulletColor
{
    Red,
    Blue,
    Green
}

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] Transform firePoint;
    [SerializeField] GameObject projectilePrefab;

    [Header("Gun")]
    [SerializeField] GameObject gunObject;

    [Header("Custom Color")]
    [SerializeField] BulletColor bulletColor = BulletColor.Red;

    [Header("Projectile")]
    [SerializeField] float projectileSpeed = 12f;
    [SerializeField] int projectileDamage = 10;
    [SerializeField] float fireCooldown = 0.2f;

    float lastFireTime = -999f;

    private void Start()
    {
        ApplyColorToObject(gunObject, BulletColorValues[(int)bulletColor]);
    }

    void Update()
    {
        if (projectilePrefab == null || firePoint == null)
            return;

        if (Input.GetButton("Fire1") && Time.time >= lastFireTime + fireCooldown)
        {
            Shoot();
            lastFireTime = Time.time;
        }
    }

    void Shoot()
    {
        var proj = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);

        var p = proj.GetComponent<Projectile>();
        if (p != null)
        {
            p.isPlayerBullet = true;
            p.damage = projectileDamage;
            p.bulletColor = bulletColor;
        }

        ApplyColorToObject(proj, BulletColorValues[(int)bulletColor]);

        var rb2d = proj.GetComponent<Rigidbody2D>();
        if (rb2d != null)
        {
            rb2d.linearVelocity = firePoint.up * projectileSpeed;
            return;
        }
    }

    public void changeColor(BulletColor newColor)
    {
        bulletColor = newColor;
        ApplyColorToObject(gunObject, BulletColorValues[(int)bulletColor]);
    }

    static readonly Color[] BulletColorValues =
    {
        new Color(1f, 0f, 0f, 1f), // Red
        new Color(0f, 0f, 1f, 1f), // Blue
        new Color(0f, 1f, 0f, 1f)  // Green
    };

    void ApplyColorToObject(GameObject obj, Color color)
    {
        if (obj == null)
            return;

        var srs = obj.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in srs)
        {
            sr.color = color;

            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 10;
        }

        var rends = obj.GetComponentsInChildren<Renderer>(true);
        foreach (var r in rends)
        {
            if (r.material != null)
                r.material.color = color;
        }
    }
}
