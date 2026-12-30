using System;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleWar.UnityOnline
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class UgsPlayer : NetworkBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private AudioListener listener;
        [SerializeField] private GameObject viewModel;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GameObject hud;
        [SerializeField] private GameObject body;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private GameObject heldPacket;
        [SerializeField] private Renderer heldRenderer;
        [SerializeField] private NoodleFeedback feedback;

        private readonly NetworkVariable<int> slot = new NetworkVariable<int>();
        private readonly NetworkVariable<int> classId = new NetworkVariable<int>(1);
        private readonly NetworkVariable<int> health = new NetworkVariable<int>(ArenaRules.MaxHealth);
        private readonly NetworkVariable<int> noodle = new NetworkVariable<int>();
        private readonly NetworkVariable<int> ammo = new NetworkVariable<int>();
        private readonly NetworkVariable<int> kills = new NetworkVariable<int>();
        private readonly NetworkVariable<int> deaths = new NetworkVariable<int>();
        private readonly NetworkVariable<int> roundKills = new NetworkVariable<int>();
        private readonly NetworkVariable<bool> alive = new NetworkVariable<bool>(false);
        private readonly NetworkVariable<bool> eligible = new NetworkVariable<bool>(true);
        private readonly NetworkVariable<bool> doubleReady = new NetworkVariable<bool>();
        private readonly NetworkVariable<double> spicyEnd = new NetworkVariable<double>();
        private readonly NetworkVariable<double> shieldEnd = new NetworkVariable<double>();
        private readonly NetworkVariable<bool> shieldFromClass = new NetworkVariable<bool>();
        private readonly NetworkVariable<double> shieldCooldownEnd = new NetworkVariable<double>();
        private readonly NetworkVariable<double> scanEnd = new NetworkVariable<double>();
        private readonly NetworkVariable<double> inkEnd = new NetworkVariable<double>();
        private readonly NetworkVariable<double> inkLockEnd = new NetworkVariable<double>();
        private readonly NetworkVariable<int> meleeSerial = new NetworkVariable<int>();
        private readonly NetworkVariable<int> shotSerial = new NetworkVariable<int>();
        private readonly NetworkVariable<int> eatSerial = new NetworkVariable<int>();
        private readonly NetworkVariable<int> eatenFlavor = new NetworkVariable<int>();
        private readonly NetworkVariable<int> inkSerial = new NetworkVariable<int>();

        private CharacterController motor;
        private UgsOwnerTransform networkTransform;
        private NWPracticeArt firstPerson;
        private SquidVision ink;
        private NookoXray xray;
        private NookoHitFlash hitFlash;
        private int lastPresentedHealth;
        private bool wasShielded;
        private MaterialPropertyBlock colors;
        private GameObject classModel, bubble;
        private Vector3 eyeLocal;
        private float pitch, verticalVelocity;
        private double shotReadyAt, meleeReadyAt, protectionEnd;
        private int seenShot, seenMelee, seenEat, seenInk, shownClass;

        public int Slot => slot.Value;
        public int ClassId => classId.Value;
        public int Health => health.Value;
        public int Kills => kills.Value;
        public int Deaths => deaths.Value;
        public int RoundKills => roundKills.Value;
        public int Ammo => ammo.Value;
        public bool Alive => alive.Value;
        public bool Eligible => eligible.Value;
        public bool DoubleReady => doubleReady.Value;
        public bool HasNoodle => noodle.Value > 0;
        public NoodleFlavor HeldFlavor => HasNoodle ? (NoodleFlavor)(noodle.Value - 1) : NoodleFlavor.Spicy;
        public bool CanPlay => Alive && UgsMatch.Instance != null && UgsMatch.Instance.Phase.Value == 2;
        public bool Shielded => shieldEnd.Value > Now;
        public bool ShieldFromClass => shieldFromClass.Value;
        public float ShieldCooldown => (float)Math.Max(0, shieldCooldownEnd.Value - Now);
        private double Now => UgsMatch.Instance != null ? UgsMatch.Instance.Now : NetworkManager.ServerTime.Time;

        public override void OnNetworkSpawn()
        {
            motor = GetComponent<CharacterController>();
            networkTransform = GetComponent<UgsOwnerTransform>();
            colors = new MaterialPropertyBlock();
            eyeLocal = view.transform.localPosition;
            seenShot = shotSerial.Value;
            seenMelee = meleeSerial.Value;
            seenEat = eatSerial.Value;
            seenInk = inkSerial.Value;
            lastPresentedHealth = Health;
            if (IsOwner)
            {
                xray = view.GetComponent<NookoXray>() ?? view.gameObject.AddComponent<NookoXray>();
                hitFlash = view.GetComponent<NookoHitFlash>() ?? view.gameObject.AddComponent<NookoHitFlash>();
                UgsSession.Current.LocalPlayer = this;
                firstPerson = gameObject.AddComponent<NWPracticeArt>();
                NookoSettings.ApplyCamera(view);
                firstPerson.SetupLocalNetwork(view);
            }
            view.enabled = IsOwner;
            listener.enabled = IsOwner;
            viewModel.SetActive(IsOwner);
            hud.SetActive(IsOwner);
            body.SetActive(!IsOwner);
            heldPacket.SetActive(false);
            var bubblePrefab = Resources.Load<GameObject>("NookoArt/shield");
            if (bubblePrefab)
            {
                bubble = Instantiate(bubblePrefab, transform, false);
                bubble.transform.localPosition = Vector3.up;
                bubble.SetActive(false);
            }
            if (IsServer)
            {
                health.Value = ArenaRules.MaxHealth;
                classId.Value = 1;
                alive.Value = false;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (UgsSession.Current != null && UgsSession.Current.LocalPlayer == this)
                UgsSession.Current.LocalPlayer = null;
        }

        public void SetSlotServer(int value) { if (IsServer) slot.Value = value; }
        public void SetEligibleServer(bool value) { if (IsServer) eligible.Value = value; }

        public void ResetMatchServer()
        {
            if (!IsServer) return;
            kills.Value = deaths.Value = roundKills.Value = 0;
            eligible.Value = true;
            alive.Value = false;
            noodle.Value = ammo.Value = 0;
        }

        public void StartRoundServer()
        {
            if (!IsServer) return;
            roundKills.Value = 0;
            noodle.Value = ammo.Value = 0;
            doubleReady.Value = false;
            spicyEnd.Value = shieldEnd.Value = shieldCooldownEnd.Value = scanEnd.Value = inkEnd.Value = inkLockEnd.Value = 0;
            shieldFromClass.Value = false;
            if (!eligible.Value) { alive.Value = false; return; }
            alive.Value = true;
            health.Value = ArenaRules.MaxHealth;
            protectionEnd = Now + 2;
            TeleportOwnerRpc(UgsSession.SpawnPosition(slot.Value), UgsSession.SpawnRotation(slot.Value));
        }

        [Rpc(SendTo.Owner)]
        private void TeleportOwnerRpc(Vector3 position, Quaternion rotation)
        {
            if (motor != null) motor.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (networkTransform != null) networkTransform.Teleport(position, rotation, transform.localScale);
            if (motor != null) motor.enabled = true;
            verticalVelocity = pitch = 0;
            view.transform.localPosition = eyeLocal;
            view.transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) UpdateOwner();
            UpdatePresentation();
        }

        private void UpdateOwner()
        {
            var session = UgsSession.Current;
            if (session == null) return;
            if (!CanPlay)
            {
                if (!Alive && UgsMatch.Instance != null && UgsMatch.Instance.Phase.Value == 2)
                    Spectate();
                return;
            }
            view.transform.localPosition = eyeLocal;
            if (!session.CanControl) return;
            float lookScale = lookDeviceIsPointer ? NookoSettings.MouseSensitivity : 140f * Time.deltaTime;
            var look = session.Look * lookScale;
            if (NookoSettings.InvertY) look.y = -look.y;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            var input = Vector2.ClampMagnitude(session.Move, 1);
            float speed = (session.Sprint ? 7f : 5f) * ArenaRules.Speed(ClassId, RemainingBoost(NoodleFlavor.Spicy) > 0);
            if (motor.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
            if (session.Jump && motor.isGrounded) verticalVelocity = Mathf.Sqrt(2f * 20f * 1.2f);
            verticalVelocity -= 20f * Time.deltaTime;
            motor.Move((transform.right * input.x + transform.forward * input.y) * (speed * Time.deltaTime)
                + Vector3.up * (verticalVelocity * Time.deltaTime));
            var keyboard = Keyboard.current;
            if (keyboard?.gKey.wasPressedThisFrame == true) DropRpc();
            if (keyboard?.qKey.wasPressedThisFrame == true) ShieldRpc();
            if (keyboard?.fKey.wasPressedThisFrame == true) MeleeRpc(view.transform.forward);
            if (session.Eat) EatRpc();
            if (session.Shoot) ShootRpc(view.transform.forward);
        }

        private bool lookDeviceIsPointer => Mouse.current != null && UgsSession.Current != null;

        private void Spectate()
        {
            var target = UgsMatch.Instance.Players().FirstOrDefault(p => p != this && p.Alive);
            if (target == null) return;
            view.transform.SetPositionAndRotation(target.transform.position - target.transform.forward * 3f + Vector3.up * 2f,
                target.transform.rotation);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ChangeClassRpc(int id)
        {
            if (id < 1 || id > 3 || UgsMatch.Instance == null) return;
            if (UgsMatch.Instance.Phase.Value == 0 || UgsMatch.Instance.Phase.Value == 1 || !Alive)
                classId.Value = id;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void DropRpc()
        {
            if (!CanPlay || !HasNoodle) return;
            noodle.Value = ammo.Value = 0;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ShieldRpc()
        {
            if (!CanPlay || ClassId != 2 || shieldCooldownEnd.Value > Now || Shielded) return;
            shieldEnd.Value = Math.Max(shieldEnd.Value, Now + 2);
            shieldFromClass.Value = true;
            shieldCooldownEnd.Value = Now + 12;
        }

        public bool CollectServer(NoodleFlavor flavor)
        {
            if (!IsServer || !CanPlay || HasNoodle) return false;
            noodle.Value = (int)flavor + 1;
            ammo.Value = ArenaRules.Shots(ClassId, flavor, doubleReady.Value);
            PickupFxRpc(transform.position);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void EatRpc()
        {
            if (!CanPlay || !HasNoodle) return;
            var flavor = HeldFlavor;
            noodle.Value = ammo.Value = 0;
            switch (flavor)
            {
                case NoodleFlavor.Chicken: health.Value = Mathf.Min(ArenaRules.MaxHealth, Health + 30); break;
                case NoodleFlavor.Beef:
                    if (ClassId == 3) health.Value = Mathf.Min(ArenaRules.MaxHealth, Health + 30);
                    else doubleReady.Value = true;
                    break;
                case NoodleFlavor.Mushroom: scanEnd.Value = 0; shieldEnd.Value = Now + 5; shieldFromClass.Value = false; break;
                case NoodleFlavor.Squid: shieldEnd.Value = 0; scanEnd.Value = Now + 7; break;
                case NoodleFlavor.Spicy: spicyEnd.Value = Now + 10; break;
            }
            eatenFlavor.Value = (int)flavor;
            eatSerial.Value++;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ShootRpc(Vector3 direction)
        {
            if (!CanPlay || !HasNoodle || shotReadyAt > Now) return;
            if (direction.sqrMagnitude < .5f) return;
            direction.Normalize();
            if (Vector3.Dot(transform.forward, Vector3.ProjectOnPlane(direction, Vector3.up).normalized) < .3f) return;
            var flavor = HeldFlavor;
            ammo.Value--;
            if (ammo.Value <= 0) noodle.Value = 0;
            doubleReady.Value = false;
            shotReadyAt = Now + .5;
            shotSerial.Value++;
            var source = SafeProjectileOrigin(direction);
            var projectilePrefab = Resources.Load<GameObject>("UgsOnline/UgsProjectile");
            if (!projectilePrefab) return;
            var shot = Instantiate(projectilePrefab, source, Quaternion.LookRotation(direction));
            var net = shot.GetComponent<NetworkObject>();
            net.Spawn(true);
            shot.GetComponent<UgsProjectile>().InitializeServer(OwnerClientId, flavor, direction, UgsMatch.Instance.Round.Value);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void MeleeRpc(Vector3 direction)
        {
            if (!CanPlay || meleeReadyAt > Now || shotReadyAt > Now || direction.sqrMagnitude < .5f) return;
            direction.Normalize();
            var flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (flat.sqrMagnitude < .05f || Vector3.Dot(transform.forward, flat.normalized) < .5f) return;
            meleeReadyAt = Now + 2;
            shotReadyAt = Math.Max(shotReadyAt, Now + .6);
            meleeSerial.Value++;
            var hit = NookoMelee.FirstHit(transform.position + Vector3.up * 1.3f, direction, transform);
            if (!hit) return;
            var target = hit.GetComponentInParent<UgsPlayer>();
            if (target == null || target == this || !target.Alive) return;
            target.TakeDamageServer(ArenaRules.MeleeDamage, OwnerClientId);
            NookoSfx.Play("Melee hit", hit.ClosestPoint(transform.position + Vector3.up));
        }

        private Vector3 SafeProjectileOrigin(Vector3 direction)
        {
            var eye = transform.position + Vector3.up * 1.3f;
            float distance = .8f;
            foreach (var hit in Physics.SphereCastAll(eye, .14f, direction, distance,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider && !hit.collider.transform.IsChildOf(transform))
                    distance = Mathf.Min(distance, Mathf.Max(.02f, hit.distance - .02f));
            }
            return eye + direction * distance;
        }

        [Rpc(SendTo.Owner)]
        private void ConfirmedHitRpc()
        {
            if (!IsOwner || !view) return;
            var marker = view.GetComponent<NookoHitMarker>() ?? view.gameObject.AddComponent<NookoHitMarker>();
            marker.Flash();
        }

        [Rpc(SendTo.Everyone)]
        private void PickupFxRpc(Vector3 position) => NookoSfx.Play("Pickup", position);

        public float RemainingBoost(NoodleFlavor flavor)
        {
            double end = flavor == NoodleFlavor.Spicy ? spicyEnd.Value :
                flavor == NoodleFlavor.Mushroom ? shieldEnd.Value :
                flavor == NoodleFlavor.Squid ? scanEnd.Value : 0;
            return (float)Math.Max(0, end - Now);
        }

        public void InkHitServer()
        {
            if (!IsServer || inkLockEnd.Value > Now) return;
            inkEnd.Value = Now + 4;
            inkLockEnd.Value = Now + 6;
            inkSerial.Value++;
        }

        public void TakeDamageServer(int amount, ulong source)
        {
            if (!IsServer || !CanPlay || amount <= 0 || Shielded || protectionEnd > Now) return;
            health.Value = Mathf.Max(0, Health - amount);
            var attacker = UgsMatch.Instance.Players().FirstOrDefault(p => p.OwnerClientId == source);
            if (attacker != null && attacker != this) attacker.ConfirmedHitRpc();
            if (Health > 0) return;
            alive.Value = false;
            deaths.Value++;
            noodle.Value = ammo.Value = 0;
            doubleReady.Value = false;
            spicyEnd.Value = shieldEnd.Value = scanEnd.Value = inkEnd.Value = inkLockEnd.Value = 0;
            shieldFromClass.Value = false;
            var killer = UgsMatch.Instance.Players().FirstOrDefault(p => p.OwnerClientId == source);
            if (killer != null && killer != this) { killer.kills.Value++; killer.roundKills.Value++; }
        }

        private void UpdatePresentation()
        {
            bool local = IsOwner;
            if (local)
            {
                if (Health < lastPresentedHealth && Alive && hitFlash) hitFlash.Flash();
                if (xray) xray.SetReveal(Alive && CanPlay && RemainingBoost(NoodleFlavor.Squid) > 0);
            }
            lastPresentedHealth = Health;
            if (bubble) bubble.SetActive(Shielded && Alive && CanPlay);
            bool shieldNow = Shielded && Alive && CanPlay;
            if (shieldNow != wasShielded) NookoVfx.Play(shieldNow ? "Shield opening" : "Shield ending", transform.position + Vector3.up);
            wasShielded = shieldNow;
            if (!local && shownClass != ClassId)
            {
                shownClass = ClassId;
                if (classModel) Destroy(classModel);
                var prefab = Resources.Load<GameObject>("NookoArt/Classes");
                if (prefab)
                {
                    classModel = Instantiate(prefab, transform, false);
                    string name = ClassId == 1 ? "Spicy" : ClassId == 2 ? "Mushroom" : "Beef";
                    foreach (var node in classModel.GetComponentsInChildren<Transform>(true))
                        if (node.name.StartsWith("NOOKO_") &&
                            (node.name.Contains("Spicy") || node.name.Contains("Mushroom") || node.name.Contains("Beef")))
                            node.gameObject.SetActive(node.name.Contains(name));
                    foreach (var a in classModel.GetComponentsInChildren<Animation>()) a.enabled = false;
                    var parts = classModel.GetComponentsInChildren<Renderer>();
                    if (parts.Length > 0)
                    {
                        var bounds = parts[0].bounds;
                        foreach (var r in parts) bounds.Encapsulate(r.bounds);
                        classModel.transform.localScale *= 1.8f / Mathf.Max(.01f, bounds.size.y);
                        bounds = parts[0].bounds;
                        foreach (var r in parts) bounds.Encapsulate(r.bounds);
                        classModel.transform.position += transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    }
                }
            }
            if (classModel) classModel.SetActive(Alive);
            body.SetActive(!local && Alive && !classModel);
            viewModel.SetActive(local && Alive);
            hud.SetActive(local && Alive);
            heldPacket.SetActive(!local && Alive && HasNoodle);
            if (!local && HasNoodle)
            {
                heldRenderer.GetPropertyBlock(colors);
                colors.SetColor("_BaseColor", NoodleFlavorVisuals.PacketColor(HeldFlavor));
                heldRenderer.SetPropertyBlock(colors);
            }
            if (bodyRenderer)
            {
                var palette = new[] { new Color(.32f,.68f,.95f), new Color(.89f,.35f,.2f),
                    new Color(.4f,.82f,.35f), new Color(.75f,.45f,.85f) };
                bodyRenderer.GetPropertyBlock(colors);
                colors.SetColor("_BaseColor", palette[Mathf.Clamp(Slot, 0, 3)]);
                bodyRenderer.SetPropertyBlock(colors);
            }
            if (shotSerial.Value != seenShot)
            {
                seenShot = shotSerial.Value;
                if (local && firstPerson) firstPerson.PlayShot();
                else NookoVfx.Play("Muzzle noodle pop", muzzle ? muzzle.position : transform.position + Vector3.up);
            }
            if (meleeSerial.Value != seenMelee)
            {
                seenMelee = meleeSerial.Value;
                if (local && firstPerson) firstPerson.PlayMelee();
                else NookoSfx.Play("Melee swing", transform.position + Vector3.up);
            }
            if (eatSerial.Value != seenEat)
            {
                seenEat = eatSerial.Value;
                if (local && firstPerson) firstPerson.Eat((NoodleFlavor)eatenFlavor.Value);
                else if (local) feedback.BeginEat((NoodleFlavor)eatenFlavor.Value);
            }
            if (inkSerial.Value != seenInk)
            {
                seenInk = inkSerial.Value;
                if (local && inkEnd.Value > Now)
                {
                    if (!ink) ink = view.gameObject.AddComponent<SquidVision>();
                    ink.enabled = true;
                    ink.SplashInk();
                }
            }
            if (ink && (!Alive || !CanPlay)) ink.enabled = false;
            NoodleFlavor active = NoodleFlavor.Spicy;
            float remaining = 0;
            foreach (NoodleFlavor flavor in Enum.GetValues(typeof(NoodleFlavor)))
                if (RemainingBoost(flavor) > remaining) { remaining = RemainingBoost(flavor); active = flavor; }
            feedback.SetExternalBoost(remaining > 0, active);
        }
    }
}
