using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    /// <summary>블랙홀 응혈 — 적을 빨아들이며 지속 피해를 준다.</summary>
    public class BlackHole : MonoBehaviour
    {
        float life = 3.2f, tick;
        Transform core;

        public static BlackHole Create(Vector3 pos)
        {
            var go = new GameObject("BlackHole");
            go.transform.position = pos;
            var bh = go.AddComponent<BlackHole>();
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(go.transform, false);
            s.transform.localScale = Vector3.one * 1.1f;
            s.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(Theme.Hex("1a0330"), Theme.Violet, 2.4f, 0.7f);
            bh.core = s.transform;
            var lg = go.AddComponent<Light>(); lg.color = Theme.Violet; lg.range = 10f; lg.intensity = 3f;
            return bh;
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            life -= dt; tick -= dt;
            if (core != null) core.Rotate(60f * dt, 120f * dt, 0f);
            transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 8f) * 0.08f);

            bool doDmg = tick <= 0f;
            if (doDmg) tick = 0.25f;

            var list = new List<Enemy>(Game.I.enemies);
            foreach (var e in list)
            {
                if (e == null || !e.IsAlive) continue;
                Vector3 to = transform.position - e.transform.position; to.y = 0;
                float d = to.magnitude;
                if (d < 7f)
                {
                    e.transform.position += to.normalized * Mathf.Min(d, 6f * dt);
                    if (doDmg) e.TakeDamage(18f * Game.I.mods.dmgMul, e.transform.position + Vector3.up * 0.6f, false);
                }
            }
            if (Random.value < 0.6f)
                Game.I.fx.Burst(transform.position + Random.insideUnitSphere * 3f, Theme.Violet, 2, 6f, 0.2f, 0.3f);

            if (life <= 0f)
            {
                Game.I.fx.Explosion(transform.position, Theme.Violet, 1.6f);
                Destroy(gameObject);
            }
        }
    }
}
