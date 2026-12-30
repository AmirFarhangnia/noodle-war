using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace NoodleWar.Online
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class OnlineChicken : NetworkBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float damage = 30f;
        [SerializeField] private float lifetime = 8f;
        [Networked] private PlayerRef Owner { get; set; }
        [Networked] private TickTimer Lifetime { get; set; }
        private NavMeshAgent agent;
        private TickTimer nextPath;
        private OnlinePlayer target;

        public void Initialize(NetworkRunner runner, PlayerRef shooter)
        {
            Owner = shooter;
            Lifetime = TickTimer.CreateFromSeconds(runner, lifetime);
        }

        public override void Spawned()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.enabled = HasStateAuthority;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (Lifetime.Expired(Runner) || !agent.isOnNavMesh) { Runner.Despawn(Object); return; }
            if (target == null)
            {
                float nearest = float.PositiveInfinity;
                foreach (var player in Runner.ActivePlayers)
                {
                    if (player == Owner) continue;
                    var candidate = OnlinePhysics.GetPlayer(Runner, player);
                    if (candidate == null) continue;
                    float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; target = candidate; }
                }
                if (target == null) return;
            }
            Vector3 offset = target.transform.position - transform.position;
            if (new Vector2(offset.x,offset.z).sqrMagnitude <= .85f * .85f && Mathf.Abs(offset.y) < 1f)
            {
                target.TakeDamage(damage, false, Owner);
                Runner.Despawn(Object);
                return;
            }
            if (!nextPath.ExpiredOrNotRunning(Runner)) return;
            nextPath = TickTimer.CreateFromSeconds(Runner, .2f);
            if (NavMesh.SamplePosition(target.transform.position, out var hit, 2f, agent.areaMask)) agent.SetDestination(hit.position);
        }

        public override void Render()
        {
            if (visual != null) visual.localPosition = Vector3.up * (.09f * Mathf.Abs(Mathf.Sin(Time.time * 17f)));
        }
    }
}
