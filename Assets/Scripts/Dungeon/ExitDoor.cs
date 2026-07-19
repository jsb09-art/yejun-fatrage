using UnityEngine;

namespace YJ
{
    /// <summary>혈관 통로 — 바닥의 살점 괄약근. 보스 방 클리어 후 등장, F로 열면(확장) 다음 층으로.</summary>
    public class ExitDoor : Interactable
    {
        Transform membrane;      // 조여진 막 (열리면 확장)
        Transform ringRoot;      // 근육 링
        Light glow;
        bool opening;
        float openT, pulse;

        public override bool CanInteract => !opening;
        public override string Prompt => "F : 혈관 통로로 진입 (다음 층)";
        public override string LockedPrompt => "";

        public static ExitDoor Create(Vector3 center, Color accent)
        {
            var go = new GameObject("ExitDoor");
            go.transform.position = new Vector3(center.x, 0f, center.z);
            var d = go.AddComponent<ExitDoor>();
            d.radius = 3.2f;
            d.Build(accent);
            return d;
        }

        void Build(Color accent)
        {
            float R = 1.7f;
            var flesh = Theme.Emissive(Theme.Hex("6a0f24"), Theme.Hex("ff2b6d"), 0.7f, 0.45f);
            var fleshDark = Theme.Lit(Theme.Hex("3a0714"), 0.4f);
            var innerGlow = Theme.Emissive(accent, accent, 3.2f, 0.7f);
            var membraneMat = Theme.Emissive(Theme.Hex("8a1030"), Theme.Hex("ff5a7a"), 1.0f, 0.5f);

            // 근육 링 (살점 블롭 원형 배치)
            ringRoot = new GameObject("ring").transform;
            ringRoot.SetParent(transform, false);
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(blob.GetComponent<Collider>());
                blob.transform.SetParent(ringRoot, false);
                float rr = R + Mathf.Sin(a * 3f) * 0.12f;
                blob.transform.localPosition = new Vector3(Mathf.Cos(a) * rr, 0.35f + Mathf.Abs(Mathf.Sin(a * 2f)) * 0.15f, Mathf.Sin(a) * rr);
                float s = 0.55f + Mathf.Sin(a * 5f) * 0.12f;
                blob.transform.localScale = new Vector3(s, s * 0.8f, s);
                blob.GetComponent<MeshRenderer>().sharedMaterial = (i % 3 == 0) ? flesh : fleshDark;
            }
            // 바깥 살점 받침
            var baseRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(baseRing.GetComponent<Collider>());
            baseRing.transform.SetParent(transform, false);
            baseRing.transform.localPosition = new Vector3(0, 0.08f, 0);
            baseRing.transform.localScale = new Vector3(R * 2.3f, 0.08f, R * 2.3f);
            baseRing.GetComponent<MeshRenderer>().sharedMaterial = fleshDark;

            // 안쪽 발광 (통로 빛)
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(inner.GetComponent<Collider>());
            inner.transform.SetParent(transform, false);
            inner.transform.localPosition = new Vector3(0, 0.12f, 0);
            inner.transform.localScale = new Vector3(R * 1.5f, 0.04f, R * 1.5f);
            inner.GetComponent<MeshRenderer>().sharedMaterial = innerGlow;

            // 조여진 막 (괄약근) — 열리면 확장하며 사라짐
            membrane = new GameObject("membrane").transform;
            membrane.SetParent(transform, false);
            membrane.localPosition = new Vector3(0, 0.4f, 0);
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dome.GetComponent<Collider>());
            dome.transform.SetParent(membrane, false);
            dome.transform.localScale = new Vector3(R * 1.7f, 0.5f, R * 1.7f);
            dome.GetComponent<MeshRenderer>().sharedMaterial = membraneMat;
            // 막 위 정맥 줄
            for (int i = 0; i < 5; i++)
            {
                var v = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(v.GetComponent<Collider>());
                v.transform.SetParent(membrane, false);
                float a = i / 5f * Mathf.PI * 2f;
                v.transform.localPosition = new Vector3(Mathf.Cos(a) * R * 0.4f, 0.18f, Mathf.Sin(a) * R * 0.4f);
                v.transform.localRotation = Quaternion.Euler(90, a * Mathf.Rad2Deg, 0);
                v.transform.localScale = new Vector3(0.06f, R * 0.7f, 0.06f);
                v.GetComponent<MeshRenderer>().sharedMaterial = Theme.Emissive(Theme.Hex("ff2b6d"), Theme.Hex("ff2b6d"), 1.2f, 0.5f);
            }

            var lg = new GameObject("glow"); lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0, 1.2f, 0);
            glow = lg.AddComponent<Light>(); glow.color = accent; glow.range = 9f; glow.intensity = 2.5f;
        }

        public override void Interact()
        {
            if (opening) return;
            opening = true;
            Game.I.audioSys.Pickup();
            Game.I.hud.HidePrompt();
            Game.I.Shake(5f);
        }

        void Update()
        {
            pulse += Time.deltaTime;
            float breathe = 1f + Mathf.Sin(pulse * 2.2f) * 0.05f;
            if (ringRoot != null) ringRoot.localScale = Vector3.one * breathe;
            if (glow != null) glow.intensity = 2.2f + Mathf.Sin(pulse * 3f) * 0.8f;

            if (!opening)
            {
                if (membrane != null) membrane.localScale = Vector3.one * (0.98f + Mathf.Sin(pulse * 2.2f) * 0.05f);
                return;
            }
            openT += Time.deltaTime;
            if (membrane != null)
            {
                float s = Mathf.Lerp(1f, 0.02f, Mathf.Clamp01(openT * 1.3f));
                membrane.localScale = new Vector3(s, 1f, s);
            }
            if (openT > 0.85f)
            {
                Game.I.fx.Explosion(transform.position + Vector3.up * 0.6f, glow != null ? glow.color : Theme.Cyan, 1.4f);
                Game.I.NextFloor();
                enabled = false;
            }
        }
    }
}
