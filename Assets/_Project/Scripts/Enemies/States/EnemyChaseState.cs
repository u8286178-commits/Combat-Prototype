using UnityEngine;

namespace CombatPrototype.Enemies
{
    public class EnemyChaseState : EnemyState
    {
        private const float RepathInterval = 0.2f;
        private float nextRepathTime;

        public EnemyChaseState(EnemyController enemy) : base(enemy)
        {
        }

        public override string Name => "Chase";

        public override void Enter()
        {
            Enemy.ResumeMoving(Enemy.ChaseSpeed, Enemy.AttackRange * 0.8f);
            nextRepathTime = 0f;
        }

        public override void Tick()
        {
            EnemySensor sensor = Enemy.Sensor;
            if (!sensor.HasTarget)
            {
                Enemy.StateMachine.ChangeState(Enemy.PatrolState);
                return;
            }

            bool canSee = sensor.TrackTarget();
            if (!canSee && !sensor.RemembersTarget)
            {
                Enemy.StateMachine.ChangeState(Enemy.PatrolState);
                return;
            }

            if (canSee && Enemy.DistanceToTarget() <= Enemy.AttackRange * EnemyAttackState.EnterRangeMultiplier)
            {
                Enemy.StateMachine.ChangeState(Enemy.AttackState);
                return;
            }

            if (Time.time >= nextRepathTime)
            {
                nextRepathTime = Time.time + RepathInterval;
                Enemy.TrySetDestination(canSee ? sensor.Target.transform.position : sensor.LastKnownPosition);
            }
        }
    }
}
