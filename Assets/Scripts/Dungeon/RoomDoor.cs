using UnityEngine;

namespace YJ
{
    /// <summary>
    /// 방 출입문 (아이작 스타일). 전투 방에 들어가면 닫히고 잠긴다.
    /// 적을 모두 처치하면 열 권한이 생기고, F로 열 수 있다. 한 번 열면 열린 채 유지.
    /// </summary>
    public class RoomDoor : Interactable
    {
        bool open = true;
        bool locked = false;
        float anim = 1f;          // 1=완전 열림, 0=완전 닫힘
        Transform lFlap, rFlap;
        BoxCollider col;
        Light glow;
        Vector3 along, up = Vector3.up;
        float halfGap;

        public override bool Active => !open;                       // 열린 문은 프롬프트 대상 아님
        public override bool CanInteract => !open && !locked;
        public override string Prompt => "F : 문 열기";
        public override string LockedPrompt => "적을 모두 처치해야 열 수 있다";

        public static RoomDoor Create(Vector3 center, Vector2Int dir, Color vein, float gap, float h)
        {
            var go = new GameObject("RoomDoor");
            go.transform.position = new Vector3(center.x, 0f, center.z);
            var d = go.AddComponent<RoomDoor>();
            d.radius = 3.2f;
            d.Build(dir, vein, gap, h);
            return d;
        }

        void Build(Vector2Int dir, Color vein, float gap, float h)
        {
            along = new Vector3(-dir.y, 0, dir.x);
            halfGap = gap * 0.5f;
            Vector3 n = new Vector3(dir.x, 0, dir.y);

            var fleshMat = Theme.Emissive(Theme.Hex("6a0f24"), vein, 0.7f, 0.5f);
            var fleshDark = Theme.Lit(Theme.Hex("3a0714"), 0.4f);
            var membraneMat = Theme.Emissive(Theme.Hex("8a1030"), Theme.Hex("ff5a7a"), 0.9f, 0.5f);

            // 살점 문틀 (블롭들)
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    var b = Sphere(along * (halfGap + 0.2f) * s + up * (0.6f + i * (h / 4f)), 0.6f + (i % 2) * 0.2f, i % 2 == 0 ? fleshMat : fleshDark);
                }
            for (int i = -1; i <= 1; i++)
                Sphere(along * (i * halfGap * 0.8f) + up * (h + 0.3f), 0.7f, fleshMat);

            // 두 짝 문 (좌/우로 물러나며 열림)
            lFlap = Flap(-1, gap, h, membraneMat, vein);
            rFlap = Flap(1, gap, h, membraneMat, vein);

            // 통행 차단 콜라이더 (닫힘 시)
            col = gameObject.AddComponent<BoxCollider>();
            col.center = up * (h * 0.5f);
            col.size = dir.x != 0 ? new Vector3(0.6f, h, gap) : new Vector3(gap, h, 0.6f);
            col.enabled = false;

            var lg = new GameObject("glow"); lg.transform.SetParent(transform, false);
            lg.transform.localPosition = up * (h * 0.5f);
            glow = lg.AddComponent<Light>(); glow.color = vein; glow.range = 5f; glow.intensity = 0f;

            SetOpenInstant(true);
        }

        Transform Flap(int side, float gap, float h, Material m, Color vein)
        {
            var pivot = new GameObject("flap").transform;
            pivot.SetParent(transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(pivot, false);
            // along 방향으로 절반 폭, 위로 h, 얇게
            Vector3 half = along * (gap * 0.25f * side);
            body.transform.localPosition = half + up * (h * 0.5f);
            Vector3 sc = Vec(Mathf.Abs(along.x) > 0.5f ? gap * 0.5f : 0.4f, h, Mathf.Abs(along.z) > 0.5f ? gap * 0.5f : 0.4f);
            body.transform.localScale = sc;
            body.GetComponent<MeshRenderer>().sharedMaterial = m;
            // 정맥 줄
            var v = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(v.GetComponent<Collider>());
            v.transform.SetParent(pivot, false);
            v.transform.localPosition = half + up * (h * 0.5f);
            v.transform.localScale = new Vector3(0.06f, h * 0.4f, 0.06f);
            v.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(vein, vein, 1.2f, 0.5f);
            return pivot;
        }

        Vector3 Vec(float x, float y, float z) => new Vector3(x, y, z);

        GameObject Sphere(Vector3 localPos, float d, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(d, d * 0.9f, d);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        // ---- 상태 제어 (Dungeon/Room에서 호출) ----
        public void Close(bool lockIt)
        {
            open = false; locked = lockIt;
        }
        public void Unlock() { locked = false; }
        public override void Interact()
        {
            if (open || locked) return;
            open = true;
            Game.I.audioSys.Pickup();
            Game.I.hud.HidePrompt();
        }

        void SetOpenInstant(bool o)
        {
            open = o; anim = o ? 1f : 0f; ApplyAnim();
        }

        void Update()
        {
            float target = open ? 1f : 0f;
            anim = Mathf.MoveTowards(anim, target, Time.deltaTime * 3.2f);
            ApplyAnim();
            if (glow != null)
                glow.intensity = locked ? 2.2f + Mathf.Sin(Time.time * 5f) * 0.8f : (open ? 0f : 1.2f);
        }

        void ApplyAnim()
        {
            // anim=1 → 양쪽으로 물러남, anim=0 → 가운데서 만남
            float retract = anim * (halfGap + 0.5f);
            if (lFlap) lFlap.localPosition = -along * retract;
            if (rFlap) rFlap.localPosition = along * retract;
            if (col != null) col.enabled = anim < 0.6f;
        }
    }
}
