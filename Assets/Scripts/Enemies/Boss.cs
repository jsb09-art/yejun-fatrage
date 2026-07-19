using UnityEngine;

namespace YJ
{
    /// <summary>트랜스 지방 코어(최종, 5페이즈) 및 심부 정맥 수호자(미니, 3페이즈).</summary>
    public class Boss : MonoBehaviour, IDamageable
    {
        public float maxHp, hp;
        public float speed = 2.2f;
        public float dmg = 14f;
        public float projSpeed = 9f;
        public int maxPhase = 5;
        public bool isFinal = true;
        public Color color = Theme.Hex("ff6a3a");
        public string bossName = "트랜스 지방 코어";

        int phase = 1;
        float actionCd = 2.5f;
        float laserT, laserAng;
        float floorY;
        MeshRenderer mr;
        Transform core;

        public bool IsAlive => hp > 0f;
        public Transform T => transform;

        public static Boss Spawn(Vector3 pos, int floor, bool isFinal)
        {
            var go = new GameObject("Boss");
            go.transform.position = pos;
            var b = go.AddComponent<Boss>();
            b.floorY = pos.y;
            b.isFinal = isFinal;
            if (isFinal)
            {
                b.maxHp = 2600f; b.dmg = 16f; b.maxPhase = 5; b.speed = 2.4f;
                b.bossName = "트랜스 지방 코어"; b.color = Theme.Hex("ff6a3a");
            }
            else
            {
                b.maxHp = 1100f; b.dmg = 12f; b.maxPhase = 3; b.speed = 2.6f;
                b.bossName = "심부 정맥 수호자"; b.color = Theme.Hex("9b6bff");
            }
            b.hp = b.maxHp;
            b.Build();
            Game.I.RegisterBoss(b);
            return b;
        }

        void Build()
        {
            var mat = Theme.Emissive(color, color, 1.4f, 0.4f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.transform.SetParent(transform, false);
            body.transform.localPosition = Vector3.up * 1.7f;
            body.transform.localScale = Vector3.one * 3.2f;
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Destroy(body.GetComponent<Collider>());
            core = body.transform;
            mr = body.GetComponent<MeshRenderer>();

            // 울퉁불퉁 지방 덩어리
            for (int i = 0; i < 10; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(body.transform, false);
                b.transform.localPosition = Random.onUnitSphere * 0.55f;
                b.transform.localScale = Vector3.one * Random.Range(0.4f, 0.7f);
                b.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(color, color, 1.1f, 0.3f);
            }
            // 눈
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(eye.GetComponent<Collider>());
                eye.transform.SetParent(body.transform, false);
                eye.transform.localPosition = new Vector3(0.28f * s, 0.15f, 0.62f);
                eye.transform.localScale = Vector3.one * 0.3f;
                eye.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(Color.white, Theme.Hot, 3f);
            }

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.height = 5f; col.radius = 1.9f; col.center = Vector3.up * 1.7f;
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            var pl = Game.I.player;
            if (pl == null) return;

            // 페이즈 전환
            float frac = hp / maxHp;
            int want = Mathf.Clamp(Mathf.CeilToInt((1f - frac) * maxPhase) + (frac >= 1f ? 1 : 0), 1, maxPhase);
            if (frac >= 1f) want = 1;
            if (want > phase) EnterPhase(want);

            Vector3 to = pl.Center - transform.position; to.y = 0;
            float dist = to.magnitude;
            Vector3 dir = dist > 0.01f ? to / dist : Vector3.forward;

            // 이동: 일정 거리 유지
            Vector3 mv;
            if (dist > 7f) mv = dir;
            else mv = Vector3.Cross(Vector3.up, dir) * 0.6f;
            Vector3 next = transform.position + mv * speed * dt;
            next.y = floorY;
            transform.position = next;
            if (core != null) core.localPosition = Vector3.up * (1.7f + Mathf.Sin(Time.time * 1.5f) * 0.15f);

            actionCd -= dt;
            if (actionCd <= 0f) DoAction(dir, dist);

            if (laserT > 0f) { laserT -= dt; LaserTick(); }

            Game.I.hud.UpdateBoss(bossName, frac, phase, maxPhase);
        }

        void EnterPhase(int p)
        {
            phase = p;
            Game.I.hud.Toast("페이즈 " + p + (p >= maxPhase ? " — 격노!" : "!"));
            Game.I.Shake(12f);
            Game.I.audioSys.Explosion();
            speed *= (p >= maxPhase ? 1.5f : 1.12f);
            Game.I.fx.Explosion(transform.position + Vector3.up * 1.7f, color, 1.6f);
        }

        void DoAction(Vector3 dir, float dist)
        {
            int r = Random.Range(0, PatternCount());
            switch (Pattern(r))
            {
                case "spread":
                    {
                        int n = isFinal ? 9 : 6;
                        for (int i = 0; i < n; i++)
                        {
                            float a = (i - (n - 1) / 2f) * 0.18f;
                            Vector3 d = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0) * dir;
                            EnemyProjectile.Spawn(transform.position + Vector3.up * 1.7f + d, d, projSpeed, dmg, Theme.Hex("ffb060"));
                        }
                        Game.I.audioSys.EnemyShoot();
                        actionCd = 1.6f;
                        break;
                    }
                case "summon":
                    {
                        int n = isFinal ? 3 : 2;
                        for (int i = 0; i < n; i++)
                            Enemy.Spawn(EnemyKind.FatCell, transform.position + Random.insideUnitSphere.WithY0().normalized * 2f + new Vector3(0, floorY - transform.position.y, 0), Game.I.floor, false, null);
                        Game.I.hud.Toast("코어가 지방 하수인을 소환한다!");
                        actionCd = 3.6f;
                        break;
                    }
                case "laser":
                    laserT = 1.5f; laserAng = Mathf.Atan2(dir.z, dir.x);
                    actionCd = 2.8f; Game.I.audioSys.Shoot();
                    break;
                case "barrage":
                    {
                        for (int i = 0; i < 18; i++)
                        {
                            float a = i / 18f * Mathf.PI * 2f;
                            Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                            EnemyProjectile.Spawn(transform.position + Vector3.up * 1.7f + d, d, projSpeed * 0.85f, dmg * 0.8f, Theme.Hex("ff8a8a"));
                        }
                        Game.I.audioSys.Explosion();
                        Game.I.Shake(6f);
                        actionCd = 2.2f;
                        break;
                    }
                case "nova":
                    Game.I.AreaDamage(transform.position, 5f, dmg, color, true);
                    Game.I.fx.Explosion(transform.position + Vector3.up * 1f, color, 2f);
                    Game.I.audioSys.Explosion();
                    Game.I.Shake(14f);
                    Game.I.hud.Toast("거대 폭발!");
                    actionCd = 3f;
                    break;
                default: // melee 압박
                    if (dist < 3.5f) Game.I.player.Hurt(dmg);
                    actionCd = 1.4f;
                    break;
            }
        }

        int PatternCount()
        {
            // 페이즈에 따라 패턴 수 증가
            if (phase <= 1) return 2;          // melee, spread
            if (phase == 2) return 3;          // + summon
            if (phase == 3) return 4;          // + laser
            if (phase == 4) return 6;          // + barrage, nova
            return 6;
        }

        string Pattern(int i)
        {
            string[] p = { "melee", "spread", "summon", "laser", "barrage", "nova" };
            return p[Mathf.Clamp(i, 0, p.Length - 1)];
        }

        void LaserTick()
        {
            var pl = Game.I.player;
            float want = Mathf.Atan2(pl.Center.z - transform.position.z, pl.Center.x - transform.position.x);
            laserAng = Mathf.LerpAngle(laserAng * Mathf.Rad2Deg, want * Mathf.Rad2Deg, 0.03f) * Mathf.Deg2Rad;
            Vector3 origin = transform.position + Vector3.up * 1.7f;
            Vector3 d = new Vector3(Mathf.Cos(laserAng), 0, Mathf.Sin(laserAng));
            Vector3 end = origin + d * 40f;
            // 플레이어가 빔 근처면 피해
            Vector3 toP = pl.Center - origin;
            float proj = Vector3.Dot(toP, d);
            if (proj > 0)
            {
                Vector3 closest = origin + d * proj;
                if (Vector3.Distance(closest, pl.Center) < 0.7f) pl.Hurt(28f * Time.deltaTime);
            }
            for (int i = 0; i < 20; i++)
                if (Random.value < 0.3f)
                    Game.I.fx.Burst(origin + d * (i * 2f), Theme.Hot, 1, 0.5f, 0.25f, 0.12f);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, bool crit)
        {
            if (!IsAlive) return;
            hp -= amount;
            Game.I.fx.Blood(hitPoint, color);
            Game.I.hud.HitMark(crit);
            if (mr != null) mr.material.color = Color.Lerp(color, Color.white, 0.5f);
            if (hp <= 0f) Die();
        }

        public void ApplySlow(float slow, float dur) { }   // 보스는 둔화 면역
        public void ApplyPoison(float dps) { hp -= dps * 0.5f; }

        void Die()
        {
            hp = 0f;
            Game.I.OnBossDefeated(this);
            Destroy(gameObject);
        }
    }
}
