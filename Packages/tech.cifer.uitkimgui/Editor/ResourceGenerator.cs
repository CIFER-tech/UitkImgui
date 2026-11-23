using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace UitkImgui.Editor
{
    // バイナリの assets (FontAsset など) を作り直すためのもの。通常の利用では実行しない
    public static class ResourceGenerator
    {
        private const string ResourcesDirectory = "Packages/tech.cifer.uitkimgui/Runtime/Resources/UitkImgui";
        private const string FontName = "NotoSansJP-Medium";
        private const int SamplingPointSize = 64;
        private const int AtlasPadding = 6;
        private const int AtlasSize = 1024;

        [MenuItem("Tools/UitkImgui/Generate Resources")]
        public static void Generate()
        {
            var fontAsset = CreateFontAsset();
            var textSettings = CreateTextSettings(fontAsset);
            CreatePanelSettings(textSettings);
            AssetDatabase.SaveAssets();
        }

        private static FontAsset CreateFontAsset()
        {
            var assetPath = ResourcesDirectory + "/Fonts/" + FontName + " SDF.asset";
            AssetDatabase.DeleteAsset(assetPath);

            var font = AssetDatabase.LoadAssetAtPath<Font>(ResourcesDirectory + "/Fonts/" + FontName + ".otf");
            var fontAsset = FontAsset.CreateFontAsset(
                font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic);
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            // Dynamic なので、Editor で文字を表示すると、字形とアトラスがこのアセットへ追加される。
            // その変更はコミットせず、必要なら Generate Resources で作り直す
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            foreach (var atlasTexture in fontAsset.atlasTextures)
            {
                AssetDatabase.AddObjectToAsset(atlasTexture, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        private static PanelTextSettings CreateTextSettings(FontAsset fontAsset)
        {
            var assetPath = ResourcesDirectory + "/PanelTextSettings.asset";
            AssetDatabase.DeleteAsset(assetPath);

            var textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
            textSettings.defaultFontAsset = fontAsset;
            AssetDatabase.CreateAsset(textSettings, assetPath);
            return textSettings;
        }

        private static void CreatePanelSettings(PanelTextSettings textSettings)
        {
            var assetPath = ResourcesDirectory + "/PanelSettings.asset";
            AssetDatabase.DeleteAsset(assetPath);

            var panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ResourcesDirectory + "/UitkImgui.tss");
            panelSettings.textSettings = textSettings;
            panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            AssetDatabase.CreateAsset(panelSettings, assetPath);
        }
    }
}
