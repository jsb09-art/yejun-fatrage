using UnityEngine;

namespace YJ
{
    public enum PickupKind { Item, Heal, Cartridge, Key }

    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public int cost;
        public ItemDef item;
        Light glow;
        Transform priceLabel;

        public static Pickup Create(Vector3 pos, PickupKind kind, int cost, ItemDef item)
        {
            var go = new GameObject("Pickup");
            go.transform.position = pos + Vector3.up * 0.4f;
            var p = go.AddComponent<Pickup>();
            p.kind = kind; p.cost = cost; p.item = item;

            Color c = Theme.Cyan;
            Transform model;
            switch (kind)
            {
                case PickupKind.Item:
                    c = item != null ? Items.RarityColor(item.rarity) : Theme.Cyan;
                    model = Models.Pill(go.transform, Color.Lerp(c, Color.white, 0.25f), c, 1f);
                    break;
                case PickupKind.Key:
                    c = Theme.Gold; model = Models.Key(go.transform, 0.9f);
                    break;
                case PickupKind.Heal:
                    c = Theme.Hot; model = HealModel(go.transform);
                    break;
                default:
                    c = Theme.Gold; model = CartridgeModel(go.transform);
                    break;
            }
            model.gameObject.AddComponent<Floater>();

            var lg = go.AddComponent<Light>(); lg.color = c; lg.range = 4.5f; lg.intensity = 1.8f;
            p.glow = lg;

            // 상점 가격표 (코인 몇 필요한지)
            if (cost > 0)
            {
                var lt = new GameObject("price");
                lt.transform.SetParent(go.transform, false);
                lt.transform.localPosition = Vector3.up * 1.15f;
                var tm = lt.AddComponent<TextMesh>();
                tm.text = cost + " 코인";
                tm.font = Theme.UIFont;
                tm.fontSize = 60; tm.characterSize = 0.09f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.color = Theme.Gold; tm.fontStyle = FontStyle.Bold;
                var mr = lt.GetComponent<MeshRenderer>();
                if (Theme.UIFont != null) mr.sharedMaterial = Theme.UIFont.material;
                p.priceLabel = lt.transform;
            }
            return p;
        }

        static Transform HealModel(Transform parent)
        {
            var root = new GameObject("Heal").transform; root.SetParent(parent, false);
            var m = Theme.Emissive(Theme.Hot, Theme.Hot, 1.6f, 0.7f);
            Box(root, new Vector3(0, 0, 0), new Vector3(0.16f, 0.5f, 0.16f), m);
            Box(root, new Vector3(0, 0.08f, 0), new Vector3(0.5f, 0.16f, 0.16f), m);
            return root;
        }
        static Transform CartridgeModel(Transform parent)
        {
            var root = new GameObject("Cart").transform; root.SetParent(parent, false);
            var m = Theme.Emissive(Theme.Gold, Theme.Gold, 1.2f, 0.85f);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(c.GetComponent<Collider>());
            c.transform.SetParent(root, false); c.transform.localScale = new Vector3(0.3f, 0.35f, 0.3f);
            c.GetComponent<MeshRenderer>().sharedMaterial = m;
            return root;
        }
        static void Box(Transform p, Vector3 pos, Vector3 s, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false); go.transform.localPosition = pos; go.transform.localScale = s;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) return;
            var pl = Game.I.player;
            if (pl == null) return;
            // 가격표를 카메라 쪽으로 (빌보드)
            if (priceLabel != null && Game.I.cam != null)
            {
                Vector3 dir = priceLabel.position - Game.I.cam.transform.position;
                if (dir.sqrMagnitude > 0.001f) priceLabel.rotation = Quaternion.LookRotation(dir);
            }
            if (Vector3.Distance(pl.Center, transform.position) < 1.5f) TryTake();
        }

        void TryTake()
        {
            if (cost > 0 && Game.I.currency < cost)
            {
                Game.I.hud.Toast("체지방 포인트 부족 (필요 " + cost + ")");
                return;
            }
            Game.I.currency -= Mathf.Max(0, cost);

            switch (kind)
            {
                case PickupKind.Item:
                    if (item != null) Game.I.ApplyItem(item);
                    break;
                case PickupKind.Key:
                    Game.I.keys++;
                    Game.I.hud.Toast("열쇠 획득! (보유 " + Game.I.keys + ")");
                    break;
                case PickupKind.Heal:
                    Game.I.player.Heal(60f);
                    Game.I.hud.Toast("체력 회복 +60");
                    break;
                case PickupKind.Cartridge:
                    Game.I.mods.cartridgeBonus += 6;
                    Game.I.hud.Toast("카트리지 확장 +6");
                    break;
            }
            Game.I.fx.Burst(transform.position, glow != null ? glow.color : Theme.Cyan, 18, 5f, 0.3f, 0.5f);
            Game.I.audioSys.Pickup();
            Destroy(gameObject);
        }
    }
}
