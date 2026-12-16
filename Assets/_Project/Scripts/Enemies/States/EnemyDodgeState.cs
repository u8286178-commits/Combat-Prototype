using UnityEngine;

namespace CombatPrototype.Enemies
{
    public class EnemyDodgeState : EnemyState
    {
        private Vector3 direction;
        private float endTime;
        private float invulnerableUntil;

        public EnemyDodgeState(EnemyController enemy) : base(enemy)
        {
        }

        public override string Name => "Dodge";

        public void Setup(Vector3 dodgeDirection)
        {
            dodgeDirection.y = 0f;
            direction = dodgeDirection.normalized;
        }

        public override void Enter()
        {
            Enemy.StopMoving();
            Enemy.Agent.updateRotation = false;
            Enemy.FaceDirectionInstant(direction);
            endTime = Time.time + Enemy.DodgeDuration;
            invulnerableUntil = Time.time + Enemy.DodgeInvulnerability;
            Enemy.Health.IsInvulnerable = true;
        }

        public override void Tick()
        {
            if (Enemy.Agent.isOnNavMesh)
            {
                Enemy.Agent.Move(direction * Enemy.DodgeSpeed * Time.deltaTime);
            }

            if (Time.time >= invulnerableUntil)
            {
                Enemy.Health.IsInvulnerable = false;
            }

            if (Time.time >= endTime)
            {
                Enemy.StateMachine.ChangeState(Enemy.Sensor.HasTarget ? Enemy.AttackState : Enemy.PatrolState);
            }
        }

        public override void Exit()
        {
            Enemy.Health.IsInvulnerable = false;
            if (Enemy.Agent.enabled)
            {
                Enemy.Agent.updateRotation = true;
            }
        }
    }
}
