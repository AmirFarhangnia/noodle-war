using Fusion;
using UnityEngine;

namespace NoodleWar.Online
{
    public sealed class OnlineHeatZone : NetworkBehaviour
    {
        [SerializeField] private float radius = 2.2f;
        [SerializeField] private float duration = 5f;
        [SerializeField] private float damagePerSecond = 15f;
        [Networked] private PlayerRef Owner { get; set; }
        [Networked] private TickTimer Lifetime { get; set; }
        private TickTimer nextDamage;
        private const float TickInterval = .25f;

        public void Initialize(NetworkRunner runner, PlayerRef owner)
        {
            Owner = owner;
            Lifetime = TickTimer.CreateFromSeconds(runner, duration);
            nextDamage = TickTimer.CreateFromSeconds(runner, TickInterval);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (Lifetime.Expired(Runner)) { Runner.Despawn(Object); return; }
            if (!nextDamage.ExpiredOrNotRunning(Runner)) return;
            nextDamage = TickTimer.CreateFromSeconds(Runner, TickInterval);
            foreach (var player in Runner.ActivePlayers)
            {
                var victim = OnlinePhysics.GetPlayer(Runner, player);
                if (victim == null) continue;
                Vector3 difference = victim.transform.position - transform.position;
                if (difference.y < -.5f || difference.y > 1f || new Vector2(difference.x,difference.z).sqrMagnitude > radius * radius) continue;
                victim.TakeDamage(damagePerSecond * TickInterval, true, Owner);
            }
        }
    }
}
