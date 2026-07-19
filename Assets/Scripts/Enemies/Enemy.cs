using UnityEngine;

namespace YJ
{
    public enum EnemyKind { FatCell, Slime, Plaque, Parasite }

    public class Enemy : MonoBehaviour, IDamageable
    {
        public EnemyKind kind;
        public bool elite;
        public Room room;

        public float maxHp = 30f, hp;
        public float speed = 2.5f;
        public float dmg = 8f;
        public bool ranged;
        public float attackRange = 1.6f;
        public Color color = Theme.Gold;

        float attackCd;
        float slowFactor = 1f, slowTimer;
        float poisonDps, poisonTimer;
        float summonCd = 4f;
        float floorY;
        int splitGen;
        MeshRenderer bodyMr;
        Material bodyMat;
        float flash;

        public bool IsAlive => hp > 0f;
        public Transform T => transform;

        static Texture2D _fatTex;
        static Texture2D FatTex
        {
            get { if (_fatTex == null) _fatTex = Resources.Load<Texture2D>("Images/fatcell"); return _fatTex; }
        }

        public static Enemy Spawn(EnemyKind kind, Vector3 pos, int floor, bool elite, Room room, int splitGen = 0)
        {
            var go = new GameObject("Enemy_" + kind + (elite ? "_Elite" : ""));
            go.transform.position = pos;
            var e = go.AddComponent<Enemy>();
            e.kind = kind; e.elite = elite; e.room = room; e.floorY = pos.y; e.splitGen = splitGen;
            e.Build(floor);
            Game.I.enemies.Add(e);
            return e;
        }

        void Build(int floor)
        {
            float fs = 1f + 0.2f * floor;
            switch (kind)
            {
                case EnemyKind.FatCell:
                    maxHp = 26f * fs; speed = 2.4f; dmg = 9f; ranged = false; color = Theme.Hex("ffd76a"); break;
                case EnemyKind.Slime:
                    maxHp = 34f * fs; speed = 2.9f; dmg = 8f; ranged = false; color = Theme.Hex("8dff5a"); break;
                case EnemyKind.Plaque:
                    maxHp = 40f * fs; speed = 1.8f; dmg = 7f; ranged = true; attackRange = 9f; color = Theme.Hex("ff7a3a"); break;
                case EnemyKind.Parasite:
                    maxHp = 20f * fs; speed = 4.4f; dmg = 10f; ranged = false; color = Theme.Hex("ff5a7a"); break;
            }
            if (elite) { maxHp *= 2.2f; dmg *= 1.4f; speed *= 1.1f; }
            if (splitGen > 0) { maxHp *= 0.4f; }
            dmg *= (1f + 0.12f * floor);
            maxHp *= Game.I.difficulty;
            dmg *= Mathf.Lerp(1f, Game.I.difficulty, 0.6f);
            hp = maxHp;

            float d = kind == EnemyKind.Parasite ? 0.8f : 1.1f;
            if (elite) d *= 1.35f;
            if (splitGen > 0) d *= 0.65f;

            bodyMat = elite ? Theme.Emissive(color, color, 1.6f, 0.3f) : Theme.Lit(color, 0.25f);
            if (kind == EnemyKind.FatCell && FatTex != null) bodyMat.mainTexture = FatTex;

            var body = GameObject.CreatePrimitive(kind == EnemyKind.Plaque ? PrimitiveType.Cube : PrimitiveType.Sphere);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localScale = Vector3.one * d;
            body.transform.localPosition = Vector3.up * (d * 0.5f);
            bodyMr = body.GetComponent<MeshRenderer>();
            bodyMr.sharedMaterial = bodyMat;

            // 눈 (개성)
            MakeEye(body.transform, new Vector3(0.22f, 0.1f, 0.42f), d);
            MakeEye(body.transform, new Vector3(-0.22f, 0.1f, 0.42f), d);

            // 충돌체
            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.height = d * 1.2f; cap.radius = d * 0.5f; cap.center = Vector3.up * (d * 0.6f);

            transform.position = new Vector3(transform.position.x, floorY, transform.position.z);
        }

        void MakeEye(Transform parent, Vector3 local, float d)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(parent, false);
            eye.transform.localPosition = local;
            eye.transform.localScale = Vector3.one * 0.28f;
            eye.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(Color.white, Theme.Hot, 2f);
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) { return; }
            float dt = Time.deltaTime;

            if (flash > 0f)
            {
                flash -= dt * 4f;
                if (bodyMr != null)
                    bodyMr.material.color = Color.Lerp(color, Color.white, Mathf.Clamp01(flash));
            }

            // 상태이상
            if (slowTimer > 0f) { slowTimer -= dt; if (slowTimer <= 0f) slowFactor = 1f; }
            if (poisonTimer > 0f)
            {
                poisonTimer -= dt;
                hp -= poisonDps * dt;
                if (hp <= 0f) { Die(); return; }
            }

            var pl = Game.I.player;
            if (pl == null) return;
            Vector3 to = pl.Center - transform.position; to.y = 0f;
            float dist = to.magnitude;
            Vector3 dir = dist > 0.001f ? to / dist : Vector3.forward;

            if (!ranged)
            {
                if (dist > attackRange)
                    StepTo(dir, dt);
                else
                {
                    attackCd -= dt;
                    if (attackCd <= 0f)
                    {
                        pl.Hurt(dmg);
                        attackCd = 1.1f;
                        Game.I.fx.Burst(pl.Center, color, 6, 3f, 0.2f, 0.2f);
                    }
                }
            }
            else
            {
                if (dist > attackRange) StepTo(dir, dt);
                else if (dist < attackRange * 0.5f) StepTo(-dir, dt * 0.7f);
                attackCd -= dt;
                if (attackCd <= 0f && dist <= attackRange)
                {
                    Vector3 muzzle = transform.position + Vector3.up * 0.8f + dir * 0.6f;
                    EnemyProjectile.Spawn(muzzle, dir, 9f, dmg, color);
                    Game.I.audioSys.EnemyShoot();
                    attackCd = elite ? 1.2f : 1.8f;
                }
            }

            // 엘리트 기생충 여왕: 소환
            if (elite && kind == EnemyKind.Parasite)
            {
                summonCd -= dt;
                if (summonCd <= 0f && Game.I.enemies.Count < 60)
                {
                    Enemy.Spawn(EnemyKind.Parasite, transform.position + Random.insideUnitSphere.WithY0() * 1.2f + new Vector3(0, floorY - transform.position.y, 0), Game.I.floor, false, room);
                    if (room != null) room.RegisterLateEnemy();
                    summonCd = 5f;
                }
            }

            // 살짝 위아래로 부유
            if (bodyMr != null)
                bodyMr.transform.localRotation = Quaternion.Euler(0, Time.time * 40f % 360f, 0);
        }

        void StepTo(Vector3 dir, float dt)
        {
            float sp = speed * slowFactor;
            // 벽 회피
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            if (Physics.Raycast(origin, dir, out var h, 1.3f, ~0, QueryTriggerInteraction.Ignore) &&
                h.collider.GetComponentInParent<Enemy>() == null &&
                h.collider.GetComponentInParent<PlayerController>() == null)
            {
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                if (Physics.Raycast(origin, side, 1.2f)) side = -side;
                dir = (dir + side * 1.2f).normalized;
            }
            Vector3 next = transform.position + dir * sp * dt;
            next.y = floorY;
            transform.position = next;
        }

        public void TakeDamage(float amount, Vector3 hitPoint, bool crit)
        {
            if (!IsAlive) return;
            float a = amount;
            if (elite && kind == EnemyKind.Plaque) a *= 0.5f; // 경화 플라크: 피해 감소
            hp -= a;
            flash = 1f;
            Game.I.fx.Blood(hitPoint, color);
            Game.I.hud.HitMark(crit);
            if (hp <= 0f) Die();
        }

        public void ApplySlow(float slow, float dur)
        {
            slowFactor = Mathf.Min(slowFactor, 1f - slow);
            slowTimer = Mathf.Max(slowTimer, dur);
        }

        public void ApplyPoison(float dps)
        {
            poisonDps = Mathf.Max(poisonDps, dps);
            poisonTimer = 3f;
        }

        void Die()
        {
            hp = 0f;
            Game.I.enemies.Remove(this);
            Game.I.fx.Blood(transform.position + Vector3.up * 0.6f, color);
            Game.I.fx.Burst(transform.position + Vector3.up * 0.6f, color, 16, 4f, 0.3f, 0.5f);

            if (elite && kind == EnemyKind.FatCell)
            {
                Game.I.AreaDamage(transform.position, 3f, dmg * 1.5f, color, true);
                Game.I.fx.Explosion(transform.position + Vector3.up * 0.5f, color, 1.1f);
                Game.I.Shake(6f);
            }
            if (kind == EnemyKind.Slime && splitGen < (elite ? 2 : 1))
            {
                for (int i = 0; i < 2; i++)
                {
                    var sp = transform.position + Random.insideUnitSphere.WithY0().normalized * 0.8f;
                    var c = Enemy.Spawn(EnemyKind.Slime, new Vector3(sp.x, floorY, sp.z), Game.I.floor, false, room, splitGen + 1);
                    if (room != null) room.RegisterLateEnemy();
                }
            }

            Game.I.OnEnemyKilled(this);
            Destroy(gameObject);
        }
    }

    public static class VecExt
    {
        public static Vector3 WithY0(this Vector3 v) { v.y = 0; return v; }
    }
}
