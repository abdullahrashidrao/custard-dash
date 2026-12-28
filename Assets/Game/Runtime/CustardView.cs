using UnityEngine;
using WobbleRun.Rules;

namespace WobbleRun
{
    /// <summary>
    /// The custard: a line of springs along the surface (only for show), a filled body,
    /// a see-through front layer so she looks "inside" when under, and a brown outline.
    /// </summary>
    public class CustardView : MonoBehaviour
    {
        const float Spacing = 0.25f;
        const int Count = 128;

        readonly float[] h = new float[Count];
        readonly float[] v = new float[Count];
        readonly int[] owner = new int[Count]; // world column index stored in each slot
        Mesh body, front;
        Vector3[] bodyVerts, frontVerts;
        Color[] bodyCols, frontCols;
        LineRenderer outline, shine;
        Vector3[] linePts, shinePts;
        float bottom;
        Tuning tuning;
        Color top = Art.Custard, deep = Art.Hex(0xF2A33A);
        Color targetTop, targetDeep;
        float time;
        public Zone zone;
        bool shineSet; Flavour shineFlavour;

        public void Init(Tuning tn, float bowlBottom)
        {
            tuning = tn;
            bottom = bowlBottom;
            for (int i = 0; i < Count; i++) owner[i] = int.MinValue;
            body = MakeMesh("CustardBody", -20, out bodyVerts, out bodyCols);
            front = MakeMesh("CustardFront", 15, out frontVerts, out frontCols);
            outline = MakeLine("Outline", 16, 0.11f, Art.Brown);
            shine = MakeLine("Shine", 14, 0.08f, new Color(1f, 0.97f, 0.8f, 0.9f));
            linePts = new Vector3[Count];
            shinePts = new Vector3[Count];
            SetZone(Zone.Warm, true);
        }

        Mesh MakeMesh(string name, int order, out Vector3[] verts, out Color[] cols)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Unlit;
            mr.sortingOrder = order;
            var m = new Mesh { name = name };
            m.MarkDynamic();
            verts = new Vector3[Count * 2];
            cols = new Color[Count * 2];
            var uv = new Vector2[Count * 2];
            var tris = new int[(Count - 1) * 6];
            for (int i = 0; i < Count - 1; i++)
            {
                int a = i * 2, t = i * 6;
                tris[t] = a; tris[t + 1] = a + 2; tris[t + 2] = a + 1;
                tris[t + 3] = a + 1; tris[t + 4] = a + 2; tris[t + 5] = a + 3;
            }
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);
            m.vertices = verts;
            m.uv = uv;
            m.triangles = tris;
            m.bounds = new Bounds(Vector3.zero, new Vector3(100000f, 100f, 1f));
            mf.sharedMesh = m;
            return m;
        }

        LineRenderer MakeLine(string name, int order, float width, Color c)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Art.Unlit;
            lr.sortingOrder = order;
            lr.positionCount = Count;
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = c;
            lr.numCapVertices = 2;
            lr.useWorldSpace = true;
            return lr;
        }

        public Flavour flavour;

        // Top and deep colour for each flavour (custard, chocolate, jelly) and zone (warm, hot, cold).
        static readonly int[] Looks =
        {
            0xFFD449, 0xEE9A2E,  0xFFA21F, 0xD93A14,  0xE3E89A, 0x8FC9B9,
            0xB0703F, 0x6A3519,  0xC8662A, 0x7E1F0E,  0xC4AE9C, 0x6F8F8C,
            0xFF7FA0, 0xC72A5E,  0xFF6A48, 0xB3122E,  0xF6C2DE, 0x9E8FD6,
        };

        public void SetZone(Zone z, bool instant = false) => SetLook(flavour, z, instant);

        public void SetLook(Flavour f, Zone z, bool instant = false)
        {
            zone = z;
            flavour = f;
            int i = ((int)f * 3 + (int)z) * 2;
            targetTop = Art.Hex(Looks[i]);
            targetDeep = Art.Hex(Looks[i + 1]);
            if (instant) { top = targetTop; deep = targetDeep; }
        }

        /// <summary>Push the surface at world x (negative = down).</summary>
        public void Poke(float x, float impulse, float width = 0.8f)
        {
            int c = Mathf.RoundToInt(x / Spacing);
            int r = Mathf.CeilToInt(width / Spacing);
            for (int k = -r; k <= r; k++)
            {
                int col = c + k;
                int slot = Slot(col);
                if (owner[slot] != col) continue;
                float f = 1f - Mathf.Abs(k) / (float)(r + 1);
                v[slot] += impulse * f;
            }
        }

        public float HeightAt(float x)
        {
            int col = Mathf.RoundToInt(x / Spacing);
            int s = Slot(col);
            return owner[s] == col ? h[s] : 0f;
        }

        static int Slot(int col) { int s = col % Count; return s < 0 ? s + Count : s; }

        public void Tick(float dt, float camLeft, float speedScale)
        {
            time += dt;
            top = Color.Lerp(top, targetTop, dt * 1.5f);
            deep = Color.Lerp(deep, targetDeep, dt * 1.5f);
            if (!shineSet || shineFlavour != flavour)
            {
                shineSet = true; shineFlavour = flavour;
                var sc = flavour == Flavour.Chocolate ? new Color(0.95f, 0.78f, 0.6f, 0.75f) : new Color(1f, 0.97f, 0.8f, 0.9f);
                shine.startColor = shine.endColor = sc;
            }

            int first = Mathf.FloorToInt(camLeft / Spacing) - 2;
            float k = tuning.springStiffness, d = tuning.springDamping, spread = tuning.springSpread;
            float waveSpeed = zone == Zone.Cold ? 0.5f : (zone == Zone.Hot ? 1.6f : 1f);

            // Claim slots for the visible columns.
            for (int i = 0; i < Count; i++)
            {
                int col = first + i;
                int s = Slot(col);
                if (owner[s] != col) { owner[s] = col; h[s] = 0f; v[s] = 0f; }
            }
            // Springs.
            for (int i = 0; i < Count; i++)
            {
                int s = Slot(first + i);
                float left = i > 0 ? h[Slot(first + i - 1)] : h[s];
                float right = i < Count - 1 ? h[Slot(first + i + 1)] : h[s];
                float a = -k * h[s] - d * v[s] + spread * (left + right - 2f * h[s]);
                v[s] += a * dt;
            }
            for (int i = 0; i < Count; i++)
            {
                int s = Slot(first + i);
                h[s] += v[s] * dt;
            }

            Color frontTop = new Color(top.r, top.g, top.b, 0.14f);
            Color frontDeep = new Color(deep.r, deep.g, deep.b, 0.2f);
            for (int i = 0; i < Count; i++)
            {
                int col = first + i;
                int s = Slot(col);
                float x = col * Spacing;
                float idle = Mathf.Sin(x * 0.9f + time * 1.7f * waveSpeed) * 0.05f + Mathf.Sin(x * 2.3f - time * 2.9f * waveSpeed) * 0.025f;
                float y = h[s] + idle;
                bodyVerts[i * 2] = new Vector3(x, y, 0f);
                bodyVerts[i * 2 + 1] = new Vector3(x, bottom, 0f);
                bodyCols[i * 2] = top;
                bodyCols[i * 2 + 1] = deep;
                frontVerts[i * 2] = new Vector3(x, y, 0f);
                frontVerts[i * 2 + 1] = new Vector3(x, bottom, 0f);
                frontCols[i * 2] = frontTop;
                frontCols[i * 2 + 1] = frontDeep;
                linePts[i] = new Vector3(x, y, 0f);
                shinePts[i] = new Vector3(x, y - 0.16f, 0f);
            }
            body.vertices = bodyVerts; body.colors = bodyCols;
            front.vertices = frontVerts; front.colors = frontCols;
            outline.SetPositions(linePts);
            shine.SetPositions(shinePts);
        }
    }
}
