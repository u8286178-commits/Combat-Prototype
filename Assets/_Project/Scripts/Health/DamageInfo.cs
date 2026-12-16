using UnityEngine;

namespace CombatPrototype.HealthSystem
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly GameObject Source;
        public readonly Vector3 HitPoint;
        public readonly Vector3 Direction;
        public readonly float Knockback;

        public DamageInfo(float amount, GameObject source, Vector3 hitPoint, Vector3 direction, float knockback)
        {
            Amount = amount;
            Source = source;
            HitPoint = hitPoint;
            Direction = direction;
            Knockback = knockback;
        }
    }
}
