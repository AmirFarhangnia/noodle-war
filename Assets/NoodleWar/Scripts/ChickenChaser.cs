using UnityEngine;
using UnityEngine.AI;

namespace NoodleWar
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class ChickenChaser : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damage = 30f;
        [SerializeField, Min(.1f)] private float lifetime = 8f;
        [SerializeField] private Transform visual;
        private NavMeshAgent agent;
        private CombatHealth owner;
        private CombatHealth target;
        private float expiresAt;
        private float nextRepath;

        public static void Spawn(ChickenChaser prefab, Vector3 impact, CombatHealth owner)
        {
            Vector3 floorPoint = new Vector3(impact.x, 0f, impact.z);
            if (!NavMesh.SamplePosition(floorPoint, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return;
            var chicken = Instantiate(prefab, hit.position, Quaternion.identity);
            chicken.Initialize(owner);
        }

        private void Initialize(CombatHealth shooter)
        {
            owner = shooter;
            agent = GetComponent<NavMeshAgent>();
            expiresAt = Time.time + lifetime;
            float closest = float.PositiveInfinity;
            foreach (var candidate in FindObjectsByType<CombatHealth>(FindObjectsSortMode.None))
            {
                if (candidate == owner) continue;
                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                target = candidate;
            }
        }

        private void Update()
        {
            if (target == null || Time.time >= expiresAt || !agent.isOnNavMesh)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 offset = target.transform.position - transform.position;
            if (new Vector2(offset.x, offset.z).sqrMagnitude <= .85f * .85f && Mathf.Abs(offset.y) < 1f)
            {
                target.TakeDamage(damage, false, owner);
                Destroy(gameObject);
                return;
            }
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + .2f;
                if (NavMesh.SamplePosition(target.transform.position, out NavMeshHit goal, 2f, agent.areaMask))
                    agent.SetDestination(goal.position);
            }
            if (visual != null) visual.localPosition = Vector3.up * (.09f * Mathf.Abs(Mathf.Sin(Time.time * 17f)));
        }
    }
}
