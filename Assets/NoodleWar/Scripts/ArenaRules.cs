using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace NoodleWar
{
    public static class ArenaRules
    {
        public const int Count = 15;
        public const int MaxHealth = 130;
        public const int MeleeDamage = 20;
        public const int SpicyBlastDamage = 50;
        public static int ShotDamage(NoodleFlavor flavor)
        {
            switch (flavor)
            {
                case NoodleFlavor.Chicken: return 55;
                case NoodleFlavor.Beef: return 45;
                case NoodleFlavor.Mushroom: return 40; // Reflected shots retain 40 damage.
                case NoodleFlavor.Squid: return 35;
                default: return SpicyBlastDamage;
            }
        }
        public static float Speed(int role, bool boosted) => boosted ? 1.5f : role == 1 ? 1.35f : 1f;
        public static int Shots(int role, NoodleFlavor flavor, bool doubled)
        {
            if (role == 3) return 2;
            int count = flavor == NoodleFlavor.Beef ? 2 : 1;
            return doubled ? 2 : count;
        }

        public static NoodleFlavor Flavor(int i)
        {
            if (i < 0 || i >= Count) throw new System.ArgumentOutOfRangeException(nameof(i));
            if (i < 7) return NoodleFlavor.Chicken;
            if (i < 9) return NoodleFlavor.Spicy;
            if (i < 11) return NoodleFlavor.Beef;
            if (i < 13) return NoodleFlavor.Mushroom;
            return NoodleFlavor.Squid;
        }

        public const int SiteCount = 20;
        // Kept for the disabled legacy online implementation to compile.
        public static bool Layout(Vector3 origin, Vector3[] starts, out Vector3[] result, int required = Count)
        {
            result = null;
            if (!TryGetSites(origin, starts, out var sites) || required > sites.Length) return false;
            result = ChooseSites(sites, required);
            return true;
        }


        // Five columns and four rows keep the available packet sites spread across the arena.
        // The fixed seed makes the same twenty sites reusable throughout a match.
        public static bool TryGetSites(Vector3 origin, Vector3[] starts, out Vector3[] sites)
        {
            sites = null;
            var found = new List<Vector3>(SiteCount);
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(origin, out var source, 3f, NavMesh.AllAreas)) return false;
            var random = new System.Random(14029);
            for (int row = 0; row < 4; row++)
            for (int column = 0; column < 5; column++)
            {
                bool accepted = false;
                for (int attempt = 0; attempt < 160 && !accepted; attempt++)
                {
                    float x = -22f + (column + .12f + (float)random.NextDouble() * .76f) * 8.8f;
                    float z = -20f + (row + .12f + (float)random.NextDouble() * .76f) * 10f;
                    if (!NavMesh.SamplePosition(new Vector3(x, 0, z), out var hit, .75f, NavMesh.AllAreas)) continue;
                    var point = hit.position;
                    if (Mathf.Abs(point.y) > .25f || found.Exists(p => (p - point).sqrMagnitude < 12.25f)) continue;
                    if (System.Array.Exists(starts, p => (p - point).sqrMagnitude < 6.25f)) continue;
                    if (!NavMesh.CalculatePath(source.position, point, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    found.Add(point);
                    accepted = true;
                }
                if (!accepted) return false;
            }
            sites = found.ToArray();
            return true;
        }

        public static Vector3[] ChooseSites(Vector3[] sites, int count)
        {
            if (sites == null || sites.Length < count) return null;
            var indices = new int[sites.Length];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            for (int i = indices.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }
            var result = new Vector3[count];
            for (int i = 0; i < count; i++) result[i] = sites[indices[i]];
            return result;
        }

        public static bool TryChooseFreeSite(Vector3[] sites, Vector3[] occupied, out Vector3 point)
        {
            point = default;
            if (sites == null || sites.Length == 0) return false;
            var free = new List<Vector3>();
            foreach (var site in sites)
                if (!System.Array.Exists(occupied, p => (p - site).sqrMagnitude < 1f)) free.Add(site);
            if (free.Count == 0) return false;
            point = free[Random.Range(0, free.Count)];
            return true;
        }
    }
}
