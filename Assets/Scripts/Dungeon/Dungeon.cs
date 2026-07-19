using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    public enum RoomType { Start, Combat, Treasure, Shop, Boss }

    public class Room : MonoBehaviour
    {
        public RoomType type;
        public Vector2Int grid;
        public Vector3 center;
        public bool cleared;
        public bool locked;
        public bool entered;
        public int alive;
        public readonly HashSet<Vector2Int> neighborDirs = new HashSet<Vector2Int>();
        public readonly List<RoomDoor> doors = new List<RoomDoor>();

        // 전투 중 문 닫고 잠금 / 클리어 시 잠금 해제(F로 열 수 있게)
        public void SetLocked(bool v)
        {
            locked = v;
            foreach (var d in doors)
                if (d != null) { if (v) d.Close(true); else d.Unlock(); }
        }

        public void RegisterLateEnemy() { alive++; }
    }

    public class Dungeon : MonoBehaviour
    {
        public const float SIZE = 18f;   // 방 한 변
        public const float WALL_H = 6f;
        public const float DOOR = 4.5f;

        readonly Dictionary<Vector2Int, Room> rooms = new Dictionary<Vector2Int, Room>();
        public Room CurrentRoom { get; private set; }
        Room bossRoom;
        Transform floorRoot;

        static readonly Vector2Int[] DIRS = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        public Vector3 StartCenter { get; private set; }

        // 층별 팔레트
        Color floorCol, wallCol, ceilCol, fogCol, veinCol;
        Material floorMat, wallMat, ceilMat, membraneMat;

        public void BuildFloor(int floor)
        {
            Clear();
            PickPalette(floor);
            RenderSettings.fog = true;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f + floor * 0.001f;
            RenderSettings.ambientLight = Color.Lerp(fogCol, Color.black, 0.3f);

            floorRoot = new GameObject("Floor_" + floor).transform;
            BuildFleshMaterials(floor);

            int count = Mathf.Min(7 + floor, 13);
            GenerateLayout(count);
            AssignTypes(floor);
            foreach (var kv in rooms) BuildRoomGeo(kv.Value, floor);
            BuildDoors();

            StartCenter = rooms[Vector2Int.zero].center + new Vector3(0, 1f, 0);
            CurrentRoom = rooms[Vector2Int.zero];
            CurrentRoom.entered = true;
            CurrentRoom.cleared = true;
        }

        void BuildFleshMaterials(int floor)
        {
            Color deep = floorCol * 0.8f;
            Color mid = Color.Lerp(floorCol, wallCol, 0.6f);
            Color hi = Color.Lerp(wallCol, veinCol, 0.35f);

            FleshTex.Generate(deep, mid, hi, veinCol, 256, floor * 3 + 1, 8f, 90, out var fA, out var fE);
            floorMat = Theme.Textured(fA, fE, new Vector2(3, 3), 1.1f);

            FleshTex.Generate(floorCol * 0.7f, wallCol, Color.Lerp(wallCol, veinCol, 0.5f), veinCol, 256, floor * 3 + 2, 6f, 40, out var wA, out var wE);
            wallMat = Theme.Textured(wA, wE, new Vector2(2, 1), 1.5f);

            ceilMat = Theme.Lit(Color.Lerp(wallCol, Color.black, 0.55f), 0.08f);
            membraneMat = Theme.Emissive(veinCol, veinCol, 1.6f, 0.5f);
        }

        void PickPalette(int floor)
        {
            switch (floor)
            {
                case 1: floorCol = Theme.Hex("4a0a1c"); wallCol = Theme.Hex("7a1430"); fogCol = Theme.Hex("4a0a20"); veinCol = Theme.Hex("ff3a66"); break;
                case 2: floorCol = Theme.Hex("5a0c16"); wallCol = Theme.Hex("8a1820"); fogCol = Theme.Hex("5a0c16"); veinCol = Theme.Hex("ff4a5a"); break;
                case 3: floorCol = Theme.Hex("50141e"); wallCol = Theme.Hex("7a2230"); fogCol = Theme.Hex("55161f"); veinCol = Theme.Hex("ff3a70"); break;
                case 4: floorCol = Theme.Hex("4a2810"); wallCol = Theme.Hex("6a3a14"); fogCol = Theme.Hex("4a3510"); veinCol = Theme.Hex("ff6a3a"); break;
                case 5: floorCol = Theme.Hex("3a1410"); wallCol = Theme.Hex("5a2418"); fogCol = Theme.Hex("3a1810"); veinCol = Theme.Hex("ff5040"); break;
                case 6: floorCol = Theme.Hex("240a3a"); wallCol = Theme.Hex("3e1560"); fogCol = Theme.Hex("26104a"); veinCol = Theme.Hex("c46bff"); break;
                default: floorCol = Theme.Hex("3a0818"); wallCol = Theme.Hex("5a0c24"); fogCol = Theme.Hex("3a0818"); veinCol = Theme.Hex("ff2b6d"); break;
            }
            ceilCol = Color.Lerp(wallCol, Color.black, 0.5f);
        }

        void GenerateLayout(int count)
        {
            rooms.Clear();
            var start = new GameObject("RoomObj").AddComponent<Room>();
            start.grid = Vector2Int.zero;
            rooms[Vector2Int.zero] = start;
            var frontier = new List<Vector2Int> { Vector2Int.zero };

            int guard = 0;
            while (rooms.Count < count && guard++ < 500)
            {
                var from = frontier[Random.Range(0, frontier.Count)];
                var dir = DIRS[Random.Range(0, 4)];
                var np = from + dir;
                if (rooms.ContainsKey(np)) continue;
                var r = new GameObject("RoomObj").AddComponent<Room>();
                r.grid = np;
                rooms[np] = r;
                frontier.Add(np);
            }

            // 인접 방끼리 문 연결
            foreach (var kv in rooms)
            {
                foreach (var d in DIRS)
                    if (rooms.ContainsKey(kv.Key + d))
                        kv.Value.neighborDirs.Add(d);
            }
        }

        void AssignTypes(int floor)
        {
            // 시작에서 가장 먼 방 = 보스/출구
            Vector2Int far = Vector2Int.zero; int best = -1;
            foreach (var kv in rooms)
            {
                int d = Mathf.Abs(kv.Key.x) + Mathf.Abs(kv.Key.y);
                if (d > best) { best = d; far = kv.Key; }
            }
            var others = new List<Vector2Int>();
            foreach (var kv in rooms)
            {
                if (kv.Key == Vector2Int.zero) { kv.Value.type = RoomType.Start; continue; }
                if (kv.Key == far) { kv.Value.type = RoomType.Boss; bossRoom = kv.Value; continue; }
                kv.Value.type = RoomType.Combat;
                others.Add(kv.Key);
            }
            Shuffle(others);
            int ti = 0;
            if (others.Count > 0) { rooms[others[ti++]].type = RoomType.Treasure; }
            if (others.Count > ti) { rooms[others[ti++]].type = RoomType.Shop; }
            if (others.Count > ti && floor >= 4) { rooms[others[ti++]].type = RoomType.Treasure; }
        }

        // ---------------- 지오메트리 ----------------
        void BuildRoomGeo(Room r, int floor)
        {
            r.transform.SetParent(floorRoot, false);
            Vector3 c = new Vector3(r.grid.x * SIZE, 0, r.grid.y * SIZE);
            r.center = c;
            r.transform.position = c;

            // 바닥 / 천장 (살점 텍스처)
            var fl = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fl.transform.SetParent(r.transform, false);
            fl.transform.localPosition = new Vector3(0, -0.2f, 0);
            fl.transform.localScale = new Vector3(SIZE, 0.4f, SIZE);
            fl.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            var ce = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(ce.GetComponent<Collider>());
            ce.transform.SetParent(r.transform, false);
            ce.transform.localPosition = new Vector3(0, WALL_H, 0);
            ce.transform.localScale = new Vector3(SIZE, 0.4f, SIZE);
            ce.GetComponent<MeshRenderer>().sharedMaterial = ceilMat;

            // 은은한 조명 (방 중앙)
            var lg = new GameObject("light");
            lg.transform.SetParent(r.transform, false);
            lg.transform.localPosition = new Vector3(0, WALL_H - 1f, 0);
            var L = lg.AddComponent<Light>();
            L.type = LightType.Point; L.range = SIZE * 1.5f; L.intensity = 1.25f;
            L.color = Color.Lerp(fogCol, veinCol, 0.4f);

            // 벽 4면
            BuildWall(r, Vector2Int.up, wallMat);
            BuildWall(r, Vector2Int.down, wallMat);
            BuildWall(r, Vector2Int.left, wallMat);
            BuildWall(r, Vector2Int.right, wallMat);

            ScatterFlesh(r);
        }

        // 바닥/벽에 고퀄 혈판(핏웅덩이·혈구·핏덩이)·정맥 데코 배치
        void ScatterFlesh(Room r)
        {
            var rnd = new System.Random(r.grid.x * 73856 ^ r.grid.y * 19349 ^ Game.I.floor);
            double R() => rnd.NextDouble();
            Vector3 RandPos(float maxR) { float a = (float)R() * 6.2832f, rad = (float)R() * maxR; return new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad); }

            var wetBlood = Theme.Lit(Color.Lerp(floorCol, Color.black, 0.35f), 0.92f, 0.15f);   // 젖은 광택
            var wetBlood2 = Theme.Lit(Theme.Hex("2a0308"), 0.95f, 0.1f);
            var rimMat = Theme.Emissive(veinCol, veinCol, 0.5f, 0.85f);
            var cellMat = Theme.Emissive(Theme.Hex("ff3a5a"), Theme.Hex("ff3a5a"), 0.5f, 0.9f);
            var cellCore = Theme.Lit(Theme.Hex("7a0a1e"), 0.9f, 0.1f);

            // 1) 핏웅덩이 (광택 디스크 + 발광 테두리)
            int pools = 4;
            for (int i = 0; i < pools; i++)
            {
                var p = RandPos(SIZE * 0.4f); p.y = 0.02f;
                float d = 1.2f + (float)R() * 2.4f;
                var disc = Cyl2(r.transform, p, new Vector3(d, 0.02f, d * (0.8f + (float)R() * 0.4f)), i % 2 == 0 ? wetBlood : wetBlood2);
                disc.transform.localRotation = Quaternion.Euler(0, (float)R() * 360f, 0);
                var rim = Cyl2(r.transform, p + Vector3.up * 0.005f, new Vector3(d * 1.12f, 0.012f, d * 1.12f), rimMat);
                rim.transform.localRotation = disc.transform.localRotation;
            }
            // 2) 적혈구 (biconcave — 붉은 원반 + 오목한 중심)
            int cells = 7;
            for (int i = 0; i < cells; i++)
            {
                var p = RandPos(SIZE * 0.42f); p.y = 0.06f;
                float d = 0.35f + (float)R() * 0.6f;
                var body = Sph(r.transform, p, new Vector3(d, d * 0.32f, d), cellMat);
                Sph(r.transform, p + Vector3.up * 0.02f, new Vector3(d * 0.5f, d * 0.22f, d * 0.5f), cellCore);
            }
            // 3) 핏덩이 (울퉁불퉁한 광택 덩어리)
            int clots = 3;
            for (int i = 0; i < clots; i++)
            {
                var p = RandPos(SIZE * 0.38f); p.y = 0.1f;
                int lumps = 3 + rnd.Next(3);
                for (int j = 0; j < lumps; j++)
                {
                    var off = RandPos(0.5f); off.y = (float)R() * 0.2f;
                    float d = 0.35f + (float)R() * 0.5f;
                    Sph(r.transform, p + off, Vector3.one * d, wetBlood);
                }
            }
            // 4) 천장 정맥 (늘어진 살점 가닥)
            int veins = 3;
            for (int i = 0; i < veins; i++)
            {
                var p = RandPos(SIZE * 0.32f);
                float h = 0.6f + (float)R() * 1.6f;
                var v = Cyl2(r.transform, new Vector3(p.x, WALL_H - h, p.z), new Vector3(0.13f, h, 0.13f), membraneMat);
            }
        }

        static GameObject Cyl2(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
        static GameObject Sph(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void BuildWall(Room r, Vector2Int dir, Material wMat)
        {
            bool hasDoor = r.neighborDirs.Contains(dir);
            // 벽 축 방향
            Vector3 n = new Vector3(dir.x, 0, dir.y);            // 바깥 방향
            Vector3 along = new Vector3(-dir.y, 0, dir.x);       // 벽을 따라가는 축
            Vector3 wallCenter = n * (SIZE * 0.5f) + Vector3.up * (WALL_H * 0.5f);
            float t = 0.6f;

            if (!hasDoor)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.transform.SetParent(r.transform, false);
                w.transform.localPosition = wallCenter;
                w.transform.localScale = ScaleFor(dir, SIZE, WALL_H, t);
                w.GetComponent<MeshRenderer>().sharedMaterial = wMat;
            }
            else
            {
                float seg = (SIZE - DOOR) * 0.5f;
                float off = DOOR * 0.5f + seg * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    w.transform.SetParent(r.transform, false);
                    w.transform.localPosition = wallCenter + along * (off * s);
                    w.transform.localScale = ScaleFor(dir, seg, WALL_H, t);
                    w.GetComponent<MeshRenderer>().sharedMaterial = wMat;
                }
                // 문 위 상인방
                var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lintel.transform.SetParent(r.transform, false);
                lintel.transform.localPosition = n * (SIZE * 0.5f) + Vector3.up * (WALL_H - 0.6f);
                lintel.transform.localScale = ScaleFor(dir, DOOR, 1.2f, t);
                lintel.GetComponent<MeshRenderer>().sharedMaterial = wMat;
                // 실제 문(RoomDoor)은 BuildDoors에서 도어웨이당 1개 생성
            }
        }

        // 인접 방 쌍마다 문 1개 생성 (양쪽 방에 등록)
        void BuildDoors()
        {
            var canonical = new[] { Vector2Int.up, Vector2Int.right };
            foreach (var kv in rooms)
            {
                var r = kv.Value;
                foreach (var dir in canonical)
                {
                    if (!rooms.TryGetValue(r.grid + dir, out var nb)) continue;
                    Vector3 c = r.center + new Vector3(dir.x, 0, dir.y) * (SIZE * 0.5f);
                    var door = RoomDoor.Create(c, dir, veinCol, DOOR, WALL_H - 1.2f);
                    door.transform.SetParent(floorRoot, true);
                    r.doors.Add(door);
                    nb.doors.Add(door);
                }
            }
        }

        Vector3 ScaleFor(Vector2Int dir, float length, float h, float t)
        {
            // dir이 x축(±left/right)이면 벽은 z를 따라 length, x는 두께
            if (dir.x != 0) return new Vector3(t, h, length);
            return new Vector3(length, h, t);
        }

        // ---------------- 진행 로직 ----------------
        public void Tick()
        {
            var pl = Game.I.player;
            if (pl == null) return;
            var g = new Vector2Int(Mathf.RoundToInt(pl.transform.position.x / SIZE),
                                   Mathf.RoundToInt(pl.transform.position.z / SIZE));
            if (rooms.TryGetValue(g, out var room) && room != CurrentRoom)
                EnterRoom(room);
        }

        void EnterRoom(Room room)
        {
            CurrentRoom = room;
            Game.I.hud.UpdateMinimap();
            if (room.entered || room.cleared) return;
            room.entered = true;

            switch (room.type)
            {
                case RoomType.Combat:
                    LockAndSpawn(room);
                    break;
                case RoomType.Boss:
                    StartBossRoom(room);
                    break;
                case RoomType.Treasure:
                    SpawnTreasure(room);
                    room.cleared = true;
                    break;
                case RoomType.Shop:
                    SpawnShop(room);
                    room.cleared = true;
                    break;
            }
        }

        void LockAndSpawn(Room room)
        {
            room.SetLocked(true);
            Game.I.audioSys.SetMusic(MusicMode.Combat);
            int n = Mathf.Min(3 + Game.I.floor, 9);
            room.alive = 0;
            for (int i = 0; i < n; i++)
            {
                var kind = RandomKind(Game.I.floor);
                bool elite = Random.value < Mathf.Clamp01(0.05f + Game.I.floor * 0.045f);
                Vector3 pos = room.center + Random.insideUnitSphere.WithY0().normalized * Random.Range(2f, 6.5f);
                pos.y = 0;
                Enemy.Spawn(kind, pos, Game.I.floor, elite, room);
                room.alive++;
            }
            Game.I.hud.Toast("전투! 모든 적을 처치하라");
        }

        void StartBossRoom(Room room)
        {
            room.SetLocked(true);
            Game.I.audioSys.SetMusic(MusicMode.Boss);
            int floor = Game.I.floor;
            if (floor >= 7)
            {
                Boss.Spawn(room.center + Vector3.forward * 3f, floor, true);
            }
            else if (floor == 6)
            {
                Boss.Spawn(room.center + Vector3.forward * 3f, floor, false);
            }
            else
            {
                // 정예 아레나
                room.alive = 0;
                int n = 4 + floor;
                for (int i = 0; i < n; i++)
                {
                    bool elite = i < 2 + floor / 2;
                    var kind = RandomKind(floor);
                    Vector3 pos = room.center + Random.insideUnitSphere.WithY0().normalized * Random.Range(2f, 6f);
                    pos.y = 0;
                    Enemy.Spawn(kind, pos, floor, elite, room);
                    room.alive++;
                }
                Game.I.hud.Toast("정예 부대! 돌파하라");
            }
        }

        EnemyKind RandomKind(int floor)
        {
            float r = Random.value;
            if (floor <= 1) return r < 0.7f ? EnemyKind.FatCell : EnemyKind.Slime;
            if (floor <= 3) return r < 0.4f ? EnemyKind.FatCell : r < 0.7f ? EnemyKind.Slime : EnemyKind.Plaque;
            return r < 0.3f ? EnemyKind.Slime : r < 0.55f ? EnemyKind.Plaque : r < 0.8f ? EnemyKind.Parasite : EnemyKind.FatCell;
        }

        public void OnRoomEnemyDead(Room room)
        {
            if (room == null) return;
            room.alive--;
            if (room.alive <= 0 && room.locked)
            {
                room.cleared = true;
                room.SetLocked(false);
                Game.I.audioSys.SetMusic(MusicMode.Explore);
                Game.I.currency += Random.Range(3, 7);
                Game.I.hud.UpdateMinimap();
                if (room.type == RoomType.Boss)
                {
                    Game.I.hud.Toast("정예 부대 격파! 출구 문 개방 — F로 열어라");
                    SpawnExitDoor(room.center);
                }
                else Game.I.hud.Toast("구역 클리어! ▶ 문이 열렸다");
            }
        }

        public void OnBossRoomCleared()
        {
            if (bossRoom != null) { bossRoom.cleared = true; bossRoom.SetLocked(false); }
            SpawnExitDoor(bossRoom != null ? bossRoom.center : Vector3.zero);
        }

        void SpawnExitDoor(Vector3 pos)
        {
            var door = ExitDoor.Create(pos + Vector3.forward * 4f, Theme.Cyan);
            door.transform.SetParent(floorRoot, true);
            Game.I.hud.Toast("출구 문이 나타났다 — 가까이서 F로 열어라");
        }

        void SpawnTreasure(Room room)
        {
            var picks = Items.Draw(1, Game.I.mods, Game.I.floor);
            Chest.Create(room.center, picks).transform.SetParent(floorRoot, true);
            Game.I.hud.Toast("보물 상자 발견 — F로 열어라");
        }

        void SpawnShop(Room room)
        {
            Pickup.Create(room.center + new Vector3(-3, 1, 0), PickupKind.Heal, 5, null);
            var it = Items.Draw(1, Game.I.mods, Game.I.floor);
            if (it.Count > 0) Pickup.Create(room.center + new Vector3(0, 1, 0), PickupKind.Item, 10, it[0]);
            Pickup.Create(room.center + new Vector3(3, 1, 0), PickupKind.Cartridge, 7, null);
            Game.I.hud.Toast("상점 — 체지방 포인트로 구매");
        }

        void Shuffle<T>(List<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (l[i], l[j]) = (l[j], l[i]);
            }
        }

        public IEnumerable<Room> AllRooms => rooms.Values;
        public int RoomCount => rooms.Count;
        public bool HasExitDoor => CurrentExitDoor() != null;
        public ExitDoor CurrentExitDoor()
        {
            foreach (var it in Interactable.All) if (it is ExitDoor ed) return ed;
            return null;
        }
        public Room FirstUnentered()
        {
            foreach (var r in rooms.Values) if (!r.entered) return r;
            return null;
        }
        public Room RoomOfType(RoomType t)
        {
            foreach (var r in rooms.Values) if (r.type == t) return r;
            return null;
        }

        public void Clear()
        {
            Interactable.ClearAll();
            if (floorRoot != null) Destroy(floorRoot.gameObject);
            rooms.Clear();
            CurrentRoom = null; bossRoom = null;
        }
    }
}
