using UnityEngine;

namespace NoodleWar
{
    public sealed class PrototypeProjectile : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 14f;
        [SerializeField, Min(0.01f)] private float radius = 0.13f;
        [SerializeField, Min(0.1f)] private float lifetime = 5f;
        [SerializeField, Min(0.1f)] private float gravity = 2f;
        [SerializeField] private Transform packetVisual;
        [SerializeField, Min(0f)] private float impactDamage = 20f;
        [SerializeField] private SpicyZone heatZonePrefab;
        [SerializeField] private ChickenChaser chickenPrefab;
        public NoodleFlavor Flavor;
        private Transform owner;
        private Vector3 velocity;
        private void Start()
        {
            var model = Resources.Load<GameObject>("NookoArt/noodleball");
            if (!model) return;
            var ball = Instantiate(model, transform, false);
            var meshes = ball.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length == 0) return;
            foreach (var mesh in GetComponentsInChildren<MeshRenderer>())
                if (!mesh.transform.IsChildOf(ball.transform)) mesh.enabled = false;
        }
        public static event System.Action<Transform> ShieldReflected;
        private bool reflected;
        private float expiresAt;
        public float Radius => radius;

        public void Launch(Transform shooter, Vector3 aimPoint)
        {
            owner = shooter;
            velocity = NoodleBallistics.LaunchVelocity(aimPoint - transform.position, speed, gravity);
            expiresAt = Time.time + lifetime;
        }

        private void Update()
        {
            if (Time.time >= expiresAt)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;
            Vector3 acceleration = Vector3.down * gravity;
            Vector3 displacement = velocity * dt + .5f * acceleration * dt * dt;
            float distance = displacement.magnitude;
            if (distance > 0f && TryFindHit(transform.position, displacement / distance, distance, radius, owner, out RaycastHit hit))
            {
                var defender = hit.collider.GetComponentInParent<NoodleInventory>();
                if (defender && defender.GetBoostRemaining(NoodleFlavor.Mushroom) > 0 && owner && !reflected)
                {
                    NookoVfx.Play("Shield reflection", hit.point);
                    reflected = true;
                    ShieldReflected?.Invoke(defender.transform);
                    velocity = (owner.position + Vector3.up - transform.position).normalized * velocity.magnitude;
                    owner = defender.transform;
                    Flavor = NoodleFlavor.Mushroom;
                    return;
                }
                ApplyImpact(hit.collider, hit.point, owner, Flavor);
                Destroy(gameObject);
                return;
            }

            transform.position += displacement;
            velocity += acceleration * dt;
            if (packetVisual != null) packetVisual.Rotate(new Vector3(280f, 115f, 90f) * dt, Space.Self);
        }

        internal static bool TryFindHit(Vector3 origin, Vector3 direction, float distance, float radius,
            Transform owner, out RaycastHit nearest)
        {
            RaycastHit[] hits = radius > 0f
                ? Physics.SphereCastAll(origin, radius, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            nearest = default;
            float closest = float.PositiveInfinity;
            foreach (RaycastHit hit in hits)
            {
                if (owner != null && hit.collider.transform.IsChildOf(owner))
                    continue;
                if (hit.distance >= closest)
                    continue;
                closest = hit.distance;
                nearest = hit;
            }

            return nearest.collider != null;
        }

        internal void ApplyImpact(Collider hit, Vector3 point, Transform shooter, NoodleFlavor flavor)
        {
            NookoVfx.Impact(flavor, point);
            var target = hit.GetComponentInParent<PracticeTarget>();
            if (target != null)
                target.RegisterHit();

            var source = shooter != null ? shooter.GetComponent<CombatHealth>() : null;
            var health = hit.GetComponentInParent<CombatHealth>();
            if (flavor == NoodleFlavor.Mushroom || flavor == NoodleFlavor.Squid)
            {
                if (health != null && health != source)
                {
                    health.TakeDamage(ArenaRules.ShotDamage(flavor), false, source);
                    if (flavor == NoodleFlavor.Squid && health.TryGetComponent<NWPracticeArt>(out var art)) art.SplashInk();
                }
                return;
            }
            if (flavor == NoodleFlavor.Spicy)
            {
                foreach (var nearby in FindObjectsByType<CombatHealth>(FindObjectsSortMode.None))
                    {
                    var shape = nearby.GetComponent<Collider>();
                    Vector3 nearest = shape != null && shape.enabled ? shape.ClosestPoint(point) : nearby.transform.position;
                    if (nearby != source && (nearby == health || (point - nearest).sqrMagnitude <= 1.5f * 1.5f))
                        nearby.TakeDamage(ArenaRules.SpicyBlastDamage, false, source);
                }
                return;
            }
            if (health != null && health != source) health.TakeDamage(ArenaRules.ShotDamage(flavor), false, source);
        }
    }
}









