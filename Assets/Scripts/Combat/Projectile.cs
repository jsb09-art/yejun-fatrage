using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    /// <summary>플레이어(위고비) 탄환. 발사 시점의 아이템 습성을 스냅샷해 이동/충돌 처리.</summary>
    public class Projectile : MonoBehaviour
    {
        public float speed = 34f;
        public float damage = 14f;
        public bool crit;
        public Color color = Theme.Gold;

        // 습성 스냅샷
        public bool pierce;
        public float explosiveChance;
        public float freezeSlow;
        public float poisonDps;
        public int ricochet;
        public bool homing;
        public float lifeSteal;
        public float radius = 0.16f;

        Vector3 _dir;
        float _life = 4f;
        TrailRenderer _trail;
        readonly HashSet<IDamageable> _hitOnce = new HashSet<IDamageable>();

        public static Projectile Spawn(Vector3 pos, Vector3 dir)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "shot";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.22f;
            var p = go.AddComponent<Projectile>();
            p._dir = dir.normalized;
            return p;
        }

        void Start()
        {
            var mr = GetComponent<MeshRenderer>();
            mr.sharedMaterial = Theme.Emissive(color, color, 3.2f, 0.6f);
            transform.localScale = Vector3.one * (0.18f + radius);
            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.12f;
            _trail.startWidth = 0.18f;
            _trail.endWidth = 0f;
            _trail.numCapVertices = 4;
            var tsh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (tsh == null) tsh = Shader.Find("Sprites/Default");
            _trail.material = new Material(tsh);
            _trail.startColor = color;
            _trail.endColor = new Color(color.r, color.g, color.b, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f) { Done(); return; }

            if (homing)
            {
                var tgt = Game.I.NearestEnemy(transform.position, 22f);
                if (tgt != null)
                {
                    Vector3 want = (tgt.T.position + Vector3.up * 0.6f - transform.position).normalized;
                    _dir = Vector3.Slerp(_dir, want, 6f * dt).normalized;
                }
            }

            float step = speed * dt;
            Vector3 pos = transform.position;
            if (Physics.SphereCast(pos, radius, _dir, out var hit, step + radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var dmg = hit.collider.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg.IsAlive)
                {
                    if (!_hitOnce.Contains(dmg))
                    {
                        _hitOnce.Add(dmg);
                        ResolveHit(dmg, hit.point);
                        if (!pierce)
                        {
                            if (ricochet > 0 && Bounce(hit.point)) { /* 튕김 */ }
                            else { Impact(hit.point); return; }
                        }
                    }
                    // 관통이면 계속 진행
                }
                else if (hit.collider.GetComponentInParent<PlayerController>() == null &&
                         hit.collider.GetComponent<Projectile>() == null)
                {
                    // 환경 충돌
                    if (ricochet > 0 && Bounce(hit.point)) { }
                    else { Impact(hit.point); return; }
                }
            }
            transform.position += _dir * step;
        }

        void ResolveHit(IDamageable d, Vector3 point)
        {
            d.TakeDamage(damage, point, crit);
            if (freezeSlow > 0f) d.ApplySlow(freezeSlow, 1.6f);
            if (poisonDps > 0f) d.ApplyPoison(poisonDps);
            if (lifeSteal > 0f && Game.I.player != null) Game.I.player.Heal(damage * lifeSteal);
            Game.I.fx.Hit(point, color);
            if (explosiveChance > 0f && Random.value < explosiveChance)
            {
                Game.I.AreaDamage(point, 2.6f, damage * 0.8f, color);
                Game.I.fx.Explosion(point, color, 0.8f);
                Game.I.Shake(4f);
            }
        }

        bool Bounce(Vector3 point)
        {
            var next = Game.I.NearestEnemyExcept(point, 12f, _hitOnce);
            if (next == null) return false;
            ricochet--;
            _dir = (next.T.position + Vector3.up * 0.6f - point).normalized;
            transform.position = point;
            return true;
        }

        void Impact(Vector3 point)
        {
            Game.I.fx.Hit(point, color);
            Done();
        }

        void Done() { Destroy(gameObject); }
    }
}
