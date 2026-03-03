using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomController : MonoBehaviour
{
    [HideInInspector] public RectInt roomGridRect;
    [HideInInspector] public Vector2 roomMinWorld;
    [HideInInspector] public Vector2 roomMaxWorld;

    public GameObject enemyPrefab; 
    public GameObject healOrbPrefab; 
    public GameObject orbPrefab; 
    [Header("Enemy Prefab Helpers")]
    public GameObject enemyGunObject;

    [Header("Heal Orbs")]
    [SerializeField] int minHealOrbs = 2;
    [SerializeField] int maxHealOrbs = 4;
    public int minEnemies = 3;
    public int maxEnemies = 6;
    public float spawnInterval = 0.6f;

    [Header("Delays")]
    [SerializeField] float preCloseDelayMin = 0.2f;
    [SerializeField] float preCloseDelayMax = 1.0f;
    [SerializeField] float preSpawnDelayMin = 2.0f;
    [SerializeField] float preSpawnDelayMax = 3.0f;

    [Header("Spawn Placement")]
    [SerializeField] float spawnCheckRadius = 0.6f;
    [SerializeField] int maxSpawnAttempts = 20;

    List<Vector2> entrancePositions = new List<Vector2>();
    List<GameObject> activeEnemies = new List<GameObject>();
    List<GameObject> blockers = new List<GameObject>();
    Dictionary<BulletColor, GameObject> orbs = new Dictionary<BulletColor, GameObject>();

    bool completed = false;
    bool active = false;

    void Reset()
    {
        var bc = GetComponent<BoxCollider2D>();
        bc.isTrigger = true;

        SpawnInitialOrbs();
    }

    void Update()
    {
        foreach (BulletColor c in new BulletColor[] { BulletColor.Red, BulletColor.Blue, BulletColor.Green })
        {
            if (!orbs.ContainsKey(c) || orbs[c] == null)
            {
                SpawnOrb(c);
            }
        }
    }

    void Start()
    {
        var bc = GetComponent<BoxCollider2D>();
        bc.isTrigger = true;

        SpawnHealOrbs();
    }

    public void Initialize(RectInt gridRect, List<Vector2> entranceWorlds, GameObject enemyPrefab, int minEnemies, int maxEnemies, float spawnInterval)
    {
        this.roomGridRect = gridRect;
        this.entrancePositions = new List<Vector2>(entranceWorlds);
        this.enemyPrefab = enemyPrefab;
        this.minEnemies = minEnemies;
        this.maxEnemies = maxEnemies;
        this.spawnInterval = spawnInterval;

        float worldXmin = gridRect.xMin - (RoomGeneratorStatic.MapWidth / 2f) + 0.5f;
        float worldYmin = gridRect.yMin - (RoomGeneratorStatic.MapHeight / 2f) + 0.5f;
        float worldXmax = (gridRect.xMax - 1) - (RoomGeneratorStatic.MapWidth / 2f) + 0.5f;
        float worldYmax = (gridRect.yMax - 1) - (RoomGeneratorStatic.MapHeight / 2f) + 0.5f;
        roomMinWorld = new Vector2(worldXmin, worldYmin);
        roomMaxWorld = new Vector2(worldXmax, worldYmax);

        var bc = GetComponent<BoxCollider2D>();
        if (bc == null) 
            bc = gameObject.AddComponent<BoxCollider2D>();
        Vector2 size = new Vector2((gridRect.width), (gridRect.height));
        bc.size = size;
        bc.offset = new Vector2((gridRect.xMin + gridRect.xMax) / 2f - RoomGeneratorStatic.MapWidth / 2f, (gridRect.yMin + gridRect.yMax) / 2f - RoomGeneratorStatic.MapHeight / 2f);
        bc.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (completed || active)
            return;

        var player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
        {
            StartCoroutine(RunRoomSequence());
        }
    }

    IEnumerator RunRoomSequence()
    {
        active = true;
        float preClose = Random.Range(preCloseDelayMin, preCloseDelayMax);
        if (preClose > 0f)
            yield return new WaitForSeconds(preClose);

        CreateBlockers();

        float preSpawn = Random.Range(preSpawnDelayMin, preSpawnDelayMax);
        if (preSpawn > 0f)
            yield return new WaitForSeconds(preSpawn);

        var colors = new List<BulletColor> { BulletColor.Red, BulletColor.Blue, BulletColor.Green };
        for (int i = 0; i < colors.Count; i++)
        {
            int j = Random.Range(i, colors.Count);
            var tmp = colors[i]; colors[i] = colors[j]; colors[j] = tmp;
        }

        // Wave 1: only main color
        // Wave 2: main color + a small number of anomalies (other colors)
        // Wave 3: main color + larger number of anomalies
        for (int wave = 0; wave < 3; wave++)
        {
            var mainColor = colors[wave % colors.Count];
            int mainCount = Random.Range(minEnemies, maxEnemies + 1);

            int anomalies = 0;
            if (wave == 1) anomalies = Mathf.Max(1, mainCount / 4);
            if (wave == 2) anomalies = Mathf.Max(2, mainCount / 2);

            var spawnList = new List<BulletColor>();
            for (int i = 0; i < mainCount; i++) spawnList.Add(mainColor);
            for (int a = 0; a < anomalies; a++)
            {
                var other = colors[Random.Range(0, colors.Count)];
                if (other == mainColor)
                {
                    other = colors[(colors.IndexOf(mainColor) + 1 + a) % colors.Count];
                }
                spawnList.Add(other);
            }

            for (int s = 0; s < spawnList.Count; s++)
            {
                int r = Random.Range(s, spawnList.Count);
                var tmp = spawnList[s]; spawnList[s] = spawnList[r]; spawnList[r] = tmp;
            }

            foreach (var color in spawnList)
            {
                var type = (Random.value < 0.5f) ? EnemyType.Melee : EnemyType.Ranged;
                SpawnEnemy(color, type);
                yield return new WaitForSeconds(spawnInterval);
            }

            while (true)
            {
                activeEnemies.RemoveAll(e => e == null);
                bool anyMain = false;
                foreach (var e in activeEnemies)
                {
                    if (e == null) continue;
                    var ec = e.GetComponent<EnemyController>();
                    if (ec != null && ec.EnemyColor == mainColor)
                    {
                        anyMain = true;
                        break;
                    }
                }
                if (!anyMain) break;
                yield return null;
            }
        }

        while (true)
        {
            activeEnemies.RemoveAll(e => e == null);
            if (activeEnemies.Count == 0)
                break;
            yield return null;
        }

        RemoveBlockers();
        completed = true;
        active = false;
        yield break;
    }

    void SpawnEnemy()
    {
        SpawnEnemy(BulletColor.Red, EnemyType.Melee);
    }

    void SpawnEnemy(BulletColor color, EnemyType type)
    {
        if (enemyPrefab == null) return;

        Vector2 spawnPos = Vector2.zero;
        bool found = false;
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            float x = Random.Range(roomMinWorld.x + 0.5f, roomMaxWorld.x - 0.5f);
            float y = Random.Range(roomMinWorld.y + 0.5f, roomMaxWorld.y - 0.5f);
            spawnPos = new Vector2(x, y);

            var hit = Physics2D.OverlapCircle(spawnPos, spawnCheckRadius);
            if (hit == null)
            {
                found = true;
                break;
            }
        }

        var go = Instantiate(enemyPrefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity, transform);
        var ec = go.GetComponent<EnemyController>();
        if (ec != null)
        {
            ec.Initialize(color, type);
            if (enemyGunObject != null)
                ec.SetGunObject(enemyGunObject);
        }
        activeEnemies.Add(go);
    }

    void SpawnInitialOrbs()
    {
        foreach (BulletColor c in new BulletColor[] { BulletColor.Red, BulletColor.Blue, BulletColor.Green })
        {
            SpawnOrb(c);
        }
    }

    void SpawnOrb(BulletColor color)
    {
        Vector2 spawnPos = Vector2.zero;
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            float x = Random.Range(roomMinWorld.x + 0.5f, roomMaxWorld.x - 0.5f);
            float y = Random.Range(roomMinWorld.y + 0.5f, roomMaxWorld.y - 0.5f);
            spawnPos = new Vector2(x, y);
            var hit = Physics2D.OverlapCircle(spawnPos, spawnCheckRadius);
            if (hit == null)
                break;
        }

        GameObject o = null;
        if (orbPrefab != null)
        {
            o = Instantiate(orbPrefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity, transform);
        }
        else
        {
            o = new GameObject($"Orb_{color}");
            o.transform.parent = transform;
            o.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            var sr = o.AddComponent<SpriteRenderer>();
            sr.sprite = RoomGeneratorStatic.FallbackSprite;
            sr.color = Color.white;
            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 5;
            var cc = o.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            var orbComp = o.AddComponent<Orb>();
            orbComp.Initialize(color);
        }

        try { o.tag = "orb"; } catch { }
        var orbC = o.GetComponent<Orb>();
        if (orbC != null)
            orbC.Initialize(color);

        orbs[color] = o;
    }

    void SpawnHealOrbs()
    {
        if (healOrbPrefab == null)
            return;

        int min = Mathf.Max(0, minHealOrbs);
        int max = Mathf.Max(min, maxHealOrbs);
        int count = Random.Range(min, max + 1);
        for (int i = 0; i < count; i++)
        {
            Vector2 spawnPos = Vector2.zero;
            for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
            {
                float x = Random.Range(roomMinWorld.x + 0.5f, roomMaxWorld.x - 0.5f);
                float y = Random.Range(roomMinWorld.y + 0.5f, roomMaxWorld.y - 0.5f);
                spawnPos = new Vector2(x, y);
                var hit = Physics2D.OverlapCircle(spawnPos, spawnCheckRadius);
                if (hit == null)
                    break;
            }

            var o = Instantiate(healOrbPrefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity, transform);
        }
    }

    void CreateBlockers()
    {
        foreach (var pos in entrancePositions)
        {
            GameObject b = null;

            b = new GameObject("Blocker");
            b.transform.parent = transform;
            b.transform.position = new Vector3(pos.x, pos.y, 0f);
            var sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = RoomGeneratorStatic.FallbackSprite;
            sr.color = Color.black;
            sr.sortingLayerName = "Walls";
            sr.sortingOrder = 2;
            var bc = b.AddComponent<BoxCollider2D>();
            bc.isTrigger = false;

            try { b.tag = "obstical"; } catch { }
            blockers.Add(b);
        }
    }

    void RemoveBlockers()
    {
        foreach (var b in blockers)
        {
            if (b != null) Destroy(b);
        }
        blockers.Clear();

        StartCoroutine(CameraShake());

        var gen = FindObjectOfType<RoomGenerator>();
        if (gen != null)
            gen.OnRoomCompleted();
    }

    IEnumerator CameraShake()
    {
        var cam = Camera.main;
        if (cam == null) yield break;

        Vector3 originalPos = cam.transform.position;
        float duration = 0.5f;
        float magnitude = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            cam.transform.position = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);

            elapsed += Time.deltaTime;
            yield return null;
        }

        cam.transform.position = originalPos;
    }

    void ShowCompletionText()
    {
        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        var textGO = new GameObject("RoomCompletedText");
        textGO.transform.SetParent(canvas.transform, false);

        var text = textGO.AddComponent<UnityEngine.UI.Text>();
        text.text = "Room Completed";
        text.fontSize = 60;
        text.color = Color.yellow;
        text.alignment = TextAnchor.MiddleCenter;

        var rectTransform = textGO.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(400, 100);

        StartCoroutine(AnimateUIText(textGO));
    }

    IEnumerator AnimateUIText(GameObject textGO)
    {
        float duration = 2.5f;
        float elapsed = 0f;

        var text = textGO.GetComponent<UnityEngine.UI.Text>();
        Color startColor = text.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            Color newColor = startColor;
            newColor.a = Mathf.Lerp(1f, 0f, t);
            text.color = newColor;

            yield return null;
        }

        Destroy(textGO);
    }
}

public static class RoomGeneratorStatic
{
    public static int MapWidth = 120;
    public static int MapHeight = 80;
    public static Sprite FallbackSprite;
}
