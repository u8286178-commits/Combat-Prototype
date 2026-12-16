using UnityEngine;

namespace CombatPrototype.Enemies
{
    public class EnemyAttackState : EnemyState
    {
        public const float EnterRangeMultiplier = 1.6f;

        private const float LeaveRangeMultiplier = 1.9f;
        private const float RepathInterval = 0.15f;
        private const float CombatSpeedMultiplier = 0.65f;
        private const float TooCloseMultiplier = 0.65f;
        private const float SurroundDistanceMultiplier = 1.25f;

        private float nextRepathTime;

        public EnemyAttackState(EnemyController enemy) : base(enemy)
        {
        }

        public override string Name => "Attack";

        public override void Enter()
        {
            Enemy.Agent.updateRotation = false;
            Enemy.ResumeMoving(Enemy.ChaseSpeed * CombatSpeedMultiplier, 0.05f);
            nextRepathTime = 0f;
        }

        public override void Tick()
        {
            EnemySensor sensor = Enemy.Sensor;
            if (!sensor.HasTarget)
            {
                if (!Enemy.Melee.IsAttacking)
                {
                    Enemy.StateMachine.ChangeState(Enemy.PatrolState);
                }

                return;
            }

            bool canSee = sensor.TrackTarget();
            if (!canSee && !Enemy.Melee.IsAttacking)
            {
                Enemy.StateMachine.ChangeState(Enemy.ChaseState);
                return;
            }

            Vector3 targetPosition = sensor.Target.transform.position;
            float distance = Enemy.DistanceToTarget();

            if (Enemy.Melee.IsAttacking)
            {
                Enemy.ApplyComboLunge(targetPosition, distance);
                return;
            }

            if (Enemy.IsInCombo)
            {
                if (Enemy.TryContinueCombo(targetPosition, distance) || Enemy.TryDisengageDodge())
                {
                    return;
                }
            }

            if (distance > Enemy.AttackRange * LeaveRangeMultiplier)
            {
                Enemy.StateMachine.ChangeState(Enemy.ChaseState);
                return;
            }

            Enemy.FaceTowards(targetPosition);

            if (Enemy.CanStartAttack && distance <= Enemy.AttackRange)
            {
                Enemy.StopMoving();
                if (Enemy.IsFacing(targetPosition))
                {
                    Enemy.StartAttack();
                }

                return;
            }

            UpdateCombatPosition(targetPosition, distance);
        }

        public override void Exit()
        {
            Enemy.EndCombo();
            if (Enemy.Agent.enabled)
            {
                Enemy.Agent.updateRotation = true;
            }
        }

        private void UpdateCombatPosition(Vector3 targetPosition, float distance)
        {
            float stoppingDistance = Enemy.CanStartAttack ? Enemy.AttackRange * 0.75f : 0.05f;
            Enemy.ResumeMoving(Enemy.ChaseSpeed * CombatSpeedMultiplier, stoppingDistance);

            if (Time.time < nextRepathTime)
            {
                return;
            }

            nextRepathTime = Time.time + RepathInterval;

            Vector3 destination;
            if (distance < Enemy.AttackRange * TooCloseMultiplier && !Enemy.CanStartAttack)
            {
                destination = EnemyCombatCoordinator.GetRetreatDestination(Enemy, Enemy.AttackRange);
            }
            else if (Enemy.CanStartAttack)
            {
                destination = targetPosition;
            }
            else
            {
                destination = EnemyCombatCoordinator.GetSurroundDestination(Enemy, Enemy.AttackRange * SurroundDistanceMultiplier);
            }

            Enemy.TrySetDestination(destination);
        }
    }
}
