using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace WobbleRun.EditorTools
{
    /// <summary>
    /// Draws the app icon from the game's own pictures (chicken, cherry, custard) and sets it for the phone.
    /// Also turns off the "Made with Unity" start logo. Menu: Custard Dash > Make App Icon.
    /// </summary>
    public static class AppIcon
    {
        const string Folder = "Assets/Art/Icon";
        const int Size = 1024;
        static readonly Color Teal = Hex(0x7CCFCB), TealLight = Hex(0xA8E3DF), Custard = Hex(0xFFD449),
            CustardDeep = Hex(0xF2A93B), Brown = Hex(0x4A2412), Cream = Hex(0xFFF6DC);

        [MenuItem("Custard Dash/Make App Icon")]
        public static string Make()
        {
            Directory.CreateDirectory(Folder);
            var chicken = Load("Assets/Resources/Sprites/chicken_stomp.png");
            var cherry = Load("Assets/Resources/Sprites/cherry.png");

            // Full icon: kitchen teal, a wave of custard, the chicken stomping on it, a cherry.
            var full = Background();
            Stamp(full, chicken, 500, 330, 700);
            Stamp(full, cherry, 215, 760, 230);
            Splashes(full);
            var fullPath = Save(full, "icon.png");

            // Android adaptive icon: the phone cuts it into a circle or a rounded square,
            // so the chicken stays inside the middle part.
            var back = Background();
            var backPath = Save(back, "icon_background.png");
            var front = new Color[Size * Size];
            Stamp(front, chicken, 512, 345, 470);
            Stamp(front, cherry, 300, 680, 140);
            var frontPath = Save(front, "icon_foreground.png");
            // One-colour version for phones that tint all icons to match the wallpaper.
            var mono = new Color[Size * Size];
            for (int i = 0; i < mono.Length; i++) mono[i] = new Color(1f, 1f, 1f, front[i].a);
            var monoPath = Save(mono, "icon_monochrome.png");

            var fullTex = Import(fullPath);
            var backTex = Import(backPath);
            var frontTex = Import(frontPath);
            var monoTex = Import(monoPath);

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { fullTex }, IconKind.Any);
            int set = 0;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var icon in icons)
                {
                    if (icon.minLayerCount >= 3) icon.SetTextures(backTex, frontTex, monoTex); // background, foreground, one colour
                    else if (icon.minLayerCount == 2) icon.SetTextures(backTex, frontTex);
                    else icon.SetTexture(fullTex);
                    set++;
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }

            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            AssetDatabase.SaveAssets();
            return $"icon set ({set} Android sizes), Unity start logo off: {!PlayerSettings.SplashScreen.show}";
        }

        // ---------- drawing ----------

        static Color[] Background()
        {
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x - 512f) / 512f, dy = (y - 700f) / 512f;
                    Color c = Color.Lerp(TealLight, Teal, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 1.1f));
                    float wave = Wave(x);
                    if (y < wave)
                    {
                        // Custard: bright on top, deeper towards the bottom, with a shine line.
                        c = Color.Lerp(CustardDeep, Custard, Mathf.Clamp01(y / wave * 1.25f));
                        if (y > wave - 46f && y < wave - 30f && x > 120 && x < 360) c = Color.Lerp(c, Cream, 0.8f);
                    }
                    if (Mathf.Abs(y - wave) < 11f) c = Brown; // thick outline along the custard top
                    px[y * Size + x] = c;
                }
            }
            return px;
        }

        static float Wave(int x) => 360f + 26f * Mathf.Sin(x * 0.012f) + 12f * Mathf.Sin(x * 0.031f + 1f);

        static void Splashes(Color[] px)
        {
            Blob(px, 300, 420, 26); Blob(px, 250, 470, 18); Blob(px, 720, 430, 24); Blob(px, 780, 480, 16);
        }

        static void Blob(Color[] px, int cx, int cy, int r)
        {
            for (int y = cy - r - 8; y <= cy + r + 8; y++)
                for (int x = cx - r - 8; x <= cx + r + 8; x++)
                {
                    if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d < r) px[y * Size + x] = Custard;
                    else if (d < r + 7) px[y * Size + x] = Brown;
                }
        }

        /// <summary>Draws a picture with its bottom centre at (cx, bottom), scaled to the given width.</summary>
        static void Stamp(Color[] px, Texture2D tex, int cx, int bottom, int width)
        {
            float k = tex.width / (float)width;
            int height = Mathf.RoundToInt(tex.height / k);
            int x0 = cx - width / 2;
            for (int y = 0; y < height; y++)
            {
                int ty = bottom + y;
                if (ty < 0 || ty >= Size) continue;
                for (int x = 0; x < width; x++)
                {
                    int tx = x0 + x;
                    if (tx < 0 || tx >= Size) continue;
                    var s = tex.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height);
                    if (s.a <= 0f) continue;
                    var d = px[ty * Size + tx];
                    float a = s.a + d.a * (1f - s.a);
                    var c = a > 0f ? (s * s.a + d * d.a * (1f - s.a)) / a : Color.clear;
                    c.a = a;
                    px[ty * Size + tx] = c;
                }
            }
        }

        static Texture2D Load(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static string Save(Color[] px, string name)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            t.SetPixels(px);
            t.Apply();
            string path = Folder + "/" + name;
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            return path;
        }

        static Texture2D Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = Size;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
