using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace YJ
{
    public class Cinematic : MonoBehaviour
    {
        Transform canvas;
        GameObject rootGo;
        RawImage screen;
        Text caption, skipHint;
        VideoPlayer vp;
        RenderTexture rt;
        Action onDone;
        bool running;
        float fallbackT;
        bool useFallback;

        public void Setup(Transform canvasT) { canvas = canvasT; }

        public void PlayIntro(Action done)
        {
            onDone = done;
            running = true;
            fallbackT = 0f;

            var rtf = Theme.Rect(canvas, "Cinematic");
            Theme.Stretch(rtf);
            rootGo = rtf.gameObject;
            var bg = rootGo.AddComponent<Image>();
            bg.color = Color.black;

            screen = new GameObject("video", typeof(RectTransform)).AddComponent<RawImage>();
            screen.transform.SetParent(rtf, false);
            Theme.Stretch(screen.rectTransform);
            screen.color = Color.white;

            caption = Theme.Label(rtf, "cap", "당신은 미니화되고 있다...", 24, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            Theme.Anchor(caption.rectTransform, new Vector2(0.1f, 0.08f), new Vector2(0.9f, 0.2f), Vector2.zero, Vector2.zero);
            skipHint = Theme.Label(rtf, "skip", "아무 키나 눌러 건너뛰기", 14, new Color(1, 1, 1, 0.6f), TextAnchor.LowerRight, FontStyle.Normal);
            Theme.Anchor(skipHint.rectTransform, new Vector2(0.5f, 0.02f), new Vector2(0.98f, 0.06f), Vector2.zero, Vector2.zero);

            string path = Path.Combine(Application.streamingAssetsPath, "intro.mp4");
            // WebGL은 streamingAssetsPath가 URL이라 File.Exists가 동작하지 않음 → URL로 직접 재생 시도
            bool webgl = Application.platform == RuntimePlatform.WebGLPlayer;
            if (webgl || File.Exists(path))
            {
                rt = new RenderTexture(1280, 720, 0);
                screen.texture = rt;
                vp = rootGo.AddComponent<VideoPlayer>();
                vp.source = VideoSource.Url;
                vp.url = path;
                vp.renderMode = VideoRenderMode.RenderTexture;
                vp.targetTexture = rt;
                vp.isLooping = false;
                vp.playOnAwake = false;
                vp.audioOutputMode = VideoAudioOutputMode.None; // 음악은 테마곡 사용
                vp.errorReceived += (s, msg) => { useFallback = true; };
                vp.loopPointReached += (s) => Finish();
                vp.prepareCompleted += (s) => { s.Play(); };
                vp.Prepare();
            }
            else useFallback = true;

            Game.I.audioSys.SetMusic(MusicMode.Menu);
        }

        void Update()
        {
            if (!running) return;

            if (Input.anyKeyDown) { Finish(); return; }

            if (useFallback)
            {
                fallbackT += Time.unscaledDeltaTime;
                float p = fallbackT / 8f;
                if (screen != null) screen.color = Color.Lerp(Theme.Blood, Theme.Bg0, Mathf.PingPong(fallbackT, 1f));
                caption.text = p < 0.35f ? "당신은 미니화되고 있다..."
                             : p < 0.7f ? "식도를 타고... 혈류 속으로!"
                             : "예준이의 몸속에 온 걸 환영한다, 전사여.";
                if (fallbackT >= 8f) Finish();
                return;
            }

            if (vp != null && vp.isPlaying && vp.length > 0)
            {
                double p = vp.time / vp.length;
                caption.text = p < 0.35 ? "당신은 미니화되고 있다..."
                             : p < 0.7 ? "식도를 타고... 혈류 속으로!"
                             : "예준이의 몸속에 온 걸 환영한다, 전사여.";
            }
        }

        void Finish()
        {
            if (!running) return;
            running = false;
            if (vp != null) vp.Stop();
            if (rootGo != null) Destroy(rootGo);
            if (rt != null) { rt.Release(); rt = null; }
            var cb = onDone; onDone = null;
            cb?.Invoke();
        }
    }
}
