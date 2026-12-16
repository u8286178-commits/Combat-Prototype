using System.Collections;
using UnityEngine;

namespace CombatPrototype.Combat
{
    [RequireComponent(typeof(MeleeAttack))]
    public class WeaponTrail : MonoBehaviour
    {
        [SerializeField] private TrailRenderer trail;
        [Tooltip("Fraction of the windup after which the trail starts emitting.")]
        [SerializeField, Range(0f, 1f)] private float startAtWindup = 0.4f;
        [SerializeField] private float lingerAfterHit = 0.12f;

        private MeleeAttack meleeAttack;
        private Coroutine routine;

        private void Awake()
        {
            meleeAttack = GetComponent<MeleeAttack>();
            SetEmitting(false);
        }

        private void OnEnable()
        {
            meleeAttack.AttackStarted += OnAttackStarted;
            meleeAttack.AttackHitFrame += OnHitFrame;
            meleeAttack.AttackEnded += OnAttackEnded;
        }

        private void OnDisable()
        {
            meleeAttack.AttackStarted -= OnAttackStarted;
            meleeAttack.AttackHitFrame -= OnHitFrame;
            meleeAttack.AttackEnded -= OnAttackEnded;
        }

        private void OnAttackStarted(AttackData data)
        {
            Restart(EmitAfter(data.windup * startAtWindup, true));
        }

        private void OnHitFrame(AttackData data, int hits)
        {
            Restart(EmitAfter(lingerAfterHit, false));
        }

        private void OnAttackEnded()
        {
            Restart(null);
            SetEmitting(false);
        }

        private void Restart(IEnumerator next)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            if (next != null)
            {
                routine = StartCoroutine(next);
            }
        }

        private IEnumerator EmitAfter(float delay, bool emitting)
        {
            yield return new WaitForSeconds(delay);
            SetEmitting(emitting);
            routine = null;
        }

        private void SetEmitting(bool emitting)
        {
            if (trail != null)
            {
                trail.emitting = emitting;
            }
        }
    }
}
