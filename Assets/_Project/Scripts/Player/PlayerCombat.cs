using CombatPrototype.Combat;
using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Player
{
    [RequireComponent(typeof(MeleeAttack), typeof(PlayerController), typeof(PlayerInputHandler))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Combo")]
        [SerializeField] private AttackData[] combo =
        {
            new AttackData { name = "Slash 1", animation = "Attack1", damage = 15f, reach = 1.1f, radius = 0.9f, windup = 0.18f, recovery = 0.3f, knockback = 2f },
            new AttackData { name = "Slash 2", animation = "Attack2", damage = 15f, reach = 1.1f, radius = 0.9f, windup = 0.18f, recovery = 0.3f, knockback = 2f },
            new AttackData { name = "Finisher", animation = "Attack3", damage = 30f, reach = 1.3f, radius = 1.1f, windup = 0.3f, recovery = 0.5f, knockback = 8f }
        };
        [SerializeField] private float inputBufferTime = 0.25f;
        [SerializeField] private float comboResetTime = 0.5f;

        [Header("Target Assist")]
        [SerializeField] private float assistRadius = 3.5f;
        [SerializeField, Range(0f, 180f)] private float assistHalfAngle = 70f;

        private readonly Collider[] assistBuffer = new Collider[16];
        private MeleeAttack meleeAttack;
        private PlayerController controller;
        private PlayerInputHandler input;
        private Team ownTeam;
        private int comboIndex;
        private float bufferedUntil = -1f;
        private float lastAttackEndTime = -10f;

        public bool IsAttacking => meleeAttack.IsAttacking;
        public int ComboStep => comboIndex;

        private void Awake()
        {
            meleeAttack = GetComponent<MeleeAttack>();
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputHandler>();
            ownTeam = GetComponent<Health>().Team;
        }

        private void OnEnable()
        {
            input.AttackPressed += BufferAttack;
            meleeAttack.AttackEnded += OnAttackEnded;
        }

        private void OnDisable()
        {
            input.AttackPressed -= BufferAttack;
            meleeAttack.AttackEnded -= OnAttackEnded;
        }

        private void Update()
        {
            if (Time.time > bufferedUntil || meleeAttack.IsAttacking || !controller.CanAttack || combo.Length == 0)
            {
                return;
            }

            bufferedUntil = -1f;

            if (Time.time - lastAttackEndTime > comboResetTime)
            {
                comboIndex = 0;
            }

            controller.FaceDirectionInstant(GetAttackDirection());
            if (meleeAttack.TryAttack(combo[comboIndex]))
            {
                comboIndex = (comboIndex + 1) % combo.Length;
            }
        }

        public void CancelAttack()
        {
            meleeAttack.Cancel();
            bufferedUntil = -1f;
        }

        private void BufferAttack()
        {
            bufferedUntil = Time.time + inputBufferTime;
        }

        private void OnAttackEnded()
        {
            lastAttackEndTime = Time.time;
        }

        private Vector3 GetAttackDirection()
        {
            Vector3 desired = controller.GetMoveDirection();
            if (desired.sqrMagnitude < 0.01f)
            {
                desired = transform.forward;
            }

            Transform bestTarget = null;
            float bestDistance = float.MaxValue;
            int count = Physics.OverlapSphereNonAlloc(transform.position, assistRadius, assistBuffer, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                IDamageable target = assistBuffer[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || target.Team == ownTeam)
                {
                    continue;
                }

                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                if (distance < bestDistance && Vector3.Angle(desired, toTarget) <= assistHalfAngle)
                {
                    bestDistance = distance;
                    bestTarget = target.transform;
                }
            }

            return bestTarget != null ? bestTarget.position - transform.position : desired;
        }
    }
}
