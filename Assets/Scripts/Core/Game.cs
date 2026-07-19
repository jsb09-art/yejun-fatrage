using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YJ
{
    public enum GameState { Boot, Menu, Intro, Playing, Cards, Paused, Ending, Dead }

    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        public GameState State = GameState.Boot;

        // 시스템
        public PlayerController player;
        public Weapon weapon;
        public Camera cam;
        public Transform shakeNode;
        public HUD hud;
        public Screens screens;
        public AudioSys audioSys;
        public Particles fx;
        public Dungeon dungeon;
        public Cinematic cinematic;
        public ItemState mods = new ItemState();

        // 상태
        public readonly List<Enemy> enemies = new List<Enemy>();
        public Boss boss;
        public int floor = 1;
        public float time;
        public int kills, shots, hits, currency, keys;
        public float bestTime;

        // 설정
        public float sensitivity = 2.2f;
        public float masterVol = 0.9f;
        public float musicVol = 0.85f;
        public int difficultyIdx = 0;
        public int diffUnlocked = 0;    // 해금된 최고 난이도 인덱스 (단계적)
        public float difficulty = 1f;

        int pendingFloor;
        float shakeAmt;
        List<ItemDef> lastOffer;

        static readonly string[] FloorTitles =
        { "거대 혈관", "심장 판막", "동맥", "간 — 독성 지대", "심부 정맥", "정맥 코어", "최종 장기 — 보스 아레나" };

        public string DiffName => new[] { "쉬움", "보통", "어려움", "격노" }[difficultyIdx];

        // ---------------- 부트 ----------------
        public void Boot()
        {
            I = this;
            Application.targetFrameRate = 120;
            bestTime = PlayerPrefs.GetFloat("yj_best", 0f);
            sensitivity = PlayerPrefs.GetFloat("yj_sens", 2.2f);
            masterVol = PlayerPrefs.GetFloat("yj_vol", 0.9f);
            diffUnlocked = PlayerPrefs.GetInt("yj_diffunlock", 0);
            difficultyIdx = Mathf.Clamp(PlayerPrefs.GetInt("yj_diff", 0), 0, diffUnlocked);
            ApplyDifficulty();

            BuildCameraAndPlayer();
            BuildUI();

            fx = gameObject.AddComponent<Particles>();
            audioSys = gameObject.AddComponent<AudioSys>();
            audioSys.Setup();
            dungeon = gameObject.AddComponent<Dungeon>();

            State = GameState.Menu;
            SetCursor(false);
            screens.ShowMenu();
            audioSys.SetMusic(MusicMode.Menu);
            Debug.Log("[YJ] Boot 완료 — 메뉴 표시");

            if (HasArg("-yjauto"))
            {
                Debug.Log("[YJ] AUTOTEST 모드 시작");
                gameObject.AddComponent<AutoTest>();
                StartRun();
            }
            else if (HasArg("-yjshot"))
            {
                Debug.Log("[YJ] SCREENSHOT 모드 시작");
                StartRun();
                gameObject.AddComponent<ShotCam>();
            }
            else if (HasArg("-yjwin"))
            {
                Debug.Log("[YJ] WIN 스크린샷 모드");
                StartRun();
                Win();
                gameObject.AddComponent<ShotCam>();
            }
            else if (HasArg("-yjcards"))
            {
                Debug.Log("[YJ] CARDS 스크린샷 모드");
                StartRun();
                NextFloor();
                gameObject.AddComponent<ShotCam>();
            }
            else if (HasArg("-yjshop"))
            {
                Debug.Log("[YJ] SHOP 스크린샷 모드");
                StartRun();
                gameObject.AddComponent<ShotCam>();
            }
        }

        static bool HasArg(string a)
        {
            foreach (var s in System.Environment.GetCommandLineArgs())
                if (s == a) return true;
            return false;
        }

        void BuildCameraAndPlayer()
        {
            var pgo = new GameObject("Player");
            pgo.transform.position = Vector3.up;
            var cc = pgo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0, 0.9f, 0);
            player = pgo.AddComponent<PlayerController>();

            var head = new GameObject("Head").transform;
            head.SetParent(pgo.transform, false);
            head.localPosition = new Vector3(0, 1.6f, 0);

            shakeNode = new GameObject("Shake").transform;
            shakeNode.SetParent(head, false);

            var cgo = new GameObject("Main Camera");
            cgo.tag = "MainCamera";
            cgo.transform.SetParent(shakeNode, false);
            cam = cgo.AddComponent<Camera>();
            cam.fieldOfView = 78f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Bg0;
            cgo.AddComponent<AudioListener>();
            cgo.AddComponent<BloomEffect>();

            player.cam = cam;
            player.head = head;
            player.Setup();

            weapon = pgo.AddComponent<Weapon>();
            weapon.Setup(cam);
        }

        void BuildUI()
        {
            var cgo = new GameObject("UICanvas");
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            hud = gameObject.AddComponent<HUD>();
            hud.Setup(canvas.transform);
            screens = gameObject.AddComponent<Screens>();
            screens.Setup(canvas.transform);
            cinematic = gameObject.AddComponent<Cinematic>();
            cinematic.Setup(canvas.transform);
        }

        // ---------------- 게임 흐름 ----------------
        public void StartIntro()
        {
            State = GameState.Intro;
            screens.HideAll();
            SetCursor(false);
            Time.timeScale = 1f;
            cinematic.PlayIntro(StartRun);
        }

        public void StartRun()
        {
            mods.Reset();
            floor = 1; time = 0; kills = 0; shots = 0; hits = 0; currency = 0; keys = 0;
            boss = null;
            ClearEntities();
            player.maxHp = 120; player.hp = 120; player.armor = 0; player.maxArmor = 0;

            BuildAndEnterFloor();
            Debug.Log("[YJ] StartRun — 1층 생성, 방 " + dungeon.RoomCount + "개");

            weapon.ResetForRun();
            hud.SetVisible(true);
            hud.RefreshItems();
            hud.UpdateMinimap();
            screens.HideAll();
            State = GameState.Playing;
            Time.timeScale = 1f;
            SetCursor(true);
            audioSys.SetMusic(MusicMode.Explore);
        }

        void BuildAndEnterFloor()
        {
            ClearEntities();
            dungeon.BuildFloor(floor);
            player.ResetForRun(dungeon.StartCenter);
            hud.UpdateMinimap();
            hud.Banner(floor, FloorTitles[Mathf.Clamp(floor - 1, 0, FloorTitles.Length - 1)]);
        }

        public void NextFloor()
        {
            // 포탈 진입 → 업그레이드 카드 → 다음 층
            pendingFloor = floor + 1;
            if (pendingFloor > 7) { Win(); return; }
            State = GameState.Cards;
            Time.timeScale = 0f;
            SetCursor(false);
            audioSys.SetMusic(MusicMode.Menu);
            lastOffer = Items.Draw(3, mods, pendingFloor);
            screens.ShowCards(lastOffer);
        }

        public void AutoPickFirstCard()
        {
            if (lastOffer != null && lastOffer.Count > 0) PickCard(lastOffer[0]);
        }

        public void PickCard(ItemDef def)
        {
            screens.HideAll();          // 카드 창 닫기 (버그 수정)
            lastOffer = null;
            ApplyItem(def);
            floor = pendingFloor;
            State = GameState.Playing;
            Time.timeScale = 1f;
            SetCursor(true);
            BuildAndEnterFloor();
            audioSys.SetMusic(MusicMode.Explore);
        }

        public void ApplyItem(ItemDef def)
        {
            def.apply(mods);
            mods.owned.Add(def.name);
            // 스탯 재적용
            float ratio = player.maxHp > 0 ? player.hp / player.maxHp : 1f;
            player.maxHp = 120 + mods.maxHpBonus;
            if (def.name.Contains("심장")) player.hp = player.maxHp; else player.hp = player.maxHp * ratio;
            player.maxArmor = mods.maxArmorBonus;
            player.armor = Mathf.Min(player.armor, player.maxArmor);
            if (mods.drone) weapon.ResetForRun();
            hud.RefreshItems();
            hud.Toast("획득: " + def.name);
        }

        public void ApplyDifficulty()
        {
            difficulty = new[] { 0.7f, 1f, 1.4f, 1.9f }[Mathf.Clamp(difficultyIdx, 0, 3)];
        }

        public void OnBossDefeated(Boss b)
        {
            boss = null;
            hud.HideBoss();
            kills++;
            fx.Explosion(b.transform.position + Vector3.up * 1.5f, b.color, 2.5f);
            Shake(16f);
            if (b.isFinal) { Win(); }
            else { dungeon.OnBossRoomCleared(); audioSys.SetMusic(MusicMode.Explore); }
        }

        public void Win()
        {
            State = GameState.Ending;
            Time.timeScale = 1f;
            hud.SetVisible(false);
            SetCursor(false);
            if (bestTime <= 0f || time < bestTime) { bestTime = time; PlayerPrefs.SetFloat("yj_best", bestTime); }

            // 난이도 단계 해금: 현재 난이도를 깨면 다음 난이도 열림
            string unlockMsg = "";
            if (difficultyIdx >= diffUnlocked && diffUnlocked < 3)
            {
                diffUnlocked++;
                PlayerPrefs.SetInt("yj_diffunlock", diffUnlocked);
                PlayerPrefs.Save();
                unlockMsg = "\n★ 새 난이도 해금: " + new[] { "쉬움", "보통", "어려움", "격노" }[diffUnlocked] + " ★";
            }

            audioSys.SetMusic(MusicMode.Win);
            string acc = shots > 0 ? Mathf.RoundToInt(hits / (float)shots * 100f) + "%" : "—";
            string stats = "클리어 시간 " + HUD.FmtTime(time) + "    처치 " + kills + "    명중률 " + acc
                         + "\n난이도 " + DiffName + "    획득 아이템 " + mods.owned.Count + "개" + unlockMsg;
            screens.ShowWin(stats);
            ClearEntities();
        }

        public void OnPlayerDead()
        {
            if (State != GameState.Playing) return;
            State = GameState.Dead;
            Time.timeScale = 1f;
            hud.SetVisible(false);
            SetCursor(false);
            audioSys.SetMusic(MusicMode.Menu);
            fx.Explosion(player.Center, Theme.Danger, 2f);
            string stats = floor + "층까지 도달    처치 " + kills + "    " + HUD.FmtTime(time);
            screens.ShowDead(stats);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            SetCursor(false);
            screens.ShowPause();
        }

        public void Resume()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            SetCursor(true);
            screens.HideAll();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SavePrefs();
            StartRun();
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            State = GameState.Menu;
            ClearEntities();
            dungeon.Clear();
            hud.SetVisible(false);
            SetCursor(false);
            SavePrefs();
            screens.ShowMenu();
            audioSys.SetMusic(MusicMode.Menu);
        }

        void SavePrefs()
        {
            PlayerPrefs.SetFloat("yj_sens", sensitivity);
            PlayerPrefs.SetFloat("yj_vol", masterVol);
            PlayerPrefs.SetInt("yj_diff", difficultyIdx);
            PlayerPrefs.Save();
        }

        // ---------------- 업데이트 ----------------
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }

            // 카드 선택: 1 / 2 / 3
            if (State == GameState.Cards && lastOffer != null)
            {
                int pick = -1;
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) pick = 0;
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) pick = 1;
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) pick = 2;
                if (pick >= 0 && pick < lastOffer.Count) { audioSys.Pickup(); PickCard(lastOffer[pick]); }
            }

            if (State == GameState.Playing)
            {
                time += Time.deltaTime;
                dungeon.Tick();
            }
        }

        void LateUpdate()
        {
            // 카메라 흔들림
            if (shakeNode != null)
            {
                shakeAmt = Mathf.MoveTowards(shakeAmt, 0f, Time.unscaledDeltaTime * 30f);
                float s = shakeAmt * 0.01f;
                shakeNode.localPosition = new Vector3(Random.Range(-s, s), Random.Range(-s, s), 0);
                shakeNode.localRotation = Quaternion.Euler(Random.Range(-s, s) * 30f, Random.Range(-s, s) * 30f, Random.Range(-s, s) * 20f);
            }
        }

        // ---------------- 유틸 ----------------
        public void Shake(float amt) { shakeAmt = Mathf.Min(20f, shakeAmt + amt); }

        public void RegisterShot() { shots++; }
        public void RegisterHit() { hits++; }
        public void RegisterBoss(Boss b) { boss = b; }

        public void OnEnemyKilled(Enemy e)
        {
            kills++;
            if (Random.value < 0.35f) currency += Random.Range(1, 3);
            if (Random.value < 0.10f)   // 10% 열쇠 드롭
                Pickup.Create(e.transform.position + Vector3.up * 0.6f, PickupKind.Key, 0, null);
            if (e.room != null) dungeon.OnRoomEnemyDead(e.room);
        }

        public IDamageable NearestEnemy(Vector3 pos, float range)
        {
            IDamageable best = null; float bd = range * range;
            foreach (var e in enemies)
            {
                if (e == null || !e.IsAlive) continue;
                float d = (e.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (boss != null && boss.IsAlive)
            {
                float d = (boss.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = boss; }
            }
            return best;
        }

        public IDamageable NearestEnemyExcept(Vector3 pos, float range, HashSet<IDamageable> exclude)
        {
            IDamageable best = null; float bd = range * range;
            foreach (var e in enemies)
            {
                if (e == null || !e.IsAlive || exclude.Contains(e)) continue;
                float d = (e.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (boss != null && boss.IsAlive && !exclude.Contains(boss))
            {
                float d = (boss.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = boss; }
            }
            return best;
        }

        public void AreaDamage(Vector3 c, float r, float dmg, Color col, bool enemySource = false)
        {
            if (enemySource)
            {
                if (player != null && Vector3.Distance(player.Center, c) <= r) player.Hurt(dmg);
                return;
            }
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || !e.IsAlive) continue;
                if (Vector3.Distance(e.transform.position, c) <= r)
                    e.TakeDamage(dmg, e.transform.position + Vector3.up * 0.6f, false);
            }
            if (boss != null && boss.IsAlive && Vector3.Distance(boss.transform.position, c) <= r)
                boss.TakeDamage(dmg, boss.transform.position + Vector3.up, false);
        }

        void ClearEntities()
        {
            foreach (var e in enemies) if (e != null) Destroy(e.gameObject);
            enemies.Clear();
            if (boss != null) { Destroy(boss.gameObject); boss = null; }
            foreach (var p in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            foreach (var p in Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            Interactable.ClearAll();
            if (hud != null) { hud.HideBoss(); hud.HidePrompt(); }
        }

        void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
