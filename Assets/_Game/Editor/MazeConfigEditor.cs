using UnityEngine;
using UnityEditor;
using TowerDefense.Level;

namespace TowerDefense.Editor
{
/// <summary>
/// Custom Inspector for MazeConfig.
/// Left-click to toggle wall/path.
/// Right-click set spawn, Shift+Right-click set destination.
/// </summary>
[CustomEditor(typeof(MazeConfig))]
public class MazeConfigEditor : UnityEditor.Editor
{
    private const int CELL_SIZE = 30;
    private const int GRID_W = 15;
    private const int GRID_H = 13;

    private SerializedProperty rowsProp;
    private SerializedProperty spawnPointsProp;
    private SerializedProperty destinationsProp;

    private void OnEnable()
    {
        rowsProp = serializedObject.FindProperty("rows");
        spawnPointsProp = serializedObject.FindProperty("spawnPoints");
        destinationsProp = serializedObject.FindProperty("destinations");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        MazeConfig config = (MazeConfig)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Maze Editor", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Left-click: toggle wall/path    Right-click: set spawn", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Shift+Right-click: set destination    S=Save", EditorStyles.miniLabel);
        EditorGUILayout.Space(5);

        bool changed = false;

        // Current spawns & destinations for hit-testing
        Vector2Int[] spawns = GetSpawnPoints(spawnPointsProp);
        Vector2Int[] dests = GetDestinations(destinationsProp);

        EditorGUILayout.BeginVertical();
        var cellStyle = new GUIStyle(EditorStyles.boldLabel);
        cellStyle.alignment = TextAnchor.MiddleCenter;
        cellStyle.normal.textColor = Color.white;
        // Draw from bottom row to top row so that editor matches in-game camera view
        for (int zi = GRID_H - 1; zi >= 0; zi--)
        {
            int z = zi;
            SerializedProperty rowProp = rowsProp.GetArrayElementAtIndex(z);
            string row = rowProp.stringValue;
            if (string.IsNullOrEmpty(row) || row.Length < GRID_W)
                row = new string('0', GRID_W);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(10);

            for (int x = 0; x < GRID_W; x++)
            {
                bool isWall = (row[x] == '1');
                bool isSpawn = IsSet(x, z, spawns);
                bool isDest = IsSet(x, z, dests);

                // Determine appearance
                string label;
                Color bgColor;

                if (isSpawn)
                {
                    bgColor = new Color(0.0f, 0.7f, 0.0f);
                    label = "S";
                }
                else if (isDest)
                {
                    bgColor = new Color(1.0f, 0.0f, 0.0f);
                    label = "E";
                }
                else if (isWall)
                {
                    bgColor = new Color(0.55f, 0.55f, 0.55f);
                    label = "";
                }
                else
                {
                    bgColor = new Color(0.15f, 0.15f, 0.15f);
                    label = "";
                }

                // Detect mouse events before drawing
                var rect = GUILayoutUtility.GetRect(CELL_SIZE, CELL_SIZE);
                Event evt = Event.current;

                if (evt.type == EventType.MouseDown && rect.Contains(evt.mousePosition))
                {
                    if (evt.button == 0)
                    {
                        // Left-click: toggle wall/path
                        char[] chars = row.ToCharArray();
                        bool willBeWall = !isWall;
                        chars[x] = willBeWall ? '1' : '0';
                        rowProp.stringValue = new string(chars);
                        // If setting to wall, remove any spawn/dest markers on this cell
                        if (willBeWall)
                        {
                            RemoveCell(spawnPointsProp, x, z);
                            RemoveCell(destinationsProp, x, z);
                        }
                        changed = true;
                        evt.Use();
                    }
                    else if (evt.button == 1)
                    {
                        // Set cell to path first (guarantee BFS can reach)
                        EnsurePath(rowsProp, x, z);
                        if (evt.shift)
                        {
                            // Shift+Right-click: toggle destination
                            ToggleCell(destinationsProp, x, z);
                        }
                        else
                        {
                            // Right-click: toggle spawn
                            ToggleCell(spawnPointsProp, x, z);
                        }
                        changed = true;
                        evt.Use();
                    }
                }

                // Draw background rect
                EditorGUI.DrawRect(rect, bgColor);
                // Draw text label on top
                GUI.Label(rect, label, cellStyle);
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();

        // Legend
        EditorGUILayout.Space(8);
        EditorGUILayout.BeginHorizontal();
        DrawLegend(new Color(0.55f, 0.55f, 0.55f), "Wall");
        DrawLegend(new Color(0.15f, 0.15f, 0.15f), "Path");
        DrawLegend(new Color(0.0f, 0.7f, 0.0f), "Spawn");
        DrawLegend(new Color(1.0f, 0.0f, 0.0f), "Dest");
        EditorGUILayout.EndHorizontal();

        // Stats
        int wallCount = 0, pathCount = 0;
        for (int z = 0; z < GRID_H; z++)
            for (int x = 0; x < GRID_W; x++)
                if (rowsProp.GetArrayElementAtIndex(z).stringValue[x] == '1') wallCount++; else pathCount++;
        EditorGUILayout.LabelField($"Walls: {wallCount}  Paths: {pathCount}  Spawns: {spawns.Length}  Dests: {dests.Length}");

        // Buttons
        EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear (all path)", GUILayout.Height(28)))
        {
            for (int z = 0; z < GRID_H; z++)
                rowsProp.GetArrayElementAtIndex(z).stringValue = new string('0', GRID_W);
            changed = true;
        }
        if (GUILayout.Button("Fill (all wall)", GUILayout.Height(28)))
        {
            for (int z = 0; z < GRID_H; z++)
                rowsProp.GetArrayElementAtIndex(z).stringValue = new string('1', GRID_W);
            changed = true;
        }
        EditorGUILayout.EndHorizontal();

        if (changed)
        {
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
            GUI.changed = true;
            Repaint();
        }

        // Raw data below (foldable)
        EditorGUILayout.Space(15);
        EditorGUILayout.LabelField("Raw Data", EditorStyles.boldLabel);
        DrawDefaultInspector();
    }

    private bool IsSet(int x, int z, Vector2Int[] points)
    {
        foreach (var p in points)
            if (p.x == x && p.y == z) return true;
        return false;
    }

    private Vector2Int[] GetSpawnPoints(SerializedProperty prop)
    {
        var list = new System.Collections.Generic.List<Vector2Int>();
        for (int i = 0; i < prop.arraySize; i++)
            list.Add(prop.GetArrayElementAtIndex(i).vector2IntValue);
        return list.ToArray();
    }

    private Vector2Int[] GetDestinations(SerializedProperty prop)
    {
        var list = new System.Collections.Generic.List<Vector2Int>();
        for (int i = 0; i < prop.arraySize; i++)
            list.Add(prop.GetArrayElementAtIndex(i).vector2IntValue);
        return list.ToArray();
    }

    private void DrawLegend(Color color, string label)
    {
        EditorGUILayout.BeginHorizontal(GUILayout.Width(100));
        var rect = GUILayoutUtility.GetRect(16, 16);
        EditorGUI.DrawRect(rect, color);
        EditorGUILayout.LabelField(label, EditorStyles.miniLabel, GUILayout.Width(70));
        EditorGUILayout.EndHorizontal();
    }

    private void EnsurePath(SerializedProperty rows, int x, int z)
    {
        var row = rows.GetArrayElementAtIndex(z);
        char[] chars = row.stringValue.ToCharArray();
        if (chars[x] == '1')
        {
            chars[x] = '0';
            row.stringValue = new string(chars);
        }
    }

    private void ToggleCell(SerializedProperty prop, int x, int z)
    {
        int idx = FindCell(prop, x, z);
        if (idx >= 0)
            prop.DeleteArrayElementAtIndex(idx);
        else
        {
            prop.InsertArrayElementAtIndex(prop.arraySize);
            prop.GetArrayElementAtIndex(prop.arraySize - 1).vector2IntValue = new Vector2Int(x, z);
        }
    }

    private void RemoveCell(SerializedProperty prop, int x, int z)
    {
        int idx = FindCell(prop, x, z);
        if (idx >= 0)
            prop.DeleteArrayElementAtIndex(idx);
    }

    private int FindCell(SerializedProperty prop, int x, int z)
    {
        for (int i = 0; i < prop.arraySize; i++)
        {
            var v = prop.GetArrayElementAtIndex(i).vector2IntValue;
            if (v.x == x && v.y == z) return i;
        }
        return -1;
    }
}

}
