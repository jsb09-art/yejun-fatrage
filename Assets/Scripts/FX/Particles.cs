using UnityEngine;

namespace YJ
{
    /// <summary>런타임 파티클 헬퍼. 부드러운 원형 스프라이트 + 가산 재질로 네온 이펙트를 낸다.</summary>
    public class Particles : MonoBehaviour
    {
        Material _add;
        Texture2D _dot;

        void Awake()
        {
            _dot = MakeDot(48);
            var sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _add = new Material(sh);
            _add.mainTexture = _dot;
        }

        static Texture2D MakeDot(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply();
            return t;
        }

        ParticleSystem NewPS(Vector3 pos, out ParticleSystem.EmissionModule em)
        {
            var go = new GameObject("fx");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.3f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = _add;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = 5;
            em = ps.emission;
            return ps;
        }

        public void Burst(Vector3 pos, Color col, int count, float speed, float size, float life)
        {
            var ps = NewPS(pos, out var em);
            var main = ps.main;
            main.startColor = col;
            main.startSpeed = speed;
            main.startSize = size;
            main.startLifetime = life;
            main.gravityModifier = 0.35f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            var col2 = ps.colorOverLifetime; col2.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col2.color = grad;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ps.Play();
            Destroy(ps.gameObject, life + 0.4f);
        }

        public void Muzzle(Vector3 pos, Color col)
        {
            Burst(pos, col, 10, 7f, 0.28f, 0.12f);
        }

        public void Hit(Vector3 pos, Color col)
        {
            Burst(pos, col, 12, 5f, 0.22f, 0.35f);
        }

        public void Blood(Vector3 pos, Color col)
        {
            Burst(pos, col, 16, 4.5f, 0.3f, 0.55f);
        }

        public void Explosion(Vector3 pos, Color col, float scale = 1f)
        {
            Burst(pos, col, (int)(34 * scale), 9f * scale, 0.5f * scale, 0.6f);
            Burst(pos, Color.white, 8, 12f * scale, 0.3f, 0.25f);
            // 확장 링
            var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = pos;
            var mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _add != null ? new Material(_add) : null;
            if (mr.sharedMaterial != null) mr.sharedMaterial.color = col;
            var r = ring.AddComponent<RingExpand>();
            r.target = 4f * scale; r.col = col;
        }

        class RingExpand : MonoBehaviour
        {
            public float target = 4f; public Color col;
            float t; MeshRenderer mr;
            void Start() { mr = GetComponent<MeshRenderer>(); }
            void Update()
            {
                t += Time.deltaTime * 4f;
                float s = Mathf.Lerp(0.2f, target, Mathf.Clamp01(t));
                transform.localScale = Vector3.one * s;
                if (mr != null && mr.material != null)
                {
                    var c = col; c.a = Mathf.Clamp01(1f - t); mr.material.color = c;
                }
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
