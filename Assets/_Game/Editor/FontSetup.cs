using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.TextCore.LowLevel;

public class FontSetup
{
    [MenuItem("Tower Defense/Font/Generate Chinese Font")]
    public static void GenerateChineseFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansSC-Regular.ttf");
        if (font == null)
        {
            Debug.LogError("未找到字体文件！请确认 Assets/Fonts/NotoSansSC-Regular.ttf 存在");
            return;
        }

        // 先删除旧的无效资产
        AssetDatabase.DeleteAsset("Assets/Fonts/NotoSansSC-SDF.asset");
        AssetDatabase.Refresh();

        // 用 Static 模式创建，生成基础字符图集
        var sdf = TMP_FontAsset.CreateFontAsset(
            font,
            90,                      // 采样大小
            8,                       // 内边距
            GlyphRenderMode.SDFAA,   // SDF 渲染
            2048,                    // 图集宽度
            2048,                    // 图集高度
            AtlasPopulationMode.Static,
            false
        );

        if (sdf == null)
        {
            Debug.LogError("CreateFontAsset 失败！");
            return;
        }

        // 保存资产
        string path = "Assets/Fonts/NotoSansSC-SDF.asset";
        AssetDatabase.CreateAsset(sdf, path);
        if (sdf.material != null)
            AssetDatabase.AddObjectToAsset(sdf.material, sdf);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 重新加载以确保引用正确
        sdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (sdf == null)
        {
            Debug.LogError("保存后重新加载失败");
            return;
        }

        // 设置为 Dynamic 模式，支持运行时中文字符渲染
        sdf.atlasPopulationMode = AtlasPopulationMode.Dynamic;

        EditorUtility.SetDirty(sdf);
        AssetDatabase.SaveAssets();

        // 设置为 TMP 默认字体
        var settings = TMP_Settings.LoadDefaultSettings();
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_defaultFontAsset");
            prop.objectReferenceValue = sdf;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
        }

        Debug.Log($"✅ 中文字体设置完成！\n" +
                  $"字体: {sdf.name}\n" +
                  $"图集: {sdf.atlasTexture?.width}x{sdf.atlasTexture?.height}\n" +
                  $"字符数: {sdf.characterTable.Count}\n" +
                  $"材质: {sdf.material?.name}\n" +
                  $"模式: {sdf.atlasPopulationMode}");
    }
}
