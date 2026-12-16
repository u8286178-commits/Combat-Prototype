using System;
using System.Collections;
using System.Collections.Generic;
using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Combat
{
    public class MeleeAttack : MonoBehaviour
    {
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private LayerMask hitMask = ~0;

        private readonly Collider[] overlapBuffer = new Collider[16];
        private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
        private IDamageable owner;
        private Coroutine attackRoutine;

        public bool IsAttacking => attackRoutine != null;
        public AttackData CurrentAttack { get; private set; }

        public event Action<AttackData> AttackStarted;
        public event Action<AttackData, int> AttackHitFrame;
        public event Action AttackEnded;

        private void Awake()
        {
            owner = GetComponentInParent<IDamageable>();
            if (attackOrigin == null)
            {
                attackOrigin = transform;
            }
        }

        private void OnDisable()
        {
            attackRoutine = null;
        }

        public bool TryAttack(AttackData data)
        {
            if (IsAttacking || data == null || !isActiveAndEnabled)
            {
                return false;
            }

            attackRoutine = StartCoroutine(AttackRoutine(data));
            return true;
        }

        public void Cancel()
        {
            if (attackRoutine == null)
            {
                return;
            }

            StopCoroutine(attackRoutine);
            attackRoutine = null;
            AttackEnded?.Invoke();
        }

        private IEnumerator AttackRoutine(AttackData data)
        {
            CurrentAttack = data;
            AttackStarted?.Invoke(data);

            if (data.windup > 0f)
            {
                yield return new WaitForSeconds(data.windup);
            }

            int hits = PerformHit(data);
            AttackHitFrame?.Invoke(data, hits);

            if (data.recovery > 0f)
            {
                yield return new WaitForSeconds(data.recovery);
            }

            attackRoutine = null;
            AttackEnded?.Invoke();
        }

        private int PerformHit(AttackData data)
        {
            Vector3 center = GetHitCenter(data);
            int count = Physics.OverlapSphereNonAlloc(center, data.radius, overlapBuffer, hitMask, QueryTriggerInteraction.Ignore);
            hitThisSwing.Clear();

            for (int i = 0; i < count; i++)
            {
                Collider hitCollider = overlapBuffer[i];
                IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
                if (!IsValidTarget(target) || !hitThisSwing.Add(target))
                {
                    continue;
                }

                Vector3 direction = target.transform.position - transform.position;
                direction.y = 0f;
                direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;

                target.TakeDamage(new DamageInfo(data.damage, gameObject, hitCollider.bounds.ClosestPoint(center), direction, data.knockback));
            }

            return hitThisSwing.Count;
        }

        private bool IsValidTarget(IDamageable target)
        {
            if (target == null || ReferenceEquals(target, owner) || !target.IsAlive)
            {
                return false;
            }

            return owner == null || target.Team != owner.Team;
        }

        private Vector3 GetHitCenter(AttackData data)
        {
            Transform origin = attackOrigin != null ? attackOrigin : transform;
            return origin.position + origin.forward * data.reach;
        }

        private void OnDrawGizmosSelected()
        {
            if (CurrentAttack == null)
            {
                return;
            }

            Gizmos.color = IsAttacking ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(GetHitCenter(CurrentAttack), CurrentAttack.radius);
        }
    }
}
