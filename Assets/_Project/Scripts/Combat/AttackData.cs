using System;
using UnityEngine;

namespace CombatPrototype.Combat
{
    [Serializable]
    public class AttackData
    {
        public string name = "Attack";
        [Tooltip("Animator state played for this attack (clip is time-scaled to windup + recovery).")]
        public string animation = "Attack1";
        [Min(0f)] public float damage = 20f;
        [Tooltip("Distance from the attack origin to the hit sphere center.")]
        [Min(0f)] public float reach = 1.2f;
        [Min(0.05f)] public float radius = 0.9f;
        [Tooltip("Delay before the hit is applied (telegraph).")]
        [Min(0f)] public float windup = 0.2f;
        [Tooltip("Time after the hit before another action is allowed.")]
        [Min(0f)] public float recovery = 0.3f;
        [Min(0f)] public float knockback = 4f;
    }
}
