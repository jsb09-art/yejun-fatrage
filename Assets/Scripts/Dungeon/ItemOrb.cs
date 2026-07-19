using UnityEngine;

namespace YJ
{
    /// <summary>상자에서 뜬 위고비 강화 알약. 가까이 가면 이름·설명이 뜨고 F로 획득.</summary>
    public class ItemOrb : Interactable
    {
        ItemDef def;
        Light glow;

        public override bool CanInteract => true;
        public override string Prompt =>
            def.name + "   [" + Items.RarityName(def.rarity) + "]\n" + def.desc + "\n[ F ] 획득";
        public override string LockedPrompt => "";

        public static ItemOrb Create(Vector3 pos, ItemDef def)
        {
            var go = new GameObject("ItemOrb");
            go.transform.position = pos;
            var o = go.AddComponent<ItemOrb>();
            o.def = def;
            o.radius = 2.6f;
            Color c = Items.RarityColor(def.rarity);
            var pill = Models.Pill(go.transform, Color.Lerp(c, Color.white, 0.25f), c, 1.3f);
            pill.gameObject.AddComponent<Floater>();
            var lg = go.AddComponent<Light>(); lg.color = c; lg.range = 6f; lg.intensity = 2.4f;
            o.glow = lg;
            // 등장 파티클
            Game.I.fx.Burst(pos, c, 22, 5f, 0.35f, 0.6f);
            return o;
        }

        public override void Interact()
        {
            Game.I.ApplyItem(def);
            Game.I.hud.HidePrompt();
            Game.I.fx.Burst(transform.position, glow != null ? glow.color : Theme.Gold, 24, 6f, 0.35f, 0.6f);
            Destroy(gameObject);
        }
    }
}
