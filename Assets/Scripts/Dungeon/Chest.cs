using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    /// <summary>고품질 보물 상자. 열쇠 1개로 F 상호작용해 열면 강화 알약이 떠오른다.</summary>
    public class Chest : Interactable
    {
        Transform lid;
        bool opened;
        List<ItemDef> loot;
        Light glow;

        public override bool CanInteract => !opened && Game.I.keys > 0;
        public override bool Active => !opened;
        public override string Prompt => "F : 상자 열기 (열쇠 " + Game.I.keys + ")";
        public override string LockedPrompt => "[ 잠김 ] 열쇠가 필요하다";

        public static Chest Create(Vector3 pos, List<ItemDef> loot)
        {
            var go = new GameObject("Chest");
            go.transform.position = pos;
            var c = go.AddComponent<Chest>();
            c.radius = 2.6f;
            c.loot = loot;
            c.Build();
            return c;
        }

        void Build()
        {
            var goldMat = Theme.Emissive(Theme.Hex("ffcf3a"), Theme.Hex("ffcf3a"), 1.0f, 0.9f);
            var goldDark = Theme.Lit(Theme.Hex("b8860b"), 0.85f, 0.9f);
            var woodMat = Theme.Lit(Theme.Hex("6a2f12"), 0.35f);
            var woodDark = Theme.Lit(Theme.Hex("47200c"), 0.3f);
            var gemMat = Theme.Emissive(Theme.Hot, Theme.Hot, 2.2f, 0.8f);

            // 하단 몸통 + 나무 판자 질감(줄무늬)
            Box(transform, new Vector3(0, 0.42f, 0), new Vector3(1.5f, 0.86f, 1.0f), woodMat);
            for (int i = -1; i <= 1; i++)
                Box(transform, new Vector3(i * 0.5f, 0.42f, 0.51f), new Vector3(0.06f, 0.86f, 0.02f), woodDark);
            // 금속 밴드
            Box(transform, new Vector3(0, 0.12f, 0), new Vector3(1.56f, 0.16f, 1.06f), goldDark);
            Box(transform, new Vector3(-0.55f, 0.42f, 0), new Vector3(0.12f, 0.9f, 1.04f), goldDark);
            Box(transform, new Vector3(0.55f, 0.42f, 0), new Vector3(0.12f, 0.9f, 1.04f), goldDark);
            // 자물쇠 + 보석
            Box(transform, new Vector3(0, 0.62f, 0.52f), new Vector3(0.26f, 0.3f, 0.1f), goldMat);
            P(PrimitiveType.Sphere, transform, new Vector3(0, 0.66f, 0.58f), new Vector3(0.14f, 0.14f, 0.14f), gemMat);

            // 뚜껑 (경첩 회전) — 둥근 상단
            var hinge = new GameObject("hinge").transform;
            hinge.SetParent(transform, false);
            hinge.localPosition = new Vector3(0, 0.85f, -0.5f);
            lid = hinge;
            Box(hinge, new Vector3(0, 0.02f, 0.5f), new Vector3(1.5f, 0.28f, 1.0f), woodMat);
            Box(hinge, new Vector3(0, 0.16f, 0.5f), new Vector3(1.2f, 0.14f, 0.75f), goldDark);
            Box(hinge, new Vector3(-0.55f, 0.05f, 0.5f), new Vector3(0.12f, 0.34f, 1.02f), goldDark);
            Box(hinge, new Vector3(0.55f, 0.05f, 0.5f), new Vector3(0.12f, 0.34f, 1.02f), goldDark);

            var lg = new GameObject("glow"); lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0, 0.9f, 0);
            glow = lg.AddComponent<Light>(); glow.color = Theme.Gold; glow.range = 5.5f; glow.intensity = 1.4f;
        }

        static void Box(Transform p, Vector3 pos, Vector3 s, Material m)
            => P(PrimitiveType.Cube, p, pos, s, m);
        static GameObject P(PrimitiveType t, Transform p, Vector3 pos, Vector3 s, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false); go.transform.localPosition = pos; go.transform.localScale = s;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        public override void Interact()
        {
            if (opened || Game.I.keys <= 0) return;
            opened = true;
            Game.I.keys--;                          // 열쇠 소모
            Game.I.audioSys.Pickup();
            Game.I.hud.HidePrompt();
            Game.I.fx.Burst(transform.position + Vector3.up * 1f, Theme.Gold, 26, 5f, 0.35f, 0.6f);
            Game.I.Shake(4f);
            // 아이템을 즉시 주지 않고 떠오르게 → 다시 F로 획득
            if (loot != null)
                foreach (var d in loot)
                    ItemOrb.Create(transform.position + Vector3.up * 1.5f, d);
        }

        void Update()
        {
            if (glow != null) glow.intensity = 1.2f + Mathf.Sin(Time.time * 3f) * 0.4f;
            if (opened && lid != null)
                lid.localRotation = Quaternion.Slerp(lid.localRotation, Quaternion.Euler(-115f, 0, 0), 7f * Time.deltaTime);
        }
    }
}
