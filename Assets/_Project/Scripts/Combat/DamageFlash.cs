using System.Collections;
using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Combat
{
    [RequireComponent(typeof(Health))]
    public class DamageFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float duration = 0.12f;

        private Health health;
        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;
        private Coroutine routine;

        private void Awake()
        {
            health = GetComponent<Health>();
            var meshRenderers = GetComponentsInChildren<MeshRenderer>();
            var skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();
            renderers = new Renderer[meshRenderers.Length + skinnedRenderers.Length];
            meshRenderers.CopyTo(renderers, 0);
            skinnedRenderers.CopyTo(renderers, meshRenderers.Length);
            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable() => health.Damaged += OnDamaged;

        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo info)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            SetOverride(true);
            yield return new WaitForSeconds(duration);
            SetOverride(false);
            routine = null;
        }

        private void SetOverride(bool enabled)
        {
            foreach (Renderer target in renderers)
            {
                if (target == null)
                {
                    continue;
                }

                if (enabled)
                {
                    propertyBlock.Clear();
                    propertyBlock.SetColor(BaseColorId, flashColor);
                    target.SetPropertyBlock(propertyBlock);
                }
                else
                {
                    target.SetPropertyBlock(null);
                }
            }
        }
    }
}
