using UnityEngine;
using UnityEditor;
using UnityEngine.TextCore.Text;

namespace Ceylon.EditorTools
{
    public static class FontAssetGenerator
    {
        private const string Root =
            "Assets/_CEYLON/UI/Assets/Fonts";

        [MenuItem("CEYLON/UI/Generate Font Assets")]
        public static void Generate()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[CEYLON FONT] Stop Play Mode first."
                );
                return;
            }

            FontAsset english = CreateFont(
                "English/NotoSans.ttf",
                "NotoSans"
            );

            FontAsset sinhala = CreateFont(
                "Sinhala/NotoSansSinhala.ttf",
                "NotoSansSinhala"
            );

            FontAsset tamil = CreateFont(
                "Tamil/NotoSansTamil.ttf",
                "NotoSansTamil"
            );

            FontAsset historical = CreateFont(
                "Historical/Cinzel.ttf",
                "Cinzel"
            );

            if (english == null ||
                sinhala == null ||
                tamil == null ||
                historical == null)
            {
                Debug.LogError(
                    "[CEYLON FONT] Font generation incomplete."
                );
                return;
            }

            AddFallback(english, sinhala);
            AddFallback(english, tamil);

            AddFallback(sinhala, english);
            AddFallback(tamil, english);

            AddFallback(historical, english);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[CEYLON FONT] All four font assets generated."
            );
        }

        private static FontAsset CreateFont(
            string source,
            string assetName)
        {
            string output =
                $"{Root}/Generated/{assetName}.asset";

            FontAsset existing =
                AssetDatabase.LoadAssetAtPath<FontAsset>(
                    output
                );

            if (existing != null)
                return existing;

            Font font =
                AssetDatabase.LoadAssetAtPath<Font>(
                    $"{Root}/{source}"
                );

            if (font == null)
            {
                Debug.LogError(
                    $"[CEYLON FONT] Missing font: {source}"
                );

                return null;
            }

            FontAsset asset =
                FontAsset.CreateFontAsset(font);

            if (asset == null)
            {
                Debug.LogError(
                    $"[CEYLON FONT] Creation failed: {assetName}"
                );

                return null;
            }

            asset.name = assetName;

            AssetDatabase.CreateAsset(asset, output);

            if (asset.material != null &&
                !AssetDatabase.Contains(asset.material))
            {
                AssetDatabase.AddObjectToAsset(
                    asset.material,
                    asset
                );
            }

            foreach (Texture2D texture in asset.atlasTextures)
            {
                if (texture != null &&
                    !AssetDatabase.Contains(texture))
                {
                    AssetDatabase.AddObjectToAsset(
                        texture,
                        asset
                    );
                }
            }

            EditorUtility.SetDirty(asset);

            Debug.Log(
                $"[CEYLON FONT] Created: {assetName}"
            );

            return asset;
        }

        private static void AddFallback(
            FontAsset primary,
            FontAsset fallback)
        {
            if (primary == null || fallback == null)
                return;

            if (primary.fallbackFontAssetTable == null)
            {
                primary.fallbackFontAssetTable =
                    new System.Collections.Generic.List<FontAsset>();
            }

            if (!primary.fallbackFontAssetTable.Contains(fallback))
            {
                primary.fallbackFontAssetTable.Add(fallback);
                EditorUtility.SetDirty(primary);
            }
        }
    }
}
