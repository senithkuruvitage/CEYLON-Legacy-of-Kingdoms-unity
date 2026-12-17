
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Ceylon.Core;

namespace Ceylon.EditorTools
{
    public static class HistoricalArtworkImporter
    {
        private const string ArtworkFolder =
            "Assets/_CEYLON/UI/HistoricalAtlas/Assets/Campaigns";

        private const string CampaignFolder =
            "Assets/_CEYLON/Resources/Campaigns";

        private const int MaxTextureSize = 1024;

        [MenuItem(
            "CEYLON/Historical Atlas/Import Chapter Artwork")]
        public static void ImportArtwork()
        {
            AssetDatabase.Refresh();

            if (!Directory.Exists(ArtworkFolder))
            {
                Debug.LogError(
                    "[CEYLON ARTWORK] Artwork folder not found."
                );

                return;
            }

            var images = Directory
                .GetFiles(ArtworkFolder, "*.png")
                .ToDictionary(
                    file => Path.GetFileNameWithoutExtension(file),
                    file => file.Replace('\\', '/'),
                    StringComparer.OrdinalIgnoreCase
                );

            var chapters = AssetDatabase
                .FindAssets(
                    "t:CampaignData",
                    new[] { CampaignFolder }
                )
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(path =>
                    AssetDatabase.LoadAssetAtPath<CampaignData>(
                        path
                    )
                )
                .Where(chapter =>
                    chapter != null &&
                    chapter.campaignOrder >= 1 &&
                    chapter.campaignOrder <= 15
                )
                .OrderBy(chapter => chapter.campaignOrder)
                .ToArray();

            if (chapters.Length != 15 ||
                chapters.Select(c => c.campaignOrder)
                    .Distinct().Count() != 15)
            {
                Debug.LogError(
                    "[CEYLON ARTWORK] Expected 15 unique chapters."
                );

                return;
            }

            var assignments =
                new List<(CampaignData chapter, string path)>();

            // Validate everything before making changes.

            foreach (var chapter in chapters)
            {
                string expectedName =
                    $"Ceylon_Chapter_{chapter.campaignOrder:00}_" +
                    chapter.campaignId;

                if (!images.TryGetValue(
                    expectedName,
                    out string imagePath))
                {
                    Debug.LogError(
                        $"[CEYLON ARTWORK] Missing: {expectedName}.png"
                    );

                    return;
                }

                if (!(AssetImporter.GetAtPath(imagePath)
                    is TextureImporter))
                {
                    Debug.LogError(
                        $"[CEYLON ARTWORK] Invalid texture: {imagePath}"
                    );

                    return;
                }

                assignments.Add((chapter, imagePath));
            }

            int imported = 0;
            int assigned = 0;

            try
            {
                foreach (var item in assignments)
                {
                    EditorUtility.DisplayProgressBar(
                        "CEYLON Historical Artwork",
                        item.chapter.titleEnglish,
                        assigned / 15f
                    );

                    var importer =
                        (TextureImporter)AssetImporter.GetAtPath(
                            item.path
                        );

                    bool needsImport =
                        importer.textureType !=
                            TextureImporterType.Sprite ||
                        importer.spriteImportMode !=
                            SpriteImportMode.Single ||
                        importer.maxTextureSize != MaxTextureSize ||
                        importer.mipmapEnabled ||
                        importer.isReadable ||
                        importer.textureCompression !=
                            TextureImporterCompression.Compressed ||
                        importer.npotScale !=
                            TextureImporterNPOTScale.None ||
                        importer.filterMode != FilterMode.Bilinear ||
                        importer.wrapMode != TextureWrapMode.Clamp ||
                        !importer.sRGBTexture;

                    if (needsImport)
                    {
                        importer.textureType =
                            TextureImporterType.Sprite;

                        importer.spriteImportMode =
                            SpriteImportMode.Single;

                        importer.maxTextureSize = MaxTextureSize;

                        importer.mipmapEnabled = false;
                        importer.isReadable = false;

                        importer.textureCompression =
                            TextureImporterCompression.Compressed;

                        importer.npotScale =
                            TextureImporterNPOTScale.None;

                        importer.filterMode = FilterMode.Bilinear;
                        importer.wrapMode = TextureWrapMode.Clamp;
                        importer.sRGBTexture = true;

                        importer.SaveAndReimport();

                        imported++;
                    }

                    Sprite sprite =
                        AssetDatabase.LoadAssetAtPath<Sprite>(
                            item.path
                        );

                    if (sprite == null)
                    {
                        throw new InvalidOperationException(
                            $"Unable to load Sprite: {item.path}"
                        );
                    }

                    if (item.chapter.campaignArtwork != sprite)
                    {
                        Undo.RecordObject(
                            item.chapter,
                            "Assign Historical Artwork"
                        );

                        item.chapter.campaignArtwork = sprite;

                        EditorUtility.SetDirty(item.chapter);
                    }

                    assigned++;

                    Debug.Log(
                        $"[CEYLON ARTWORK] Assigned " +
                        $"{item.chapter.campaignOrder:00}: " +
                        item.chapter.titleEnglish
                    );
                }

                AssetDatabase.SaveAssets();

                Debug.Log(
                    "[CEYLON ARTWORK] Import completed successfully.\n" +
                    $"Textures optimized: {imported}\n" +
                    $"Chapter artworks assigned: {assigned}/15\n" +
                    "Chapter 16 unchanged."
                );
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
