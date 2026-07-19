using UnityEngine;

namespace YJ
{
    /// <summary>절차적 살점 텍스처 — 아이작 '자궁' 느낌. 핏줄(글로우), 혈구, 정맥 얼룩.</summary>
    public static class FleshTex
    {
        static float Fbm(float x, float y, int oct = 4)
        {
            float a = 0.5f, f = 1f, s = 0f, norm = 0f;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f, y * f); norm += a; f *= 2f; a *= 0.5f; }
            return s / norm;
        }

        /// <summary>albedo + emission(핏줄 발광) 텍스처 한 쌍 생성.</summary>
        public static void Generate(Color deep, Color mid, Color hi, Color vein, int n, int seed,
                                    float veinScale, int cellCount, out Texture2D albedo, out Texture2D emis)
        {
            var col = new Color[n * n];
            var em = new Color[n * n];
            float so = seed * 19.3f;

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float fx = x / (float)n, fy = y / (float)n;
                    // 얼룩진 살점
                    float m = Fbm(fx * 4f + so, fy * 4f + so);
                    // 도메인 워프된 정맥
                    float wx = fx * veinScale + Fbm(fx * 2f + so, fy * 2f + so) * 0.6f;
                    float wy = fy * veinScale + Fbm(fx * 2f + 5f + so, fy * 2f + 5f + so) * 0.6f;
                    float ridged = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(wx, wy) - 1f);
                    float vein2 = Mathf.SmoothStep(0.72f, 0.97f, ridged);
                    float thin = Mathf.SmoothStep(0.88f, 1f, ridged);

                    Color c = Color.Lerp(deep, mid, m);
                    c = Color.Lerp(c, hi, Mathf.SmoothStep(0.68f, 1f, m) * 0.5f);
                    c = Color.Lerp(c, deep * 0.55f, vein2 * 0.7f);      // 정맥 골 어둡게
                    int idx = y * n + x;
                    col[idx] = c;
                    em[idx] = vein * (thin * 0.9f);                     // 얇은 핏줄만 발광
                }
            }

            // 혈구 (biconcave 도넛)
            var rnd = new System.Random(seed * 977 + 13);
            for (int i = 0; i < cellCount; i++)
            {
                float cx = (float)rnd.NextDouble() * n;
                float cy = (float)rnd.NextDouble() * n;
                float r = Mathf.Lerp(n * 0.012f, n * 0.035f, (float)rnd.NextDouble());
                Color cellHi = Color.Lerp(mid, hi, 0.6f);
                Color cellRim = deep * 0.7f;
                int r0 = Mathf.Max(0, (int)(cx - r)), r1 = Mathf.Min(n - 1, (int)(cx + r));
                int c0 = Mathf.Max(0, (int)(cy - r)), c1 = Mathf.Min(n - 1, (int)(cy + r));
                for (int yy = c0; yy <= c1; yy++)
                    for (int xx = r0; xx <= r1; xx++)
                    {
                        float d = Mathf.Sqrt((xx - cx) * (xx - cx) + (yy - cy) * (yy - cy)) / r;
                        if (d > 1f) continue;
                        float a = Mathf.SmoothStep(1f, 0.65f, d);      // 가장자리 페이드
                        float dip = Mathf.SmoothStep(0f, 0.5f, d);     // 중앙 오목
                        Color cc = Color.Lerp(cellRim, cellHi, dip);
                        int idx = yy * n + xx;
                        col[idx] = Color.Lerp(col[idx], cc, a * 0.85f);
                    }
            }

            albedo = new Texture2D(n, n, TextureFormat.RGBA32, true);
            albedo.wrapMode = TextureWrapMode.Repeat;
            albedo.SetPixels(col); albedo.Apply();
            emis = new Texture2D(n, n, TextureFormat.RGBA32, true);
            emis.wrapMode = TextureWrapMode.Repeat;
            emis.SetPixels(em); emis.Apply();
        }
    }
}
