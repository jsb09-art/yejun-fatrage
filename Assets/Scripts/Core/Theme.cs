using UnityEngine;
using UnityEngine.UI;

namespace YJ
{
    /// <summary>
    /// 색상 팔레트 · 재질 팩토리 · 프리미티브 헬퍼 · 폰트 공급자.
    /// 웹 프로토타입의 네온-바이오 룩을 그대로 계승한다.
    /// </summary>
    public static class Theme
    {
        // 팔레트 (기획서와 동일 계열)
        public static readonly Color Hot     = Hex("ff2b6d");
        public static readonly Color Hot2    = Hex("ff6fa0");
        public static readonly Color Cyan    = Hex("38f0ff");
        public static readonly Color Gold    = Hex("ffcf3a");
        public static readonly Color Lime    = Hex("8dff5a");
        public static readonly Color Violet  = Hex("c46bff");
        public static readonly Color Danger  = Hex("ff4d4d");
        public static readonly Color Blood   = Hex("c8143c");
        public static readonly Color Ink     = Hex("ffeaf3");
        public static readonly Color Bg0     = Hex("0b0210");
        public static readonly Color Flesh   = Hex("3a0716");
        public static readonly Color FleshHi = Hex("6a1030");

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        // ---------------- 폰트 ----------------
        static Font _font, _title;
        public static Font UIFont
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("Fonts/Jua");   // 멋진 본문 폰트
                    if (_font == null)
                    {
                        try { _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim" }, 32); }
                        catch { _font = null; }
                    }
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _font;
            }
        }
        public static Font TitleFont
        {
            get
            {
                if (_title == null)
                {
                    _title = Resources.Load<Font>("Fonts/BlackHanSans");   // 임팩트 있는 타이틀 폰트
                    if (_title == null) _title = UIFont;
                }
                return _title;
            }
        }

        // ---------------- 재질 ----------------
        static Shader _standard;
        static Shader Standard => _standard != null ? _standard : (_standard = Shader.Find("Standard"));

        public static Material Lit(Color albedo, float smoothness = 0.2f, float metallic = 0f)
        {
            var m = new Material(Standard);
            m.color = albedo;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static Material Emissive(Color albedo, Color emission, float intensity = 2.2f, float smoothness = 0.35f)
        {
            var m = new Material(Standard);
            m.color = albedo;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emission * intensity);
            return m;
        }

        public static Material Textured(Texture2D albedo, Texture2D emis, Vector2 tiling, float emisI, float smoothness = 0.12f)
        {
            var m = new Material(Standard);
            m.mainTexture = albedo;
            m.mainTextureScale = tiling;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", 0f);
            if (emis != null)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetTexture("_EmissionMap", emis);
                m.SetTextureScale("_EmissionMap", tiling);
                m.SetColor("_EmissionColor", Color.white * emisI);
            }
            return m;
        }

        static Shader _unlit;
        static Shader UnlitShader => _unlit != null ? _unlit : (_unlit = Shader.Find("Unlit/Color"));
        public static Material Unlit(Color c)
        {
            var m = new Material(UnlitShader);
            m.color = c;
            return m;
        }

        // ---------------- 프리미티브 헬퍼 ----------------
        public static GameObject Box(Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Sphere(Transform parent, Vector3 pos, float d, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * d;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Capsule(Transform parent, Vector3 pos, float d, float h, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(d, h, d);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ---------------- uGUI 헬퍼 ----------------
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, string txt, int size, Color color,
                                 TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold,
                                 Font font = null)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font != null ? font : UIFont;
            t.text = txt;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
