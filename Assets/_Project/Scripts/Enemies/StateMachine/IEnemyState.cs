namespace CombatPrototype.Enemies
{
    public interface IEnemyState
    {
        string Name { get; }
        void Enter();
        void Tick();
        void Exit();
    }
}
