using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shanhai.EditorTools
{
    /// <summary>
    /// 自动为 Assets/Resources/Art 下的图片套用导入设置：
    ///   Pixel/Player、Pixel/NPC、Pixel/Props ：16 PPU、Point 过滤、脚底枢轴（BottomCenter）
    ///   Pixel/Ground                         ：16 PPU、Point 过滤、居中
    ///   Items（物品图标 24×24）              ：16 PPU、Point 过滤、居中
    ///   UI                                   ：100 PPU、Bilinear、居中，九宫格图片带边框（border 直接写进资源）
    ///   Portraits                            ：100 PPU、Bilinear、居中、最大 2048（动漫立绘）
    /// 全部：Sprite(Single)、不压缩、无 mipmap、Clamp、可读、FullRect。
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        const string ArtRoot = "Assets/Resources/Art/";

        /// <summary>UI 九宫格图片的边框（左、下、右、上），与 UIFactory 里使用的边框一致。</summary>
        static Vector4 UIBorder(string name)
        {
            switch (name)
            {
                case "panel": return new Vector4(12, 12, 12, 12);
                case "panel_dark": return new Vector4(10, 10, 10, 10);
                case "panel_story": return new Vector4(14, 14, 14, 14);
                case "btn":
                case "btn_primary": return new Vector4(10, 10, 10, 10);
                case "input": return new Vector4(8, 8, 8, 8);
                case "name_plate": return new Vector4(10, 10, 10, 10);
                case "swatch_frame": return new Vector4(6, 6, 6, 6);
                case "slot":
                case "slot_sel": return new Vector4(6, 6, 6, 6);
                case "bar_bg": return new Vector4(6, 6, 6, 6);
                case "prompt_bg":
                case "toast_bg": return new Vector4(8, 8, 8, 8);
                default: return Vector4.zero;
            }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            string rel = assetPath.Substring(ArtRoot.Length).Replace('\\', '/');
            bool isItem = rel.StartsWith("Items/");
            bool isPixel = rel.StartsWith("Pixel/") || isItem;
            bool isGround = rel.StartsWith("Pixel/Ground/");
            bool isUI = rel.StartsWith("UI/");
            bool isPortrait = rel.StartsWith("Portraits/");
            bool isBeastPortrait = rel.StartsWith("Beasts/");
            bool footPivot = isPixel && !isGround && !isItem;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = (isPixel || isBeastPortrait) ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = isPixel ? 16f : 100f;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.filterMode = isPixel ? FilterMode.Point : FilterMode.Bilinear;
            settings.spritePixelsPerUnit = isPixel ? 16f : 100f;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 1;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.spriteBorder = isUI ? UIBorder(Path.GetFileNameWithoutExtension(assetPath)) : Vector4.zero;
            if (footPivot)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 0f);
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
            }
            importer.SetTextureSettings(settings);
            if (isPortrait) importer.maxTextureSize = 2048;
        }
    }
}
