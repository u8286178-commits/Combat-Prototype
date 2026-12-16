using System.Collections.Generic;
using CombatPrototype.HealthSystem;
using UnityEngine;
using UnityEngine.AI;

namespace CombatPrototype.Enemies
{
    internal static class EnemyCombatCoordinator
    {
        private const float CoordinationRadius = 8f;
        private const float DestinationSampleRadius = 3f;
        private const float OrbitDegreesPerSecond = 25f;

        private static readonly List<EnemyController> Enemies = new List<EnemyController>();
        private static EnemyController attackOwner;
        private static Health attackTarget;
        private static float attackReservationEnd;

        public static void Register(EnemyController enemy)
        {
            if (!Enemies.Contains(enemy))
            {
                Enemies.Add(enemy);
            }
        }

        public static void Unregister(EnemyController enemy)
        {
            Enemies.Remove(enemy);
            ReleaseAttack(enemy);

            if (Enemies.Count == 0)
            {
                attackOwner = null;
                attackTarget = null;
                attackReservationEnd = 0f;
            }
        }

        public static bool IsAttackAvailable(EnemyController enemy)
        {
            if (attackOwner == null || attackOwner == enemy)
            {
                return true;
            }

            return !IsReservationActive() || attackTarget != enemy.Sensor.Target;
        }

        public static bool TryReserveAttack(EnemyController enemy, float duration)
        {
            if (!IsAttackAvailable(enemy))
            {
                return false;
            }

            attackOwner = enemy;
            attackTarget = enemy.Sensor.Target;
            attackReservationEnd = Time.time + Mathf.Max(0.1f, duration);
            return true;
        }

        public static void ReleaseAttack(EnemyController enemy)
        {
            if (attackOwner != enemy)
            {
                return;
            }

            attackOwner = null;
            attackTarget = null;
            attackReservationEnd = 0f;
        }

        public static Vector3 GetSurroundDestination(EnemyController enemy, float distance)
        {
            Health target = enemy.Sensor.Target;
            if (target == null)
            {
                return enemy.transform.position;
            }

            int count = 0;
            int slot = 0;
            float coordinationRadiusSqr = CoordinationRadius * CoordinationRadius;

            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyController candidate = Enemies[i];
                if (candidate == null || !candidate.Health.IsAlive || candidate.Sensor.Target != target)
                {
                    continue;
                }

                Vector3 offset = candidate.transform.position - target.transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude > coordinationRadiusSqr)
                {
                    continue;
                }

                if (candidate == enemy)
                {
                    slot = count;
                }

                count++;
            }

            if (count == 0)
            {
                return enemy.transform.position;
            }

            Vector3 referenceForward = target.transform.forward;
            referenceForward.y = 0f;
            if (referenceForward.sqrMagnitude < 0.0001f)
            {
                referenceForward = Vector3.forward;
            }

            float slotAngle = 360f * slot / count;
            float orbitAngle = Time.time * OrbitDegreesPerSecond;
            Vector3 direction = Quaternion.AngleAxis(slotAngle + orbitAngle, Vector3.up) * referenceForward.normalized;
            Vector3 destination = target.transform.position + direction * distance;
            return ProjectToNavMesh(destination, enemy.transform.position);
        }

        public static Vector3 GetRetreatDestination(EnemyController enemy, float distance)
        {
            Health target = enemy.Sensor.Target;
            if (target == null)
            {
                return enemy.transform.position;
            }

            Vector3 awayFromTarget = enemy.transform.position - target.transform.position;
            awayFromTarget.y = 0f;
            if (awayFromTarget.sqrMagnitude < 0.0001f)
            {
                awayFromTarget = -target.transform.forward;
                awayFromTarget.y = 0f;
            }

            Vector3 destination = target.transform.position + awayFromTarget.normalized * distance;
            return ProjectToNavMesh(destination, enemy.transform.position);
        }

        private static bool IsReservationActive()
        {
            if (attackOwner == null || attackOwner.Health == null || !attackOwner.Health.IsAlive)
            {
                return false;
            }

            return attackOwner.Melee.IsAttacking || Time.time <= attackReservationEnd;
        }

        private static Vector3 ProjectToNavMesh(Vector3 destination, Vector3 fallback)
        {
            return NavMesh.SamplePosition(destination, out NavMeshHit hit, DestinationSampleRadius, NavMesh.AllAreas)
                ? hit.position
                : fallback;
        }
    }
}
