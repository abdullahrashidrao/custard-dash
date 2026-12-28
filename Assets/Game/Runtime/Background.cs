using UnityEngine;

namespace WobbleRun
{
    /// <summary>Kitchen background in three layers that move at different speeds: wall tiles, shelves with jars, bowl rim.</summary>
    public class Background : MonoBehaviour
    {
        const float ShelfSpan = 24f;
        SpriteRenderer tiles;
        Transform[] shelves = new Transform[2];
        Transform rim;
        SpriteRenderer bowl, bowlEdge;
        Color tileTint = Color.white, tileTarget = Color.white;
        static readonly Color[] FlavourTint = { Color.white, Art.Hex(0xF5C9A8), Art.Hex(0xE8C8FF) };

        /// <summary>The wall tiles take a soft tint of the bowl's flavour.</summary>
        public void SetFlavour(WobbleRun.Rules.Flavour f, bool instant = false)
        {
            tileTarget = FlavourTint[(int)f];
            if (instant) { tileTint = tileTarget; tiles.color = tileTint; }
        }

        public void Init(float bowlBottom)
        {
            tiles = Art.NewSprite("Tiles", transform, Art.Tile, -60);
            tiles.drawMode = SpriteDrawMode.Tiled;
            tiles.size = new Vector2(40f, 14f);

            for (int i = 0; i < 2; i++) shelves[i] = MakeShelfSet(i);

            rim = new GameObject("Rim").transform;
            rim.SetParent(transform, false);
            var white = Art.NewSprite("RimWhite", rim, Art.White, -35, Art.Cream);
            SetBox(white, 0f, 0.55f, 100f, 1.3f);
            var blue = Art.NewSprite("RimBlue", rim, Art.White, -34, Art.Hex(0x4A90D9));
            SetBox(blue, 0f, 0.5f, 100f, 0.28f);
            var line = Art.NewSprite("RimLine", rim, Art.White, -34, Art.Hex(0xDDEFF0));
            SetBox(line, 0f, 1.15f, 100f, 0.1f);

            bowl = Art.NewSprite("BowlBottom", transform, Art.White, -19, Art.Hex(0xC9782E));
            SetBox(bowl, 0f, bowlBottom - 1.5f, 100f, 3f);
            bowlEdge = Art.NewSprite("BowlEdge", transform, Art.White, -18, Art.Brown);
            SetBox(bowlEdge, 0f, bowlBottom, 100f, 0.12f);
        }

        static void SetBox(SpriteRenderer sr, float x, float y, float w, float hgt)
        {
            sr.transform.localPosition = new Vector3(x, y, 0f);
            // White sprite is 4 px at 4 ppu = 1 m.
            sr.transform.localScale = new Vector3(w, hgt, 1f);
        }

        Transform MakeShelfSet(int seed)
        {
            var root = new GameObject("Shelves" + seed).transform;
            root.SetParent(transform, false);
            var rnd = new System.Random(seed * 77 + 5); // looks only, not the course
            Color[] jarColors = { Art.Hex(0xF3D47A), Art.Hex(0xF2B8C6), Art.Hex(0xE88F8F), Art.Hex(0xBFE3A5), Art.Hex(0xF6E59A) };
            Color shelfC = Art.Hex(0x5FB3AE);
            // window
            var frame = Art.NewSprite("Window", root, Art.RoundFill, -50, Art.Hex(0xF4FBF8));
            frame.drawMode = SpriteDrawMode.Sliced; frame.size = new Vector2(3.6f, 3.2f);
            frame.transform.localPosition = new Vector3(ShelfSpan * 0.5f, 3.0f, 0f);
            var glass = Art.NewSprite("Glass", root, Art.RoundFill, -49, Art.Hex(0xFFF2B8));
            glass.drawMode = SpriteDrawMode.Sliced; glass.size = new Vector2(3.1f, 2.7f);
            glass.transform.localPosition = new Vector3(ShelfSpan * 0.5f, 3.0f, 0f);
            var sun = Art.NewSprite("Sun", root, Art.Circle, -48, Art.Hex(0xFFD84F));
            sun.transform.localPosition = new Vector3(ShelfSpan * 0.5f + 0.6f, 3.5f, 0f);
            sun.transform.localScale = Vector3.one * 0.8f;
            var hill = Art.NewSprite("Hill", root, Art.Circle, -48, Art.Hex(0xA8D8A0));
            hill.transform.localPosition = new Vector3(ShelfSpan * 0.5f, 1.65f, 0f);
            hill.transform.localScale = new Vector3(2.4f, 1.0f, 1f);
            var bar = Art.NewSprite("Bar", root, Art.White, -47, Art.Hex(0xF4FBF8));
            SetBox(bar, ShelfSpan * 0.5f, 3.0f, 0.12f, 2.7f);

            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 4.5f : ShelfSpan - 5.5f;
                var board = Art.NewSprite("Shelf", root, Art.RoundFill, -47, shelfC);
                board.drawMode = SpriteDrawMode.Sliced; board.size = new Vector2(6.5f, 0.28f);
                board.transform.localPosition = new Vector3(sx, 2.2f, 0f);
                int jars = 3 + rnd.Next(2);
                for (int j = 0; j < jars; j++)
                {
                    float jw = 0.9f + (float)rnd.NextDouble() * 0.4f, jh = 1.0f + (float)rnd.NextDouble() * 0.6f;
                    float jx = sx - 2.6f + j * (5.2f / (jars - 1));
                    var jar = Art.NewSprite("Jar", root, Art.RoundFill, -46, jarColors[rnd.Next(jarColors.Length)] * new Color(1, 1, 1, 0.85f));
                    jar.drawMode = SpriteDrawMode.Sliced; jar.size = new Vector2(jw, jh);
                    jar.transform.localPosition = new Vector3(jx, 2.34f + jh * 0.5f, 0f);
                    var lid = Art.NewSprite("Lid", root, Art.RoundFill, -45, Art.Hex(0x5FB3AE));
                    lid.drawMode = SpriteDrawMode.Sliced; lid.size = new Vector2(jw * 0.8f, 0.25f);
                    lid.transform.localPosition = new Vector3(jx, 2.34f + jh + 0.08f, 0f);
                    var label = Art.NewSprite("Label", root, Art.RoundFill, -45, new Color(1, 1, 1, 0.7f));
                    label.drawMode = SpriteDrawMode.Sliced; label.size = new Vector2(jw * 0.65f, jh * 0.35f);
                    label.transform.localPosition = new Vector3(jx, 2.34f + jh * 0.5f, 0f);
                }
            }
            return root;
        }

        public void Tick(Vector3 cam, float dt)
        {
            if (tileTint != tileTarget) { tileTint = Color.Lerp(tileTint, tileTarget, dt * 1.5f); tiles.color = tileTint; }
            // Far layer: tiles move at 20% of the camera.
            const float tileW = 1.6f;
            tiles.transform.position = new Vector3(cam.x - Mathf.Repeat(cam.x * 0.2f, tileW), cam.y + 0.5f, 0f);
            // Middle layer: shelves at 45%.
            float mid = cam.x * 0.55f;
            float baseX = Mathf.Floor((cam.x - mid) / ShelfSpan) * ShelfSpan;
            for (int i = 0; i < 2; i++)
                shelves[i].position = new Vector3(mid + baseX + (i - 0.5f) * ShelfSpan, 0f, 0f);
            // Near: the bowl rim and bottom follow the camera (they look the same everywhere).
            rim.position = new Vector3(cam.x, 0f, 0f);
            bowl.transform.position = new Vector3(cam.x, bowl.transform.position.y, 0f);
            bowlEdge.transform.position = new Vector3(cam.x, bowlEdge.transform.position.y, 0f);
        }
    }
}
