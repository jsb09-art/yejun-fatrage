using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YJ
{
    public class HUD : MonoBehaviour
    {
        RectTransform root;
        Text tTime, tKills, tFloor, tEnemies, tCoin, tKeys;
        RectTransform hpFill, arFill, stFill;
        Text hpVal, arVal, stVal;
        Text wAmmo, wCharge;
        RectTransform reloadFill;
        // 액티브 아이템 (우클릭)
        RectTransform activeBox; Text activeIcon, activeCdText; RectTransform activeFill;
        // Tab 인벤토리
        RectTransform invPanel;
        Image vignette;
        Image hitmark;
        Text toast; float toastT;
        RectTransform banner; Text bannerN, bannerT; float bannerTime;
        // boss
        RectTransform bossBar; Text bossName, bossPhase; RectTransform bossFill; float bossHideT;
        // minimap
        RectTransform miniRoot;
        RectTransform playerMark;
        // item icons
        RectTransform itemRow;
        // 상호작용 프롬프트
        Text promptText; RectTransform promptBox;
        float dmgFlash;

        public void Setup(Transform canvas)
        {
            root = Theme.Rect(canvas, "HUD");
            Theme.Stretch(root);

            // ---- 상단 칩 ----
            var top = Theme.Rect(root, "top");
            Theme.Anchor(top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-360, -46), new Vector2(360, -12));
            var hl = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            tTime = Chip(top, "시간 00:00");
            tKills = Chip(top, "처치 0");
            tFloor = Chip(top, "1층");
            tEnemies = Chip(top, "적 0");
            tCoin = Chip(top, "코인 0");
            tKeys = Chip(top, "열쇠 0");

            // ---- 좌하단 바 ----
            var bars = Theme.Rect(root, "bars");
            Theme.Anchor(bars, new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 22), new Vector2(322, 96));
            hpFill = Bar(bars, 0, Theme.Hot, "체력", out hpVal);
            arFill = Bar(bars, 1, Theme.Cyan, "방어막", out arVal);
            stFill = Bar(bars, 2, Theme.Lime, "스태미나", out stVal);

            // ---- 우하단 무기 ----
            var wp = Theme.Rect(root, "weapon");
            Theme.Anchor(wp, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-260, 22), new Vector2(-20, 120));
            Theme.Label(wp, "wn", "위고비 인젝터", 16, Theme.Gold, TextAnchor.LowerRight).rectTransform.anchorMin = new Vector2(0, 0.66f);
            var wnRt = wp.GetChild(wp.childCount - 1).GetComponent<RectTransform>();
            Theme.Anchor(wnRt, new Vector2(0, 0.62f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            wAmmo = Theme.Label(wp, "ammo", "18 / 18", 30, Theme.Ink, TextAnchor.LowerRight);
            Theme.Anchor(wAmmo.rectTransform, new Vector2(0, 0.18f), new Vector2(1, 0.66f), Vector2.zero, Vector2.zero);
            wCharge = Theme.Label(wp, "charge", "", 13, Theme.Gold, TextAnchor.LowerRight);
            Theme.Anchor(wCharge.rectTransform, new Vector2(0, 0f), new Vector2(1, 0.2f), Vector2.zero, Vector2.zero);
            var rb = Theme.Panel(wp, "reloadBg", new Color(0, 0, 0, 0.5f)).rectTransform;
            Theme.Anchor(rb, new Vector2(0.5f, 0f), new Vector2(1, 0.08f), Vector2.zero, Vector2.zero);
            reloadFill = Theme.Panel(rb, "reloadFill", Theme.Gold).rectTransform;
            Theme.Anchor(reloadFill, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);

            // 아이템 아이콘 행
            itemRow = Theme.Rect(root, "items");
            Theme.Anchor(itemRow, new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 104), new Vector2(420, 140));
            var ihl = itemRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ihl.spacing = 4; ihl.childAlignment = TextAnchor.MiddleLeft;
            ihl.childForceExpandWidth = false; ihl.childForceExpandHeight = false;

            // ---- 크로스헤어 ----
            BuildCrosshair();
            BuildHitmark();

            // ---- 비네트 ----
            vignette = Theme.Panel(root, "vignette", new Color(1, 1, 1, 0));
            Theme.Stretch(vignette.rectTransform);
            vignette.sprite = VignetteSprite();
            vignette.type = Image.Type.Simple;
            vignette.raycastTarget = false;

            // ---- 토스트 ----
            toast = Theme.Label(root, "toast", "", 18, Theme.Gold, TextAnchor.MiddleCenter);
            Theme.Anchor(toast.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), new Vector2(-300, -20), new Vector2(300, 20));
            toast.color = new Color(1, 1, 1, 0);

            // ---- 배너 ----
            banner = Theme.Rect(root, "banner");
            Theme.Anchor(banner, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(-400, -60), new Vector2(400, 60));
            bannerN = Theme.Label(banner, "bn", "", 16, Theme.Hot2, TextAnchor.MiddleCenter);
            Theme.Anchor(bannerN.rectTransform, new Vector2(0, 0.6f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            bannerT = Theme.Label(banner, "bt", "", 46, Theme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, Theme.TitleFont);
            Theme.Anchor(bannerT.rectTransform, new Vector2(0, 0f), new Vector2(1, 0.62f), Vector2.zero, Vector2.zero);
            banner.gameObject.SetActive(false);

            // ---- 보스바 ----
            bossBar = Theme.Rect(root, "boss");
            Theme.Anchor(bossBar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-320, -110), new Vector2(320, -56));
            bossName = Theme.Label(bossBar, "bnm", "", 18, Theme.Danger, TextAnchor.MiddleCenter);
            Theme.Anchor(bossName.rectTransform, new Vector2(0, 0.62f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var bbg = Theme.Panel(bossBar, "bbg", new Color(0, 0, 0, 0.6f)).rectTransform;
            Theme.Anchor(bbg, new Vector2(0, 0.24f), new Vector2(1, 0.58f), Vector2.zero, Vector2.zero);
            bossFill = Theme.Panel(bbg, "bfill", Theme.Danger).rectTransform;
            Theme.Anchor(bossFill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bossPhase = Theme.Label(bossBar, "bph", "", 12, Theme.Hot2, TextAnchor.MiddleCenter);
            Theme.Anchor(bossPhase.rectTransform, new Vector2(0, 0f), new Vector2(1, 0.22f), Vector2.zero, Vector2.zero);
            bossBar.gameObject.SetActive(false);

            // ---- 미니맵 (확대) ----
            var mm = Theme.Panel(root, "minimap", new Color(0.05f, 0.01f, 0.03f, 0.55f));
            Theme.Anchor(mm.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -240), new Vector2(-16, -40));
            var mmOutline = mm.gameObject.AddComponent<Outline>();
            mmOutline.effectColor = new Color(1f, 0.4f, 0.6f, 0.6f); mmOutline.effectDistance = new Vector2(2, 2);
            var mmTitle = Theme.Label(mm.rectTransform, "mt", "MAP", 11, new Color(1, 0.6f, 0.75f), TextAnchor.UpperLeft);
            Theme.Anchor(mmTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -18), new Vector2(-8, -2));
            var cells = Theme.Rect(mm.rectTransform, "cells");
            Theme.Anchor(cells, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, -16));
            miniRoot = cells;

            // 내 위치 마커 (항상 중앙 = 현재 방)
            playerMark = Theme.Rect(miniRoot, "me");
            Theme.Anchor(playerMark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-7, -7), new Vector2(7, 7));
            var meImg = playerMark.gameObject.AddComponent<Image>();
            meImg.sprite = CrosshairSprite();
            meImg.color = Theme.Cyan;

            // ---- 상호작용 프롬프트 ----
            promptBox = Theme.Panel(root, "prompt", new Color(0, 0, 0, 0.68f)).rectTransform;
            Theme.Anchor(promptBox, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.4f), new Vector2(-250, -52), new Vector2(250, 52));
            var pOut = promptBox.gameObject.AddComponent<Outline>();
            pOut.effectColor = Theme.Gold; pOut.effectDistance = new Vector2(1.5f, 1.5f);
            promptText = Theme.Label(promptBox, "pt", "", 18, Theme.Gold);
            Theme.Stretch(promptText.rectTransform);
            promptText.horizontalOverflow = HorizontalWrapMode.Wrap;
            promptBox.gameObject.SetActive(false);

            // ---- 액티브 아이템 박스 (하단 중앙) ----
            activeBox = Theme.Panel(root, "active", new Color(0, 0, 0, 0.5f)).rectTransform;
            Theme.Anchor(activeBox, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-34, 20), new Vector2(34, 88));
            var aOut = activeBox.gameObject.AddComponent<Outline>();
            aOut.effectColor = Theme.Violet; aOut.effectDistance = new Vector2(1.5f, 1.5f);
            var aFillBg = Theme.Panel(activeBox, "acdbg", new Color(0.1f, 0.02f, 0.14f, 0.9f)).rectTransform;
            Theme.Anchor(aFillBg, Vector2.zero, new Vector2(1, 1), Vector2.zero, Vector2.zero);
            activeFill = Theme.Panel(aFillBg, "acd", new Color(0.5f, 0.2f, 0.7f, 0.55f)).rectTransform;
            Theme.Anchor(activeFill, Vector2.zero, new Vector2(1, 0), Vector2.zero, Vector2.zero);
            activeIcon = Theme.Label(activeBox, "aic", "", 30, Color.white);
            Theme.Anchor(activeIcon.rectTransform, new Vector2(0, 0.3f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            activeCdText = Theme.Label(activeBox, "act", "우클릭", 11, new Color(1, 1, 1, 0.8f));
            Theme.Anchor(activeCdText.rectTransform, new Vector2(0, 0f), new Vector2(1, 0.3f), Vector2.zero, Vector2.zero);
            activeBox.gameObject.SetActive(false);

            // ---- Tab 인벤토리 오버레이 ----
            invPanel = Theme.Panel(root, "inv", new Color(0.03f, 0.005f, 0.03f, 0.9f)).rectTransform;
            Theme.Anchor(invPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360, -260), new Vector2(360, 260));
            var iOut = invPanel.gameObject.AddComponent<Outline>();
            iOut.effectColor = new Color(1f, 0.4f, 0.6f, 0.7f); iOut.effectDistance = new Vector2(2, 2);
            var iTitle = Theme.Label(invPanel, "it", "보유 아이템 (Tab)", 22, Theme.Gold, TextAnchor.UpperCenter);
            Theme.Anchor(iTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44), new Vector2(0, -8));
            invPanel.gameObject.SetActive(false);

            SetVisible(false);
        }

        public void ShowPrompt(string msg, bool ready)
        {
            if (promptBox == null) return;
            promptBox.gameObject.SetActive(true);
            promptText.text = msg;
            promptText.color = ready ? Theme.Gold : new Color(1, 0.5f, 0.5f);
        }

        public void HidePrompt()
        {
            if (promptBox != null) promptBox.gameObject.SetActive(false);
        }

        Text Chip(RectTransform parent, string txt)
        {
            var p = Theme.Panel(parent, "chip", new Color(0, 0, 0, 0.42f));
            var le = p.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 84; le.minHeight = 30; le.preferredHeight = 30;
            var t = Theme.Label(p.rectTransform, "t", txt, 14, Theme.Ink);
            Theme.Stretch(t.rectTransform);
            return t;
        }

        RectTransform Bar(RectTransform parent, int idx, Color col, string label, out Text val)
        {
            var bg = Theme.Panel(parent, "barbg", new Color(0, 0, 0, 0.5f));
            Theme.Anchor(bg.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -22 - idx * 24), new Vector2(0, -4 - idx * 24));
            var fill = Theme.Panel(bg.rectTransform, "fill", col);
            Theme.Anchor(fill.rectTransform, Vector2.zero, new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var lab = Theme.Label(bg.rectTransform, "lab", label, 11, Theme.Ink, TextAnchor.MiddleLeft);
            Theme.Anchor(lab.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            val = Theme.Label(bg.rectTransform, "val", "100", 11, Theme.Ink, TextAnchor.MiddleRight);
            Theme.Anchor(val.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            return fill.rectTransform;
        }

        void BuildCrosshair()
        {
            var ch = Theme.Rect(root, "crosshair");
            Theme.Anchor(ch, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24, -24), new Vector2(24, 24));
            var img = ch.gameObject.AddComponent<Image>();
            img.sprite = CrosshairSprite();
            img.raycastTarget = false;
        }

        Sprite _cross;
        Sprite CrosshairSprite()
        {
            if (_cross != null) return _cross;
            int n = 96; float c = (n - 1) * 0.5f;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            Color line = new Color(1f, 0.95f, 0.98f, 1f);
            Color glow = new Color(1f, 0.2f, 0.42f, 1f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = new Color(0, 0, 0, 0);
                    // 얇은 링
                    float ring = Mathf.Abs(r - c * 0.62f);
                    if (ring < 1.6f) col = Color.Lerp(line, col, ring / 1.6f);
                    // 네 방향 눈금 (중앙 갭)
                    float arm = 1.7f;
                    bool onV = Mathf.Abs(dx) < arm && r > c * 0.14f && r < c * 0.42f;
                    bool onH = Mathf.Abs(dy) < arm && r > c * 0.14f && r < c * 0.42f;
                    if (onV || onH) col = line;
                    // 중앙 점
                    if (r < 2.1f) col = glow;
                    // 외곽 글로우(살짝)
                    if (col.a < 0.5f && Mathf.Abs(ring) < 3.2f) col = new Color(glow.r, glow.g, glow.b, 0.25f * (1f - ring / 3.2f));
                    px[y * n + x] = col;
                }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Clamp; t.Apply();
            _cross = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return _cross;
        }

        void BuildHitmark()
        {
            var h = Theme.Rect(root, "hitmark");
            Theme.Anchor(h, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-16, -16), new Vector2(16, 16));
            hitmark = h.gameObject.AddComponent<Image>();
            hitmark.color = new Color(1, 1, 1, 0);
            hitmark.raycastTarget = false;
            void Tick(float rot, float x, float y)
            {
                var i = Theme.Panel(h, "t", Color.white);
                i.transform.localRotation = Quaternion.Euler(0, 0, 45);
                Theme.Anchor(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - 2, y - 5), new Vector2(x + 2, y + 5));
            }
            Tick(0, 0, 11); Tick(0, 0, -11); Tick(0, 11, 0); Tick(0, -11, 0);
        }

        Sprite _vig;
        Sprite VignetteSprite()
        {
            if (_vig != null) return _vig;
            int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01((d - 0.55f) / 0.45f);
                    a = a * a;
                    t.SetPixel(x, y, new Color(0.8f, 0, 0.15f, a));
                }
            t.wrapMode = TextureWrapMode.Clamp; t.Apply();
            _vig = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return _vig;
        }

        // ---------------- 업데이트 ----------------
        void LateUpdate()
        {
            var g = Game.I; if (g == null) return;
            var pl = g.player;
            float dt = Time.unscaledDeltaTime;

            // 내 위치 마커 펄스
            if (playerMark != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.18f;
                playerMark.localScale = new Vector3(s, s, 1f);
                playerMark.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 60f);
            }
            if (g.State != GameState.Playing) HidePrompt();

            if (pl != null)
            {
                SetFill(hpFill, pl.hp / Mathf.Max(1, pl.maxHp));
                SetFill(arFill, pl.maxArmor > 0 ? pl.armor / pl.maxArmor : 0f);
                SetFill(stFill, pl.stamina / pl.maxStamina);
                hpVal.text = Mathf.CeilToInt(pl.hp).ToString();
                arVal.text = Mathf.CeilToInt(pl.armor).ToString();
                stVal.text = Mathf.CeilToInt(pl.stamina).ToString();
            }
            var w = g.weapon;
            if (w != null)
            {
                wAmmo.text = w.ammo + " / " + w.Mag;
                reloadFill.anchorMax = new Vector2(w.reloading ? 1f - w.reloadT / w.reloadTime : 0f, 1);
                bool hasActive = g.mods.active != ActiveKind.None;
                wCharge.text = (!hasActive && w.charge > 0.05f) ? "차지 " + Mathf.RoundToInt(w.charge * 100) + "%" : "";

                // 액티브 아이템 박스
                if (hasActive)
                {
                    if (!activeBox.gameObject.activeSelf) activeBox.gameObject.SetActive(true);
                    activeIcon.text = ActiveIcon(g.mods.active);
                    float f = w.ActiveMaxCd > 0 ? Mathf.Clamp01(w.activeCd / w.ActiveMaxCd) : 0f;
                    activeFill.anchorMax = new Vector2(1, f);
                    activeCdText.text = w.activeCd > 0.05f ? Mathf.CeilToInt(w.activeCd) + "초" : "우클릭";
                }
                else if (activeBox.gameObject.activeSelf) activeBox.gameObject.SetActive(false);
            }
            tTime.text = "시간 " + FmtTime(g.time);
            tKills.text = "처치 " + g.kills;
            tFloor.text = g.floor + "층";
            tEnemies.text = "적 " + g.enemies.Count;
            tCoin.text = "코인 " + g.currency;
            tKeys.text = "열쇠 " + g.keys;

            // Tab 인벤토리
            bool showInv = g.State == GameState.Playing && Input.GetKey(KeyCode.Tab);
            if (showInv && !invPanel.gameObject.activeSelf) BuildInventory();
            if (invPanel.gameObject.activeSelf != showInv) invPanel.gameObject.SetActive(showInv);

            // 비네트
            if (dmgFlash > 0f) dmgFlash -= dt * 2.2f;
            float lowHp = pl != null ? Mathf.Clamp01(1f - pl.hp / Mathf.Max(1, pl.maxHp)) : 0f;
            float vig = Mathf.Max(dmgFlash, lowHp * 0.35f);
            vignette.color = new Color(1, 1, 1, Mathf.Clamp01(vig));

            // 히트마크
            var hc = hitmark.color; hc.a = Mathf.MoveTowards(hc.a, 0f, dt * 4f); hitmark.color = hc;
            hitmark.transform.localScale = Vector3.Lerp(hitmark.transform.localScale, Vector3.one, dt * 8f);

            // 토스트
            if (toastT > 0f) { toastT -= dt; var tc = toast.color; tc.a = Mathf.Clamp01(toastT); toast.color = tc; }

            // 배너
            if (banner.gameObject.activeSelf)
            {
                bannerTime -= dt;
                float a = Mathf.Clamp01(bannerTime > 0.5f ? 1f : bannerTime * 2f);
                bannerN.color = new Color(bannerN.color.r, bannerN.color.g, bannerN.color.b, a);
                bannerT.color = new Color(bannerT.color.r, bannerT.color.g, bannerT.color.b, a);
                if (bannerTime <= 0f) banner.gameObject.SetActive(false);
            }

            if (bossHideT > 0f) { bossHideT -= dt; if (bossHideT <= 0f) bossBar.gameObject.SetActive(false); }
        }

        void SetFill(RectTransform fill, float f) { if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(f), 1); }

        public static string FmtTime(float s)
        {
            int m = (int)(s / 60), sec = (int)(s % 60);
            return m.ToString("00") + ":" + sec.ToString("00");
        }

        public void SetVisible(bool v) { if (root != null) root.gameObject.SetActive(v); }

        public void FlashDamage() { dmgFlash = 0.8f; }

        public void HitMark(bool crit)
        {
            Game.I.RegisterHit();
            if (hitmark == null) return;
            hitmark.color = crit ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(1, 1, 1, 1);
            hitmark.transform.localScale = Vector3.one * 1.5f;
            Game.I.audioSys.HitSfx();
        }

        public void Toast(string msg) { toast.text = msg; toast.color = Theme.Gold; toastT = 2.2f; }

        public void Banner(int floor, string title)
        {
            banner.gameObject.SetActive(true);
            bannerN.text = floor + "층";
            bannerT.text = title;
            bannerTime = 2.4f;
        }

        public void UpdateBoss(string name, float frac, int phase, int maxPhase)
        {
            if (!bossBar.gameObject.activeSelf) bossBar.gameObject.SetActive(true);
            bossHideT = 0f;
            bossName.text = name;
            bossFill.anchorMax = new Vector2(Mathf.Clamp01(frac), 1);
            bossPhase.text = "페이즈 " + phase + " / " + maxPhase;
        }

        public void HideBoss() { bossHideT = 0.01f; }

        public void UpdateMinimap()
        {
            if (miniRoot == null || Game.I.dungeon == null) return;
            for (int i = miniRoot.childCount - 1; i >= 0; i--)
            {
                var ch = miniRoot.GetChild(i);
                if (ch == playerMark) continue;
                Destroy(ch.gameObject);
            }
            var cur = Game.I.dungeon.CurrentRoom;
            Vector2Int c = cur != null ? cur.grid : Vector2Int.zero;
            const float step = 26f, half = 11f;
            foreach (var r in Game.I.dungeon.AllRooms)
            {
                var cell = Theme.Panel(miniRoot, "c", RoomColor(r));
                var rt = cell.rectTransform;
                // y축: 그리드 +z가 위로 오도록 부호 유지
                Vector2 p = new Vector2((r.grid.x - c.x) * step, (r.grid.y - c.y) * step);
                Theme.Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), p + new Vector2(-half, -half), p + new Vector2(half, half));
                // 특수 방 아이콘
                string ic = r.type == RoomType.Boss ? "★" : r.type == RoomType.Treasure ? "◆"
                          : r.type == RoomType.Shop ? "$" : r.type == RoomType.Start ? "●" : "";
                if (ic != "" && r.entered)
                {
                    var t = Theme.Label(rt, "ic", ic, 12, new Color(0, 0, 0, 0.8f));
                    Theme.Stretch(t.rectTransform);
                }
            }
            if (playerMark != null) playerMark.SetAsLastSibling();
        }

        Color RoomColor(Room r)
        {
            bool here = Game.I.dungeon.CurrentRoom == r;
            if (here) return Color.white;
            if (!r.entered) return new Color(1, 1, 1, 0.12f);
            switch (r.type)
            {
                case RoomType.Boss: return new Color(1, 0.3f, 0.3f, 0.85f);
                case RoomType.Treasure: return new Color(1, 0.8f, 0.2f, 0.85f);
                case RoomType.Shop: return new Color(0.77f, 0.42f, 1f, 0.85f);
                case RoomType.Start: return new Color(0.2f, 0.9f, 1f, 0.85f);
                default: return new Color(1, 0.4f, 0.6f, 0.6f);
            }
        }

        public void RefreshItems()
        {
            if (itemRow == null) return;
            for (int i = itemRow.childCount - 1; i >= 0; i--) Destroy(itemRow.GetChild(i).gameObject);
            foreach (var name in Game.I.mods.owned)
            {
                var def = Items.All.Find(d => d.name == name);
                var iconRt = Theme.Rect(itemRow, "iti");
                var img = iconRt.gameObject.AddComponent<Image>();
                if (def != null) { img.sprite = IconGen.Get(def); img.preserveAspect = true; }
                else img.color = Color.gray;
                var le = iconRt.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 30; le.minHeight = 30;
            }
        }

        static string ActiveIcon(ActiveKind k)
        {
            switch (k) { case ActiveKind.Nuke: return "인"; case ActiveKind.Regen: return "재"; case ActiveKind.BlackHole: return "블"; default: return "·"; }
        }

        // Tab 인벤토리: 획득 아이템 이름/설명 목록
        void BuildInventory()
        {
            // 타이틀(첫 자식) 제외하고 정리
            for (int i = invPanel.childCount - 1; i >= 1; i--) Destroy(invPanel.GetChild(i).gameObject);

            var owned = Game.I.mods.owned;
            if (owned.Count == 0)
            {
                var empty = Theme.Label(invPanel, "e", "아직 획득한 아이템이 없다", 16, new Color(1, 1, 1, 0.6f));
                Theme.Anchor(empty.rectTransform, new Vector2(0, 0.4f), new Vector2(1, 0.6f), Vector2.zero, Vector2.zero);
                return;
            }

            // 스크롤 없이 2열 그리드
            var grid = Theme.Rect(invPanel, "grid");
            Theme.Anchor(grid, new Vector2(0, 0), new Vector2(1, 1), new Vector2(16, 12), new Vector2(-16, -52));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(330, 62);
            g.spacing = new Vector2(12, 8);
            g.childAlignment = TextAnchor.UpperCenter;

            // 중복 카운트
            var seen = new Dictionary<string, int>();
            foreach (var n in owned) { seen.TryGetValue(n, out int c); seen[n] = c + 1; }

            foreach (var kv in seen)
            {
                var def = Items.All.Find(d => d.name == kv.Key);
                var cell = Theme.Panel(grid, "row", new Color(0.12f, 0.03f, 0.08f, 0.9f));
                var co = cell.gameObject.AddComponent<Outline>();
                co.effectColor = def != null ? Items.RarityColor(def.rarity) : Color.gray;
                co.effectDistance = new Vector2(1.5f, 1.5f);
                var icRt = Theme.Rect(cell.rectTransform, "ic");
                Theme.Anchor(icRt, new Vector2(0.02f, 0.12f), new Vector2(0.15f, 0.88f), Vector2.zero, Vector2.zero);
                var icImg = icRt.gameObject.AddComponent<Image>();
                if (def != null) { icImg.sprite = IconGen.Get(def); icImg.preserveAspect = true; }
                else icImg.color = Color.gray;
                string nm = (def != null ? def.name : kv.Key) + (kv.Value > 1 ? "  ×" + kv.Value : "");
                var nmT = Theme.Label(cell.rectTransform, "nm", nm, 15, Theme.Gold, TextAnchor.LowerLeft);
                Theme.Anchor(nmT.rectTransform, new Vector2(0.16f, 0.5f), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-6, -2));
                var dsT = Theme.Label(cell.rectTransform, "ds", def != null ? def.desc : "", 12, new Color(1, 0.85f, 0.92f), TextAnchor.UpperLeft, FontStyle.Normal);
                Theme.Anchor(dsT.rectTransform, new Vector2(0.16f, 0), new Vector2(1, 0.5f), new Vector2(0, 2), new Vector2(-6, 0));
                dsT.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }
    }
}
