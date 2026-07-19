using System;
using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    public enum Rarity { Common, Epic, Legendary }
    public enum ActiveKind { None, Nuke, Regen, BlackHole }

    /// <summary>플레이어가 획득한 모든 강화의 누적 상태. 위고비 한 자루의 거동을 전부 바꾼다.</summary>
    public class ItemState
    {
        public float dmgMul = 1f;
        public float rateMul = 1f;      // 낮을수록 빠름 (발사 간격 배수)
        public float moveMul = 1f;
        public float critChance = 0.05f;
        public float critMul = 2f;
        public int maxHpBonus = 0;
        public int maxArmorBonus = 0;

        public bool pierce = false;
        public float explosiveChance = 0f;
        public float freezeSlow = 0f;   // 0..0.6
        public float poisonDps = 0f;
        public int ricochet = 0;
        public bool homing = false;
        public int multishot = 1;
        public float lifeSteal = 0f;
        public bool drone = false;
        public int cartridgeBonus = 0;
        public ActiveKind active = ActiveKind.None;   // 우클릭 액티브 아이템

        public readonly List<string> owned = new List<string>();

        public void Reset()
        {
            dmgMul = 1f; rateMul = 1f; moveMul = 1f;
            critChance = 0.05f; critMul = 2f;
            maxHpBonus = 0; maxArmorBonus = 0;
            pierce = false; explosiveChance = 0f; freezeSlow = 0f; poisonDps = 0f;
            ricochet = 0; homing = false; multishot = 1; lifeSteal = 0f; drone = false;
            cartridgeBonus = 0; active = ActiveKind.None;
            owned.Clear();
        }
    }

    public class ItemDef
    {
        public string icon;
        public string name;
        public string desc;
        public Rarity rarity;
        public Action<ItemState> apply;
        public bool unique; // 한 번만 등장

        // 이모지는 폰트 미지원 → 한글 이니셜을 아이콘으로 사용 (항상 렌더됨)
        public string Glyph => string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);

        public ItemDef(string ic, string nm, string ds, Rarity r, Action<ItemState> ap, bool uniq = false)
        { icon = ic; name = nm; desc = ds; rarity = r; apply = ap; unique = uniq; }
    }

    public static class Items
    {
        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            // ---- Common: 스탯 ----
            new ItemDef("💥","고용량 주사","위고비 피해량 +20%.", Rarity.Common, s => s.dmgMul *= 1.2f),
            new ItemDef("⚡","속효성 제형","발사 속도 +30%.", Rarity.Common, s => s.rateMul *= 0.77f),
            new ItemDef("🎯","정밀 조준","치명타 확률 +15%.", Rarity.Common, s => s.critChance += 0.15f),
            new ItemDef("🏃","아드레날린","이동 속도 +18%.", Rarity.Common, s => s.moveMul *= 1.18f),
            new ItemDef("❤️","심장 강화","최대 체력 +40 & 완전 회복.", Rarity.Common, s => s.maxHpBonus += 40),
            new ItemDef("🔩","확장 카트리지","탄창 용량 +6.", Rarity.Common, s => s.cartridgeBonus += 6),
            new ItemDef("💢","치명 증폭","치명타 배율 +0.6.", Rarity.Common, s => s.critMul += 0.6f),

            // ---- Epic: 탄환 습성 ----
            new ItemDef("🧨","폭발 캡슐","탄환이 40% 확률로 폭발한다.", Rarity.Epic, s => s.explosiveChance = Mathf.Min(1f, s.explosiveChance + 0.4f)),
            new ItemDef("🎇","관통 침","탄환이 적을 관통한다.", Rarity.Epic, s => s.pierce = true, true),
            new ItemDef("❄️","빙결 혈청","맞은 적을 둔화시킨다.", Rarity.Epic, s => s.freezeSlow = Mathf.Min(0.6f, s.freezeSlow + 0.3f)),
            new ItemDef("☠️","독성 배합","적을 지속 중독시킨다(+6 DPS).", Rarity.Epic, s => s.poisonDps += 6f),
            new ItemDef("🔁","도탄 코팅","탄환이 근처 적에게 튕긴다(+1).", Rarity.Epic, s => s.ricochet += 1),
            new ItemDef("🩸","흡혈 나노봇","가한 피해의 8%를 회복.", Rarity.Epic, s => s.lifeSteal += 0.08f),

            // ---- Legendary: 룰 브레이커 ----
            new ItemDef("🤖","자율 드론","드론이 자동으로 적을 사격한다.", Rarity.Legendary, s => s.drone = true, true),
            new ItemDef("🎱","유도 탄환","탄환이 가장 가까운 적을 추적한다.", Rarity.Legendary, s => s.homing = true, true),
            new ItemDef("🌀","이중 발사","기본 사격이 한 발 더 발사된다.", Rarity.Legendary, s => s.multishot += 1),

            // ---- Legendary: 액티브 (우클릭) ----
            new ItemDef("💣","인슐린 대폭발","우클릭: 주변 광역 대폭발. (재사용 8초)", Rarity.Legendary, s => s.active = ActiveKind.Nuke, true),
            new ItemDef("💉","재생 세럼","우클릭: 체력 70 회복 + 방어막 40. (재사용 12초)", Rarity.Legendary, s => s.active = ActiveKind.Regen, true),
            new ItemDef("🕳️","블랙홀 응혈","우클릭: 적을 빨아들여 지속 피해. (재사용 10초)", Rarity.Legendary, s => s.active = ActiveKind.BlackHole, true),
        };

        public static bool IsActive(ItemDef d) => d.name.Contains("폭발") || d.name.Contains("세럼") || d.name.Contains("블랙홀");

        static readonly Color[] rarCol = { Theme.Cyan, Theme.Violet, Theme.Gold };
        public static Color RarityColor(Rarity r) => rarCol[(int)r];
        public static string RarityName(Rarity r) => r == Rarity.Common ? "COMMON" : r == Rarity.Epic ? "EPIC" : "LEGENDARY";

        /// <summary>중복/유니크를 고려해 n개의 서로 다른 선택지를 뽑는다.</summary>
        public static List<ItemDef> Draw(int n, ItemState state, int floor)
        {
            var pool = new List<ItemDef>();
            foreach (var it in All)
            {
                if (it.unique && state.owned.Contains(it.name)) continue;
                pool.Add(it);
            }
            // 층이 높을수록 희귀 아이템 가중치 상승
            var pick = new List<ItemDef>();
            for (int i = 0; i < n && pool.Count > 0; i++)
            {
                // 가중 추첨
                float total = 0f;
                foreach (var it in pool) total += Weight(it.rarity, floor);
                float r = UnityEngine.Random.value * total;
                int idx = 0;
                for (; idx < pool.Count; idx++)
                {
                    r -= Weight(pool[idx].rarity, floor);
                    if (r <= 0f) break;
                }
                if (idx >= pool.Count) idx = pool.Count - 1;
                pick.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return pick;
        }

        static float Weight(Rarity r, int floor)
        {
            float f = Mathf.Clamp01(floor / 7f);
            switch (r)
            {
                case Rarity.Common: return 1f;
                case Rarity.Epic: return 0.4f + 0.5f * f;
                default: return 0.12f + 0.35f * f;
            }
        }
    }
}
