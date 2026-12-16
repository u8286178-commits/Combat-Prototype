using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.UI
{
    public class HealthBarUI : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private RectTransform fill;
        [SerializeField] private RectTransform delayedFill;
        [SerializeField] private float delayedFillSpeed = 0.6f;
        [SerializeField] private bool billboard;
        [SerializeField] private bool hideOnDeath;

        private float delayedValue = 1f;
        private Camera mainCamera;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponentInParent<Health>();
            }

            mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.Changed += OnChanged;
                health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Changed -= OnChanged;
                health.Died -= OnDied;
            }
        }

        private void Start()
        {
            if (health != null)
            {
                delayedValue = health.Normalized;
                SetFill(fill, health.Normalized);
                SetFill(delayedFill, delayedValue);
            }
        }

        private void LateUpdate()
        {
            if (health != null && delayedFill != null)
            {
                delayedValue = Mathf.MoveTowards(delayedValue, health.Normalized, delayedFillSpeed * Time.deltaTime);
                SetFill(delayedFill, delayedValue);
            }

            if (billboard && mainCamera != null)
            {
                transform.rotation = mainCamera.transform.rotation;
            }
        }

        private void OnChanged(float current, float max)
        {
            SetFill(fill, max > 0f ? current / max : 0f);
        }

        private void OnDied()
        {
            if (hideOnDeath)
            {
                gameObject.SetActive(false);
            }
        }

        private static void SetFill(RectTransform target, float value)
        {
            if (target != null)
            {
                target.anchorMax = new Vector2(Mathf.Clamp01(value), target.anchorMax.y);
            }
        }
    }
}
