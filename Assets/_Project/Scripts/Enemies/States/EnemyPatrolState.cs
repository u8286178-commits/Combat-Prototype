using UnityEngine;

namespace CombatPrototype.Enemies
{
    public class EnemyPatrolState : EnemyState
    {
        private float waitUntil;
        private bool waiting;

        public EnemyPatrolState(EnemyController enemy) : base(enemy)
        {
        }

        public override string Name => "Patrol";

        public override void Enter()
        {
            Enemy.ResumeMoving(Enemy.PatrolSpeed, 0.2f);
            waiting = false;
            Enemy.TrySetDestination(Enemy.GetNextPatrolPoint());
        }

        public override void Tick()
        {
            if (Enemy.Sensor.DetectTarget())
            {
                Enemy.StateMachine.ChangeState(Enemy.ChaseState);
                return;
            }

            if (waiting)
            {
                if (Time.time >= waitUntil)
                {
                    waiting = false;
                    Enemy.TrySetDestination(Enemy.GetNextPatrolPoint());
                }

                return;
            }

            if (Enemy.HasReachedDestination())
            {
                waiting = true;
                waitUntil = Time.time + Enemy.PatrolWaitTime;
            }
        }
    }
}
