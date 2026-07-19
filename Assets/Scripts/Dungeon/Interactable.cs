using System.Collections.Generic;
using UnityEngine;

namespace YJ
{
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public float radius = 2.6f;

        public abstract bool CanInteract { get; }
        public virtual bool Active => true;      // false면 프롬프트 대상에서 제외
        public abstract string Prompt { get; }
        public virtual string LockedPrompt => "적을 모두 처치하라";
        public abstract void Interact();

        protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        public static Interactable Nearest(Vector3 pos)
        {
            Interactable best = null; float bd = float.MaxValue;
            foreach (var it in All)
            {
                if (it == null || !it.Active) continue;
                float d = Vector3.Distance(pos, it.transform.position);
                if (d <= it.radius && d < bd) { bd = d; best = it; }
            }
            return best;
        }

        public static void ClearAll()
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] != null) Destroy(All[i].gameObject);
            All.Clear();
        }
    }
}
