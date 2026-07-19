using UnityEngine;
using UnityEngine.UI;

namespace YJ
{
    /// <summary>메뉴/엔딩 살점 배경의 은은한 맥동 애니메이션.</summary>
    public class PulseBG : MonoBehaviour
    {
        Image img;
        RectTransform rt;
        Color baseCol;

        void Start()
        {
            img = GetComponent<Image>();
            rt = GetComponent<RectTransform>();
            if (img != null) baseCol = img.color;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 1.6f);
            if (rt != null)
            {
                float s = 1.04f + pulse * 0.04f;
                rt.localScale = new Vector3(s, s, 1f);
            }
            if (img != null)
            {
                var c = baseCol;
                c.a = baseCol.a * (0.85f + pulse * 0.25f);
                img.color = c;
            }
        }
    }
}
