using Fusion;
using UnityEngine;

namespace NoodleWar.Online
{
    internal static class OnlinePhysics
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[64];

        public static bool FindHit(NetworkRunner runner, Vector3 origin, Vector3 direction, float distance,
            float radius, Transform ignore, out RaycastHit nearest)
        {
            var scene = runner.GetPhysicsScene();
            if (!scene.IsValid()) scene = Physics.defaultPhysicsScene;
            int count = radius > 0f
                ? scene.SphereCast(origin, radius, direction, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : scene.Raycast(origin, direction, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            nearest = default;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.collider == null || (ignore != null && hit.collider.transform.IsChildOf(ignore)) || hit.distance >= closest) continue;
                closest = hit.distance;
                nearest = hit;
            }
            return nearest.collider != null;
        }

        public static OnlinePlayer GetPlayer(NetworkRunner runner, PlayerRef player)
        {
            return runner.TryGetPlayerObject(player, out var avatar) ? avatar.GetComponent<OnlinePlayer>() : null;
        }
    }
}
