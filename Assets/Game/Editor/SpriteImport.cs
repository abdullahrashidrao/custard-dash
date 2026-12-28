using UnityEditor;
using UnityEngine;

namespace WobbleRun.EditorTools
{
    /// <summary>Imports the game pictures as sprites with the right size in metres.</summary>
    public class SpriteImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Sprites/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.spritePixelsPerUnit = PixelsPerUnit(System.IO.Path.GetFileNameWithoutExtension(assetPath));
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(s);
        }

        // Pixels per metre, from the sizes in Docs/GAME_DESIGN.md.
        static float PixelsPerUnit(string name)
        {
            switch (name)
            {
                case "chicken_stomp":
                case "chicken_sink":
                case "chicken_rise":
                case "chicken_stuck": return 230f;   // about 2.2 m picture, 2 m chicken
                case "biscuit_wall": return 160f;    // 1.6 m wide
                case "ladle": return 160f;           // 2.0 m wide
                case "raisins": return 140f;         // 3.0 m wide
                case "strawberry": return 135f;      // 1.9 m wide, hit circle 1.8 m
                case "whisk": return 250f;           // 1.3 m wide
                case "giant_spoon": return 90f;
                case "hard_custard": return 175f;    // 2.4 m wide plate
                case "cherry": return 230f;
                case "bubble": return 160f;
                case "custard_drop": return 200f;
                default: return 100f;
            }
        }
    }
}
