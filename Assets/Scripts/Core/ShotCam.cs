using UnityEngine;

namespace YJ
{
    /// <summary>스크린샷 자동 촬영(개발용). 로딩 히칭에 견고하도록 프레임 기반으로 대기.</summary>
    public class ShotCam : MonoBehaviour
    {
        bool moved, shopMode;
        int frames;
        string dir;

        void Start()
        {
            dir = ParseArg("-yjshotdir", Application.persistentDataPath);
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-yjshop") shopMode = true;
        }

        void Update()
        {
            var g = Game.I;

            if (!moved)
            {
                Room r = shopMode ? g.dungeon.RoomOfType(RoomType.Shop) : g.dungeon.FirstUnentered();
                if (r != null)
                    g.player.Teleport(r.center + (shopMode ? new Vector3(0, 1f, -3f) : Vector3.up));
                moved = true;
                return;
            }

            frames++;

            // 적 방향 응시
            if (!shopMode && g.enemies.Count > 0)
            {
                var e = g.enemies[0];
                if (e != null) g.player.transform.rotation = Quaternion.LookRotation(
                    new Vector3(e.transform.position.x - g.player.transform.position.x, 0,
                                e.transform.position.z - g.player.transform.position.z));
            }

            if (frames == 40) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "yj_gameplay.png"), 1);
            if (frames == 70) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "yj_gameplay2.png"), 1);
            if (frames > 100) { Debug.Log("[YJ] SCREENSHOT DONE -> " + dir); Application.Quit(0); enabled = false; }
        }

        static string ParseArg(string key, string def)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == key) return a[i + 1];
            return def;
        }
    }
}
