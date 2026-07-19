using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YJ
{
    public class Screens : MonoBehaviour
    {
        Transform canvas;
        GameObject menu, howto, settings, pause, cards, win, dead;
        Text menuBest;
        Text winStats; Image winImg;
        Text deadStats;
        RectTransform cardRow;
        Text setSens, setVol, setDiff;

        public void Setup(Transform canvasT)
        {
            canvas = canvasT;
            BuildMenu();
            BuildHowTo();
            BuildSettings();
            BuildPause();
            BuildCards();
            BuildWin();
            BuildDead();
            HideAll();
        }

        // ---------- 공통 헬퍼 ----------
        static Sprite _flesh;
        Sprite FleshSprite()
        {
            if (_flesh != null) return _flesh;
            FleshTex.Generate(Theme.Hex("28040e"), Theme.Hex("5a0c1e"), Theme.Hex("8a1832"),
                              Theme.Hex("ff2b6d"), 512, 7, 7f, 300, out var a, out _);
            _flesh = Sprite.Create(a, new Rect(0, 0, 512, 512), new Vector2(0.5f, 0.5f));
            return _flesh;
        }

        GameObject Screen(string name, float bgAlpha = 0.92f, bool flesh = false)
        {
            var rt = Theme.Rect(canvas, name);
            Theme.Stretch(rt);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.01f, 0.05f, bgAlpha);

            if (flesh)
            {
                var fImg = Theme.Rect(rt, "flesh");
                Theme.Stretch(fImg);
                var img = fImg.gameObject.AddComponent<Image>();
                img.sprite = FleshSprite();
                img.color = new Color(0.7f, 0.7f, 0.7f, 0.55f);
                img.raycastTarget = false;
                fImg.gameObject.AddComponent<PulseBG>();
                // 가독성용 어둡게
                var dark = Theme.Rect(rt, "dim");
                Theme.Stretch(dark);
                var dimg = dark.gameObject.AddComponent<Image>();
                dimg.color = new Color(0.02f, 0f, 0.03f, 0.5f);
                dimg.raycastTarget = false;
            }
            return rt.gameObject;
        }

        Button Btn(Transform parent, string txt, Color col, Action onClick, int w = 260, int h = 52)
        {
            var rt = Theme.Rect(parent, "btn");
            var img = rt.gameObject.AddComponent<Image>();
            img.color = col;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = w; le.minHeight = h; le.preferredWidth = w; le.preferredHeight = h;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = new Color(1, 1, 1, 1); cb.normalColor = new Color(0.9f, 0.9f, 0.9f, 1);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1); b.colors = cb;
            b.onClick.AddListener(() => { Game.I.audioSys.UI(); onClick(); });
            var t = Theme.Label(rt, "t", txt, 19, Color.white);
            Theme.Stretch(t.rectTransform);
            return b;
        }

        VerticalLayoutGroup Column(GameObject screen, float top = 0)
        {
            var col = Theme.Rect(screen.transform, "col");
            Theme.Anchor(col, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -400), new Vector2(460, 400));
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 12; v.childAlignment = TextAnchor.MiddleCenter;
            v.childForceExpandWidth = false; v.childForceExpandHeight = false;
            return v;
        }

        // ---------- 메뉴 ----------
        void BuildMenu()
        {
            menu = Screen("MENU", 0.9f, true);
            var v = Column(menu);
            AddTitle(v.transform);
            var blurb = Theme.Label(v.transform, "blurb",
                "미니화되어 예준이의 몸속으로 흡입되었다.\n절차적으로 얽힌 신체 던전을 돌파하고,\n오직 위고비 한 자루와 주운 아이템으로\n최종 보스 트랜스 지방 코어를 파괴하라.",
                16, new Color(1, 0.85f, 0.92f), TextAnchor.MiddleCenter, FontStyle.Normal);
            Size(blurb, 640, 120);
            Btn(v.transform, "▶ 임무 시작", Theme.Hot, () => Game.I.StartIntro());
            var row = Theme.Rect(v.transform, "row");
            Size(row, 540, 56);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childAlignment = TextAnchor.MiddleCenter; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            Btn(row, "조작법", Theme.Hex("2ec5d8"), () => Show(howto), 170, 48);
            Btn(row, "설정", Theme.Hex("2ec5d8"), () => { RefreshSettings(); Show(settings); }, 170, 48);
            menuBest = Theme.Label(v.transform, "best", "", 13, new Color(1, 1, 1, 0.6f));
            Size(menuBest, 500, 24);
        }

        void AddTitle(Transform parent)
        {
            var t = Theme.Label(parent, "title", "예준이의 지방의 격노", 62, Theme.Hot2, TextAnchor.MiddleCenter, FontStyle.Bold, Theme.TitleFont);
            Size(t, 760, 92);
            var s = Theme.Label(parent, "sub", "혈관 속 대혈전 · 1인칭 로그라이트", 15, Theme.Cyan, TextAnchor.MiddleCenter, FontStyle.Normal);
            Size(s, 700, 24);
        }

        // ---------- 조작법 ----------
        void BuildHowTo()
        {
            howto = Screen("HOWTO");
            var v = Column(howto);
            Theme.Label(v.transform, "h", "조작법", 34, Theme.Gold).rectTransform.sizeDelta = new Vector2(400, 50);
            var body = Theme.Label(v.transform, "b",
                "WASD 이동   ·   마우스 시점   ·   좌클릭 발사\n" +
                "우클릭(홀드) 차지샷   ·   R 재장전\n" +
                "Shift 달리기   ·   Space 점프   ·   Ctrl 슬라이드\n" +
                "F 상호작용 (문 · 상자)   ·   Esc 일시정지\n\n" +
                "전투 방에 들어가면 문이 잠긴다. 모든 적을 처치하면\n" +
                "보물 상자와 출구 문이 열려 F로 상호작용할 수 있다.\n" +
                "각 층 끝의 보스 방을 돌파하고 출구 문(F)으로 다음 층으로.",
                17, Theme.Ink, TextAnchor.MiddleCenter, FontStyle.Normal);
            Size(body, 660, 300);
            Btn(v.transform, "◀ 뒤로", Theme.Hot, () => Show(menu));
        }

        // ---------- 설정 ----------
        void BuildSettings()
        {
            settings = Screen("SETTINGS");
            var v = Column(settings);
            Theme.Label(v.transform, "h", "설정", 34, Theme.Gold).rectTransform.sizeDelta = new Vector2(400, 50);
            setSens = OptionRow(v.transform, "마우스 감도", () => Adjust(ref Game.I.sensitivity, -0.2f, 0.4f, 6f), () => Adjust(ref Game.I.sensitivity, 0.2f, 0.4f, 6f));
            setVol = OptionRow(v.transform, "전체 음량", () => AdjustVol(-0.1f), () => AdjustVol(0.1f));
            setDiff = OptionRow(v.transform, "난이도", () => CycleDiff(-1), () => CycleDiff(1));
            Btn(v.transform, "◀ 뒤로", Theme.Hot, () => Show(Game.I.State == GameState.Paused ? pause : menu));
        }

        Text OptionRow(Transform parent, string label, Action minus, Action plus)
        {
            var row = Theme.Rect(parent, "opt");
            Size(row, 520, 46);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childAlignment = TextAnchor.MiddleCenter; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            var l = Theme.Label(row, "l", label, 17, Theme.Ink, TextAnchor.MiddleRight);
            var le = l.gameObject.AddComponent<LayoutElement>(); le.minWidth = 220; le.minHeight = 40;
            Btn(row, "◀", Theme.Hex("2ec5d8"), minus, 54, 40);
            var val = Theme.Label(row, "v", "", 17, Theme.Gold);
            var le2 = val.gameObject.AddComponent<LayoutElement>(); le2.minWidth = 120; le2.minHeight = 40;
            Btn(row, "▶", Theme.Hex("2ec5d8"), plus, 54, 40);
            return val;
        }

        void Adjust(ref float field, float delta, float min, float max)
        { field = Mathf.Clamp(field + delta, min, max); RefreshSettings(); }
        void AdjustVol(float d) { Game.I.masterVol = Mathf.Clamp01(Game.I.masterVol + d); RefreshSettings(); }
        void CycleDiff(int d)
        {
            Game.I.difficultyIdx = Mathf.Clamp(Game.I.difficultyIdx + d, 0, Game.I.diffUnlocked);
            Game.I.ApplyDifficulty();
            RefreshSettings();
        }
        void RefreshSettings()
        {
            if (setSens != null) setSens.text = Game.I.sensitivity.ToString("0.0");
            if (setVol != null) setVol.text = Mathf.RoundToInt(Game.I.masterVol * 100) + "%";
            if (setDiff != null)
                setDiff.text = Game.I.DiffName + (Game.I.diffUnlocked < 3 ? "  (해금 " + (Game.I.diffUnlocked + 1) + "/4)" : "");
        }

        // ---------- 일시정지 ----------
        void BuildPause()
        {
            pause = Screen("PAUSE", 0.8f);
            var v = Column(pause);
            Theme.Label(v.transform, "h", "일시정지", 40, Theme.Hot2).rectTransform.sizeDelta = new Vector2(400, 60);
            Btn(v.transform, "▶ 계속하기", Theme.Hot, () => Game.I.Resume());
            Btn(v.transform, "설정", Theme.Hex("2ec5d8"), () => { RefreshSettings(); Show(settings); });
            Btn(v.transform, "다시 시작", Theme.Hex("c8143c"), () => Game.I.Restart());
            Btn(v.transform, "메뉴로", Theme.Hex("555"), () => Game.I.QuitToMenu());
        }

        // ---------- 업그레이드 카드 ----------
        void BuildCards()
        {
            cards = Screen("CARDS", 0.9f);
            var v = Column(cards);
            Theme.Label(v.transform, "h", "위고비 강화 선택", 36, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, Theme.TitleFont).rectTransform.sizeDelta = new Vector2(600, 52);
            Theme.Label(v.transform, "s", "층을 돌파했다. 카드를 클릭하거나 1 · 2 · 3 키로 선택하라.", 15, Theme.Ink, TextAnchor.MiddleCenter, FontStyle.Normal).rectTransform.sizeDelta = new Vector2(680, 26);
            var rowRt = Theme.Rect(v.transform, "cardrow");
            Size(rowRt, 720, 300);
            var h = rowRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16; h.childAlignment = TextAnchor.MiddleCenter; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            cardRow = rowRt;
        }

        public void ShowCards(List<ItemDef> picks)
        {
            for (int i = cardRow.childCount - 1; i >= 0; i--) Destroy(cardRow.GetChild(i).gameObject);
            int idx = 0;
            foreach (var def in picks)
            {
                int num = idx + 1;
                var card = Theme.Rect(cardRow, "card");
                var img = card.gameObject.AddComponent<Image>();
                img.color = new Color(0.12f, 0.03f, 0.09f, 0.96f);
                var le = card.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 210; le.minHeight = 280; le.preferredWidth = 210; le.preferredHeight = 280;
                var outline = card.gameObject.AddComponent<Outline>();
                outline.effectColor = Items.RarityColor(def.rarity); outline.effectDistance = new Vector2(2, 2);
                var b = card.gameObject.AddComponent<Button>(); b.targetGraphic = img;
                var d = def;
                b.onClick.AddListener(() => { Game.I.audioSys.Pickup(); Game.I.PickCard(d); });

                // 번호 배지
                var badge = Theme.Panel(card, "num", Items.RarityColor(def.rarity));
                Theme.Anchor(badge.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -40), new Vector2(40, -8));
                var bt = Theme.Label(badge.rectTransform, "n", num.ToString(), 20, Color.black);
                Theme.Stretch(bt.rectTransform);

                var icRt = Theme.Rect(card, "ic");
                Theme.Anchor(icRt, new Vector2(0.5f, 0.77f), new Vector2(0.5f, 0.77f), new Vector2(-46, -46), new Vector2(46, 46));
                var icImg = icRt.gameObject.AddComponent<Image>();
                icImg.sprite = IconGen.Get(def);
                icImg.preserveAspect = true;
                var nm = Theme.Label(card, "nm", def.name, 19, Theme.Gold);
                Theme.Anchor(nm.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.64f), new Vector2(8, 0), new Vector2(-8, 0));
                var ds = Theme.Label(card, "ds", def.desc, 13, new Color(1, 0.85f, 0.92f), TextAnchor.UpperCenter, FontStyle.Normal);
                Theme.Anchor(ds.rectTransform, new Vector2(0, 0.14f), new Vector2(1, 0.5f), new Vector2(12, 0), new Vector2(-12, 0));
                var rar = Theme.Label(card, "rar", Items.RarityName(def.rarity), 11, Items.RarityColor(def.rarity));
                Theme.Anchor(rar.rectTransform, new Vector2(0, 0.02f), new Vector2(1, 0.12f), Vector2.zero, Vector2.zero);
                idx++;
            }
            Show(cards);
        }

        // ---------- 승리 ----------
        void BuildWin()
        {
            win = Screen("WIN", 0.9f, true);
            var v = Column(win);
            Theme.Label(v.transform, "h", "예준이의 지방, 격퇴 완료!", 42, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, Theme.TitleFont).rectTransform.sizeDelta = new Vector2(820, 58);
            var imgRt = Theme.Rect(v.transform, "img");
            Size(imgRt, 760, 500);
            winImg = imgRt.gameObject.AddComponent<Image>();
            winImg.preserveAspect = true;
            var tex = Resources.Load<Texture2D>("Images/win");
            if (tex != null) winImg.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            else winImg.color = new Color(1, 1, 1, 0.05f);
            var wf = imgRt.gameObject.AddComponent<Outline>();
            wf.effectColor = Theme.Gold; wf.effectDistance = new Vector2(3, 3);
            winStats = Theme.Label(v.transform, "st", "", 16, Theme.Ink, TextAnchor.MiddleCenter, FontStyle.Normal);
            Size(winStats, 620, 60);
            var row = Theme.Rect(v.transform, "row"); Size(row, 540, 56);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childAlignment = TextAnchor.MiddleCenter; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            Btn(row, "다시 도전", Theme.Hot, () => Game.I.Restart(), 200, 50);
            Btn(row, "메뉴로", Theme.Hex("2ec5d8"), () => Game.I.QuitToMenu(), 200, 50);
        }

        public void ShowWin(string stats)
        {
            winStats.text = stats;
            Show(win);
        }

        // ---------- 패배 ----------
        void BuildDead()
        {
            dead = Screen("DEAD", 0.88f, true);
            var v = Column(dead);
            Theme.Label(v.transform, "h", "쓰러졌다...", 48, Theme.Danger, TextAnchor.MiddleCenter, FontStyle.Bold, Theme.TitleFont).rectTransform.sizeDelta = new Vector2(500, 66);
            var imgRt = Theme.Rect(v.transform, "img");
            Size(imgRt, 660, 460);
            var dImg = imgRt.gameObject.AddComponent<Image>();
            dImg.preserveAspect = true;
            var dtex = Resources.Load<Texture2D>("Images/lose");
            if (dtex != null) dImg.sprite = Sprite.Create(dtex, new Rect(0, 0, dtex.width, dtex.height), new Vector2(0.5f, 0.5f));
            else dImg.color = new Color(1, 1, 1, 0.05f);
            var df = imgRt.gameObject.AddComponent<Outline>();
            df.effectColor = Theme.Danger; df.effectDistance = new Vector2(2, 2);
            Theme.Label(v.transform, "s", "예준이의 지방은 아직 건재하다.", 16, Theme.Ink, TextAnchor.MiddleCenter, FontStyle.Normal).rectTransform.sizeDelta = new Vector2(560, 26);
            deadStats = Theme.Label(v.transform, "st", "", 15, new Color(1, 0.85f, 0.92f), TextAnchor.MiddleCenter, FontStyle.Normal);
            Size(deadStats, 560, 50);
            Btn(v.transform, "다시 시작", Theme.Hot, () => Game.I.Restart());
            Btn(v.transform, "메뉴로", Theme.Hex("2ec5d8"), () => Game.I.QuitToMenu());
        }

        public void ShowDead(string stats) { deadStats.text = stats; Show(dead); }

        // ---------- 표시 제어 ----------
        void Size(Component c, float w, float h)
        {
            var rt = c.GetComponent<RectTransform>();
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.minWidth = w; le.minHeight = h; le.preferredWidth = w; le.preferredHeight = h;
            rt.sizeDelta = new Vector2(w, h);
        }

        public void HideAll()
        {
            menu.SetActive(false); howto.SetActive(false); settings.SetActive(false);
            pause.SetActive(false); cards.SetActive(false); win.SetActive(false); dead.SetActive(false);
        }

        void Show(GameObject g) { HideAll(); g.SetActive(true); }

        public void ShowMenu()
        {
            HideAll(); menu.SetActive(true);
            menuBest.text = Game.I.bestTime > 0 ? "최고 기록: " + HUD.FmtTime(Game.I.bestTime) : "첫 도전을 기다리는 중";
        }
        public void ShowPause() { Show(pause); }
        public void HideMenusForPlay() { HideAll(); }
    }
}
