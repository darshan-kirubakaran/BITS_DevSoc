using UnityEngine;

public class Orb : MonoBehaviour
{
    [Header("Orb Color")]
    [SerializeField] BulletColor orbColor = BulletColor.Red;

    public BulletColor OrbColor => orbColor;

    void Start()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            var mapping = new Color[]
            {
                new Color(1f, 0f, 0f, 1f), // Red
                new Color(0f, 0f, 1f, 1f), // Blue
                new Color(0f, 1f, 0f, 1f)  // Green
            };
            sr.color = mapping[(int)orbColor];
        }
    }

    public void Initialize(BulletColor color)
    {
        orbColor = color;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            var mapping = new Color[]
            {
                new Color(1f, 0f, 0f, 1f), // Red
                new Color(0f, 0f, 1f, 1f), // Blue
                new Color(0f, 1f, 0f, 1f)  // Green
            };
            sr.color = mapping[(int)orbColor];
        }
    }
}
