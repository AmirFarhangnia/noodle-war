using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace NoodleWar
{
    [RequireComponent(typeof(CombatHealth), typeof(NavMeshAgent), typeof(NoodleInventory))]
    public sealed class PracticeRival : MonoBehaviour
    {
        [SerializeField] private Transform muzzle;
        [SerializeField] private PrototypeProjectile projectilePrefab;
        [SerializeField] private PrototypeProjectile chickenProjectilePrefab;
        [SerializeField] private PrototypeProjectile beefProjectilePrefab;
        [SerializeField] private Transform heldPacket;
        [SerializeField] private Renderer packetBody;
        [SerializeField] private ParticleSystem boostAura;
        [SerializeField, Min(1f)] private float attackRange = 24f;
        [SerializeField, Min(.1f)] private float shotInterval = 2.5f;
        [SerializeField, Min(1f)] private float preferredRange = 9f;
        [SerializeField, Min(.1f)] private float repathInterval = .35f;

        private FirstPersonController player;
        private NavMeshAgent agent;
        private NavMeshPath path;
        private NoodleInventory inventory;
        private CombatHealth health;
        private NoodlePickup[] pickups;
        private MaterialPropertyBlock packetProperties;
        private readonly int[] flavorUses = new int[5];
        private readonly Vector3 heldPosition = new Vector3(-.43f, 1.08f, .38f);
        private readonly Vector3 mouthPosition = new Vector3(0f, 1.42f, .48f);
        private float baseSpeed;
        private float nextUse;
        private float nextRepath;
        private float nextStrafeChange;
        private float strafeDirection = 1f;
        private float eatStarted = -1f;
        private float hopStarted = -1f;
        private float nextHop;
        private int observedDeaths;
        private NoodleFlavor eatingFlavor;
        private NoodleFlavor auraFlavor;

        private void Awake()
        {
            inventory = GetComponent<NoodleInventory>();
            health = GetComponent<CombatHealth>();
            agent = GetComponent<NavMeshAgent>();
            packetProperties = new MaterialPropertyBlock();
        }

        private void OnEnable() => inventory.Eaten += BeginEat;
        private void OnDisable() => inventory.Eaten -= BeginEat;

        private void Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            pickups = FindObjectsByType<NoodlePickup>(FindObjectsSortMode.None);
            path = new NavMeshPath();
            agent.updateRotation = false;
            baseSpeed = agent.speed;
            nextStrafeChange = Time.time + 3f;
        }

        private void Update()
        {
            if (player == null) return;
            UpdateBoosts();
            Vector3 aim = player.transform.position + Vector3.up * 1.1f;
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            Vector3 heading = Vector3.ProjectOnPlane(agent.velocity, Vector3.up);
            if (heading.sqrMagnitude < .04f) heading = toPlayer;
            if (heading.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 600f * Time.deltaTime);
            Vector3 delta = aim - muzzle.position;
            bool canAttack = inventory.HasNoodle && delta.sqrMagnitude <= attackRange * attackRange && HasLineOfSight(delta);

            if (agent.enabled && !agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var recovery, 2f, agent.areaMask))
                agent.Warp(recovery.position);
            if (agent.isOnNavMesh && Time.time >= nextRepath)
            {
                nextRepath = Time.time + repathInterval;
                if (inventory.HasNoodle || !SeekPickup()) ChooseMovement(toPlayer, canAttack);
            }

            TryUseNoodle(canAttack, aim, delta);
            UpdatePacketVisual();
        }

        private bool SeekPickup()
        {
            foreach (var pickup in pickups.Where(x => x != null && x.IsAvailable)
                         .OrderBy(x => flavorUses[(int)x.Flavor]).ThenBy(x => (x.transform.position - transform.position).sqrMagnitude))
            {
                Vector3 offset = pickup.transform.position - transform.position;
                if (new Vector2(offset.x, offset.z).sqrMagnitude < .35f)
                {
                    agent.ResetPath();
                    return true;
                }
                if (TryMoveTo(pickup.transform.position)) return true;
            }
            return false;
        }

        private void TryUseNoodle(bool canAttack, Vector3 aim, Vector3 delta)
        {
            if (!inventory.HasNoodle || Time.time < nextUse || Time.time - inventory.HeldSince < .4f) return;
            NoodleFlavor flavor = inventory.HeldFlavor;
            int index = (int)flavor;
            float heldFor = Time.time - inventory.HeldSince;
            bool shouldEat = flavor == NoodleFlavor.Chicken && health.CurrentHealth <= health.MaxHealth - 30f;
            shouldEat |= flavor == NoodleFlavor.Spicy && !canAttack && heldFor > 2f &&
                inventory.GetBoostRemaining(NoodleFlavor.Spicy) <= 0f;
            shouldEat |= flavor == NoodleFlavor.Mushroom && health.CurrentHealth <= health.MaxHealth * .5f &&
                inventory.GetBoostRemaining(NoodleFlavor.Mushroom) <= 0f;
            shouldEat |= flavor == NoodleFlavor.Beef && !canAttack && heldFor > 6f && !inventory.DoubleReady;
            shouldEat |= flavor == NoodleFlavor.Squid && !canAttack && heldFor > 6f &&
                inventory.GetBoostRemaining(NoodleFlavor.Squid) <= 0f;
            if (shouldEat)
            {
                if (inventory.TryEat())
                {
                    flavorUses[index]++;
                    nextUse = Time.time + .7f;
                }
                return;
            }
            if (!canAttack || !inventory.TryShoot(out flavor)) return;
            var prefab = ProjectileFor(flavor);
            
            
            {
                var pose=GetComponent<RivalPose>();
            if(pose) pose.Recoil();
            var origin=pose && pose.Barrel ? pose.Barrel.position : muzzle.position;
            if(PrototypeProjectile.TryFindHit(muzzle.position,(origin-muzzle.position).normalized,Vector3.Distance(origin,muzzle.position),prefab.Radius,transform,out var obstacle)) origin=muzzle.position;
            var shot = Instantiate(prefab, origin, Quaternion.LookRotation(aim-origin));
            shot.Flavor = flavor;
            shot.Launch(transform, aim);
            }
            flavorUses[(int)flavor]++;
            nextUse = Time.time + shotInterval;
        }

        private PrototypeProjectile ProjectileFor(NoodleFlavor flavor)
        {
            switch (flavor)
            {
                case NoodleFlavor.Chicken: return chickenProjectilePrefab;
                case NoodleFlavor.Beef: return beefProjectilePrefab;
                default: return projectilePrefab;
            }
        }

        private void BeginEat(NoodleFlavor flavor)
        {
            eatingFlavor = flavor;
            eatStarted = Time.time;
            if (flavor == NoodleFlavor.Chicken) nextHop = Time.time;
        }

        private void UpdatePacketVisual()
        {
            bool eating = eatStarted >= 0f && Time.time - eatStarted < .65f;
            bool visible = (inventory.HasNoodle || eating) && !(TryGetComponent<RivalPose>(out var visualPose) && visualPose.HasWeapon);
            heldPacket.gameObject.SetActive(visible);
            if (!visible) return;
            NoodleFlavor flavor = eating ? eatingFlavor : inventory.HeldFlavor;
            packetBody.GetPropertyBlock(packetProperties);
            packetProperties.SetColor("_BaseColor", NoodleFlavorVisuals.PacketColor(flavor));
            packetBody.SetPropertyBlock(packetProperties);
            float progress = eating ? Mathf.Clamp01((Time.time - eatStarted) / .65f) : 0f;
            float raise = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, progress * 2.5f));
            heldPacket.localPosition = Vector3.Lerp(heldPosition, mouthPosition, raise);
            heldPacket.localScale = Vector3.one * (eating ? Mathf.Lerp(1f, .05f, progress) : 1f);
        }

        private void UpdateBoosts()
        {
            if (health.Deaths != observedDeaths)
            {
                observedDeaths = health.Deaths;
                eatStarted = hopStarted = -1f;
                nextUse = Time.time + .5f;
                nextRepath = 0f;
                nextHop = 0f;
            }
            agent.speed = baseSpeed * inventory.SpeedMultiplier;
            bool boosted = inventory.BoostRemaining > 0f;
            if (boosted)
            {
                if (!boostAura.isPlaying || auraFlavor != inventory.ActiveBoostFlavor)
                {
                    auraFlavor = inventory.ActiveBoostFlavor;
                    Color color = NoodleFlavorVisuals.EffectColor(auraFlavor);
                    var main = boostAura.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, .4f));
                    if (!boostAura.isPlaying) boostAura.Play();
                }
            }
            else if (boostAura.isPlaying) boostAura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (inventory.GetBoostRemaining(NoodleFlavor.Chicken) > 0f && hopStarted < 0f && Time.time >= nextHop && agent.isOnNavMesh)
            {
                hopStarted = Time.time;
                nextHop = Time.time + 1.7f;
            }
            float hop = hopStarted < 0f ? 1f : (Time.time - hopStarted) / .75f;
            if (hop >= 1f)
            {
                hopStarted = -1f;
                agent.baseOffset = 0f;
            }
            else agent.baseOffset = 4f * 1.9f * hop * (1f - hop);
        }

        private bool HasLineOfSight(Vector3 delta)
        {
            Vector3 eye = transform.position + Vector3.up * 1.1f;
            Vector3 eyeToMuzzle = muzzle.position - eye;
            if (PrototypeProjectile.TryFindHit(eye, eyeToMuzzle.normalized, eyeToMuzzle.magnitude, 0f, transform, out _)) return false;
            return !PrototypeProjectile.TryFindHit(muzzle.position, delta.normalized, delta.magnitude,
                0f, transform, out RaycastHit hit) || hit.collider.transform.IsChildOf(player.transform);
        }

        private void ChooseMovement(Vector3 toPlayer, bool hasLineOfSight)
        {
            float distance = toPlayer.magnitude;
            if (Time.time >= nextStrafeChange)
            {
                strafeDirection *= -1f;
                nextStrafeChange = Time.time + 3f;
            }
            Vector3 toward = distance > .05f ? toPlayer / distance : transform.forward;
            Vector3 tangent = Vector3.Cross(Vector3.up, toward) * strafeDirection;
            if (distance > preferredRange + 3f || (!hasLineOfSight && distance > 4f))
            {
                TryMoveTo(player.transform.position);
                return;
            }
            float correction = Mathf.Clamp(distance - preferredRange, -3f, 3f);
            Vector3 radial = toward * correction;
            if (TryMoveTo(transform.position + tangent * 3.5f + radial)) return;
            strafeDirection *= -1f;
            if (TryMoveTo(transform.position - tangent * 3.5f + radial)) return;
            TryMoveTo(transform.position + radial);
        }

        private bool TryMoveTo(Vector3 desired)
        {
            if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, 2f, agent.areaMask)) return false;
            Vector3 difference = hit.position - transform.position;
            difference.y = 0f;
            if (difference.sqrMagnitude < .35f) return false;
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            if (agent.hasPath && !agent.isPathStale && agent.pathStatus == NavMeshPathStatus.PathComplete && (agent.destination-hit.position).sqrMagnitude < .04f) return true;
            return agent.SetPath(path);
        }
    }
}









