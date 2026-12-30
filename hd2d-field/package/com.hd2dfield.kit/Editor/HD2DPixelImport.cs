// HD2DPixelImport.cs: import settings for pixel art. Point filter, no compression, no mipmaps, size as it is.
// - Boards: Sprite, 32 pixels per unit (32 px = 1 m), clamp, pivot at the middle of the foot.
// - Tiles: Default, repeat. Laid in world space, 32 px = 1 m.
// Applied to every PNG below /HD2DArt/Sprites/ and /HD2DArt/Textures/, and to the art of this package.
// By hand: select pictures in the Project window, then menu HD2D Kit/Import.
using UnityEditor;
using UnityEngine;

namespace HD2DKit.Editor
{
    public class HD2DPixelImport : AssetPostprocessor
    {
        const string Pkg = "Packages/com.hd2dfield.kit/Art/";
        static bool IsSprite(string p) => p.Contains("/HD2DArt/Sprites/") || p.StartsWith(Pkg + "Sprites/");
        static bool IsTexture(string p) => p.Contains("/HD2DArt/Textures/") || p.StartsWith(Pkg + "Textures/");

        void OnPreprocessTexture()
        {
            if (!assetPath.EndsWith(".png")) return;
            var ti = (TextureImporter)assetImporter;
            if (IsSprite(assetPath)) AsSprite(ti); else if (IsTexture(assetPath)) AsTexture(ti);
        }

        public static void AsSprite(TextureImporter ti)
        {
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.spritePixelsPerUnit = 32f;
            Common(ti); ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = true;
            var st = new TextureImporterSettings(); ti.ReadTextureSettings(st); st.spriteAlignment = (int)SpriteAlignment.BottomCenter; st.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(st);
        }
        public static void AsTexture(TextureImporter ti) { ti.textureType = TextureImporterType.Default; Common(ti); ti.wrapMode = TextureWrapMode.Repeat; }
        static void Common(TextureImporter ti)
        {
            ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.isReadable = true;
        }

        [MenuItem("HD2D Kit/Import/Selected pictures as boards (32 px = 1 m)")]
        static void SelSprites() => Apply(true);
        [MenuItem("HD2D Kit/Import/Selected pictures as tiles (32 px = 1 m)")]
        static void SelTextures() => Apply(false);
        static void Apply(bool sprite)
        {
            foreach (var o in Selection.objects)
            {
                var p = AssetDatabase.GetAssetPath(o); if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                if (sprite) AsSprite(ti); else AsTexture(ti); ti.SaveAndReimport();
            }
        }
    }
}
