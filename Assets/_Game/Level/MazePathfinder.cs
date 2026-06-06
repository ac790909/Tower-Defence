using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Level
{
    /// <summary>
    /// Grid-based path system for maze levels.
    /// Uses BFS distance map: precompute distance from every cell to destination.
    /// Each enemy then simply moves to the neighboring cell with the lowest distance.
    /// This is O(1) per enemy per frame and O(grid) per rebuild.
    /// </summary>
    public static class MazePathfinder
    {
        private static int[,] distMap; // distance to destination, -1 = wall
        private static int gridW, gridH;
        private static float cellSize = 2f;
        private static float originX, originZ;
        public static bool IsReady { get; private set; } = false;

        /// <summary>Build distance map from ALL destination cells outward through walkable cells.</summary>
        public static void BuildMap(int[,] mazeGrid, int mw, int mh, float cellSz, float ox, float oz,
                                    System.Collections.Generic.List<(int gx, int gz)> destCells)
        {
            cellSize = cellSz;
            originX = ox;
            originZ = oz;
            gridW = mw;
            gridH = mh;
            distMap = new int[gridW, gridH];

            // Initialize: -1 = wall/unreachable
            for (int x = 0; x < gridW; x++)
                for (int z = 0; z < gridH; z++)
                    distMap[x, z] = mazeGrid[z, x] == 0 ? int.MaxValue : -1;

            // BFS from ALL destination cells (multi-source)
            var queue = new Queue<(int x, int z)>();
            foreach (var d in destCells)
            {
                int gx = UnityEngine.Mathf.Clamp(d.gx, 0, gridW - 1);
                int gz = UnityEngine.Mathf.Clamp(d.gz, 0, gridH - 1);
                if (distMap[gx, gz] == int.MaxValue) // walkable
                {
                    distMap[gx, gz] = 0;
                    queue.Enqueue((gx, gz));
                }
            }

            if (queue.Count == 0)
            {
                Debug.LogError("[MazePath] No valid destination cells!");
                IsReady = false;
                return;
            }

            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                int cd = distMap[cx, cz];

                for (int i = 0; i < 4; i++)
                {
                    int nx = cx + dx[i], nz = cz + dz[i];
                    if (nx < 0 || nx >= gridW || nz < 0 || nz >= gridH) continue;
                    if (distMap[nx, nz] != int.MaxValue) continue; // wall or already visited
                    distMap[nx, nz] = cd + 1;
                    queue.Enqueue((nx, nz));
                }
            }

            IsReady = true;
            int destCount = destCells.Count;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append($"[MazePath] Build complete, destinations:");
            foreach (var d in destCells)
                sb.Append($" ({d.gx},{d.gz})");
            sb.Append($", {destCount} destinations");
            Debug.Log(sb.ToString());
        }

        /// <summary>Pick a direction toward destination. Deterministic: prefers East→West→South→North.</summary>
        private static (int x, int z) PickDirection(int cx, int cz)
        {
            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };
            int currentDist = distMap[cx, cz];
            if (currentDist <= 0) return (cx, cz);

            // Return the first valid neighbor with strictly lower distance
            // This is DETERMINISTIC — all enemies from the same spawn follow the same path
            for (int i = 0; i < 4; i++)
            {
                int nx = cx + dx[i], nz = cz + dz[i];
                if (nx < 0 || nx >= gridW || nz < 0 || nz >= gridH) continue;
                if (distMap[nx, nz] >= 0 && distMap[nx, nz] < currentDist)
                    return (nx, nz);
            }

            return (cx, cz); // stuck
        }

        /// <summary>Get next step toward destination from current grid position.</summary>
        public static Vector3? GetNextStep(Vector3 currentWorldPos)
        {
            if (!IsReady) return null;

            int gx = Mathf.FloorToInt((currentWorldPos.x - originX) / cellSize);
            int gz = Mathf.FloorToInt((currentWorldPos.z - originZ) / cellSize);
            gx = Mathf.Clamp(gx, 0, gridW - 1);
            gz = Mathf.Clamp(gz, 0, gridH - 1);

            if (distMap[gx, gz] <= 0) return null;

            var (nx, nz) = PickDirection(gx, gz);
            if (nx == gx && nz == gz) return null;

            return new Vector3(originX + nx * cellSize + cellSize * 0.5f, 0.1f,
                               originZ + nz * cellSize + cellSize * 0.5f);
        }

        /// <summary>Get a full path from a world position to destination (for visualization).</summary>
        public static List<Vector3> GetFullPath(Vector3 startWorldPos)
        {
            var path = new List<Vector3>();
            if (!IsReady) return path;

            int gx = Mathf.FloorToInt((startWorldPos.x - originX) / cellSize);
            int gz = Mathf.FloorToInt((startWorldPos.z - originZ) / cellSize);
            gx = Mathf.Clamp(gx, 0, gridW - 1);
            gz = Mathf.Clamp(gz, 0, gridH - 1);

            int safety = 0;
            while (distMap[gx, gz] > 0 && safety < 200)
            {
                safety++;
                var (nx, nz) = PickDirection(gx, gz);
                if (nx == gx && nz == gz) break;

                path.Add(new Vector3(originX + nx * cellSize + cellSize * 0.5f, 0.1f,
                                     originZ + nz * cellSize + cellSize * 0.5f));
                gx = nx; gz = nz;
            }

            return path;
        }
    }
}
