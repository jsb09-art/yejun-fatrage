using UnityEngine;

namespace YJ
{
    /// <summary>
    /// 씬/프리팹 없이 게임 전체를 코드로 부팅한다.
    /// 어떤 씬에서 Play를 눌러도 자동으로 게임이 생성된다.
    /// </summary>
    public static class Bootstrap
    {
        static bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (started) return;
            started = true;

            var go = new GameObject("YJ_Game");
            Object.DontDestroyOnLoad(go);
            var game = go.AddComponent<Game>();
            game.Boot();
        }
    }
}
