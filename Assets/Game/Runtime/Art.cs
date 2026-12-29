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
        public static Sprite Shield, AirBottle, Magnet, Pennant, Star, Scroll, StickerIcon, GoldenCherry, ChocoBowl, JellyBowl, Jelly, Fish, Badge;
        public static readonly Color Gold = Hex(0xFFC21F);
        public static Sprite[] Powers;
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
            MakeExtras();
            Crack = Make(64, 256, (x, y) =>
            {
                float cx = 32f + 12f * Mathf.Sin(y * 0.15f) + 6f * Mathf.Sin(y * 0.41f);
                float a = Mathf.Clamp01(1f - Mathf.Abs(x - cx) / 3f);
                return new Color(Brown.r, Brown.g, Brown.b, a);
            }, 64f);
        }

        // ---------- power-ups, flag, star: flat shapes with the thick brown outline ----------

        static readonly Vector2[] ShieldPts =
        {
            new Vector2(22, 110), new Vector2(64, 119), new Vector2(106, 110), new Vector2(104, 70), new Vector2(94, 44),
            new Vector2(78, 24), new Vector2(64, 11), new Vector2(50, 24), new Vector2(34, 44), new Vector2(24, 70),
        };
        static readonly Vector2[] PennantPts = { new Vector2(10, 118), new Vector2(118, 86), new Vector2(10, 54) };

        static void MakeExtras()
        {
            Color blue = Hex(0x4FA3E0), light = Hex(0x8CCFF5), sky = Hex(0xA9E6FF), steel = Hex(0xDDE3E6);
            Shield = Shape(128, (x, y) => Poly(x, y, ShieldPts), (x, y) =>
            {
                if (Poly(x, y, StarPts(64, 72, 22, 10)) < 0f) return Color.white;
                return x < 64 ? light : blue;
            }, 110f);
            AirBottle = Shape(128, (x, y) => Mathf.Min(Mathf.Min(
                    RoundBox(x, y, 64, 52, 32, 42, 18), RoundBox(x, y, 64, 99, 14, 10, 4)), RoundBox(x, y, 64, 114, 20, 9, 5)),
                (x, y) =>
                {
                    if (y > 104) return Boot;
                    if (Dist(x, y, 72, 52) < 8f || Dist(x, y, 56, 34) < 5f || Dist(x, y, 66, 74) < 4f) return Color.white;
                    if (x > 40 && x < 49 && y > 28 && y < 80) return Color.Lerp(sky, Color.white, 0.7f);
                    return sky;
                }, 110f);
            Magnet = Shape(128, (x, y) =>
            {
                float d = y <= 60 ? Mathf.Abs(Dist(x, y, 64, 60) - 30f) - 12f : Mathf.Min(Mathf.Abs(x - 34f), Mathf.Abs(x - 94f)) - 12f;
                return Mathf.Max(d, y - 112f);
            }, (x, y) => y > 88 ? steel : Boot, 110f);
            Pennant = Shape(128, (x, y) => Poly(x, y, PennantPts), (x, y) => (Mathf.FloorToInt(x / 18f) + Mathf.FloorToInt(y / 18f)) % 2 == 0 ? Boot : Color.white, 128f);
            Star = Shape(128, (x, y) => Poly(x, y, StarPts(64, 62, 58, 26)), (x, y) => Custard, 128f);
            Scroll = Shape(128, (x, y) => RoundBox(x, y, 64, 64, 46, 56, 10), (x, y) =>
            {
                bool line = (y > 30 && y < 98) && x > 36 && x < 92 && Mathf.Repeat(y - 30, 17) < 6;
                return line ? Hex(0xC9A46A) : Cream;
            }, 128f);
            Powers = new[] { Shield, AirBottle, Magnet };
            // Golden cherry: two round gold berries, brown stems and a green leaf.
            Color stem = Hex(0x8B5A2B), leaf = Hex(0x6CC24A), goldDark = Hex(0xE89B0C), goldLight = Hex(0xFFF6C8);
            GoldenCherry = Shape(128, (x, y) => Mathf.Min(Mathf.Min(Dist(x, y, 44, 40) - 27f, Dist(x, y, 86, 36) - 25f),
                    Mathf.Min(Mathf.Min(Seg(x, y, 48, 62, 72, 106, 4f), Seg(x, y, 84, 56, 72, 106, 4f)), Dist(x, y, 88, 108) - 12f)),
                (x, y) =>
                {
                    if (Dist(x, y, 88, 108) <= 12.5f) return leaf;
                    bool inBerry = Dist(x, y, 44, 40) <= 27.5f || Dist(x, y, 86, 36) <= 25.5f;
                    if (!inBerry) return stem;
                    if (Dist(x, y, 34, 50) < 7f || Dist(x, y, 77, 45) < 6f) return goldLight;
                    return y < 26 ? goldDark : Gold;
                }, 110f);
            // Jelly Bounce pad: a wobbly pink jelly with a shine, a darker base and a cherry on top.
            Color jellyPink = Hex(0xFF5C8A), jellyDark = Hex(0xD93A6A), jellyLight = Hex(0xFFB3C8);
            Jelly = Shape(128, (x, y) => Mathf.Min(RoundBox(x, y, 64, 40, 58, 30, 22), Dist(x, y, 64, 86) - 17f),
                (x, y) =>
                {
                    if (Dist(x, y, 64, 86) <= 17.5f) return Dist(x, y, 58, 92) < 4.5f ? Color.white : Boot;
                    if (Dist(x, y, 34, 52) < 9f || Seg(x, y, 30, 34, 30, 44, 4f) < 0f) return jellyLight;
                    return y < 20 ? jellyDark : jellyPink;
                }, 128f / 2.4f);
            // Gummy fish: a green gummy with a tail, a shine and a big eye. Nose to the right.
            Color gummy = Hex(0x7ED957), gummyDark = Hex(0x4FAF3A), gummyLight = Hex(0xC9F5B0);
            Fish = Shape(128, (x, y) => Mathf.Min(
                    Mathf.Sqrt(((x - 72f) / 44f) * ((x - 72f) / 44f) + ((y - 64f) / 30f) * ((y - 64f) / 30f)) * 30f - 30f,
                    Poly(x, y, new[] { new Vector2(34, 64), new Vector2(8, 92), new Vector2(8, 36) })),
                (x, y) =>
                {
                    if (Dist(x, y, 96, 70) < 8f) return Dist(x, y, 98, 72) < 3.5f ? Color.white : Brown;
                    if (Dist(x, y, 70, 78) < 9f) return gummyLight;
                    if (x < 30f) return gummyDark;
                    return y < 50f ? gummyDark : gummy;
                }, 128f / 1.5f);
            // Letter badge: a round gold coin with a cream middle (the letter is written on top).
            Badge = Shape(128, (x, y) => Dist(x, y, 64, 64) - 56f,
                (x, y) =>
                {
                    float d = Dist(x, y, 64, 64);
                    if (d < 42f) return Dist(x, y, 46, 84) < 9f ? Color.white : Cream;
                    return d < 48f ? Hex(0xE89B0C) : Gold;
                }, 128f);
            ChocoBowl = MakeBowl(Hex(0x9A5A2E), Hex(0xC98A55));
            JellyBowl = MakeBowl(Hex(0xFF5C8A), Hex(0xFFA3BE));
            // Sticker book button: a cream sticker with a red heart and a peeled corner.
            StickerIcon = Shape(128, (x, y) => Mathf.Max(RoundBox(x, y, 64, 64, 50, 50, 14), 52f - (x + y)),
                (x, y) =>
                {
                    float hx = (x - 66f) / 30f, hy = (y - 60f) / 30f;
                    float h = hx * hx + hy * hy - 1f;
                    if (h * h * h - hx * hx * hy * hy * hy <= 0f) return Boot;
                    if (x + y < 70f) return Hex(0xE8D5A8);
                    return Cream;
                }, 128f);
        }

        /// <summary>A small bowl of dessert with a cherry on top, for the sticker book.</summary>
        static Sprite MakeBowl(Color dessert, Color shine)
        {
            return Shape(128, (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Dist(x, y, 64, 70) - 54f, y - 70f),
                    Mathf.Max(Dist((x - 64f) / 46f * 30f + 64f, y, 64, 70) - 30f, 70f - y - 2f)), Dist(x, y, 64, 104) - 11f),
                (x, y) =>
                {
                    if (Dist(x, y, 64, 104) <= 11.5f) return Dist(x, y, 60, 108) < 3.5f ? Color.white : Boot;
                    if (y < 70f) return y > 62f ? Color.white : Teal;
                    return Dist(x, y, 46, 84) < 8f ? shine : dessert;
                }, 128f);
        }

        static float Seg(float px, float py, float ax, float ay, float bx, float by, float r)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float k = Mathf.Clamp01((wx * vx + wy * vy) / (vx * vx + vy * vy));
            float dx = wx - vx * k, dy = wy - vy * k;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        static Vector2[] StarPts(float cx, float cy, float r1, float r0)
        {
            var p = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = (i & 1) == 0 ? r1 : r0;
                p[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return p;
        }

        /// <summary>A sprite from a distance function (pixels, below zero is inside), filled, with a brown outline.</summary>
        static Sprite Shape(int size, System.Func<float, float, float> sdf, System.Func<float, float, Color> fill, float ppu)
        {
            const float line = 7f;
            return Make(size, size, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = sdf(px, py);
                if (d > 1f) return new Color(0, 0, 0, 0);
                float a = Mathf.Clamp01(0.5f - d);
                Color c = Color.Lerp(fill(px, py), Brown, Mathf.Clamp01(d + line + 0.5f));
                c.a = a;
                return c;
            }, ppu);
        }

        static float RoundBox(float px, float py, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(px - cx) - hw + r, qy = Mathf.Abs(py - cy) - hh + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Signed distance to a polygon (pixels).</summary>
        static float Poly(float px, float py, Vector2[] v)
        {
            var p = new Vector2(px, py);
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, b.sqrMagnitude);
                if ((v[i].y > py) != (v[j].y > py) && px < (v[j].x - v[i].x) * (py - v[i].y) / (v[j].y - v[i].y) + v[i].x) inside = !inside;
            }
            d = Mathf.Sqrt(d);
            return inside ? -d : d;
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
