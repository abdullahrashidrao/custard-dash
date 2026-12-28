using UnityEngine;

namespace WobbleRun
{
    /// <summary>The game pictures (from Assets/Resources/Sprites) and a few simple shapes drawn in code.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // filled again in GameRoot.Awake
    public static class Art
    {
        public static readonly Color Custard = Hex(0xFFD449);
        public static readonly Color Boot = Hex(0xE2323B);
        public static readonly Color Teal = Hex(0x7CCFCB);
        public static readonly Color Brown = Hex(0x4A2412);
        public static readonly Color DarkTeal = Hex(0x2E8B86);
        public static readonly Color Cream = Hex(0xFFF6DC);

        public static Sprite ChickenStomp, ChickenSink, ChickenRise, ChickenStuck;
        public static Sprite Biscuit, Ladle, Raisins, Strawberry, Whisk, Spoon, HardCustard, Cherry, Bubble, Drop;
        public static Sprite White, Circle, SoftCircle, RoundFill, RoundLine, Triangle, Gear, Tile, Crack, Ring;
        public static Material Unlit;

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static void Load(Material unlit)
        {
            Unlit = unlit;
            ChickenStomp = L("chicken_stomp"); ChickenSink = L("chicken_sink");
            ChickenRise = L("chicken_rise"); ChickenStuck = L("chicken_stuck");
            Biscuit = L("biscuit_wall"); Ladle = L("ladle"); Raisins = L("raisins");
            Strawberry = L("strawberry"); Whisk = L("whisk"); Spoon = L("giant_spoon");
            HardCustard = L("hard_custard"); Cherry = L("cherry"); Bubble = L("bubble"); Drop = L("custard_drop");

            White = Make(4, 4, (x, y) => Color.white, 4f);
            Circle = Make(128, 128, (x, y) => Disc(x, y, 64, 64, 62, 1.5f), 128f);
            SoftCircle = Make(64, 64, (x, y) => { float d = Dist(x, y, 32, 32) / 32f; return new Color(1, 1, 1, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)); }, 64f);
            Ring = Make(128, 128, (x, y) => { float d = Dist(x, y, 64, 64); float a = Mathf.Clamp01(1f - Mathf.Abs(d - 54f) / 8f); return new Color(1, 1, 1, a); }, 128f);
            RoundFill = MakeSliced(64, 20, false);
            RoundLine = MakeSliced(64, 20, true);
            Triangle = Make(128, 128, (x, y) =>
            {
                float a = InTri(x, y, 36, 22, 36, 106, 108, 64) ? 1f : 0f;
                return new Color(1, 1, 1, a);
            }, 128f);
            Gear = Make(128, 128, (x, y) =>
            {
                float d = Dist(x, y, 64, 64);
                float ang = Mathf.Atan2(y - 64, x - 64);
                float outer = 50f + (Mathf.Cos(ang * 8f) > 0.2f ? 10f : 0f);
                float a = (d < outer && d > 20f) ? 1f : 0f;
                return new Color(1, 1, 1, a);
            }, 128f);
            Tile = MakeTile();
            Crack = Make(64, 256, (x, y) =>
            {
                float cx = 32f + 12f * Mathf.Sin(y * 0.15f) + 6f * Mathf.Sin(y * 0.41f);
                float a = Mathf.Clamp01(1f - Mathf.Abs(x - cx) / 3f);
                return new Color(Brown.r, Brown.g, Brown.b, a);
            }, 64f);
        }

        static Sprite L(string name)
        {
            var s = Resources.Load<Sprite>("Sprites/" + name);
            if (s == null) Debug.LogError("Missing sprite " + name);
            return s;
        }

        static float Dist(float x, float y, float cx, float cy) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

        static Color Disc(float x, float y, float cx, float cy, float r, float soft)
        {
            float d = Dist(x + 0.5f, y + 0.5f, cx, cy);
            return new Color(1, 1, 1, Mathf.Clamp01((r - d) / soft));
        }

        static bool InTri(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
            float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
            float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static Sprite Make(int w, int h, System.Func<float, float, Color> f, float ppu)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeSliced(int size, int radius, bool outlineOnly)
        {
            const float line = 7f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Max(Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)), 0f);
                    float qy = Mathf.Max(Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)), 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - radius; // < 0 inside
                    float inside = Mathf.Clamp01(-d);
                    float a = outlineOnly ? inside * Mathf.Clamp01(d + line + 1f) : inside;
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            float b = radius + 2;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeTile()
        {
            // One wall tile: teal with a lighter border, 1.6 m square. Drawn tiled behind everything.
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[s * s];
            Color a = Teal, b = Color.Lerp(Teal, Color.white, 0.25f), g = Color.Lerp(Teal, DarkTeal, 0.18f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    bool grout = x < 4 || y < 4;
                    bool hi = (x > 8 && x < 16) || (y > s - 16 && y < s - 8);
                    px[y * s + x] = grout ? g : (hi ? b : a);
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 80f, 0, SpriteMeshType.FullRect);
        }

        public static SpriteRenderer NewSprite(string name, Transform parent, Sprite sprite, int order, Color? color = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (Unlit != null) sr.sharedMaterial = Unlit;
            if (color.HasValue) sr.color = color.Value;
            return sr;
        }
    }
}
