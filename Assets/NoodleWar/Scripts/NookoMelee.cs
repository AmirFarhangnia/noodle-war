using System;
using UnityEngine;

namespace NoodleWar
{
    public static class NookoMelee
    {
        public const float Range = 2.1f;

        public static Collider FirstHit(Vector3 origin, Vector3 direction, Transform attacker)
        {
            var hits = Physics.SphereCastAll(origin, .25f, direction.normalized, Range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
                if (hit.collider && !hit.collider.transform.IsChildOf(attacker)) return hit.collider;
            return null;
        }
    }
}
