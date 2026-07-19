using UnityEngine;

namespace YJ
{
    /// <summary>자율 드론 — 플레이어 주위를 돌며 가장 가까운 적을 자동 사격한다.</summary>
    public class Drone : MonoBehaviour
    {
        float ang;
        float cd;

        public static Drone Create()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Drone";
            go.transform.localScale = Vector3.one * 0.5f;
            go.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(Theme.Cyan, Theme.Cyan, 2.4f, 0.6f);
            return go.AddComponent<Drone>();
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) return;
            var pl = Game.I.player;
            if (pl == null) return;
            ang += Time.deltaTime * 1.6f;
            Vector3 orbit = pl.transform.position + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 1.7f + Vector3.up * 1.5f;
            transform.position = Vector3.Lerp(transform.position, orbit, 8f * Time.deltaTime);

            cd -= Time.deltaTime;
            if (cd <= 0f)
            {
                var e = Game.I.NearestEnemy(transform.position, 18f);
                if (e != null)
                {
                    Vector3 dir = (e.T.position + Vector3.up * 0.6f - transform.position).normalized;
                    var p = Projectile.Spawn(transform.position, dir);
                    p.damage = 10f * Game.I.mods.dmgMul; p.color = Theme.Cyan; p.radius = 0.14f;
                    cd = 0.5f;
                }
            }
        }
    }
}
