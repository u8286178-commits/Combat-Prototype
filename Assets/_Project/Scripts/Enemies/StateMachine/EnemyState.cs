namespace CombatPrototype.Enemies
{
    public abstract class EnemyState : IEnemyState
    {
        protected readonly EnemyController Enemy;

        protected EnemyState(EnemyController enemy)
        {
            Enemy = enemy;
        }

        public abstract string Name { get; }

        public virtual void Enter()
        {
        }

        public virtual void Tick()
        {
        }

        public virtual void Exit()
        {
        }
    }
}
