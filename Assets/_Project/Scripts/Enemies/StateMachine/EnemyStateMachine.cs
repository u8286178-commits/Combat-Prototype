using System;

namespace CombatPrototype.Enemies
{
    public class EnemyStateMachine
    {
        public IEnemyState Current { get; private set; }

        public event Action<IEnemyState, IEnemyState> StateChanged;

        public void ChangeState(IEnemyState next)
        {
            if (next == null)
            {
                return;
            }

            IEnemyState previous = Current;
            previous?.Exit();
            Current = next;
            next.Enter();
            StateChanged?.Invoke(previous, next);
        }

        public void Tick()
        {
            Current?.Tick();
        }
    }
}
