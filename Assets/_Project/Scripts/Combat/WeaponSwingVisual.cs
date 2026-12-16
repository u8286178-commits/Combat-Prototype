using System.Collections;
using UnityEngine;

namespace CombatPrototype.Combat
{
    [RequireComponent(typeof(MeleeAttack))]
    public class WeaponSwingVisual : MonoBehaviour
    {
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private float windupAngle = -70f;
        [SerializeField] private float swingAngle = 80f;
        [SerializeField] private float swingDuration = 0.08f;
        [SerializeField] private bool alternateSides = true;

        private MeleeAttack meleeAttack;
        private Quaternion restRotation;
        private Coroutine routine;
        private float side = 1f;

        private void Awake()
        {
            meleeAttack = GetComponent<MeleeAttack>();
            if (weaponPivot != null)
            {
                restRotation = weaponPivot.localRotation;
            }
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
            Play(Pose(windupAngle * side), data.windup);
        }

        private void OnHitFrame(AttackData data, int hits)
        {
            Play(Pose(swingAngle * side), swingDuration);
        }

        private void OnAttackEnded()
        {
            if (alternateSides)
            {
                side = -side;
            }

            Play(restRotation, 0.12f);
        }

        private Quaternion Pose(float yaw)
        {
            return restRotation * Quaternion.Euler(0f, yaw, 0f);
        }

        private void Play(Quaternion target, float duration)
        {
            if (weaponPivot == null)
            {
                return;
            }

            if (routine != null)
            {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(RotateTo(target, duration));
        }

        private IEnumerator RotateTo(Quaternion target, float duration)
        {
            Quaternion start = weaponPivot.localRotation;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                weaponPivot.localRotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, time / duration));
                yield return null;
            }

            weaponPivot.localRotation = target;
            routine = null;
        }
    }
}
