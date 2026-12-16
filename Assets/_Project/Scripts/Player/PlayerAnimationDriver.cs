using CombatPrototype.Combat;
using CombatPrototype.Core;
using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Player
{
    [RequireComponent(typeof(CharacterAnimator), typeof(PlayerController), typeof(MeleeAttack))]
    public class PlayerAnimationDriver : MonoBehaviour
    {
        private CharacterAnimator characterAnimator;
        private PlayerController controller;
        private MeleeAttack meleeAttack;
        private Health health;

        private void Awake()
        {
            characterAnimator = GetComponent<CharacterAnimator>();
            controller = GetComponent<PlayerController>();
            meleeAttack = GetComponent<MeleeAttack>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            meleeAttack.AttackStarted += OnAttackStarted;
            controller.DodgeStarted += OnDodgeStarted;
            controller.Jumped += OnJumped;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            meleeAttack.AttackStarted -= OnAttackStarted;
            controller.DodgeStarted -= OnDodgeStarted;
            controller.Jumped -= OnJumped;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void Update()
        {
            if (health.IsAlive)
            {
                characterAnimator.SetSpeed(controller.PlanarVelocity.magnitude / controller.SprintSpeed);
            }
        }

        private void OnAttackStarted(AttackData data) => characterAnimator.Play(data.animation, data.windup + data.recovery);

        private void OnDodgeStarted() => characterAnimator.Play(CharacterAnimator.Dodge, controller.DodgeDuration + 0.2f);

        private void OnJumped() => characterAnimator.Play(CharacterAnimator.Jump);

        private void OnDamaged(DamageInfo info)
        {
            if (health.IsAlive && !meleeAttack.IsAttacking && !controller.IsDodging)
            {
                characterAnimator.Play(CharacterAnimator.Hit, 0.4f);
            }
        }

        private void OnDied() => characterAnimator.Play(CharacterAnimator.Death);
    }
}
