using UnityEngine;

namespace YJ
{
    /// <summary>적/보스 탄환. 플레이어에게만 피해를 준다.</summary>
    public class EnemyProjectile : MonoBehaviour
    {
        public float speed = 10f;
        public float damage = 8f;
        public Color color = Theme.Danger;
        Vector3 _dir;
        float _life = 6f;

        public static void Spawn(Vector3 pos, Vector3 dir, float speed, float dmg, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "eshot";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.32f;
            var p = go.AddComponent<EnemyProjectile>();
            p._dir = dir.normalized;
            p.speed = speed; p.damage = dmg; p.color = col;
            go.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(col, col, 3f, 0.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f) { Destroy(gameObject); return; }

            float step = speed * dt;
            Vector3 pos = transform.position;
            var pl = Game.I.player;
            if (pl != null && Vector3.Distance(pos, pl.Center) < 0.6f)
            {
                pl.Hurt(damage);
                Game.I.fx.Hit(pos, color);
                Destroy(gameObject);
                return;
            }
            if (Physics.SphereCast(pos, 0.15f, _dir, out var hit, step + 0.15f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null &&
                    hit.collider.GetComponentInParent<Enemy>() == null &&
                    hit.collider.GetComponent<EnemyProjectile>() == null &&
                    hit.collider.GetComponent<Projectile>() == null)
                {
                    Game.I.fx.Hit(hit.point, color);
                    Destroy(gameObject);
                    return;
                }
            }
            transform.position += _dir * step;
        }
    }
}
