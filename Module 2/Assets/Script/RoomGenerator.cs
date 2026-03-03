using System.Collections.Generic;
using UnityEngine;

public class RoomGenerator : MonoBehaviour
{
    [Header("Map Size")]
    [SerializeField] int mapWidth = 120;
    [SerializeField] int mapHeight = 80;

    [Header("Rooms")]
    [SerializeField] int maxRooms = 18;
    [SerializeField] int minRoomSize = 6;
    [SerializeField] int maxRoomSize = 20;

    [Header("Generation")]
    [SerializeField] bool generateOnStart = true;
    [SerializeField] bool useRandomSeed = true;
    [SerializeField] int seed = 12345;

    [Header("Corridors")]
    [SerializeField] int corridorWidth = 2;

    [Header("Prefabs")]
    [SerializeField] GameObject orbPrefab;
    [SerializeField] GameObject healOrbPrefab;

    [Header("Spawning")]
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] int minEnemiesPerRoom = 3;
    [SerializeField] int maxEnemiesPerRoom = 6;
    [SerializeField] float enemySpawnInterval = 0.6f;

    [Header("Tile Colors")]
    [SerializeField] Color floorColor = new Color(0.9f, 0.9f, 0.9f);
    [SerializeField] Color wallColor = new Color(0.2f, 0.2f, 0.2f);

    int[,] map; // 0 = empty, 1 = floor
    List<RectInt> rooms = new List<RectInt>();
    int roomsCompletedCounter = 0;

    Sprite fallbackSprite;

    void Start()
    {
        if (!generateOnStart)
            return;

        var ui = FindObjectOfType<UIManager>();
        if (ui != null && ui.mainMenuPanel != null && ui.mainMenuPanel.activeSelf)
        {
            return;
        }

        Generate();
    }

    public void Generate()
    {
        if (!useRandomSeed)
            Random.InitState(seed);
        else
            Random.InitState(System.Environment.TickCount);

        Prepare();
        roomsCompletedCounter = 0;
        CreateRooms();
        ConnectRooms();
        InstantiateMapObjects();

        RoomControllerStaticSetup();

        CreateRoomControllers();

        PlacePlayerInRandomRoom();
    }

    void RoomControllerStaticSetup()
    {
        RoomGeneratorStatic.MapWidth = mapWidth;
        RoomGeneratorStatic.MapHeight = mapHeight;
        RoomGeneratorStatic.FallbackSprite = fallbackSprite;
    }

    public void OnRoomCompleted()
    {
        if (rooms == null || rooms.Count == 0)
            return;

        roomsCompletedCounter = Mathf.Min(roomsCompletedCounter + 1, rooms.Count);

        if (roomsCompletedCounter == rooms.Count)
        {
            var ui = FindObjectOfType<UIManager>();
            if (ui != null)
                ui.ShowWin();
        }
    }

    void CreateRoomControllers()
    {
        for (int i = 0; i < rooms.Count; i++)
        {
            var room = rooms[i];
            var entrances = new List<Vector2>();

            for (int x = room.xMin; x < room.xMax; x++)
            {
                int topY = room.yMax;
                if (topY < mapHeight && map[x, topY] == 1)
                    entrances.Add(GridToWorld(x, topY));

                int botY = room.yMin - 1;
                if (botY >= 0 && map[x, botY] == 1)
                    entrances.Add(GridToWorld(x, botY));
            }

            for (int y = room.yMin; y < room.yMax; y++)
            {
                int rightX = room.xMax;
                if (rightX < mapWidth && map[rightX, y] == 1)
                    entrances.Add(GridToWorld(rightX, y));

                int leftX = room.xMin - 1;
                if (leftX >= 0 && map[leftX, y] == 1)
                    entrances.Add(GridToWorld(leftX, y));
            }

            for (int a = entrances.Count - 1; a >= 0; a--)
            {
                for (int b = 0; b < a; b++)
                {
                    if (Vector2.Distance(entrances[a], entrances[b]) < 0.1f)
                    {
                        entrances.RemoveAt(a);
                        break;
                    }
                }
            }

            var rcGO = new GameObject($"Room_{i}");
            rcGO.transform.parent = transform;
            var rc = rcGO.AddComponent<RoomController>();
            rc.orbPrefab = orbPrefab;
            rc.healOrbPrefab = healOrbPrefab;
            rc.Initialize(room, entrances, enemyPrefab, minEnemiesPerRoom, maxEnemiesPerRoom, enemySpawnInterval);
        }
    }

    Vector2 GridToWorld(int x, int y)
    {
        float worldX = x - mapWidth / 2f + 0.5f;
        float worldY = y - mapHeight / 2f + 0.5f;
        return new Vector2(worldX, worldY);
    }

    void PlacePlayerInRandomRoom()
    {
        if (rooms == null || rooms.Count == 0)
            return;

        var player = FindObjectOfType<PlayerMovement>();
        if (player == null)
            return;

        int idx = Random.Range(0, rooms.Count);
        Vector2 centerF = rooms[idx].center;
        Vector2Int center = Vector2Int.RoundToInt(centerF);

        float worldX = center.x - mapWidth / 2f + 0.5f;
        float worldY = center.y - mapHeight / 2f + 0.5f;

        var rb2d = player.GetComponent<Rigidbody2D>();
        if (rb2d != null)
        {
            rb2d.position = new Vector2(worldX, worldY);
            rb2d.linearVelocity = Vector2.zero;
        }
        else
        {
            var t = player.transform;
            t.position = new Vector3(worldX, worldY, t.position.z);
        }
    }

    void Prepare()
    {
        map = new int[mapWidth, mapHeight];
        rooms.Clear();

        if (fallbackSprite == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        for (int i = transform.childCount - 1; i >= 0; --i)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
    }

    void CreateRooms()
    {
        int attempts = 0;
        while (rooms.Count < maxRooms && attempts < maxRooms * 10)
        {
            attempts++;
            int w = Random.Range(minRoomSize, maxRoomSize + 1);
            int h = Random.Range(minRoomSize, maxRoomSize + 1);
            int x = Random.Range(1, mapWidth - w - 1);
            int y = Random.Range(1, mapHeight - h - 1);

            RectInt newRoom = new RectInt(x, y, w, h);

            bool overlaps = false;
            foreach (var r in rooms)
            {
                if (r.Overlaps(newRoom) || r.Overlaps(new RectInt(newRoom.xMin - 1, newRoom.yMin - 1, newRoom.width + 2, newRoom.height + 2)))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                rooms.Add(newRoom);
                CarveRoom(newRoom);
            }
        }
    }

    void CarveRoom(RectInt room)
    {
        for (int i = room.xMin; i < room.xMax; i++)
        {
            for (int j = room.yMin; j < room.yMax; j++)
            {
                map[i, j] = 1; // floor
            }
        }
    }

    void ConnectRooms()
    {
        if (rooms.Count == 0)
            return;

        int n = rooms.Count;
        var centers = new List<Vector2Int>(n);
        for (int i = 0; i < n; i++)
            centers.Add(Vector2Int.RoundToInt(rooms[i].center));

        var connected = new List<int> { 0 };
        var remaining = new HashSet<int>();
        for (int i = 1; i < n; i++) remaining.Add(i);

        while (remaining.Count > 0)
        {
            int bestA = -1, bestB = -1;
            float bestDist = float.MaxValue;

            foreach (int a in connected)
            {
                foreach (int b in remaining)
                {
                    float d = (centers[a] - centers[b]).sqrMagnitude;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestA = a;
                        bestB = b;
                    }
                }
            }

            if (bestA == -1 || bestB == -1)
                break;

            CarveCorridor(centers[bestA], centers[bestB], corridorWidth);

            connected.Add(bestB);
            remaining.Remove(bestB);
        }
    }

    void CarveCorridor(Vector2Int a, Vector2Int b, int width)
    {
        int x1 = a.x;
        int y1 = a.y;
        int x2 = b.x;
        int y2 = b.y;

        if (width < 1) width = 1;

        int startOffset = -(width / 2);
        int endOffset = startOffset + width - 1;

        for (int x = Mathf.Min(x1, x2); x <= Mathf.Max(x1, x2); x++)
        {
            for (int dy = startOffset; dy <= endOffset; dy++)
            {
                int yy = y1 + dy;
                if (xxInBounds(x) && yyInBounds(yy)) map[x, yy] = 1;
            }
        }

        for (int y = Mathf.Min(y1, y2); y <= Mathf.Max(y1, y2); y++)
        {
            for (int dx = startOffset; dx <= endOffset; dx++)
            {
                int xx = x2 + dx;
                if (xxInBounds(xx) && yyInBounds(y)) map[xx, y] = 1;
            }
        }
    }

    bool xxInBounds(int x) => x >= 0 && x < mapWidth;
    bool yyInBounds(int y) => y >= 0 && y < mapHeight;

    void InstantiateMapObjects()
    {
        Transform floorParent = new GameObject("Floor").transform;
        floorParent.parent = transform;
        Transform wallParent = new GameObject("Walls").transform;
        wallParent.parent = transform;

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                if (map[x, y] == 1)
                {
                    var pos = new Vector3(x - mapWidth / 2f + 0.5f, y - mapHeight / 2f + 0.5f, 0f);
                    CreateTile(floorParent, pos, floorColor, "FloorTile", false);
                }
                else
                {
                    if (IsAdjacentToFloor(x, y))
                    {
                        var pos = new Vector3(x - mapWidth / 2f + 0.5f, y - mapHeight / 2f + 0.5f, 0f);
                        CreateTile(wallParent, pos, wallColor, "WallTile", true);
                    }
                }
            }
        }
    }

    bool IsAdjacentToFloor(int x, int y)
    {
        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };
        for (int i = 0; i < 4; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];
            if (nx >= 0 && nx < mapWidth && ny >= 0 && ny < mapHeight)
            {
                if (map[nx, ny] == 1)
                    return true;
            }
        }
        return false;
    }

    void CreateTile(Transform parent, Vector3 position, Color color, string baseName, bool addCollider)
    {
        GameObject go;

        go = new GameObject(baseName);
        go.transform.parent = parent;
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = fallbackSprite;
        sr.color = color;
        sr.sortingLayerName = addCollider ? "Walls" : "Floor";
        sr.sortingOrder = addCollider ? 1 : 0;
        
        if (addCollider)
        {
            var existing = go.GetComponentInChildren<Collider2D>(true);
            if (existing == null)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.isTrigger = false;
            }

            try
            {
                go.tag = "obstical";
            }
            catch
            {
                
            }
        }
    }
}
