using System.Collections.Generic;
using UnityEngine;

namespace NoodleWar
{
    public sealed class SpicyZone : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float radius = 2.2f;
        [SerializeField, Min(0.1f)] private float duration = 5f;
        [SerializeField, Min(0f)] private float damagePerSecond = 15f;
        private const float TickInterval = .25f;
        private readonly HashSet<CombatHealth> victims = new HashSet<CombatHealth>();
        private CombatHealth source;
        private float expiresAt;
        private float nextTick;

        public void Initialize(CombatHealth shooter)
        {
            source = shooter;
            expiresAt = Time.time + duration;
            nextTick = Time.time + TickInterval;
        }

        private void Update()
        {
            if (Time.time >= expiresAt)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.time < nextTick) return;
            nextTick += TickInterval;
            victims.Clear();
            foreach (var hit in Physics.OverlapSphere(transform.position + Vector3.up * .5f, radius + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var health = hit.GetComponentInParent<CombatHealth>();
                if (health == null || !victims.Add(health)) continue;
                Vector3 offset = health.transform.position - transform.position;
                if (offset.y < -.5f || offset.y > 1f) continue;
                if (new Vector2(offset.x, offset.z).sqrMagnitude > radius * radius) continue;
                health.TakeDamage(damagePerSecond * TickInterval, true, source);
            }
        }
    }
}
