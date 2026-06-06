using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace TowerDefense.Editor
{
public class InputFixer
{
    [MenuItem("Tower Defense/Fix Input System")]
    public static void FixInput()
    {
        // Set active input handling to Both
        string symbols = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone);
        if (!symbols.Contains("ENABLE_INPUT_SYSTEM"))
        {
            if (symbols.Length > 0) symbols += ";";
            symbols += "ENABLE_INPUT_SYSTEM";
        }
        if (!symbols.Contains("ENABLE_LEGACY_INPUT_MANAGER"))
        {
            symbols += ";ENABLE_LEGACY_INPUT_MANAGER";
        }
        PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone, symbols);

        // Set activeInputHandler to Both
        var inputManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
        if (inputManager.Length > 0)
        {
            SerializedObject so = new SerializedObject(inputManager[0]);
            SerializedProperty prop = so.FindProperty("m_ActiveInputHandler");
            if (prop != null)
            {
                prop.intValue = 2; // Both
                so.ApplyModifiedProperties();
            }
        }

        Debug.Log("Input fix applied! Both input systems are now active.");
        EditorUtility.DisplayDialog("Input Fix", "Both input systems enabled. Restart editor for changes to take effect.", "OK");
    }
}

}
