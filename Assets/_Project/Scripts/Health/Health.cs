using System;
using UnityEngine;

namespace CombatPrototype.HealthSystem
{
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private Team team = Team.Enemy;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public Team Team => team;
        public bool IsAlive => Current > 0f;
        public bool IsInvulnerable { get; set; }

        public event Action<float, float> Changed;
        public event Action<DamageInfo> Damaged;
        public event Action Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || IsInvulnerable || info.Amount <= 0f)
            {
                return;
            }

            Current = Mathf.Max(0f, Current - info.Amount);
            Changed?.Invoke(Current, maxHealth);
            Damaged?.Invoke(info);

            if (Current <= 0f)
            {
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke(Current, maxHealth);
        }
    }
}
