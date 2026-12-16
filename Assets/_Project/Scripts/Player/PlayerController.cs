using System;
using System.Collections;
using CombatPrototype.Core;
using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Player
{
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(PlayerInputHandler))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float acceleration = 30f;
        [SerializeField] private float rotationSpeed = 900f;
        [SerializeField, Range(0f, 1f)] private float airControl = 0.4f;

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 1.3f;
        [SerializeField] private float gravity = -25f;
        [SerializeField] private float groundedGraceTime = 0.12f;

        [Header("Dodge")]
        [SerializeField] private float dodgeSpeed = 14f;
        [SerializeField] private float dodgeDuration = 0.3f;
        [SerializeField] private float dodgeCooldown = 0.45f;
        [SerializeField] private float invulnerabilityDuration = 0.3f;

        [Header("Combat")]
        [SerializeField, Range(0f, 1f)] private float attackMoveMultiplier = 0.15f;
        [SerializeField] private float knockbackDamping = 10f;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform model;

        private CharacterController characterController;
        private PlayerInputHandler input;
        private PlayerCombat combat;
        private Health health;

        private Vector3 planarVelocity;
        private Vector3 knockbackVelocity;
        private Vector3 dodgeDirection;
        private float verticalVelocity;
        private float dodgeEndTime;
        private float nextDodgeTime;
        private float invulnerableUntil;
        private float lastGroundedTime = float.NegativeInfinity;

        public bool IsAlive => health.IsAlive;
        public bool IsGrounded => Time.time - lastGroundedTime <= groundedGraceTime;
        public bool IsDodging { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool CanAttack => IsAlive && !IsDodging;
        public Vector3 PlanarVelocity => planarVelocity;
        public float SprintSpeed => sprintSpeed;
        public float DodgeDuration => dodgeDuration;

        public event Action DodgeStarted;
        public event Action Jumped;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputHandler>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void OnEnable()
        {
            input.JumpPressed += TryJump;
            input.DodgePressed += TryDodge;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            input.JumpPressed -= TryJump;
            input.DodgePressed -= TryDodge;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            if (IsAlive)
            {
                if (IsDodging)
                {
                    UpdateDodge();
                }
                else
                {
                    UpdateLocomotion(deltaTime);
                }

                health.IsInvulnerable = Time.time < invulnerableUntil;
            }
            else
            {
                planarVelocity = Vector3.MoveTowards(planarVelocity, Vector3.zero, acceleration * deltaTime);
            }

            ApplyGravity(deltaTime);
            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, knockbackDamping * deltaTime);

            Vector3 velocity = planarVelocity + knockbackVelocity + Vector3.up * verticalVelocity;
            characterController.Move(velocity * deltaTime);

            if (characterController.isGrounded)
            {
                lastGroundedTime = Time.time;
            }
        }

        public Vector3 GetMoveDirection()
        {
            Vector2 moveInput = input.Move;
            if (moveInput.sqrMagnitude < 0.01f)
            {
                return Vector3.zero;
            }

            Transform reference = cameraTransform != null ? cameraTransform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(reference.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(reference.right, Vector3.up).normalized;
            return Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
        }

        public void FaceDirectionInstant(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private void UpdateLocomotion(float deltaTime)
        {
            Vector3 moveDirection = GetMoveDirection();
            bool attacking = combat != null && combat.IsAttacking;

            IsSprinting = input.SprintHeld && moveDirection.sqrMagnitude > 0.01f && !attacking;
            float speed = IsSprinting ? sprintSpeed : walkSpeed;
            if (attacking)
            {
                speed *= attackMoveMultiplier;
            }

            float currentAcceleration = IsGrounded ? acceleration : acceleration * airControl;
            planarVelocity = Vector3.MoveTowards(planarVelocity, moveDirection * speed, currentAcceleration * deltaTime);

            if (moveDirection.sqrMagnitude > 0.01f && !attacking)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * deltaTime);
            }
        }

        private void UpdateDodge()
        {
            planarVelocity = dodgeDirection * dodgeSpeed;
            if (Time.time >= dodgeEndTime)
            {
                IsDodging = false;
                planarVelocity = dodgeDirection * walkSpeed;
            }
        }

        private void ApplyGravity(float deltaTime)
        {
            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * deltaTime;
        }

        private void TryJump()
        {
            if (!IsAlive || IsDodging || !IsGrounded || (combat != null && combat.IsAttacking))
            {
                return;
            }

            verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
            lastGroundedTime = float.NegativeInfinity;
            Jumped?.Invoke();
        }

        private void TryDodge()
        {
            if (!IsAlive || IsDodging || Time.time < nextDodgeTime)
            {
                return;
            }

            combat?.CancelAttack();

            Vector3 direction = GetMoveDirection();
            if (direction.sqrMagnitude < 0.01f)
            {
                direction = -transform.forward;
            }
            else
            {
                FaceDirectionInstant(direction);
            }

            dodgeDirection = direction.normalized;
            IsDodging = true;
            IsSprinting = false;
            dodgeEndTime = Time.time + dodgeDuration;
            nextDodgeTime = dodgeEndTime + dodgeCooldown;
            invulnerableUntil = Time.time + invulnerabilityDuration;
            health.IsInvulnerable = true;
            DodgeStarted?.Invoke();
        }

        private void OnDamaged(DamageInfo info)
        {
            knockbackVelocity = info.Direction * info.Knockback;
        }

        private void OnDied()
        {
            IsDodging = false;
            IsSprinting = false;
            combat?.CancelAttack();
            input.SetGameplayEnabled(false);

            CharacterAnimator characterAnimator = GetComponent<CharacterAnimator>();
            if (model != null && (characterAnimator == null || !characterAnimator.HasAnimator))
            {
                StartCoroutine(FallOver());
            }
        }

        private IEnumerator FallOver()
        {
            Quaternion startRotation = model.localRotation;
            Quaternion endRotation = Quaternion.Euler(-90f, 0f, 0f) * startRotation;
            Vector3 startPosition = model.localPosition;
            Vector3 endPosition = new Vector3(startPosition.x, 0.4f, startPosition.z);

            for (float time = 0f; time < 1f; time += Time.deltaTime / 0.5f)
            {
                float t = Mathf.SmoothStep(0f, 1f, time);
                model.localRotation = Quaternion.Slerp(startRotation, endRotation, t);
                model.localPosition = Vector3.Lerp(startPosition, endPosition, t);
                yield return null;
            }

            model.localRotation = endRotation;
            model.localPosition = endPosition;
        }
    }
}
