using UnityEngine;

namespace YJ
{
    /// <summary>위고비 인젝터 — 유일한 무기. 기본 연사 + 차지샷, 아이템으로 거동 변화.</summary>
    public class Weapon : MonoBehaviour
    {
        public Camera cam;

        public int mag = 18, ammo;
        public float reloadTime = 1.1f;
        public float baseRate = 0.14f;    // 기본 발사 간격
        public float baseDamage = 15f;

        float cd;
        public bool reloading;
        public float reloadT;
        public float charge;              // 0..1

        Transform view;      // 뷰모델 루트
        Vector3 viewHome;
        Vector3 recoil;      // 위치 반동
        float recoilRot;
        Light muzzleLight;
        float bobT;
        Drone drone;
        Transform plunger;   // 재장전 애니메이션용
        Vector3 plungerHome;
        Material liquidMat;  // 약액 발광 맥동
        Color liquidBase = Theme.Gold;

        public int Mag => mag + Game.I.mods.cartridgeBonus;

        public void Setup(Camera c)
        {
            cam = c;
            BuildViewModel();
            ammo = Mag;
        }

        public void ResetForRun()
        {
            ammo = Mag; reloading = false; reloadT = 0f; charge = 0f;
            if (Game.I.mods.drone && drone == null)
                drone = Drone.Create();
        }

        void BuildViewModel()
        {
            var root = new GameObject("Wegovy").transform;
            root.SetParent(cam.transform, false);
            root.localPosition = new Vector3(0.32f, -0.3f, 0.6f);
            root.localRotation = Quaternion.Euler(4f, -8f, 6f);
            view = root;
            viewHome = root.localPosition;

            var glassMat = Theme.Emissive(Theme.Hex("e6ecff"), Theme.Hex("bcd0ff"), 0.22f, 0.95f);
            liquidMat = Theme.Emissive(liquidBase, liquidBase, 2.8f, 0.85f);
            var chromeMat = Theme.Lit(Theme.Hex("dfe4ee"), 0.95f, 1f);
            var metalMat = Theme.Lit(Theme.Hex("8a94a6"), 0.75f, 0.95f);
            var rubberMat = Theme.Lit(Theme.Hex("2a2f38"), 0.4f, 0.2f);
            var gripMat = Theme.Lit(Theme.Hex("18b8cc"), 0.5f, 0.25f);
            var gripGlow = Theme.Emissive(Theme.Cyan, Theme.Cyan, 1.6f, 0.6f);
            var tickMat = Theme.Emissive(Color.white, Color.white, 0.7f);

            // 유리 바렐
            var body = Cyl(root, new Vector3(0, 0, 0.14f), new Vector3(0.12f, 0.32f, 0.12f), glassMat);
            body.transform.localRotation = Quaternion.Euler(90, 0, 0);
            // 내부 약액 (발광) — 앞쪽 절반만 채움
            var liquid = Cyl(root, new Vector3(0, 0, 0.16f), new Vector3(0.094f, 0.18f, 0.094f), liquidMat);
            liquid.transform.localRotation = Quaternion.Euler(90, 0, 0);
            // 고무 스토퍼 (약액 뒤)
            var stopper = Cyl(root, new Vector3(0, 0, -0.06f), new Vector3(0.095f, 0.03f, 0.095f), rubberMat);
            stopper.transform.localRotation = Quaternion.Euler(90, 0, 0);
            // 앞/뒤 플랜지 링
            var backRing = Cyl(root, new Vector3(0, 0, -0.18f), new Vector3(0.16f, 0.015f, 0.16f), chromeMat);
            backRing.transform.localRotation = Quaternion.Euler(90, 0, 0);
            // 눈금 (측정선)
            for (int i = 0; i < 6; i++)
                Box(root, new Vector3(0.115f, 0, -0.04f + i * 0.07f), new Vector3(0.035f, 0.006f, 0.016f), tickMat);
            // 앞쪽 노즐(루어락) + 금속 칼라 + 바늘
            var hub = Cyl(root, new Vector3(0, 0, 0.46f), new Vector3(0.07f, 0.05f, 0.07f), chromeMat);
            hub.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var collar = Cyl(root, new Vector3(0, 0, 0.52f), new Vector3(0.05f, 0.03f, 0.05f), metalMat);
            collar.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var needle = Cyl(root, new Vector3(0, 0, 0.66f), new Vector3(0.016f, 0.2f, 0.016f), chromeMat);
            needle.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var tip = Cyl(root, new Vector3(0, 0, 0.86f), new Vector3(0.007f, 0.03f, 0.007f), tickMat);
            tip.transform.localRotation = Quaternion.Euler(90, 0, 0);
            // 손가락 플랜지 (양쪽 날개)
            Box(root, new Vector3(0.15f, 0, -0.04f), new Vector3(0.18f, 0.025f, 0.07f), chromeMat);
            Box(root, new Vector3(-0.15f, 0, -0.04f), new Vector3(0.18f, 0.025f, 0.07f), chromeMat);

            // 플런저 (경첩 그룹 — 재장전 시 당겨짐)
            var plungerGrp = new GameObject("plunger").transform;
            plungerGrp.SetParent(root, false);
            plungerGrp.localPosition = new Vector3(0, 0, -0.2f);
            plunger = plungerGrp;
            plungerHome = plungerGrp.localPosition;
            var rod = Cyl(plungerGrp, new Vector3(0, 0, 0.08f), new Vector3(0.035f, 0.16f, 0.035f), metalMat);
            rod.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Box(plungerGrp, new Vector3(0, 0, -0.12f), new Vector3(0.24f, 0.06f, 0.06f), gripMat);
            Box(plungerGrp, new Vector3(0, 0, -0.13f), new Vector3(0.2f, 0.02f, 0.02f), gripGlow);

            // 그립
            var grip = Box(root, new Vector3(0, -0.17f, 0.04f), new Vector3(0.09f, 0.24f, 0.11f), gripMat);
            grip.transform.localRotation = Quaternion.Euler(18, 0, 0);
            Box(root, new Vector3(0, -0.14f, 0.11f), new Vector3(0.05f, 0.16f, 0.01f), gripGlow);

            // 총구 라이트
            var lgo = new GameObject("muzzle");
            lgo.transform.SetParent(root, false);
            lgo.transform.localPosition = new Vector3(0, 0, 0.8f);
            muzzleLight = lgo.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = Theme.Gold;
            muzzleLight.range = 6f; muzzleLight.intensity = 0f;
        }

        static GameObject Cyl(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
        static GameObject Box(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (muzzleLight != null) muzzleLight.intensity = Mathf.MoveTowards(muzzleLight.intensity, 0f, 24f * dt);
            if (liquidMat != null)
                liquidMat.SetColor("_EmissionColor", liquidBase * (2.4f + Mathf.Sin(Time.time * 3f) * 0.8f));

            // 뷰모델 반동/밥 회복
            recoil = Vector3.Lerp(recoil, Vector3.zero, 12f * dt);
            recoilRot = Mathf.Lerp(recoilRot, 0f, 12f * dt);
            float moveBob = (Game.I.player != null && Game.I.player.IsSprinting) ? 12f : 6f;
            bobT += dt * moveBob;
            if (view != null)
            {
                Vector3 bob = new Vector3(Mathf.Sin(bobT) * 0.006f, Mathf.Abs(Mathf.Cos(bobT)) * 0.006f, 0);

                // 재장전 모션: 아래로 내렸다 올리며 흔든다
                Vector3 rPos = Vector3.zero; Vector3 rRot = Vector3.zero;
                if (reloading)
                {
                    float p = Mathf.Clamp01(1f - reloadT / reloadTime);
                    float dip = Mathf.Sin(p * Mathf.PI);
                    rPos = new Vector3(0.02f * dip, -0.2f * dip, -0.06f * dip);
                    rRot = new Vector3(42f * dip, 14f * dip, -22f * Mathf.Sin(p * Mathf.PI * 2f));
                    // 플런저 당겼다 밀기
                    if (plunger != null)
                    {
                        float pull = Mathf.Sin(p * Mathf.PI);
                        plunger.localPosition = plungerHome + new Vector3(0, 0, -0.14f * pull);
                    }
                }
                else if (plunger != null) plunger.localPosition = plungerHome;

                view.localPosition = viewHome + recoil + bob + rPos;
                view.localRotation = Quaternion.Euler(4f + recoilRot + rRot.x, -8f + rRot.y, 6f + rRot.z);
            }

            if (Game.I.State != GameState.Playing) return;

            if (reloading)
            {
                reloadT -= dt;
                if (reloadT <= 0f) { reloading = false; ammo = Mag; }
                return;
            }

            if (cd > 0f) cd -= dt;
            if (activeCd > 0f) activeCd -= dt;

            // 재장전
            if (Input.GetKeyDown(KeyCode.R) && ammo < Mag) StartReload();

            bool hasActive = Game.I.mods.active != ActiveKind.None;
            if (hasActive)
            {
                // 우클릭 = 액티브 아이템
                charge = 0f;
                if (Input.GetMouseButtonDown(1))
                {
                    if (activeCd <= 0f) TriggerActive();
                    else Game.I.hud.Toast("액티브 재사용 대기 " + Mathf.CeilToInt(activeCd) + "초");
                }
            }
            else
            {
                // 우클릭 = 차지샷 (기본)
                if (Input.GetMouseButton(1) && ammo > 0)
                    charge = Mathf.Min(1f, charge + dt / 0.9f);
                else if (Input.GetMouseButtonUp(1))
                {
                    if (charge > 0.25f && ammo > 0) FireCharge();
                    charge = 0f;
                }
            }

            // 기본 사격 (좌클릭)
            bool blockByCharge = !hasActive && Input.GetMouseButton(1);
            if (Input.GetMouseButton(0) && !blockByCharge && cd <= 0f)
            {
                if (ammo <= 0) { StartReload(); }
                else FirePrimary();
            }
        }

        // ---------------- 액티브 아이템 ----------------
        public float activeCd;
        public float ActiveMaxCd
        {
            get
            {
                switch (Game.I.mods.active)
                {
                    case ActiveKind.Nuke: return 8f;
                    case ActiveKind.Regen: return 12f;
                    case ActiveKind.BlackHole: return 10f;
                    default: return 1f;
                }
            }
        }

        void TriggerActive()
        {
            activeCd = ActiveMaxCd;
            var p = Game.I.player;
            switch (Game.I.mods.active)
            {
                case ActiveKind.Nuke:
                    Game.I.AreaDamage(p.Center, 9f, 260f * Game.I.mods.dmgMul, Theme.Gold);
                    Game.I.fx.Explosion(p.Center, Theme.Gold, 3.2f);
                    Game.I.Shake(16f);
                    Game.I.audioSys.Explosion();
                    Game.I.hud.Toast("인슐린 대폭발!");
                    break;
                case ActiveKind.Regen:
                    p.Heal(70f);
                    p.maxArmor = Mathf.Max(p.maxArmor, 40f);
                    p.armor = Mathf.Min(p.maxArmor, p.armor + 40f);
                    Game.I.fx.Burst(p.Center, Theme.Lime, 26, 4f, 0.35f, 0.7f);
                    Game.I.audioSys.Pickup();
                    Game.I.hud.Toast("재생 세럼 — 회복!");
                    break;
                case ActiveKind.BlackHole:
                    BlackHole.Create(p.transform.position + p.transform.forward * 5f + Vector3.up * 1f);
                    Game.I.audioSys.Explosion();
                    Game.I.hud.Toast("블랙홀 응혈!");
                    break;
            }
        }

        void StartReload()
        {
            if (reloading || ammo >= Mag) return;
            reloading = true; reloadT = reloadTime;
            Game.I.audioSys.Reload();
        }

        Vector3 Muzzle => cam.transform.position + cam.transform.forward * 0.7f;

        void FirePrimary()
        {
            var m = Game.I.mods;
            cd = baseRate * m.rateMul;
            ammo--;
            int shots = m.multishot;
            for (int i = 0; i < shots; i++)
            {
                Vector3 dir = Spread(cam.transform.forward, 0.012f + 0.01f * (shots - 1));
                Make(dir, baseDamage, 0.16f);
            }
            AfterFire(0.03f, 4f);
        }

        void FireCharge()
        {
            var m = Game.I.mods;
            ammo--;
            float dmg = baseDamage * (2.2f + charge * 4.5f);
            Vector3 dir = cam.transform.forward;
            var p = Make(dir, dmg, 0.22f + charge * 0.22f);
            p.speed = 42f;
            p.explosiveChance = Mathf.Max(p.explosiveChance, 0.5f + charge * 0.5f);
            AfterFire(0.08f, 9f);
            Game.I.Shake(5f);
        }

        Projectile Make(Vector3 dir, float dmg, float radius)
        {
            var m = Game.I.mods;
            bool crit = Random.value < m.critChance;
            float d = dmg * m.dmgMul * (crit ? m.critMul : 1f);
            var p = Projectile.Spawn(Muzzle, dir);
            p.damage = d; p.crit = crit; p.radius = radius; p.color = Theme.Gold;
            p.pierce = m.pierce;
            p.explosiveChance = m.explosiveChance;
            p.freezeSlow = m.freezeSlow;
            p.poisonDps = m.poisonDps;
            p.ricochet = m.ricochet;
            p.homing = m.homing;
            p.lifeSteal = m.lifeSteal;
            return p;
        }

        void AfterFire(float kick, float lightI)
        {
            recoil += new Vector3(0, 0.01f, -kick);
            recoilRot -= kick * 40f;
            if (muzzleLight != null) muzzleLight.intensity = lightI;
            Game.I.fx.Muzzle(Muzzle, Theme.Gold);
            Game.I.audioSys.Shoot();
            Game.I.RegisterShot();
        }

        Vector3 Spread(Vector3 fwd, float amt)
        {
            Vector3 r = cam.transform.right, u = cam.transform.up;
            return (fwd + r * Random.Range(-amt, amt) + u * Random.Range(-amt, amt)).normalized;
        }
    }
}
