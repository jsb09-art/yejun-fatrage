using UnityEngine;

namespace YJ
{
    /// <summary>재사용 3D 모델 빌더 — 위고비 강화 알약, 열쇠 등. 프리미티브 조합.</summary>
    public static class Models
    {
        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>위고비 강화 알약 — 반짝이는 2색 캡슐 + 발광 밴드.</summary>
        public static Transform Pill(Transform parent, Color a, Color b, float scale = 1f)
        {
            var root = new GameObject("Pill").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;

            var matA = Theme.Lit(a, 0.85f, 0.1f);
            var matB = Theme.Emissive(b, b, 1.4f, 0.85f);
            var shell = Theme.Emissive(Color.white, b, 0.2f, 0.9f);

            // 캡슐 본체
            var body = P(PrimitiveType.Capsule, root, Vector3.zero, new Vector3(0.42f, 0.42f, 0.42f), matA, Quaternion.Euler(0, 0, 90));
            // 반쪽 컬러 (한쪽 끝 구)
            P(PrimitiveType.Sphere, root, new Vector3(0.28f, 0, 0), new Vector3(0.44f, 0.44f, 0.44f), matB, Quaternion.identity);
            // 중앙 발광 밴드
            P(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(0.46f, 0.05f, 0.46f), shell, Quaternion.Euler(0, 0, 90));
            // 하이라이트 점
            P(PrimitiveType.Sphere, root, new Vector3(-0.15f, 0.12f, 0.14f), new Vector3(0.1f, 0.1f, 0.1f), Theme.Emissive(Color.white, Color.white, 1.2f), Quaternion.identity);
            return root;
        }

        /// <summary>황금 열쇠.</summary>
        public static Transform Key(Transform parent, float scale = 1f)
        {
            var root = new GameObject("Key").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var gold = Theme.Emissive(Theme.Hex("ffcf3a"), Theme.Hex("ffcf3a"), 1.1f, 0.85f);

            // 손잡이 링 (사각 프레임 4개)
            float r = 0.22f;
            P(PrimitiveType.Cube, root, new Vector3(0, r, 0), new Vector3(0.28f, 0.07f, 0.07f), gold, Quaternion.identity);
            P(PrimitiveType.Cube, root, new Vector3(0, -r + 0.06f, 0), new Vector3(0.28f, 0.07f, 0.07f), gold, Quaternion.identity);
            P(PrimitiveType.Cube, root, new Vector3(-0.14f, 0.13f, 0), new Vector3(0.07f, 0.28f, 0.07f), gold, Quaternion.identity);
            P(PrimitiveType.Cube, root, new Vector3(0.14f, 0.13f, 0), new Vector3(0.07f, 0.28f, 0.07f), gold, Quaternion.identity);
            // 몸통 샤프트
            P(PrimitiveType.Cylinder, root, new Vector3(0, -0.25f, 0), new Vector3(0.06f, 0.28f, 0.06f), gold, Quaternion.identity);
            // 이빨
            P(PrimitiveType.Cube, root, new Vector3(0.11f, -0.42f, 0), new Vector3(0.16f, 0.07f, 0.07f), gold, Quaternion.identity);
            P(PrimitiveType.Cube, root, new Vector3(0.09f, -0.52f, 0), new Vector3(0.12f, 0.07f, 0.07f), gold, Quaternion.identity);
            return root;
        }
    }

    /// <summary>줍는 아이템 등의 둥실 회전 애니메이션.</summary>
    public class Floater : MonoBehaviour
    {
        public float spin = 55f, bob = 0.12f, speed = 2.2f;
        Vector3 home; float t;
        void Start() { home = transform.localPosition; t = Random.value * 6f; }
        void Update()
        {
            t += Time.deltaTime;
            transform.localPosition = home + Vector3.up * Mathf.Sin(t * speed) * bob;
            transform.Rotate(0, spin * Time.deltaTime, 0, Space.Self);
        }
    }
}
