using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Level
{
    /// <summary>
    /// Stores a 15x13 maze grid with explicit spawn points and destination.
    /// 0=path, 1=wall. Custom MazeConfigEditor provides visual editing.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMaze", menuName = "Tower Defense/Config/Maze Config")]
    public class MazeConfig : ScriptableObject
    {
        // Public so the custom editor can use SerializedProperty to save changes properly
        public string[] rows = new string[13]
        {
            "111111111111111",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "111111111111111",
        };

        public Vector2Int[] spawnPoints = new Vector2Int[]
        {
            new Vector2Int(0, 1),
            new Vector2Int(0, 6),
            new Vector2Int(0, 11),
        };

        public Vector2Int[] destinations = new Vector2Int[]
        {
            new Vector2Int(14, 3),
            new Vector2Int(14, 7),
            new Vector2Int(14, 11),
        };

        public const int WIDTH = 15;
        public const int HEIGHT = 13;

        /// <summary>Get the maze grid as int[,] for the pathfinder.</summary>
        public int[,] ToGrid()
        {
            int[,] grid = new int[HEIGHT, WIDTH];
            for (int z = 0; z < HEIGHT && z < rows.Length; z++)
            {
                string row = rows[z];
                if (string.IsNullOrEmpty(row)) continue;
                for (int x = 0; x < WIDTH && x < row.Length; x++)
                    grid[z, x] = (row[x] == '1') ? 1 : 0;
            }
            return grid;
        }
    }
}
