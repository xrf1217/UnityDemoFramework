using UnityEngine;
using System.Collections.Generic;
using UnityEditor;

namespace Editor.AutoImporter
{
    public class AutoSpriteImporter : AssetPostprocessor
    {
        private static readonly List<string> TargetFolders = new List<string>()
        {
            "Assets/Res/ImageSprite",
            "Assets/Res/UISprite"
        };

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            foreach (var assetPath in importedAssets)
            {
                if (!assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                foreach (var folder in TargetFolders)
                {
                    if (assetPath.StartsWith(folder))
                    {
                        ImportToSprite(assetPath);
                        break;
                    }
                }
            }
        }

        private static void ImportToSprite(string assetPath)
        {
            // 获取 Importer
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;
            bool changed = false;

            // 设置为 Sprite
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single; // 单图
                changed = true;
            }

            // 开启透明通道
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            // 保存
            if (changed)
            {
                importer.SaveAndReimport();
                Debug.Log($"[AutoSpriteImporter] 自动将 {assetPath} 设为 Sprite");
            }
        }
    }
}