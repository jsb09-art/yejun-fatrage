using UnityEngine;

namespace YJ
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform T { get; }
        void TakeDamage(float amount, Vector3 hitPoint, bool crit);
        void ApplySlow(float slow, float dur);
        void ApplyPoison(float dps);
    }
}
