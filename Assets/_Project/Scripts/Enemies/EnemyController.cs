using System;
using System.Collections;
using CombatPrototype.Combat;
using CombatPrototype.Core;
using CombatPrototype.HealthSystem;
using UnityEngine;
using UnityEngine.AI;

namespace CombatPrototype.Enemies
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemySensor))]
    [RequireComponent(typeof(MeleeAttack))]
    public class EnemyController : MonoBehaviour
    {
        private const float ComboChainRangeMultiplier = 1.3f;
        private const float ComboLungeSpeed = 1.8f;

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.8f;
        [SerializeField] private float chaseSpeed = 4.2f;
        [SerializeField] private float turnSpeed = 540f;

        [Header("Patrol")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolWaitTime = 1.5f;
        [SerializeField] private float randomPatrolRadius = 6f;

        [Header("Combat")]
        [SerializeField] private AttackData[] combo =
        {
            new AttackData { name = "Slash 1", animation = "Attack1", damage = 8f, reach = 1.1f, radius = 0.9f, windup = 0.18f, recovery = 0.3f, knockback = 2f },
            new AttackData { name = "Slash 2", animation = "Attack2", damage = 8f, reach = 1.1f, radius = 0.9f, windup = 0.18f, recovery = 0.3f, knockback = 2f },
            new AttackData { name = "Finisher", animation = "Attack3", damage = 14f, reach = 1.3f, radius = 1.1f, windup = 0.3f, recovery = 0.5f, knockback = 8f }
        };
        [SerializeField, Min(1)] private int minComboHits = 2;
        [SerializeField] private float comboChainWindow = 0.35f;
        [SerializeField] private float attackRange = 1.8f;
        [SerializeField] private float attackCooldown = 1.2f;
        [SerializeField] private float attackFacingAngle = 30f;

        [Header("Dodge")]
        [SerializeField] private float dodgeSpeed = 12f;
        [SerializeField] private float dodgeDuration = 0.3f;
        [SerializeField] private float dodgeCooldown = 2f;
        [SerializeField] private float dodgeInvulnerability = 0.25f;
        [SerializeField, Range(0f, 1f)] private float dodgeChance = 0.45f;
        [SerializeField, Range(0f, 1f)] private float disengageDodgeChance = 0.35f;
        [SerializeField] private float threatRadius = 3.2f;
        [SerializeField, Range(0f, 180f)] private float threatHalfAngle = 75f;

        [Header("Pressure Escape")]
        [SerializeField] private float pressurePerSwing = 1f;
        [SerializeField] private float pressurePerHit = 1.5f;
        [SerializeField] private float pressureDecay = 1.2f;
        [SerializeField, Range(0f, 1f)] private float pressureDodgeBonus = 0.15f;
        [SerializeField, Range(0f, 1f)] private float maxDodgeChance = 0.9f;
        [SerializeField, Range(0f, 1f)] private float escapeDodgeChance = 0.25f;
        [SerializeField] private float escapeDelay = 0.15f;
        [SerializeField] private float minStaggerBeforeEscape = 0.1f;
        [SerializeField] private float pressuredThreshold = 1.5f;
        [SerializeField] private float pressuredDodgeCooldown = 0.8f;

        [Header("Hit Reaction")]
        [SerializeField] private float staggerDuration = 0.35f;

        [Header("Death")]
        [SerializeField] private Transform model;
        [SerializeField] private float destroyDelay = 3f;

        private readonly Vector3[] dodgeCandidates = new Vector3[3];
        private int patrolIndex = -1;
        private float nextAttackTime;
        private int comboStep;
        private int comboLength;
        private float lastHitEndTime;
        private float nextDodgeTime;
        private Health observedTarget;
        private MeleeAttack observedTargetMelee;
        private float pressure;
        private float escapeCheckTime = -1f;

        public NavMeshAgent Agent { get; private set; }
        public EnemySensor Sensor { get; private set; }
        public Health Health { get; private set; }
        public MeleeAttack Melee { get; private set; }
        public EnemyStateMachine StateMachine { get; private set; }

        public EnemyPatrolState PatrolState { get; private set; }
        public EnemyChaseState ChaseState { get; private set; }
        public EnemyAttackState AttackState { get; private set; }
        public EnemyDodgeState DodgeState { get; private set; }
        public EnemyStaggerState StaggerState { get; private set; }
        public EnemyDeadState DeadState { get; private set; }

        public float PatrolSpeed => patrolSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float PatrolWaitTime => patrolWaitTime;
        public float AttackRange => attackRange;
        public float StaggerDuration => staggerDuration;
        public float DodgeSpeed => dodgeSpeed;
        public float DodgeDuration => dodgeDuration;
        public float DodgeInvulnerability => dodgeInvulnerability;
        public bool IsInCombo { get; private set; }
        public float Pressure => pressure;
        public bool CanStartAttack => !IsInCombo && Time.time >= nextAttackTime && !Melee.IsAttacking && EnemyCombatCoordinator.IsAttackAvailable(this);
        public string CurrentStateName => StateMachine?.Current?.Name ?? "None";
        public Vector3 SpawnPosition { get; private set; }

        private bool CanDodge =>
            Health.IsAlive && Time.time >= nextDodgeTime && !Melee.IsAttacking && Agent.enabled && Agent.isOnNavMesh &&
            (StateMachine.Current == AttackState || StateMachine.Current == ChaseState ||
             (StateMachine.Current == StaggerState && StaggerState.Elapsed >= minStaggerBeforeEscape));

        public event Action<EnemyController> Died;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Sensor = GetComponent<EnemySensor>();
            Health = GetComponent<Health>();
            Melee = GetComponent<MeleeAttack>();

            StateMachine = new EnemyStateMachine();
            PatrolState = new EnemyPatrolState(this);
            ChaseState = new EnemyChaseState(this);
            AttackState = new EnemyAttackState(this);
            DodgeState = new EnemyDodgeState(this);
            StaggerState = new EnemyStaggerState(this);
            DeadState = new EnemyDeadState(this);

            SpawnPosition = transform.position;
        }

        private void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            Melee.AttackEnded += OnAttackEnded;
            EnemyCombatCoordinator.Register(this);
        }

        private void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
            Melee.AttackEnded -= OnAttackEnded;
            ObserveTarget(null);
            IsInCombo = false;
            EnemyCombatCoordinator.Unregister(this);
        }

        private void Start()
        {
            if (!Agent.isOnNavMesh)
            {
                Agent.Warp(transform.position);
            }

            StateMachine.ChangeState(PatrolState);
        }

        private void Update()
        {
            ObserveTarget(Sensor.Target);
            pressure = Mathf.MoveTowards(pressure, 0f, pressureDecay * Time.deltaTime);

            if (escapeCheckTime >= 0f && Time.time >= escapeCheckTime)
            {
                escapeCheckTime = -1f;
                TryEscapeDodge();
            }

            if (IsInCombo && !Melee.IsAttacking && Time.time - lastHitEndTime > comboChainWindow)
            {
                EndCombo();
            }

            StateMachine.Tick();
        }

        public float DistanceToTarget()
        {
            if (!Sensor.HasTarget)
            {
                return float.MaxValue;
            }

            Vector3 offset = Sensor.Target.transform.position - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        public bool IsTargetInAttackRange() => DistanceToTarget() <= attackRange;

        public void FaceTowards(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        public void FaceDirectionInstant(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        public bool IsFacing(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            return Vector3.Angle(transform.forward, direction) <= attackFacingAngle;
        }

        public bool StartAttack()
        {
            if (combo == null || combo.Length == 0 || IsInCombo)
            {
                return false;
            }

            if (!EnemyCombatCoordinator.TryReserveAttack(this, GetReservationTime(combo[0])))
            {
                return false;
            }

            comboStep = 0;
            comboLength = UnityEngine.Random.Range(Mathf.Clamp(minComboHits, 1, combo.Length), combo.Length + 1);
            IsInCombo = true;

            if (!PerformComboHit())
            {
                EndCombo();
                return false;
            }

            return true;
        }

        public bool TryContinueCombo(Vector3 targetPosition, float distance)
        {
            if (!IsInCombo || Melee.IsAttacking)
            {
                return false;
            }

            if (comboStep >= comboLength || distance > attackRange * ComboChainRangeMultiplier)
            {
                EndCombo();
                return false;
            }

            FaceDirectionInstant(targetPosition - transform.position);
            if (!PerformComboHit())
            {
                EndCombo();
                return false;
            }

            return true;
        }

        public void ApplyComboLunge(Vector3 targetPosition, float distance)
        {
            if (!IsInCombo || distance <= attackRange * 0.6f || !Agent.isOnNavMesh)
            {
                return;
            }

            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;
            Agent.Move(direction.normalized * ComboLungeSpeed * Time.deltaTime);
        }

        public void EndCombo()
        {
            if (!IsInCombo)
            {
                return;
            }

            IsInCombo = false;
            comboStep = 0;
            nextAttackTime = Time.time + attackCooldown;
            EnemyCombatCoordinator.ReleaseAttack(this);
        }

        public void CancelCombo()
        {
            EndCombo();
            Melee.Cancel();
        }

        public bool TryDisengageDodge()
        {
            if (!CanDodge || UnityEngine.Random.value > disengageDodgeChance || !Sensor.HasTarget)
            {
                return false;
            }

            Vector3 away = GetAwayFromTarget();
            Vector3 side = Vector3.Cross(Vector3.up, away) * RandomSign();
            dodgeCandidates[0] = away;
            dodgeCandidates[1] = (away + side).normalized;
            dodgeCandidates[2] = (away - side).normalized;
            return TryDodge();
        }

        public bool TrySetDestination(Vector3 destination)
        {
            return Agent.isOnNavMesh && Agent.SetDestination(destination);
        }

        public bool HasReachedDestination()
        {
            return Agent.isOnNavMesh && !Agent.pathPending && Agent.remainingDistance <= Agent.stoppingDistance + 0.1f;
        }

        public void ResumeMoving(float speed, float stoppingDistance)
        {
            if (!Agent.isOnNavMesh)
            {
                return;
            }

            Agent.speed = speed;
            Agent.stoppingDistance = stoppingDistance;
            Agent.isStopped = false;
        }

        public void StopMoving()
        {
            if (!Agent.isOnNavMesh)
            {
                return;
            }

            Agent.isStopped = true;
            Agent.ResetPath();
            Agent.velocity = Vector3.zero;
        }

        public Vector3 GetNextPatrolPoint()
        {
            if (patrolPoints != null && patrolPoints.Length > 0)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                if (patrolPoints[patrolIndex] != null)
                {
                    return patrolPoints[patrolIndex].position;
                }
            }

            Vector3 random = SpawnPosition + UnityEngine.Random.insideUnitSphere * randomPatrolRadius;
            return NavMesh.SamplePosition(random, out NavMeshHit hit, randomPatrolRadius, NavMesh.AllAreas) ? hit.position : SpawnPosition;
        }

        public void PlayDeath()
        {
            foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
            {
                bodyCollider.enabled = false;
            }

            StartCoroutine(DeathRoutine());
        }

        private bool PerformComboHit()
        {
            AttackData data = combo[comboStep];
            if (data == null || !Melee.TryAttack(data))
            {
                return false;
            }

            EnemyCombatCoordinator.TryReserveAttack(this, GetReservationTime(data));
            comboStep++;
            return true;
        }

        private float GetReservationTime(AttackData data)
        {
            return data.windup + data.recovery + comboChainWindow + 0.1f;
        }

        private void ObserveTarget(Health target)
        {
            if (target == observedTarget)
            {
                return;
            }

            if (observedTargetMelee != null)
            {
                observedTargetMelee.AttackStarted -= OnTargetAttackStarted;
            }

            observedTarget = target;
            observedTargetMelee = target != null ? target.GetComponent<MeleeAttack>() : null;

            if (observedTargetMelee != null)
            {
                observedTargetMelee.AttackStarted += OnTargetAttackStarted;
            }
        }

        private void OnTargetAttackStarted(AttackData data)
        {
            if (!Health.IsAlive || !Sensor.HasTarget || !IsThreatenedByTarget())
            {
                return;
            }

            float chance = Mathf.Min(maxDodgeChance, dodgeChance + pressure * pressureDodgeBonus);
            pressure += pressurePerSwing;

            if (!CanDodge || UnityEngine.Random.value > chance)
            {
                return;
            }

            SetSideDodgeCandidates();
            TryDodge();
        }

        private void TryEscapeDodge()
        {
            if (!CanDodge || !Sensor.HasTarget)
            {
                return;
            }

            float chance = Mathf.Min(maxDodgeChance, escapeDodgeChance + pressure * pressureDodgeBonus);
            if (UnityEngine.Random.value > chance)
            {
                return;
            }

            SetSideDodgeCandidates();
            TryDodge();
        }

        private bool IsThreatenedByTarget()
        {
            Transform target = Sensor.Target.transform;
            Vector3 fromTarget = transform.position - target.position;
            fromTarget.y = 0f;
            Vector3 targetForward = target.forward;
            targetForward.y = 0f;
            return fromTarget.magnitude <= threatRadius && Vector3.Angle(targetForward, fromTarget) <= threatHalfAngle;
        }

        private void SetSideDodgeCandidates()
        {
            Vector3 away = GetAwayFromTarget();
            Vector3 side = Vector3.Cross(Vector3.up, away) * RandomSign();
            dodgeCandidates[0] = (side + away * 0.5f).normalized;
            dodgeCandidates[1] = (-side + away * 0.5f).normalized;
            dodgeCandidates[2] = away;
            TryDodge();
        }

        private bool TryDodge()
        {
            float distance = dodgeSpeed * dodgeDuration * 0.8f;
            for (int i = 0; i < dodgeCandidates.Length; i++)
            {
                Vector3 direction = dodgeCandidates[i];
                if (direction.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                if (NavMesh.Raycast(transform.position, transform.position + direction * distance, out NavMeshHit _, NavMesh.AllAreas))
                {
                    continue;
                }

                EndCombo();
                DodgeState.Setup(direction);
                StateMachine.ChangeState(DodgeState);
                escapeCheckTime = -1f;
                nextDodgeTime = Time.time + dodgeDuration + (pressure >= pressuredThreshold ? pressuredDodgeCooldown : dodgeCooldown);
                return true;
            }

            return false;
        }

        private Vector3 GetAwayFromTarget()
        {
            Vector3 away = transform.position - Sensor.Target.transform.position;
            away.y = 0f;
            return away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
        }

        private static float RandomSign() => UnityEngine.Random.value < 0.5f ? -1f : 1f;

        private void OnAttackEnded()
        {
            lastHitEndTime = Time.time;
            if (!IsInCombo)
            {
                EnemyCombatCoordinator.ReleaseAttack(this);
            }
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!Health.IsAlive)
            {
                return;
            }

            Sensor.Alert();
            pressure += pressurePerHit;
            escapeCheckTime = Time.time + escapeDelay;
            StaggerState.Setup(info);
            StateMachine.ChangeState(StaggerState);
        }

        private void OnDied()
        {
            StateMachine.ChangeState(DeadState);
            Died?.Invoke(this);
        }

        private IEnumerator DeathRoutine()
        {
            CharacterAnimator characterAnimator = GetComponent<CharacterAnimator>();
            bool animated = characterAnimator != null && characterAnimator.HasAnimator;

            if (model != null && !animated)
            {
                Quaternion startRotation = model.localRotation;
                Quaternion endRotation = Quaternion.Euler(-90f, 0f, 0f) * startRotation;
                Vector3 startPosition = model.localPosition;
                Vector3 endPosition = new Vector3(startPosition.x, 0.4f, startPosition.z);

                for (float time = 0f; time < 1f; time += Time.deltaTime / 0.4f)
                {
                    float t = Mathf.SmoothStep(0f, 1f, time);
                    model.localRotation = Quaternion.Slerp(startRotation, endRotation, t);
                    model.localPosition = Vector3.Lerp(startPosition, endPosition, t);
                    yield return null;
                }
            }

            yield return new WaitForSeconds(destroyDelay);
            Destroy(gameObject);
        }
    }
}
