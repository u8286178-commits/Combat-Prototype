using System.Collections.Generic;
using UnityEngine;

namespace CombatPrototype.Core
{
    public class CharacterAnimator : MonoBehaviour
    {
        public const string Locomotion = "Locomotion";
        public const string Dodge = "Dodge";
        public const string Jump = "Jump";
        public const string Hit = "Hit";
        public const string Death = "Death";

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int ActionSpeedId = Animator.StringToHash("ActionSpeed");

        [SerializeField] private Animator animator;
        [SerializeField] private float crossFadeDuration = 0.08f;
        [SerializeField] private float speedDampTime = 0.08f;

        private readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();

        public bool HasAnimator => animator != null && animator.runtimeAnimatorController != null;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (!HasAnimator)
            {
                return;
            }

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                clipLengths[clip.name] = clip.length;
            }
        }

        public void SetSpeed(float normalizedSpeed)
        {
            if (HasAnimator)
            {
                animator.SetFloat(SpeedId, normalizedSpeed, speedDampTime, Time.deltaTime);
            }
        }

        public void Play(string state, float targetDuration = -1f)
        {
            if (!HasAnimator || string.IsNullOrEmpty(state) || !animator.HasState(0, Animator.StringToHash(state)))
            {
                return;
            }

            float speed = 1f;
            if (targetDuration > 0f && clipLengths.TryGetValue(state, out float length) && length > 0f)
            {
                speed = length / targetDuration;
            }

            animator.SetFloat(ActionSpeedId, speed);
            animator.CrossFadeInFixedTime(state, crossFadeDuration, 0, 0f);
        }
    }
}
