using CombatPrototype.Combat;
using CombatPrototype.Core;
using UnityEngine;

namespace CombatPrototype.Enemies
{
    [RequireComponent(typeof(CharacterAnimator), typeof(EnemyController))]
    public class EnemyAnimationDriver : MonoBehaviour
    {
        private CharacterAnimator characterAnimator;
        private EnemyController enemy;

        private void Awake()
        {
            characterAnimator = GetComponent<CharacterAnimator>();
            enemy = GetComponent<EnemyController>();
        }

        private void Start()
        {
            enemy.Melee.AttackStarted += OnAttackStarted;
            enemy.StateMachine.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (enemy == null || enemy.Melee == null || enemy.StateMachine == null)
            {
                return;
            }

            enemy.Melee.AttackStarted -= OnAttackStarted;
            enemy.StateMachine.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            if (enemy.Agent.enabled)
            {
                characterAnimator.SetSpeed(enemy.Agent.velocity.magnitude / enemy.ChaseSpeed);
            }
        }

        private void OnAttackStarted(AttackData data) => characterAnimator.Play(data.animation, data.windup + data.recovery);

        private void OnStateChanged(IEnemyState previous, IEnemyState next)
        {
            if (next == enemy.StaggerState)
            {
                characterAnimator.Play(CharacterAnimator.Hit, enemy.StaggerDuration + 0.25f);
            }
            else if (next == enemy.DodgeState)
            {
                characterAnimator.Play(CharacterAnimator.Dodge, enemy.DodgeDuration + 0.2f);
            }
            else if (next == enemy.DeadState)
            {
                characterAnimator.Play(CharacterAnimator.Death);
            }
            else if (previous == enemy.StaggerState)
            {
                characterAnimator.Play(CharacterAnimator.Locomotion);
            }
        }
    }
}
