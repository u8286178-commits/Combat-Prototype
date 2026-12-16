using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Combat
{
    [RequireComponent(typeof(Health))]
    public class HitEffectSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject hitEffectPrefab;
        [SerializeField] private float maxLifetime = 2f;

        private Health health;

        private void Awake() => health = GetComponent<Health>();

        private void OnEnable() => health.Damaged += OnDamaged;

        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo info)
        {
            if (hitEffectPrefab == null)
            {
                return;
            }

            Vector3 facing = info.Direction.sqrMagnitude > 0.0001f ? -info.Direction : Vector3.up;
            GameObject effect = Instantiate(hitEffectPrefab, info.HitPoint, Quaternion.LookRotation(facing));
            Destroy(effect, maxLifetime);
        }
    }
}
