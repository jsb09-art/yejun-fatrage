using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    /// <summary>
    /// -yjauto 인자로 실행 시에만 동작하는 헤드리스 통합 스모크 테스트.
    /// 던전 생성 → 방 진입/전투 → 보스 → 포탈 → 다음 층 → 승리 흐름을
    /// 텔레포트/강제처치로 빠르게 훑으며 예외 없이 완주하는지 검증한다.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        float step, total;
        int lastFloor = 1;

        void Update()
        {
            var g = Game.I;
            total += Time.unscaledDeltaTime;
            if (total > 90f) { Finish("TIMEOUT (진행 중 멈춤)"); return; }

            try
            {
                if (g.State == GameState.Cards) { g.AutoPickFirstCard(); return; }
                if (g.State == GameState.Ending) { Finish("WIN — 최종 보스 격파, 엔딩 도달"); return; }
                if (g.State == GameState.Dead) { Finish("DEAD — 플레이어 사망(테스트 실패 아님)"); return; }
                if (g.State != GameState.Playing) return;

                // 무적(테스트 중 사망 방지)
                if (g.player != null) g.player.hp = g.player.maxHp;

                if (g.floor != lastFloor) { lastFloor = g.floor; Debug.Log("[YJ] === " + g.floor + "층 진입 ==="); }

                step += Time.unscaledDeltaTime;
                if (step < 1.1f) return;
                step = 0f;

                KillAll(g);

                var door = g.dungeon.CurrentExitDoor();
                if (door != null)
                {
                    var pp = door.transform.position; pp.y = 0f;
                    g.player.Teleport(pp + Vector3.up * 1f);
                    door.Interact();
                    Debug.Log("[YJ] 출구 문 상호작용 (floor " + g.floor + ")");
                    return;
                }

                var r = g.dungeon.FirstUnentered();
                if (r != null)
                {
                    g.player.Teleport(r.center + Vector3.up * 1f);
                    Debug.Log("[YJ] 방 이동 -> " + r.type + " grid(" + r.grid.x + "," + r.grid.y + ")  적:" + g.enemies.Count);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[YJ] AUTOTEST 예외: " + e);
                Finish("EXCEPTION");
            }
        }

        void KillAll(Game g)
        {
            var list = new List<Enemy>(g.enemies);
            foreach (var e in list)
                if (e != null && e.IsAlive) e.TakeDamage(999999f, e.transform.position + Vector3.up * 0.5f, false);
            if (g.boss != null && g.boss.IsAlive)
                g.boss.TakeDamage(999999f, g.boss.transform.position + Vector3.up, false);
        }

        void Finish(string reason)
        {
            Debug.Log("[YJ] AUTOTEST DONE: " + reason + "  (경과 " + total.ToString("0.0") + "s, 처치 " + Game.I.kills + ")");
            enabled = false;
            Application.Quit(0);
        }
    }
}
