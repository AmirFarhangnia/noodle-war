using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace NoodleWar.UnityOnline
{
    public sealed class UgsProjectile : NetworkBehaviour
    {
        [SerializeField] private Transform packetVisual;
        private readonly NetworkVariable<int> flavor = new NetworkVariable<int>();
        private readonly NetworkVariable<ulong> source = new NetworkVariable<ulong>();
        private readonly NetworkVariable<int> firedRound = new NetworkVariable<int>();
        private Vector3 velocity;
        private double lifeEnd;
        private int shownFlavor = -1;
        private Transform ballVisual;
        private static readonly RaycastHit[] Hits = new RaycastHit[64];
        private const float Gravity = 2f;
        private const float Radius = .14f;

        private void Awake()
        {
            if (!packetVisual) return;
            foreach (var renderer in packetVisual.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Noodle Ball";
            ball.transform.SetParent(packetVisual, false);
            ball.transform.localPosition = Vector3.zero;
            ball.transform.localRotation = Quaternion.identity;
            ball.transform.localScale = Vector3.one * .42f;
            var collider = ball.GetComponent<Collider>();
            if (collider) Destroy(collider);
            ballVisual = ball.transform;
        }

        public void InitializeServer(ulong owner, NoodleFlavor kind, Vector3 direction, int round)
        {
            if (!IsServer) return;
            source.Value = owner;
            flavor.Value = (int)kind;
            firedRound.Value = round;
            float speed = kind == NoodleFlavor.Beef ? 37.5f : 23.75f;
            velocity = NoodleBallistics.LaunchVelocity(direction * 80f, speed, Gravity);
            lifeEnd = NetworkManager.ServerTime.Time + 5;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (ballVisual) ballVisual.Rotate(new Vector3(280f, 115f, 90f) * Time.deltaTime, Space.Self);
            if (shownFlavor == flavor.Value) return;
            shownFlavor = flavor.Value;
            if (ballVisual)
            {
                var renderer = ballVisual.GetComponent<Renderer>();
                var colors = new[] { new Color(.86f,.24f,.12f), new Color(.33f,.72f,.24f),
                    new Color(.76f,.48f,.25f), new Color(.93f,.59f,.16f), new Color(.47f,.36f,.72f) };
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", colors[Mathf.Clamp(flavor.Value, 0, colors.Length - 1)]);
                block.SetColor("_Color", colors[Mathf.Clamp(flavor.Value, 0, colors.Length - 1)]);
                renderer.SetPropertyBlock(block);
            }
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            var match = UgsMatch.Instance;
            if (match == null || match.Phase.Value != 2 || match.Round.Value != firedRound.Value ||
                NetworkManager.ServerTime.Time >= lifeEnd)
            {
                NetworkObject.Despawn();
                return;
            }
            var owner = match.Players().FirstOrDefault(p => p.OwnerClientId == source.Value);
            if (owner == null) { NetworkObject.Despawn(); return; }
            float dt = Time.fixedDeltaTime;
            Vector3 acceleration = Vector3.down * Gravity;
            Vector3 step = velocity * dt + .5f * acceleration * dt * dt;
            float length = step.magnitude;
            if (length > 0 && FindHit(transform.position, step / length, length, owner.transform, out var hit))
            {
                var target = hit.collider.GetComponentInParent<UgsPlayer>();
                if (target != null && target.Alive && target.Shielded)
                {
                    ReflectFxRpc(hit.point);
                    source.Value = target.OwnerClientId;
                    flavor.Value = (int)NoodleFlavor.Mushroom;
                    velocity = (owner.transform.position + Vector3.up - transform.position).normalized * velocity.magnitude;
                    transform.position += velocity.normalized * .25f;
                    return;
                }
                Impact(hit.collider, hit.point);
                ImpactFxRpc(flavor.Value, hit.point);
                NetworkObject.Despawn();
                return;
            }
            transform.position += step;
            velocity += acceleration * dt;
        }

        private static bool FindHit(Vector3 origin, Vector3 direction, float distance, Transform ignore, out RaycastHit closest)
        {
            int count = Physics.SphereCastNonAlloc(origin, Radius, direction, Hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            closest = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.collider == null || hit.distance >= best ||
                    (ignore != null && hit.collider.transform.IsChildOf(ignore))) continue;
                best = hit.distance;
                closest = hit;
            }
            return closest.collider != null;
        }

        private void Impact(Collider collider, Vector3 point)
        {
            var kind = (NoodleFlavor)flavor.Value;
            if (kind == NoodleFlavor.Spicy)
            {
                foreach (var player in UgsMatch.Instance.Players())
                {
                    if (player.OwnerClientId == source.Value) continue;
                    var capsule = player.GetComponent<CharacterController>();
                    var near = capsule != null && capsule.enabled ? capsule.ClosestPoint(point) : player.transform.position;
                    if ((point - near).sqrMagnitude <= 1.5f * 1.5f || collider.GetComponentInParent<UgsPlayer>() == player)
                        player.TakeDamageServer(ArenaRules.SpicyBlastDamage, source.Value);
                }
                return;
            }
            var victim = collider.GetComponentInParent<UgsPlayer>();
            if (victim == null || victim.OwnerClientId == source.Value) return;
            int damage = ArenaRules.ShotDamage(kind);
            victim.TakeDamageServer(damage, source.Value);
            if (kind == NoodleFlavor.Squid && victim.Alive) victim.InkHitServer();
        }

        [Rpc(SendTo.Everyone)]
        private void ImpactFxRpc(int flavorId, Vector3 point)
        {
            NookoVfx.Impact((NoodleFlavor)flavorId, point);
        }

        [Rpc(SendTo.Everyone)]
        private void ReflectFxRpc(Vector3 point)
        {
            NookoVfx.Play("Shield reflection", point);
        }
    }
}

