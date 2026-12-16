namespace CombatPrototype.Enemies
{
    public class EnemyDeadState : EnemyState
    {
        public EnemyDeadState(EnemyController enemy) : base(enemy)
        {
        }

        public override string Name => "Dead";

        public override void Enter()
        {
            Enemy.CancelCombo();
            Enemy.StopMoving();
            Enemy.Agent.enabled = false;
            Enemy.PlayDeath();
        }
    }
}
