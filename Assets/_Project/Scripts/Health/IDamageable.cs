using UnityEngine;

namespace CombatPrototype.HealthSystem
{
    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        Transform transform { get; }
        void TakeDamage(DamageInfo info);
    }
}
