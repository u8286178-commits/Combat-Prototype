using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Enemies
{
    public class EnemyStaggerState : EnemyState
    {
        private Vector3 knockbackVelocity;
        private float endTime;
        private float enterTime;

        public EnemyStaggerState(EnemyController enemy) : base(enemy)
        {
        }

        public override string Name => "Stagger";
        public float Elapsed => Time.time - enterTime;

        public void Setup(DamageInfo info)
        {
            knockbackVelocity = info.Direction * info.Knockback;
        }

        public override void Enter()
        {
            Enemy.CancelCombo();
            Enemy.StopMoving();
            Enemy.Agent.updateRotation = false;
            enterTime = Time.time;
            endTime = Time.time + Enemy.StaggerDuration;
        }

        public override void Tick()
        {
            if (Enemy.Agent.isOnNavMesh)
            {
                Enemy.Agent.Move(knockbackVelocity * Time.deltaTime);
            }

            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, 10f * Time.deltaTime);

            if (Time.time >= endTime)
            {
                Enemy.StateMachine.ChangeState(Enemy.Sensor.HasTarget ? Enemy.ChaseState : Enemy.PatrolState);
            }
        }

        public override void Exit()
        {
            if (Enemy.Agent.enabled)
            {
                Enemy.Agent.updateRotation = true;
            }
        }
    }
}
