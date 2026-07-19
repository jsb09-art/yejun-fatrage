using UnityEngine;

namespace YJ
{
    [RequireComponent(typeof(Camera))]
    public class BloomEffect : MonoBehaviour
    {
        public float threshold = 0.65f;
        public float intensity = 1.35f;
        public float blur = 2.4f;
        public int iterations = 3;

        Material mat;
        bool ok;

        void OnEnable()
        {
            var sh = Shader.Find("Hidden/YJBloom");
            if (sh != null && sh.isSupported)
            {
                mat = new Material(sh);
                mat.hideFlags = HideFlags.HideAndDontSave;
                ok = true;
            }
            else ok = false;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!ok || mat == null) { Graphics.Blit(src, dst); return; }
            int w = Mathf.Max(1, src.width / 2), h = Mathf.Max(1, src.height / 2);
            var pre = RenderTexture.GetTemporary(w, h, 0, src.format);
            mat.SetFloat("_Threshold", threshold);
            Graphics.Blit(src, pre, mat, 0);

            mat.SetFloat("_BlurSize", blur);
            for (int i = 0; i < iterations; i++)
            {
                var tmp = RenderTexture.GetTemporary(w, h, 0, src.format);
                mat.SetVector("_Dir", new Vector4(1, 0, 0, 0));
                Graphics.Blit(pre, tmp, mat, 1);
                mat.SetVector("_Dir", new Vector4(0, 1, 0, 0));
                Graphics.Blit(tmp, pre, mat, 1);
                RenderTexture.ReleaseTemporary(tmp);
            }

            mat.SetTexture("_BloomTex", pre);
            mat.SetFloat("_Intensity", intensity);
            Graphics.Blit(src, dst, mat, 2);
            RenderTexture.ReleaseTemporary(pre);
        }
    }
}
