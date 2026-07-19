using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    /// <summary>아이템 아이콘을 벡터 심볼 + 그라디언트 배경으로 그려 스프라이트로 캐시.</summary>
    public static class IconGen
    {
        const int N = 128, SS = 2, M = N * SS;   // 2x 슈퍼샘플 후 다운샘플(AA)
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(ItemDef def)
        {
            if (def == null) return null;
            if (cache.TryGetValue(def.name, out var s)) return s;
            var buf = new Color[M * M];
            var rc = Items.RarityColor(def.rarity);
            Background(buf, rc);
            DrawSymbol(buf, Category(def), Color.white);
            var tex = Downsample(buf);
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            cache[def.name] = s;
            return s;
        }

        // ---------- 카테고리 매핑 ----------
        static string Category(ItemDef d)
        {
            string n = d.name;
            if (n.Contains("고용량")) return "arrowUp";
            if (n.Contains("속효")) return "bolt";
            if (n.Contains("정밀")) return "target";
            if (n.Contains("아드레")) return "chevrons";
            if (n.Contains("심장")) return "heart";
            if (n.Contains("카트리지")) return "mag";
            if (n.Contains("치명")) return "star";
            if (n.Contains("폭발 캡슐")) return "burst";
            if (n.Contains("관통")) return "arrowR";
            if (n.Contains("빙결")) return "snow";
            if (n.Contains("독성")) return "dropG";
            if (n.Contains("도탄")) return "bounce";
            if (n.Contains("흡혈")) return "dropR";
            if (n.Contains("드론")) return "hex";
            if (n.Contains("유도")) return "target";
            if (n.Contains("이중")) return "multi";
            if (n.Contains("인슐린")) return "burst";
            if (n.Contains("세럼")) return "plus";
            if (n.Contains("블랙홀")) return "spiral";
            return "star";
        }

        // ---------- 배경 ----------
        static void Background(Color[] b, Color rc)
        {
            Color top = Color.Lerp(rc, Color.white, 0.35f);
            Color bot = Color.Lerp(rc, Color.black, 0.45f);
            float c = (M - 1) * 0.5f, rad = M * 0.42f, edge = M * 0.46f;
            for (int y = 0; y < M; y++)
                for (int x = 0; x < M; x++)
                {
                    // 라운드 사각(부드러운 모서리)
                    float dx = Mathf.Abs(x - c) - (M * 0.5f - edge - rad);
                    float dy = Mathf.Abs(y - c) - (M * 0.5f - edge - rad);
                    float d = Mathf.Sqrt(Mathf.Max(dx, 0) * Mathf.Max(dx, 0) + Mathf.Max(dy, 0) * Mathf.Max(dy, 0)) - rad;
                    int i = y * M + x;
                    if (d < 0f)
                    {
                        float t = y / (float)M;
                        Color g = Color.Lerp(bot, top, 1f - t);
                        // 상단 하이라이트
                        g = Color.Lerp(g, Color.white, Mathf.Clamp01((1f - t - 0.6f) * 0.6f) * 0.25f);
                        b[i] = g;
                    }
                    else b[i] = new Color(0, 0, 0, 0);
                }
            // 안쪽 테두리(살짝 밝게)
            RingM(b, c, c, rad + (M * 0.5f - edge - rad) - 2, 3, new Color(1, 1, 1, 0.35f));
        }

        // ---------- 심볼 ----------
        static void DrawSymbol(Color[] b, string cat, Color col)
        {
            float c = (M - 1) * 0.5f, r = M * 0.24f;
            switch (cat)
            {
                case "arrowUp": ArrowUp(b, c, c, r * 1.5f, col); break;
                case "arrowR": ArrowR(b, c, c, r * 1.5f, col); break;
                case "bolt": Bolt(b, c, c, r * 1.6f, new Color(1f, 0.95f, 0.4f)); break;
                case "target": Target(b, c, c, r * 1.4f, col); break;
                case "chevrons": Chevrons(b, c, c, r, col); break;
                case "heart": Heart(b, c, c * 1.05f, r * 1.4f, new Color(1f, 0.35f, 0.5f)); break;
                case "mag": Mag(b, c, c, r, col); break;
                case "star": Star(b, c, c, r * 1.5f, r * 0.7f, 5, new Color(1f, 0.9f, 0.5f)); break;
                case "burst": Star(b, c, c, r * 1.6f, r * 0.75f, 10, new Color(1f, 0.7f, 0.3f)); break;
                case "snow": Snow(b, c, c, r * 1.5f, new Color(0.7f, 0.95f, 1f)); break;
                case "dropG": Drop(b, c, c, r * 1.4f, new Color(0.6f, 1f, 0.4f)); break;
                case "dropR": Drop(b, c, c, r * 1.4f, new Color(1f, 0.4f, 0.45f)); break;
                case "bounce": Bounce(b, c, c, r * 1.5f, col); break;
                case "hex": Hex(b, c, c, r * 1.4f, new Color(0.6f, 0.95f, 1f)); break;
                case "multi": ArrowUp(b, c - r * 0.7f, c, r * 1.1f, col); ArrowUp(b, c + r * 0.7f, c, r * 1.1f, col); break;
                case "plus": Plus(b, c, c, r * 1.4f, new Color(0.7f, 1f, 0.6f)); break;
                case "spiral": Spiral(b, c, c, r * 1.7f, new Color(0.8f, 0.6f, 1f)); break;
            }
        }

        // ---------- 프리미티브 (하드 엣지 → 다운샘플 AA) ----------
        static void Px(Color[] b, int x, int y, Color col)
        {
            if (x < 0 || y < 0 || x >= M || y >= M) return;
            int i = y * M + x;
            var dst = b[i]; float a = col.a;
            b[i] = new Color(Mathf.Lerp(dst.r, col.r, a), Mathf.Lerp(dst.g, col.g, a), Mathf.Lerp(dst.b, col.b, a), Mathf.Max(dst.a, a));
        }
        static void Disc(Color[] b, float cx, float cy, float r, Color col)
        {
            int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(M - 1, (int)(cx + r));
            int y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(M - 1, (int)(cy + r));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Px(b, x, y, col);
        }
        static void RingM(Color[] b, float cx, float cy, float r, float w, Color col)
        {
            int x0 = Mathf.Max(0, (int)(cx - r - w)), x1 = Mathf.Min(M - 1, (int)(cx + r + w));
            int y0 = Mathf.Max(0, (int)(cy - r - w)), y1 = Mathf.Min(M - 1, (int)(cy + r + w));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (Mathf.Abs(d - r) <= w) Px(b, x, y, col);
                }
        }
        static void Seg(Color[] b, float x0, float y0, float x1, float y1, float w, Color col)
        {
            int minx = Mathf.Max(0, (int)(Mathf.Min(x0, x1) - w)), maxx = Mathf.Min(M - 1, (int)(Mathf.Max(x0, x1) + w));
            int miny = Mathf.Max(0, (int)(Mathf.Min(y0, y1) - w)), maxy = Mathf.Min(M - 1, (int)(Mathf.Max(y0, y1) + w));
            float dx = x1 - x0, dy = y1 - y0; float len2 = dx * dx + dy * dy;
            for (int y = miny; y <= maxy; y++)
                for (int x = minx; x <= maxx; x++)
                {
                    float t = len2 > 0 ? Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / len2) : 0;
                    float px = x0 + t * dx, py = y0 + t * dy;
                    if ((x - px) * (x - px) + (y - py) * (y - py) <= w * w) Px(b, x, y, col);
                }
        }
        static void Tri(Color[] b, Vector2 a, Vector2 c2, Vector2 d, Color col)
        {
            int minx = Mathf.Max(0, (int)Mathf.Min(a.x, Mathf.Min(c2.x, d.x)));
            int maxx = Mathf.Min(M - 1, (int)Mathf.Max(a.x, Mathf.Max(c2.x, d.x)));
            int miny = Mathf.Max(0, (int)Mathf.Min(a.y, Mathf.Min(c2.y, d.y)));
            int maxy = Mathf.Min(M - 1, (int)Mathf.Max(a.y, Mathf.Max(c2.y, d.y)));
            for (int y = miny; y <= maxy; y++)
                for (int x = minx; x <= maxx; x++)
                    if (InTri(x, y, a, c2, d)) Px(b, x, y, col);
        }
        static bool InTri(float px, float py, Vector2 a, Vector2 b2, Vector2 c2)
        {
            float d1 = Sign(px, py, a, b2), d2 = Sign(px, py, b2, c2), d3 = Sign(px, py, c2, a);
            bool neg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool pos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(neg && pos);
        }
        static float Sign(float px, float py, Vector2 a, Vector2 b2)
            => (px - b2.x) * (a.y - b2.y) - (a.x - b2.x) * (py - b2.y);

        // ---------- 심볼 그리기 ----------
        static void ArrowUp(Color[] b, float cx, float cy, float r, Color col)
        {
            Tri(b, new Vector2(cx, cy - r), new Vector2(cx - r * 0.8f, cy), new Vector2(cx + r * 0.8f, cy), col);
            Seg(b, cx, cy, cx, cy + r * 0.9f, r * 0.3f, col);
        }
        static void ArrowR(Color[] b, float cx, float cy, float r, Color col)
        {
            Tri(b, new Vector2(cx + r, cy), new Vector2(cx, cy - r * 0.8f), new Vector2(cx, cy + r * 0.8f), col);
            Seg(b, cx - r * 0.9f, cy, cx, cy, r * 0.3f, col);
        }
        static void Chevrons(Color[] b, float cx, float cy, float r, Color col)
        {
            for (int k = 0; k < 3; k++)
            {
                float ox = cx - r * 0.9f + k * r * 0.85f;
                Seg(b, ox - r * 0.4f, cy - r, ox + r * 0.4f, cy, r * 0.22f, col);
                Seg(b, ox + r * 0.4f, cy, ox - r * 0.4f, cy + r, r * 0.22f, col);
            }
        }
        static void Bolt(Color[] b, float cx, float cy, float r, Color col)
        {
            Vector2 p0 = new Vector2(cx + r * 0.3f, cy - r);
            Vector2 p1 = new Vector2(cx - r * 0.45f, cy + r * 0.1f);
            Vector2 p2 = new Vector2(cx + r * 0.05f, cy + r * 0.1f);
            Vector2 p3 = new Vector2(cx - r * 0.3f, cy + r);
            Seg(b, p0.x, p0.y, p1.x, p1.y, r * 0.28f, col);
            Seg(b, p1.x, p1.y, p2.x, p2.y, r * 0.28f, col);
            Seg(b, p2.x, p2.y, p3.x, p3.y, r * 0.28f, col);
        }
        static void Target(Color[] b, float cx, float cy, float r, Color col)
        {
            RingM(b, cx, cy, r, r * 0.14f, col);
            RingM(b, cx, cy, r * 0.6f, r * 0.14f, col);
            Disc(b, cx, cy, r * 0.2f, col);
        }
        static void Heart(Color[] b, float cx, float cy, float r, Color col)
        {
            Disc(b, cx - r * 0.45f, cy - r * 0.35f, r * 0.5f, col);
            Disc(b, cx + r * 0.45f, cy - r * 0.35f, r * 0.5f, col);
            Tri(b, new Vector2(cx - r * 0.9f, cy - r * 0.15f), new Vector2(cx + r * 0.9f, cy - r * 0.15f), new Vector2(cx, cy + r * 0.85f), col);
        }
        static void Mag(Color[] b, float cx, float cy, float r, Color col)
        {
            for (int y = (int)(cy - r); y <= (int)(cy + r); y++)
                for (int x = (int)(cx - r * 0.6f); x <= (int)(cx + r * 0.6f); x++)
                    Px(b, x, y, col);
            Disc(b, cx, cy + r * 0.7f, r * 0.55f, col);   // 총알 팁
        }
        static void Star(Color[] b, float cx, float cy, float ro, float ri, int pts, Color col)
        {
            int steps = pts * 2;
            var prev = Vector2.zero;
            for (int i = 0; i <= steps; i++)
            {
                float ang = -Mathf.PI / 2f + i * Mathf.PI / pts;
                float rr = (i % 2 == 0) ? ro : ri;
                var p = new Vector2(cx + Mathf.Cos(ang) * rr, cy + Mathf.Sin(ang) * rr);
                if (i > 0) Tri(b, new Vector2(cx, cy), prev, p, col);
                prev = p;
            }
        }
        static void Snow(Color[] b, float cx, float cy, float r, Color col)
        {
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f;
                float ex = cx + Mathf.Cos(a) * r, ey = cy + Mathf.Sin(a) * r;
                Seg(b, cx, cy, ex, ey, r * 0.11f, col);
                float bx = cx + Mathf.Cos(a) * r * 0.6f, by = cy + Mathf.Sin(a) * r * 0.6f;
                Seg(b, bx, by, bx + Mathf.Cos(a + 0.7f) * r * 0.3f, by + Mathf.Sin(a + 0.7f) * r * 0.3f, r * 0.09f, col);
                Seg(b, bx, by, bx + Mathf.Cos(a - 0.7f) * r * 0.3f, by + Mathf.Sin(a - 0.7f) * r * 0.3f, r * 0.09f, col);
            }
        }
        static void Drop(Color[] b, float cx, float cy, float r, Color col)
        {
            Disc(b, cx, cy + r * 0.3f, r * 0.6f, col);
            Tri(b, new Vector2(cx - r * 0.55f, cy + r * 0.35f), new Vector2(cx + r * 0.55f, cy + r * 0.35f), new Vector2(cx, cy - r * 0.85f), col);
        }
        static void Bounce(Color[] b, float cx, float cy, float r, Color col)
        {
            Seg(b, cx - r, cy + r * 0.6f, cx - r * 0.3f, cy - r * 0.6f, r * 0.16f, col);
            Seg(b, cx - r * 0.3f, cy - r * 0.6f, cx + r * 0.4f, cy + r * 0.6f, r * 0.16f, col);
            Seg(b, cx + r * 0.4f, cy + r * 0.6f, cx + r, cy - r * 0.5f, r * 0.16f, col);
            Disc(b, cx + r, cy - r * 0.5f, r * 0.2f, col);
        }
        static void Hex(Color[] b, float cx, float cy, float r, Color col)
        {
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI / 6f + i * Mathf.PI / 3f;
                var p = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
                if (i > 0) Seg(b, prev.x, prev.y, p.x, p.y, r * 0.14f, col);
                prev = p;
            }
            Disc(b, cx, cy, r * 0.35f, col);
        }
        static void Plus(Color[] b, float cx, float cy, float r, Color col)
        {
            Seg(b, cx - r, cy, cx + r, cy, r * 0.32f, col);
            Seg(b, cx, cy - r, cx, cy + r, r * 0.32f, col);
        }
        static void Spiral(Color[] b, float cx, float cy, float r, Color col)
        {
            Vector2 prev = new Vector2(cx, cy);
            int steps = 40;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                float ang = t * Mathf.PI * 3.2f;
                float rr = t * r;
                var p = new Vector2(cx + Mathf.Cos(ang) * rr, cy + Mathf.Sin(ang) * rr);
                Seg(b, prev.x, prev.y, p.x, p.y, r * 0.12f, col);
                prev = p;
            }
        }
        // ---------- 다운샘플 ----------
        static Texture2D Downsample(Color[] big)
        {
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var outp = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Color sum = new Color(0, 0, 0, 0);
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                            sum += big[(y * SS + sy) * M + (x * SS + sx)];
                    outp[y * N + x] = sum / (SS * SS);
                }
            t.SetPixels(outp); t.wrapMode = TextureWrapMode.Clamp; t.Apply();
            return t;
        }
    }
}
