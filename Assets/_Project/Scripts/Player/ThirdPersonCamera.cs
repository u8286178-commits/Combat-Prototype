using CombatPrototype.HealthSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CombatPrototype.Player
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private PlayerInputHandler input;

        [Header("Orbit")]
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private float distance = 5.5f;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float initialPitch = 18f;
        [SerializeField] private float followSmoothTime = 0.05f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private float distanceRecoverSpeed = 8f;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        private float yaw;
        private float pitch;
        private float currentDistance;
        private Vector3 smoothedPivot;
        private Vector3 pivotVelocity;
        private float shakeStrength;
        private float shakeDuration;
        private float shakeTimeLeft;

        private void Start()
        {
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                smoothedPivot = target.position + targetOffset;
            }

            if (input == null && target != null)
            {
                input = target.GetComponent<PlayerInputHandler>();
            }

            pitch = initialPitch;
            currentDistance = distance;
            SetCursorLocked(true);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                SetCursorLocked(true);
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (input != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = input.Look * mouseSensitivity;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            }

            smoothedPivot = Vector3.SmoothDamp(smoothedPivot, target.position + targetOffset, ref pivotVelocity, followSmoothTime);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rotation * Vector3.back;

            float allowedDistance = GetAllowedDistance(smoothedPivot, back);
            currentDistance = allowedDistance < currentDistance
                ? allowedDistance
                : Mathf.MoveTowards(currentDistance, allowedDistance, distanceRecoverSpeed * Time.deltaTime);

            transform.SetPositionAndRotation(smoothedPivot + back * currentDistance + GetShakeOffset(), rotation);
        }

        public void Shake(float strength, float duration)
        {
            if (strength >= shakeStrength * (shakeTimeLeft / Mathf.Max(shakeDuration, 0.0001f)))
            {
                shakeStrength = strength;
                shakeDuration = duration;
                shakeTimeLeft = duration;
            }
        }

        private Vector3 GetShakeOffset()
        {
            if (shakeTimeLeft <= 0f)
            {
                return Vector3.zero;
            }

            shakeTimeLeft -= Time.unscaledDeltaTime;
            float falloff = Mathf.Clamp01(shakeTimeLeft / shakeDuration);
            return Random.insideUnitSphere * (shakeStrength * falloff);
        }

        private float GetAllowedDistance(Vector3 pivot, Vector3 direction)
        {
            int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, direction, hitBuffer, distance, collisionMask, QueryTriggerInteraction.Ignore);
            float allowed = distance;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (hit.distance <= 0f || hit.collider.GetComponentInParent<IDamageable>() != null)
                {
                    continue;
                }

                allowed = Mathf.Min(allowed, hit.distance);
            }

            return allowed;
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
