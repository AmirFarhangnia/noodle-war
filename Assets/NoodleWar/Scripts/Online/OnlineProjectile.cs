using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace NoodleWar.Online
{
    public sealed class OnlineProjectile : NetworkBehaviour
    {
        [SerializeField, Min(.1f)] private float speed = 19f;
        [SerializeField, Min(.01f)] private float radius = .14f;
        [SerializeField, Min(.1f)] private float lifetime = 5f;
        [SerializeField, Min(.1f)] private float gravity = 2f;
        [SerializeField, Min(0f)] private float impactDamage = 20f;
        [SerializeField] private Transform packetVisual;
        [SerializeField] private NetworkObject heatPrefab;
        [SerializeField] private NetworkObject chickenPrefab;
        [Networked] private Vector3 Velocity { get; set; }
        [Networked] private PlayerRef Owner { get; set; }
        [Networked] private TickTimer Lifetime { get; set; }
        public float Radius => radius;

        [Networked] private NoodleFlavor Kind {get;set;}
        [Networked] private int FiredRound {get;set;}
        public void Initialize(NetworkRunner runner, PlayerRef shooter, Vector3 aim, NoodleFlavor flavor)
        {
            Kind=flavor;
            FiredRound=OnlinePhysics.GetPlayer(runner,shooter).RoundNumber;
            Owner = shooter;
            Velocity = NoodleBallistics.LaunchVelocity(aim - transform.position, speed, gravity);
            Lifetime = TickTimer.CreateFromSeconds(runner, lifetime);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (Lifetime.Expired(Runner)) { Runner.Despawn(Object); return; }
            float dt = Runner.DeltaTime;
            Vector3 acceleration = Vector3.down * gravity;
            Vector3 displacement = Velocity * dt + .5f * acceleration * dt * dt;
            float distance = displacement.magnitude;
            var owner = OnlinePhysics.GetPlayer(Runner, Owner);
            if(!owner || owner.Phase!=2 || owner.RoundNumber!=FiredRound){ Runner.Despawn(Object); return; }
            if (distance > 0f && OnlinePhysics.FindHit(Runner, transform.position, displacement / distance,
                    distance, radius, owner != null ? owner.transform : null, out var hit))
            {
                var defender=hit.collider.GetComponentInParent<OnlinePlayer>();
                if(defender && defender.IsAlive && defender.Shielded)
                {
                    Owner=defender.Object.InputAuthority;
                    Velocity=(owner.transform.position+Vector3.up-transform.position).normalized*Velocity.magnitude;
                    return;
                }
                ApplyImpact(Runner, Owner, hit.collider, hit.point, Kind);
                Runner.Despawn(Object);
                return;
            }
            transform.position += displacement;
            Velocity += acceleration * dt;
        }

        public override void Render()
        {
            if (packetVisual != null) packetVisual.Rotate(new Vector3(280f,115f,90f) * Time.deltaTime, Space.Self);
        }

        public void ApplyImpact(NetworkRunner runner, PlayerRef owner, Collider collider, Vector3 point, NoodleFlavor flavor)
        {
            if (flavor==NoodleFlavor.Spicy)
            {
                foreach (var id in runner.ActivePlayers)
                {
                    var target = OnlinePhysics.GetPlayer(runner, id);
                    if (target == null || id == owner) continue;
                    var capsule = target.GetComponent<CharacterController>();
                    Vector3 nearest = capsule != null && capsule.enabled ? capsule.ClosestPoint(point) : target.transform.position;
                    if ((point - nearest).sqrMagnitude <= 1.5f * 1.5f || collider.GetComponentInParent<OnlinePlayer>() == target)
                        target.TakeDamage(40f, false, owner);
                }
                return;
            }
            var victim = collider.GetComponentInParent<OnlinePlayer>();
            if(victim && victim.Object.InputAuthority!=owner && !victim.Shielded)
            {
                victim.TakeDamage(flavor==NoodleFlavor.Squid ? 20f : flavor==NoodleFlavor.Mushroom ? 40f : 30f,false,owner);
                if(flavor==NoodleFlavor.Squid && victim.IsAlive) victim.InkHit();
            }
        }
    }
}



