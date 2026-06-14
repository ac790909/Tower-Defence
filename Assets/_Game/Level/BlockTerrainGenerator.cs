using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Level
{

/// <summary>
/// Generates block-stacked maze terrain for tower defense levels.
/// 0 = path (ground, y=0), 1 = wall (y=1, towers on top)
/// 5 levels with increasing complexity:
///   L1: 3 corridors x 3 rows (intro)
///   L2: 4 corridors x 2 rows (more lanes)
///   L3: 2 corridors x 5 rows (wider paths)
///   L4: 1 corridor x 11 rows (big maze)
///   L5: 3 corridors x 3 rows (final challenge)
/// </summary>
public static class BlockTerrainGenerator
{
    // ── Proven 3-row corridor building blocks ──
    // TOP:  pillars at 3,7,11 create side-channels; S at x=0; exit at x=14=0
    // MID:  ladder at 2,4,6,8,10,12 (x=12=0 for exit access)
    // BOT:  channel with walls at 5,9 to force zigzag; x=14=1 wall

    // ── 5-row extension ──
    // EXTRA2: ladder pattern (same as MID)
    // BOT2:   exit channel (x=14=0)

    // ── Level 1: "Classic" 3 corridors × 3 rows ──
    // Path type: Zigzag. Standard proven pattern.
    // TOP: pillars at 3,7,11; MID: ladder at 2,4,6,8,10,12; BOT: channel with walls at 5,9
    public static int[,] MAZE_1 = {
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C1 top S → exit at (14,1)
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C1 mid ladder
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // C1 bot channel (x=14 wall)
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C2 top
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C2 mid
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // C2 bot
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C3 top
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C3 mid
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // C3 bot
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
    };

    // ── Level 2: "Weave" 4 corridors × 2 rows ──
    // Path type: Weaving zigzag. Each corridor has staggered walls on top & bottom
    // forcing the enemy to alternate rows at every obstacle.
    // No "escape row" — every obstacle is meaningful.
    // C1: top 2,6,10 / bot 4,8  → 3 weaves
    // C2: top 3,7,11 / bot 5,9  → 3 weaves
    // C3: top 3,9    / bot 6    → 2 weaves
    // C4: top 2,9    / bot 5    → 2 weaves
    public static int[,] MAZE_2 = {
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 0,0,1,0,0,0,1,0,0,0,1,0,0,0,0 },  // C1 top: walls at 2,6,10
        { 1,0,0,0,1,0,0,0,1,0,0,0,0,0,0 },  // C1 bot: walls at 0,4,8
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C2 top: walls at 3,7,11
        { 1,0,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // C2 bot: walls at 0,5,9
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,0,1,0,0,0,0,0,1,0,0,0,0,0 },  // C3 top: walls at 3,9
        { 1,0,0,0,0,0,1,0,0,0,0,0,0,0,0 },  // C3 bot: walls at 0,6
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,1,0,0,0,0,0,0,1,0,0,0,0,0 },  // C4 top: walls at 2,9
        { 1,0,0,0,0,1,0,0,0,0,0,0,0,0,0 },  // C4 bot: walls at 0,5
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
    };

    // ── Level 3: 2 corridors x 5 rows ──
    public static int[,] MAZE_3 = {
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C1 top S
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C1 mid
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // C1 channel
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C1 extra
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // C1 exit
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C2 top
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C2 mid
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // C2 channel
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // C2 extra
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // C2 exit
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
    };

    // ── Level 4: 1 corridor x 11 rows ──
    public static int[,] MAZE_4 = {
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // top S
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // mid
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // channel
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // extra
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // exit
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // extra
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // exit
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // extra
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // exit
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // extra
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // final exit
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
    };

    // ── Level 5: "Mixed" 3-row + 2-row + 3-row ──
    // A unique combination of corridor types not used in any other level.
    // Top: standard 3-row zigzag, Middle: 2-row offset, Bottom: 3-row with bottom exit.
    public static int[,] MAZE_5 = {
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C1 (z=1-3): 3-row classic TOP
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // MID
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,1 },  // BOT
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,1,0,0,1,0,0,1,0,0,1,0,0,1 },  // C2 (z=5-6): 2-row offset
        { 1,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },  // open escape
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // SEP
        { 0,0,0,1,0,0,0,1,0,0,0,1,0,0,0 },  // C3 (z=8-10): 3-row with EXT exit
        { 1,1,0,1,0,1,0,1,0,1,0,1,0,1,1 },  // MID
        { 1,1,0,0,0,1,0,0,0,1,0,0,0,0,0 },  // BOT with exit (x=14=0)
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // bottom wall
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },  // extra wall for spacing
    };

    // ── Level 6: 测试关卡 — 简单直线路径 ──
    public static int[,] MAZE_6 = {
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },  // 直线路径
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
        { 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1 },
    };

    private static int MAZE_W = 15;
    private static int MAZE_H = 13;
    private static float CELL = 2f;
    private static float ORIGIN_X = -MAZE_W; // -15
    private static float ORIGIN_Z = -MAZE_H; // -13

    public static List<Vector3> SpawnPoints;
    public static Vector3 DestinationPoint;
    public static List<Vector3> DestinationPoints;

    public static int[,] MazeGrid;
    public static int MazeW, MazeH;
    public static float MazeOriginX, MazeOriginZ, MazeCell;

    // Shared materials (loaded from Assets)
    private static Material _wallMat;        // 墙体基座（深灰石）
    private static Material _wallBodyMat;    // 墙身（暖棕）
    private static Material _wallCapMat;     // 墙帽（浅黄）
    private static Material _pathMat;        // 路径（草绿）
    private static Material _voidMat;
    private static Material _flatMat;
    private static Material _groundMat;      // 周围草地
    private static Material _canopyMat;      // 墙顶树冠
    private static Material _edgeMat;        // 路径边缘石
    private static Material _trimMat;        // 墙角装饰
    private static Material _paverMat;       // 路径石板

    // Shared decoration prefabs
    private static GameObject _grassPrefab;
    private static GameObject _flowerPrefab;
    private static GameObject _rockPrefab;
    // 更多装饰（来自 AurynSky + Polytope）
    private static GameObject[] _aurynRocks;
    private static GameObject _cactusPrefab;
    private static GameObject _jarPrefab;
    private static GameObject _boxPrefab;
    private static GameObject _brazierPrefab;
    private static GameObject _shrubPrefab;
    private static GameObject _mushroomPrefab;
    private static GameObject[] _ruinsPrefabs;  // 废墟立柱
    private static GameObject _ivyPrefab;       // 墙体藤蔓

    private static void EnsureMaterials()
    {
        // 始终新建（避免 domain reload 缓存导致新材质缺失）
        _wallMat = NewMat(new Color(0.03f, 0.02f, 0.01f), 0f);     // 纯黑基座
        _wallBodyMat = NewMat(new Color(0.65f, 0.28f, 0.08f), 0.4f); // 暖红褐墙身
        _wallCapMat = NewMat(new Color(0.90f, 0.78f, 0.50f), 0.5f);  // 亮米白墙帽
        _pathMat = NewMat(new Color(0.65f, 0.52f, 0.30f), 0.1f);    // 沙色路径（敌人行进道，与墙顶绿色完全区分）
        _voidMat = NewMat(Color.black, 0f);
        _groundMat = NewMat(new Color(0.06f, 0.28f, 0.04f), 0.2f);   // 深绿外围草地
        _canopyMat = NewMat(new Color(0.08f, 0.62f, 0.04f), 0.1f);   // 亮绿墙顶草冠（炮塔位）
        _edgeMat = NewMat(new Color(0.55f, 0.38f, 0.20f), 0.2f);     // 暖褐边石
        _trimMat = NewMat(new Color(0.85f, 0.72f, 0.45f), 0.5f);     // 亮米黄饰条
        _paverMat = NewMat(new Color(0.30f, 0.28f, 0.22f), 0.1f);    // 深灰石板

        // 装饰预制体仅编辑器下加载
#if UNITY_EDITOR
        _grassPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Grass_B1_40cm_01.prefab");
        _flowerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Flower_A1_H70cm_01.prefab");
        _rockPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Rock_Boulder_A1_01.prefab");
        _shrubPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Shrubs/PT_Generic_Shrub_01_green.prefab");
        _mushroomPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Mushrooms/PT_Caesars_Mushroom_01.prefab");

        // AurynSky 岩石组（增加墙顶石块多样性）
        string[] rockPaths = {
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock01.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock02.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock03.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock04.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock05.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock06.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertRock07.prefab",
        };
        _aurynRocks = new GameObject[rockPaths.Length];
        for (int i = 0; i < rockPaths.Length; i++)
            _aurynRocks[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(rockPaths[i]);

        _cactusPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Desert Pack/Prefabs/DesertCactus01.prefab");
        _jarPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Desert Pack/Prefabs/Desertjar01.prefab");
        _boxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Desert Pack/Prefabs/DesertBoxSmall_Empty.prefab");
        _brazierPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AurynSky/Desert Pack/Prefabs/Fire.prefab");

        // 废墟立柱（AurynSky Cube 作为倒塌遗迹）
        string[] ruinsPaths = {
            "Assets/AurynSky/Desert Pack/Prefabs/DesertCube01.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertCube02.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertCube01_Half.prefab",
            "Assets/AurynSky/Desert Pack/Prefabs/DesertBridgeExtra01.prefab",
        };
        _ruinsPrefabs = new GameObject[ruinsPaths.Length];
        for (int i = 0; i < ruinsPaths.Length; i++)
            _ruinsPrefabs[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ruinsPaths[i]);

        // 藤蔓 = Aurora 绿色灌木（沿墙根生长）
        _ivyPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Shrubs/PT_Generic_Shrub_01_green.prefab");
#endif
    }

    private static Material NewMat(Color color, float smoothness = 0f)
    {
        var mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Glossiness", smoothness);
        mat.SetFloat("_Metallic", 0f);
        return mat;
    }

    public static void Generate(Transform parent, int lvl)
    {
        EnsureMaterials();
        var oldTerrain = GameObject.Find("Terrain");
        if (oldTerrain != null) Object.DestroyImmediate(oldTerrain);
        var oldGround = GameObject.Find("Ground");
        if (oldGround != null) Object.DestroyImmediate(oldGround);

        var terrainGO = new GameObject("Terrain");
        terrainGO.transform.SetParent(parent);

        SpawnPoints = new List<Vector3>();
        DestinationPoint = Vector3.zero;
        DestinationPoints = new List<Vector3>();

        MazeGrid = null;
        MazeW = 0; MazeH = 0;

        switch (lvl)
        {
            case 1: GenerateMaze(terrainGO.transform, MAZE_1, MAZE_W, MAZE_H); MazeGrid = MAZE_1; break;
            case 2: GenerateMaze(terrainGO.transform, MAZE_2, MAZE_W, MAZE_H); MazeGrid = MAZE_2; break;
            case 3: GenerateMaze(terrainGO.transform, MAZE_3, MAZE_W, MAZE_H); MazeGrid = MAZE_3; break;
            case 4: GenerateMaze(terrainGO.transform, MAZE_4, MAZE_W, MAZE_H); MazeGrid = MAZE_4; break;
            case 5: GenerateMaze(terrainGO.transform, MAZE_5, MAZE_W, MAZE_H); MazeGrid = MAZE_5; break;
            case 6: GenerateMaze(terrainGO.transform, MAZE_6, MAZE_W, MAZE_H); MazeGrid = MAZE_6; break;
            default: GenerateFlat(terrainGO.transform); break;
        }
        if (MazeGrid != null)
        {
            MazeW = MAZE_W; MazeH = MAZE_H;
            MazeOriginX = ORIGIN_X; MazeOriginZ = ORIGIN_Z; MazeCell = CELL;
        }
    }

    /// <summary>Generate maze from a MazeConfig ScriptableObject (with explicit spawn/destination).</summary>
    public static void Generate(Transform parent, MazeConfig config)
    {
        EnsureMaterials();
        SpawnPoints = new List<Vector3>();
        DestinationPoints = new List<Vector3>();
        DestinationPoint = Vector3.zero;

        int[,] grid = config.ToGrid();
        GenerateMaze(parent, grid, MazeConfig.WIDTH, MazeConfig.HEIGHT);

        // Spawn points from config (overrides auto-detection in FindSpawnAndDestination)
        SpawnPoints.Clear();
        foreach (var sp in config.spawnPoints)
        {
            float wx = ORIGIN_X + sp.x * CELL + CELL * 0.5f;
            float wz = ORIGIN_Z + sp.y * CELL + CELL * 0.5f;
            SpawnPoints.Add(new Vector3(wx, 0.1f, wz));
        }

        // Destinations from config (multiple, one per corridor)
        DestinationPoints.Clear();
        foreach (var d in config.destinations)
        {
            float destX = ORIGIN_X + d.x * CELL + CELL * 0.5f;
            float destZ = ORIGIN_Z + d.y * CELL + CELL * 0.5f;
            DestinationPoints.Add(new Vector3(destX, 0.1f, destZ));
        }
        DestinationPoint = DestinationPoints.Count > 0
            ? DestinationPoints[DestinationPoints.Count / 2]
            : Vector3.zero;

        MazeGrid = grid;
        MazeW = MazeConfig.WIDTH;
        MazeH = MazeConfig.HEIGHT;
        MazeOriginX = ORIGIN_X;
        MazeOriginZ = ORIGIN_Z;
        MazeCell = CELL;
    }

    private static void GenerateMaze(Transform parent, int[,] maze, int w, int h)
    {
        EnsureMaterials();

        // ── 周围草地（替换虚空深渊，让迷宫融入自然环境）──
        float extend = 10f; // 迷宫外延伸距离
        float groundW = w * CELL + extend * 2;
        float groundH = h * CELL + extend * 2;
        float groundX = ORIGIN_X + (w * CELL) / 2f;  // 迷宫X中心
        float groundZ = ORIGIN_Z + (h * CELL) / 2f;  // 迷宫Z中心

        var ground = CreateBlock(parent, "Block_Ground",
            new Vector3(groundX, -0.6f, groundZ),
            new Vector3(groundW, 0.2f, groundH),
            _groundMat);
        ground.tag = "TerrainBlock";

        // 用固定的"高度种子"让某些墙更高
        int[,] heightSeed = {
            {1,0,1,0,1,0,1,0,0,1,0,0,1,1,0},
            {0,0,1,0,1,1,0,0,1,0,0,1,0,1,0},
            {1,0,0,1,0,0,1,1,0,1,0,0,1,0,1},
            {0,1,1,0,0,1,0,0,1,0,1,1,0,0,0},
            {1,0,0,0,1,0,0,1,0,0,1,1,0,1,0},
            {0,0,1,0,1,0,1,0,1,0,0,1,1,0,1},
            {1,1,0,1,0,0,0,1,0,1,0,0,0,1,0},
            {0,1,0,0,0,1,0,0,1,1,0,1,0,0,1},
            {1,0,0,1,1,0,1,0,0,0,0,1,0,1,0},
            {0,0,1,0,0,1,0,1,0,1,0,0,1,1,0},
            {0,1,0,1,0,0,0,0,1,0,1,0,0,0,1},
            {1,0,0,0,1,0,1,0,0,1,0,0,0,0,0},
            {0,0,1,0,0,0,1,1,0,0,1,0,0,1,0},
        };

        var rng = new System.Random(7);

        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < h; z++)
            {
                float wx = ORIGIN_X + x * CELL + CELL * 0.5f;
                float wz = ORIGIN_Z + z * CELL + CELL * 0.5f;

                if (maze[z, x] == 1)
                {
                    int sx = x % 15;
                    int sz = z % 13;
                    bool isHigh = heightSeed[sz, sx] == 1;

                    // ── 墙 = 三层结构：深石基座 + 暖棕墙身 + 浅黄墙帽 + 绿色顶冠 ──
                    float wallBaseY = 0f;
                    float bodyH = 0.65f;
                    float capH = 0.2f;

                    // 基座（地面到 0.3）
                    var baseBlock = CreateBlock(parent, $"WallBase_{x}_{z}",
                        new Vector3(wx, 0.15f, wz),
                        new Vector3(CELL, 0.3f, CELL),
                        _wallMat);
                    baseBlock.tag = "TerrainBlock";

                    // 墙身（0.3 ~ 1.0）
                    var bodyBlock = CreateBlock(parent, $"WallBody_{x}_{z}",
                        new Vector3(wx, 0.65f, wz),
                        new Vector3(CELL, bodyH, CELL),
                        _wallBodyMat);
                    bodyBlock.tag = "TerrainBlock";

                    // ── 墙角装饰柱（四角浅色石条，显结构层次）──
                    float trimW = 0.12f;
                    float trimH = 0.6f;
                    bool openL = x > 0     && maze[z, x-1] == 0;
                    bool openR = x < w - 1 && maze[z, x+1] == 0;
                    bool openD = z > 0     && maze[z-1, x] == 0;
                    bool openU = z < h - 1 && maze[z+1, x] == 0;
                    Vector3 ct = new Vector3(trimW, trimH, trimW);
                    if (openL || openD) {
                        var tr = CreateBlock(parent, $"Trim_{x}_{z}_TL",
                            new Vector3(wx - 0.88f, 0.6f, wz - 0.88f), ct, _trimMat);
                        Object.DestroyImmediate(tr.GetComponent<BoxCollider>());
                    }
                    if (openR || openD) {
                        var tr = CreateBlock(parent, $"Trim_{x}_{z}_TR",
                            new Vector3(wx + 0.88f, 0.6f, wz - 0.88f), ct, _trimMat);
                        Object.DestroyImmediate(tr.GetComponent<BoxCollider>());
                    }
                    if (openL || openU) {
                        var tr = CreateBlock(parent, $"Trim_{x}_{z}_BL",
                            new Vector3(wx - 0.88f, 0.6f, wz + 0.88f), ct, _trimMat);
                        Object.DestroyImmediate(tr.GetComponent<BoxCollider>());
                    }
                    if (openR || openU) {
                        var tr = CreateBlock(parent, $"Trim_{x}_{z}_BR",
                            new Vector3(wx + 0.88f, 0.6f, wz + 0.88f), ct, _trimMat);
                        Object.DestroyImmediate(tr.GetComponent<BoxCollider>());
                    }

                    // ── 墙面藤蔓（沿墙根，8%概率）──
                    if (_ivyPrefab != null && rng.Next(12) == 0)
                    {
                        int[] sides = { 0, 1, 2, 3 };
                        int si = rng.Next(4);
                        float ox = 0f, oz = 0f;
                        if (sides[si] == 0 && openL) { ox = -0.8f; oz = (float)(rng.NextDouble()-0.5)*1.2f; }
                        else if (sides[si] == 1 && openR) { ox = 0.8f; oz = (float)(rng.NextDouble()-0.5)*1.2f; }
                        else if (sides[si] == 2 && openD) { oz = -0.8f; ox = (float)(rng.NextDouble()-0.5)*1.2f; }
                        else if (sides[si] == 3 && openU) { oz = 0.8f; ox = (float)(rng.NextDouble()-0.5)*1.2f; }
                        if (ox != 0f || oz != 0f)
                        {
                            var vine = Object.Instantiate(_ivyPrefab,
                                new Vector3(wx+ox, 0.2f, wz+oz),
                                Quaternion.Euler(0f, rng.Next(360), 0), parent);
                            vine.transform.localScale = Vector3.one * 0.55f;
                            DestroyColliders(vine);
                        }
                    }

                    // 墙帽（1.0 ~ 1.15）— 加宽突出，俯瞰可见米白边框
                    var capBlock = CreateBlock(parent, $"WallCap_{x}_{z}",
                        new Vector3(wx, 1.075f, wz),
                        new Vector3(CELL + 0.5f, capH, CELL + 0.5f),
                        _wallCapMat);
                    Object.DestroyImmediate(capBlock.GetComponent<BoxCollider>());
                    capBlock.tag = "TerrainBlock";

                    // 顶部草冠（居中，比墙帽小一圈，绿草炮塔平台）
                    var canopyTop = CreateBlock(parent, $"WallTop_{x}_{z}",
                        new Vector3(wx, 1.2f, wz),
                        new Vector3(CELL - 0.3f, 0.1f, CELL - 0.3f),
                        _canopyMat);
                    // ← 保留碰撞体供炮塔放置检测
                    canopyTop.tag = "TerrainBlock";

                    // 墙身侧面点缀：随机小石块/灌木（仅装饰，无碰撞）
                    float sideDeco = (float)rng.NextDouble();
                    if (sideDeco < 0.12f && _aurynRocks != null)
                    {
                        int ri = rng.Next(_aurynRocks.Length);
                        if (_aurynRocks[ri] != null)
                        {
                            float ox = (float)(rng.NextDouble() - 0.5) * 1.2f;
                            float oz = (float)(rng.NextDouble() - 0.5) * 1.2f;
                            var deco = Object.Instantiate(_aurynRocks[ri],
                                new Vector3(wx + ox, 0.8f, wz + oz),
                                Quaternion.Euler(0, rng.Next(360), 0), parent);
                            deco.transform.localScale = Vector3.one * 0.25f;
                            DestroyColliders(deco);
                        }
                    }

                    // 高坡墙：在低墙（高1.25）之上再叠加一层
                    if (isHigh)
                    {
                        // 第二层墙身（坐落在低墙草冠顶部 y=1.25 之上）
                        var highBody = CreateBlock(parent, $"WallHighBody_{x}_{z}",
                            new Vector3(wx, 1.6f, wz),
                            new Vector3(CELL, 0.7f, CELL),
                            _wallBodyMat);
                        highBody.tag = "TerrainBlock";

                        // 第二层墙帽
                        var highCap = CreateBlock(parent, $"WallHighCap_{x}_{z}",
                            new Vector3(wx, 2.025f, wz),
                            new Vector3(CELL + 0.5f, 0.15f, CELL + 0.5f),
                            _wallCapMat);
                        Object.DestroyImmediate(highCap.GetComponent<BoxCollider>());
                        highCap.tag = "TerrainBlock";

                        // 顶部草冠
                        var highTop = CreateBlock(parent, $"WallHighTop_{x}_{z}",
                            new Vector3(wx, 2.15f, wz),
                            new Vector3(CELL, 0.1f, CELL),
                            _canopyMat);
                        // ← 保留碰撞体，炮塔可放置
                        highTop.tag = "TerrainBlock";

                        // 高墙特殊装饰：火盆（4%概率在墙顶）
                        if (_brazierPrefab != null && rng.Next(25) == 0)
                        {
                            var fire = Object.Instantiate(_brazierPrefab,
                                new Vector3(wx, 2.3f, wz),
                                Quaternion.Euler(-90, 0, 0), parent);
                            fire.transform.localScale = Vector3.one * 0.6f;
                            DestroyColliders(fire);
                        }
                    }
                    else
                    {
                        // 矮墙顶部装饰：石块（15%）/ 灌木（8%）
                        float topDeco = (float)rng.NextDouble();
                        if (topDeco < 0.15f)
                        {
                            // 随机选一种岩石
                            var rockPrefab = (rng.Next(2) == 0 && _rockPrefab != null) ? _rockPrefab
                                : (_aurynRocks != null && _aurynRocks.Length > 0 ? _aurynRocks[rng.Next(_aurynRocks.Length)] : null);
                            if (rockPrefab != null)
                            {
                                var rock = Object.Instantiate(rockPrefab,
                                    new Vector3(wx, 1.3f, wz),
                                    Quaternion.Euler(0, rng.Next(360), 0), parent);
                                rock.transform.localScale = Vector3.one * (0.35f + (float)rng.NextDouble() * 0.25f);
                                DestroyColliders(rock);
                            }
                        }
                        else if (topDeco < 0.23f && _shrubPrefab != null)
                        {
                            var shrub = Object.Instantiate(_shrubPrefab,
                                new Vector3(wx, 1.3f, wz),
                                Quaternion.Euler(0, rng.Next(360), 0), parent);
                            shrub.transform.localScale = Vector3.one * 0.5f;
                            DestroyColliders(shrub);
                        }
                    }
                }
                else
                {
                    // ── 路径：草地块 ──
                    var block = CreateBlock(parent, $"Block_Path_{x}_{z}",
                        new Vector3(wx, -0.4f, wz),
                        new Vector3(CELL, 0.2f, CELL),
                        _pathMat);
                    Object.DestroyImmediate(block.GetComponent<BoxCollider>());
                    block.tag = "TerrainBlock";

                    // ── 路径石板铺装：中央浅灰古旧石板 ──
                    var paver = CreateBlock(parent, $"Paver_{x}_{z}",
                        new Vector3(wx, -0.25f, wz),
                        new Vector3(1.6f, 0.1f, 1.6f),
                        _paverMat);
                    Object.DestroyImmediate(paver.GetComponent<BoxCollider>());

                    // ── 路径边缘收边石（相邻墙体的路径边）──
                    bool nearWall = (x > 0 && maze[z, x - 1] == 1) ||
                                    (x < w - 1 && maze[z, x + 1] == 1) ||
                                    (z > 0 && maze[z - 1, x] == 1) ||
                                    (z < h - 1 && maze[z + 1, x] == 1);
                    if (nearWall)
                    {
                        // 在路径边缘加一条细石条
                        // 检测哪些边邻墙，在各边加装饰
                        if (x > 0 && maze[z, x - 1] == 1)
                        {
                            var edge = CreateBlock(parent, $"EdgeL_{x}_{z}",
                                new Vector3(wx - 0.85f, -0.25f, wz),
                                new Vector3(0.2f, 0.2f, CELL),
                                _edgeMat);
                            Object.DestroyImmediate(edge.GetComponent<BoxCollider>());
                            edge.tag = "TerrainBlock";
                        }
                        if (x < w - 1 && maze[z, x + 1] == 1)
                        {
                            var edge = CreateBlock(parent, $"EdgeR_{x}_{z}",
                                new Vector3(wx + 0.85f, -0.25f, wz),
                                new Vector3(0.2f, 0.2f, CELL),
                                _edgeMat);
                            Object.DestroyImmediate(edge.GetComponent<BoxCollider>());
                            edge.tag = "TerrainBlock";
                        }
                        if (z > 0 && maze[z - 1, x] == 1)
                        {
                            var edge = CreateBlock(parent, $"EdgeT_{x}_{z}",
                                new Vector3(wx, -0.25f, wz - 0.85f),
                                new Vector3(CELL, 0.2f, 0.2f),
                                _edgeMat);
                            Object.DestroyImmediate(edge.GetComponent<BoxCollider>());
                            edge.tag = "TerrainBlock";
                        }
                        if (z < h - 1 && maze[z + 1, x] == 1)
                        {
                            var edge = CreateBlock(parent, $"EdgeB_{x}_{z}",
                                new Vector3(wx, -0.25f, wz + 0.85f),
                                new Vector3(CELL, 0.2f, 0.2f),
                                _edgeMat);
                            Object.DestroyImmediate(edge.GetComponent<BoxCollider>());
                            edge.tag = "TerrainBlock";
                        }
                    }

                    // 路径装饰：草丛、花、蘑菇、小罐子等
                    float deco = (float)rng.NextDouble();
                    if (deco < 0.2f && _grassPrefab != null)
                    {
                        var g = Object.Instantiate(_grassPrefab, new Vector3(
                            wx + (float)(rng.NextDouble() - 0.5) * 1.2f,
                            -0.2f,
                            wz + (float)(rng.NextDouble() - 0.5) * 1.2f
                        ), Quaternion.Euler(0, rng.Next(360), 0), parent);
                        g.transform.localScale = Vector3.one * 0.6f;
                        DestroyColliders(g);
                    }
                    else if (deco < 0.3f && _flowerPrefab != null)
                    {
                        var f = Object.Instantiate(_flowerPrefab, new Vector3(
                            wx + (float)(rng.NextDouble() - 0.5) * 1.0f,
                            -0.2f,
                            wz + (float)(rng.NextDouble() - 0.5) * 1.0f
                        ), Quaternion.Euler(0, rng.Next(360), 0), parent);
                        f.transform.localScale = Vector3.one * 0.5f;
                        DestroyColliders(f);
                    }
                    else if (deco < 0.33f && _mushroomPrefab != null)
                    {
                        var m = Object.Instantiate(_mushroomPrefab, new Vector3(
                            wx + (float)(rng.NextDouble() - 0.5) * 0.8f,
                            -0.2f,
                            wz + (float)(rng.NextDouble() - 0.5) * 0.8f
                        ), Quaternion.Euler(0, rng.Next(360), 0), parent);
                        m.transform.localScale = Vector3.one * 0.3f;
                        DestroyColliders(m);
                    }
                    else if (deco < 0.36f && _jarPrefab != null)
                    {
                        var jar = Object.Instantiate(_jarPrefab,
                            new Vector3(wx, -0.1f, wz),
                            Quaternion.Euler(0, rng.Next(360), 0), parent);
                        jar.transform.localScale = Vector3.one * 0.3f;
                        DestroyColliders(jar);
                    }
                    else if (deco < 0.38f && _cactusPrefab != null)
                    {
                        var cactus = Object.Instantiate(_cactusPrefab,
                            new Vector3(wx + (float)(rng.NextDouble() - 0.5) * 0.8f,
                                -0.3f,
                                wz + (float)(rng.NextDouble() - 0.5) * 0.8f),
                            Quaternion.Euler(0, rng.Next(360), 0), parent);
                        cactus.transform.localScale = Vector3.one * 0.5f;
                        DestroyColliders(cactus);
                    }
                }
            }
        }

        // ── 外围环境：废墟立柱 ──
#if UNITY_EDITOR
        if (_ruinsPrefabs != null)
        {
            float outerMinX = ORIGIN_X - 6f;
            float outerMaxX = ORIGIN_X + w * CELL + 6f;
            float outerMinZ = ORIGIN_Z - 4f;
            float outerMaxZ = ORIGIN_Z + h * CELL + 4f;
            for (int i = 0; i < 6; i++)
            {
                int pi = rng.Next(_ruinsPrefabs.Length);
                if (_ruinsPrefabs[pi] == null) continue;
                float rx = outerMinX + (float)rng.NextDouble() * (outerMaxX - outerMinX);
                float rz = outerMinZ + (float)rng.NextDouble() * (outerMaxZ - outerMinZ);
                if (rx > ORIGIN_X && rx < ORIGIN_X + w * CELL && rz > ORIGIN_Z && rz < ORIGIN_Z + h * CELL)
                    continue;
                var ruin = Object.Instantiate(_ruinsPrefabs[pi],
                    new Vector3(rx, -0.3f, rz),
                    Quaternion.Euler(0f, rng.Next(360), 0f), parent);
                ruin.transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.5f);
                DestroyColliders(ruin);
            }
        }

        // ── 外围密集树木/岩石 ──
        var treePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Tree_C1_9m_01.prefab");
        if (treePrefab != null)
        {
            for (int i = 0; i < 16; i++)
            {
                float ex = ORIGIN_X - 8f + (float)rng.NextDouble() * (w * CELL + 16f);
                float ez = ORIGIN_Z - 6f + (float)rng.NextDouble() * (h * CELL + 12f);
                if (ex > ORIGIN_X - 1f && ex < ORIGIN_X + w * CELL + 1f &&
                    ez > ORIGIN_Z - 1f && ez < ORIGIN_Z + h * CELL + 1f)
                    continue;
                var t = Object.Instantiate(treePrefab,
                    new Vector3(ex, -0.4f, ez),
                    Quaternion.Euler(0f, rng.Next(360), 0f), parent);
                t.transform.localScale = Vector3.one * (0.7f + (float)rng.NextDouble() * 0.5f);
                DestroyColliders(t);
            }
            for (int i = 0; i < 10; i++)
            {
                float ex = ORIGIN_X - 8f + (float)rng.NextDouble() * (w * CELL + 16f);
                float ez = ORIGIN_Z - 6f + (float)rng.NextDouble() * (h * CELL + 12f);
                if (ex > ORIGIN_X - 1f && ex < ORIGIN_X + w * CELL + 1f &&
                    ez > ORIGIN_Z - 1f && ez < ORIGIN_Z + h * CELL + 1f)
                    continue;
                var rPrefab = _rockPrefab != null ? _rockPrefab :
                    (_aurynRocks != null && _aurynRocks.Length > 0 ? _aurynRocks[0] : null);
                if (rPrefab != null)
                {
                    var r = Object.Instantiate(rPrefab,
                        new Vector3(ex, -0.3f, ez),
                        Quaternion.Euler(0f, rng.Next(360), 0f), parent);
                    r.transform.localScale = Vector3.one * (0.6f + (float)rng.NextDouble() * 0.5f);
                    DestroyColliders(r);
                }
            }
        }
#endif

        FindSpawnAndDestination(maze, w, h);
    }

    private static GameObject CreateBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static void DestroyColliders(GameObject go)
    {
        var cols = go.GetComponentsInChildren<Collider>(true);
        foreach (var c in cols) Object.DestroyImmediate(c);
    }

    private static void FindSpawnAndDestination(int[,] maze, int w, int h)
    {
        SpawnPoints.Clear();
        DestinationPoints.Clear();

        // Spawn points: all left-edge path cells
        for (int z = 0; z < h; z++)
        {
            if (maze[z, 0] == 0)
            {
                float wx = ORIGIN_X + CELL * 0.5f;
                float wz = ORIGIN_Z + z * CELL + CELL * 0.5f;
                SpawnPoints.Add(new Vector3(wx, 0.1f, wz));
            }
        }

        // Destinations: one per corridor section at right edge.
        // Find full-wall separator rows to define corridor sections.
        var sepRows = new List<int>();
        for (int z = 0; z < h; z++)
        {
            bool allWall = true;
            for (int x = 0; x < w; x++)
                if (maze[z, x] == 0) { allWall = false; break; }
            if (allWall) sepRows.Add(z);
        }

        float destX = ORIGIN_X + (w - 1) * CELL + CELL * 0.5f;

        // Each pair of separator rows defines a corridor band
        for (int s = 0; s < sepRows.Count - 1; s++)
        {
            int zStart = sepRows[s] + 1;
            int zEnd = sepRows[s + 1] - 1;
            if (zStart > zEnd) continue;

            int bestZ = -1;
            int midZ = (zStart + zEnd) / 2;
            for (int z = zStart; z <= zEnd; z++)
            {
                if (maze[z, w - 1] == 0)
                {
                    // Prefer row closest to the bottom of the corridor band
                    // (enemies exit at the last open row in 2-row corridors)
                    if (bestZ == -1 || Mathf.Abs(z - zEnd) < Mathf.Abs(bestZ - zEnd))
                        bestZ = z;
                }
            }
            if (bestZ >= 0)
            {
                float destZ = ORIGIN_Z + bestZ * CELL + CELL * 0.5f;
                DestinationPoints.Add(new Vector3(destX, 0.1f, destZ));
            }
        }

        // Fallback: if no sep rows found (e.g. single corridor), scan all right-edge cells
        if (DestinationPoints.Count == 0)
        {
            int bestZ = -1;
            for (int z = 0; z < h; z++)
            {
                if (maze[z, w - 1] == 0)
                {
                    if (bestZ == -1 || Mathf.Abs(z - h / 2) < Mathf.Abs(bestZ - h / 2))
                        bestZ = z;
                }
            }
            if (bestZ >= 0)
            {
                float destZ = ORIGIN_Z + bestZ * CELL + CELL * 0.5f;
                DestinationPoints.Add(new Vector3(destX, 0.1f, destZ));
            }
        }

        if (DestinationPoints.Count > 0)
            DestinationPoint = DestinationPoints[DestinationPoints.Count / 2];
        else
            DestinationPoint = Vector3.zero;

        Debug.Log($"[MazeGen] {DestinationPoints.Count} destinations");
    }

    private static void GenerateFlat(Transform parent)
    {
        var block = CreateBlock(parent, "Block_Ground",
            Vector3.zero,
            new Vector3(28, 1, 22),
            _groundMat);
        block.tag = "TerrainBlock";
    }
}
}
