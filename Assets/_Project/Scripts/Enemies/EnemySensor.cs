using CombatPrototype.HealthSystem;
using UnityEngine;

namespace CombatPrototype.Enemies
{
    public class EnemySensor : MonoBehaviour
    {
        [SerializeField] private Health target;

        [Header("Vision")]
        [SerializeField] private float viewRadius = 10f;
        [SerializeField, Range(0f, 360f)] private float viewAngle = 110f;
        [SerializeField] private float proximityRadius = 2.5f;
        [SerializeField] private float loseRadius = 16f;
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float targetHeight = 1.2f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        [Header("Memory")]
        [SerializeField] private float memoryTime = 3f;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        private float lastSeenTime = float.NegativeInfinity;

        public Health Target => target;
        public bool HasTarget => target != null && target.IsAlive;
        public bool RemembersTarget => Time.time - lastSeenTime <= memoryTime;
        public Vector3 LastKnownPosition { get; private set; }

        private void Start()
        {
            if (target == null)
            {
                target = FindPlayerTarget();
            }
        }

        public bool DetectTarget()
        {
            return Sense(viewRadius, true);
        }

        public bool TrackTarget()
        {
            return Sense(loseRadius, false);
        }

        public void Alert()
        {
            if (!HasTarget)
            {
                return;
            }

            lastSeenTime = Time.time;
            LastKnownPosition = target.transform.position;
        }

        private bool Sense(float radius, bool useViewCone)
        {
            if (!HasTarget)
            {
                return false;
            }

            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance > radius)
            {
                return false;
            }

            bool insideCone = !useViewCone || distance <= proximityRadius || Vector3.Angle(transform.forward, toTarget) <= viewAngle * 0.5f;
            if (!insideCone || !HasLineOfSight())
            {
                return false;
            }

            lastSeenTime = Time.time;
            LastKnownPosition = target.transform.position;
            return true;
        }

        private bool HasLineOfSight()
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPoint = target.transform.position + Vector3.up * targetHeight;
            Vector3 direction = targetPoint - eye;
            float distance = direction.magnitude;

            int count = Physics.RaycastNonAlloc(eye, direction / distance, hitBuffer, distance, obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hitBuffer[i].collider.GetComponentInParent<IDamageable>() == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static Health FindPlayerTarget()
        {
            foreach (Health candidate in FindObjectsByType<Health>(FindObjectsSortMode.None))
            {
                if (candidate.Team == Team.Player)
                {
                    return candidate;
                }
            }

            return null;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            Gizmos.color = new Color(1f, 0.9f, 0f, 0.8f);
            Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
            Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
            Gizmos.DrawLine(origin, origin + left * viewRadius);
            Gizmos.DrawLine(origin, origin + right * viewRadius);
            Gizmos.DrawWireSphere(origin, viewRadius);
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.8f);
            Gizmos.DrawWireSphere(origin, proximityRadius);
            Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            Gizmos.DrawWireSphere(origin, loseRadius);
        }
    }
}
