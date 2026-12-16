using CombatPrototype.Combat;
using CombatPrototype.Core;
using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Player
{
    public class PlayerCombatFeedback : MonoBehaviour
    {
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private Health health;
        [SerializeField] private ThirdPersonCamera cameraRig;
        [SerializeField] private HitStop hitStop;

        [Header("Landing a hit")]
        [SerializeField] private float hitStopDuration = 0.06f;
        [SerializeField] private float hitShake = 0.12f;
        [SerializeField] private float heavyHitMultiplier = 1.8f;
        [SerializeField] private float heavyDamageThreshold = 25f;

        [Header("Taking damage")]
        [SerializeField] private float damagedShake = 0.25f;

        private void Awake()
        {
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (health == null)
            {
                health = GetComponent<Health>();
            }
        }

        private void OnEnable()
        {
            meleeAttack.AttackHitFrame += OnAttackHitFrame;
            health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            meleeAttack.AttackHitFrame -= OnAttackHitFrame;
            health.Damaged -= OnDamaged;
        }

        private void OnAttackHitFrame(AttackData data, int hits)
        {
            if (hits == 0)
            {
                return;
            }

            float multiplier = data.damage >= heavyDamageThreshold ? heavyHitMultiplier : 1f;
            hitStop?.Trigger(hitStopDuration * multiplier);
            cameraRig?.Shake(hitShake * multiplier, 0.15f);
        }

        private void OnDamaged(DamageInfo info)
        {
            cameraRig?.Shake(damagedShake, 0.25f);
        }
    }
}
