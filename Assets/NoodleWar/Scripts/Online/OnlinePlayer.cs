using Fusion;
using UnityEngine;

namespace NoodleWar.Online
{
    [RequireComponent(typeof(NetworkCharacterController))]
    public sealed partial class OnlinePlayer : NetworkBehaviour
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
        [SerializeField] private NetworkObject spicyProjectile;
        [SerializeField] private NetworkObject chickenProjectile;
        [SerializeField] private NetworkObject beefProjectile;
        private Vector3 originalEye;
        private NetworkCharacterController motor;
        private MaterialPropertyBlock colors;
                [Networked] public int RoundKills { get; set; }
        [Networked] public NetworkBool IsAlive { get; set; }
private int lastEatSerial;

        [Networked] public int SpawnSlot { get; set; }
        [Networked] public float Health { get; private set; }
        [Networked] public int HeldNoodle { get; private set; }
        [Networked] public int Kills { get; private set; }
        [Networked] public int Deaths { get; private set; }
        [Networked] public float Pitch { get; private set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }
        [Networked] private TickTimer SpicyBoost { get; set; }
        [Networked] public int ClassId {get;set;}
        [Networked] public TickTimer ShieldTimer {get;set;}
        [Networked] public TickTimer ShieldCooldown {get;set;}
        [Networked] public TickTimer ScanTimer {get;set;}
        [Networked] public TickTimer InkTimer {get;set;}
        [Networked] public TickTimer InkLock {get;set;}
        public bool Shielded => !ShieldTimer.ExpiredOrNotRunning(Runner);
        SquidVision ink;
        int seenInk;
        NWPracticeArt firstPerson;
        GameObject classModel, bubble;
        int previousClass;
        [Networked] int ShotSerial {get;set;}
        int seenShot;
        [Networked] int InkSerial {get;set;}
        public void InkHit()
        {
            if(!HasStateAuthority || !InkLock.ExpiredOrNotRunning(Runner))return;
            InkTimer=TickTimer.CreateFromSeconds(Runner,4);
            InkLock=TickTimer.CreateFromSeconds(Runner,6);
            InkSerial++;
        }
        [Rpc(RpcSources.InputAuthority,RpcTargets.StateAuthority)]
        public void RPC_Class(int id)
        {
            if((Phase==0 || Phase==1) && id>=1 && id<=3) ClassId=id;
        }
        [Networked] public int Ammo { get; private set; }
        [Networked] public NetworkBool DoubleReady { get; private set; }
        [Networked] private TickTimer ShotCooldown { get; set; }
        [Networked] private TickTimer RespawnProtection { get; set; }
        [Networked] private int EatSerial { get; set; }
        [Networked] private NoodleFlavor LastEatenFlavor { get; set; }
        public bool HasNoodle => HeldNoodle > 0;
        public NoodleFlavor HeldFlavor => HasNoodle ? (NoodleFlavor)(HeldNoodle - 1) : NoodleFlavor.Spicy;

        public override void Spawned()
        {
            motor = GetComponent<NetworkCharacterController>();
            originalEye = view.transform.localPosition;
            colors = new MaterialPropertyBlock();
            bool local = Object.HasInputAuthority;
            if (local && Runner.TryGetComponent<OnlineSession>(out var session)) session.LocalAvatar = this;
            seenShot=ShotSerial;
            seenInk=InkSerial;
            if(local)
            {
                firstPerson=gameObject.AddComponent<NWPracticeArt>();
                firstPerson.SetupLocalNetwork(view);
            }
            var bubblePrefab=Resources.Load<GameObject>("NookoArt/shield");
            if(bubblePrefab)
            {
                bubble=Instantiate(bubblePrefab,transform,false);
                bubble.transform.localPosition=Vector3.up;
                bubble.SetActive(false);
            }
            view.enabled = local;
            listener.enabled = local;
            viewModel.SetActive(local);
            hud.SetActive(local);
            body.SetActive(!local);
            heldPacket.SetActive(false);
            var playerColors = new[] { new Color(.32f,.68f,.95f), new Color(.89f,.35f,.2f), new Color(.4f,.82f,.35f), new Color(.75f,.45f,.85f) };
            bodyRenderer.GetPropertyBlock(colors);
            colors.SetColor("_BaseColor", playerColors[Mathf.Clamp(SpawnSlot, 0, 3)]);
            bodyRenderer.SetPropertyBlock(colors);
            lastEatSerial = EatSerial;
            if (HasStateAuthority)
            {
                if(ClassId==0) ClassId=1;
                Health = 200f;
                HeldNoodle = Ammo = 0;
                RespawnProtection = TickTimer.CreateFromSeconds(Runner, 1.5f);
            }
            if (local)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (SpawnSlot == 0 && HasStateAuthority) { AdvanceMatch(); CollectPackets(); }
            if (!IsAlive || Phase != 2) return;
            if (!GetInput<NoodleInput>(out var input)) return;
            NetworkButtons pressed = input.Buttons.GetPressed(PreviousButtons);
            PreviousButtons = input.Buttons;
            Vector2 look = Vector2.ClampMagnitude(input.Look, 45f);
            transform.Rotate(0f, look.x, 0f);
            Pitch = Mathf.Clamp(Pitch - look.y, -85f, 85f);
            view.transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);

            motor.maxSpeed = (input.Buttons.IsSet(NoodleButton.Sprint) ? 7f : 5f) * (ArenaRules.Speed(ClassId,BoostActive(NoodleFlavor.Spicy)));
            if (pressed.IsSet(NoodleButton.Jump))
                motor.Jump(overrideImpulse: Mathf.Sqrt(2f * 20f * 1.2f));
            Vector2 move = Vector2.ClampMagnitude(input.Move, 1f);
            // NetworkCharacterController retains the prediction and rollback state.
            motor.Move(transform.right * move.x + transform.forward * move.y);

            // Only the host spends resources, applies damage and spawns gameplay objects.
            if (!HasStateAuthority) return;
            if (pressed.IsSet(NoodleButton.Drop)) { HeldNoodle=Ammo=0; return; }
            if (pressed.IsSet(NoodleButton.Shield) && ClassId==2 && ShieldCooldown.ExpiredOrNotRunning(Runner))
            {
                ShieldTimer=TickTimer.CreateFromSeconds(Runner,3);
                ShieldCooldown=TickTimer.CreateFromSeconds(Runner,10);
            }
            if (pressed.IsSet(NoodleButton.Eat) && HasNoodle) Eat();
            if (pressed.IsSet(NoodleButton.Shoot) && HasNoodle && ShotCooldown.ExpiredOrNotRunning(Runner)) Shoot();
        }

        public bool TryCollect(NoodleFlavor flavor)
        {
            if (!IsAlive || Phase != 2 || !HasStateAuthority || HasNoodle) return false;
            HeldNoodle = (int)flavor + 1;
            Ammo = ArenaRules.Shots(ClassId,flavor,DoubleReady);
            return true;
        }

        private void Eat()
        {
            NoodleFlavor flavor = HeldFlavor;
            HeldNoodle = Ammo = 0;
            TickTimer timer = TickTimer.CreateFromSeconds(Runner, 10f);
            switch (flavor)
            {
                case NoodleFlavor.Chicken: Health = Mathf.Min(200f, Health + 30f); break;
                case NoodleFlavor.Beef:
                    DoubleReady=ClassId!=3;
                    if(ClassId==3) Health=Mathf.Min(200f,Health+30);
                    break;
                case NoodleFlavor.Mushroom: ScanTimer=default; ShieldTimer=TickTimer.CreateFromSeconds(Runner,5); break;
                case NoodleFlavor.Squid: ShieldTimer=default; ScanTimer=TickTimer.CreateFromSeconds(Runner,7); break;
                default: SpicyBoost = timer; break;
            }
            LastEatenFlavor = flavor;
            EatSerial++;
        }

        private void Shoot()
        {
            ShotSerial++;
            NoodleFlavor flavor = HeldFlavor;
            if (--Ammo <= 0) HeldNoodle = 0;
            DoubleReady = false;
            ShotCooldown = TickTimer.CreateFromSeconds(Runner, .5f);
            var prefab = flavor == NoodleFlavor.Chicken ? chickenProjectile : flavor == NoodleFlavor.Beef ? beefProjectile : spicyProjectile;
            var projectile = prefab.GetComponent<OnlineProjectile>();
            Transform eye = view.transform;
            Vector3 eyeToMuzzle = muzzle.position - eye.position;
            if (OnlinePhysics.FindHit(Runner, eye.position, eyeToMuzzle.normalized, eyeToMuzzle.magnitude, projectile.Radius, transform, out var blocked))
            {
                projectile.ApplyImpact(Runner, Object.InputAuthority, blocked.collider, blocked.point, flavor);
                return;
            }
            Vector3 aim = eye.position + eye.forward * 80f;
            if (OnlinePhysics.FindHit(Runner, eye.position, eye.forward, 80f, 0f, transform, out var hit))
            {
                aim = hit.point;
                if (Vector3.Dot(aim - muzzle.position, eye.forward) <= 0f)
                {
                    projectile.ApplyImpact(Runner, Object.InputAuthority, hit.collider, hit.point, flavor);
                    return;
                }
            }

            Vector3 direction = (aim - muzzle.position).normalized;
            Runner.Spawn(prefab, muzzle.position, Quaternion.LookRotation(direction), null,
                (r, obj) => obj.GetComponent<OnlineProjectile>().Initialize(r, Object.InputAuthority, aim, flavor));
        }

        public bool BoostActive(NoodleFlavor flavor) => RemainingBoost(flavor) > 0f;

        public float RemainingBoost(NoodleFlavor flavor)
        {
            TickTimer timer = flavor==NoodleFlavor.Mushroom?ShieldTimer:flavor==NoodleFlavor.Squid?ScanTimer:flavor==NoodleFlavor.Spicy?SpicyBoost:default;
            return Mathf.Max(0f, timer.RemainingTime(Runner) ?? 0f);
        }

        public void TakeDamage(float amount, bool heat, PlayerRef source)
        {
            if (!IsAlive || Phase != 2 || !HasStateAuthority || Shielded || amount <= 0f || !RespawnProtection.ExpiredOrNotRunning(Runner)) return;
            
            
            Health = Mathf.Max(0f, Health - amount);
            if (Health > 0f) return;
            Deaths++;
            var killer = OnlinePhysics.GetPlayer(Runner, source);
            if (killer != null && killer != this) { killer.Kills++; killer.RoundKills++; }
            HeldNoodle = Ammo = 0;
            DoubleReady = false;
            ShieldTimer = ScanTimer = InkTimer = InkLock = ShieldCooldown = SpicyBoost = default;
            IsAlive = false;
        }

        public void StartNextRound()
        {
            IsAlive = true;
            RoundKills = 0;
            HeldNoodle = Ammo = 0;
            DoubleReady = false;
            ShieldTimer = ScanTimer = InkTimer = InkLock = ShieldCooldown = SpicyBoost = ShotCooldown = default;
            if(ClassId==0) ClassId=1;
                Health = 200f;
            Pitch = 0f;
            motor.Velocity = Vector3.zero;
            motor.Grounded = false;
            motor.Teleport(OnlineSession.SpawnPosition(SpawnSlot), OnlineSession.SpawnRotation(SpawnSlot));
            RespawnProtection = TickTimer.CreateFromSeconds(Runner, 1.5f);
        }

        public override void Render()
        {
            DrawPackets();
            if(HasInputAuthority && InkSerial!=seenInk)
            {
                seenInk=InkSerial;
                if(IsAlive && Phase==2 && !InkTimer.ExpiredOrNotRunning(Runner))
                {
                    if(!ink) ink=view.gameObject.AddComponent<SquidVision>();
                    ink.enabled=true;
                    ink.SplashInk();
                }
            }
            if(ink && (!IsAlive || Phase!=2)) ink.enabled=false;
            view.transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
            bool local = Object.HasInputAuthority;
            if (local && Runner.TryGetComponent<OnlineSession>(out var session)) session.LocalAvatar = this;
            if (local && IsAlive) view.transform.localPosition = originalEye;
            if(bubble)bubble.SetActive(Shielded && IsAlive && Phase==2);
            if(!local && previousClass!=ClassId && ClassId>0)
            {
                previousClass=ClassId;
                if(classModel)Destroy(classModel);
                var prefab=Resources.Load<GameObject>("NookoArt/Classes");
                if(prefab)
                {
                    classModel=Instantiate(prefab,transform,false);
                    string choice=ClassId==1?"Spicy":ClassId==2?"Mushroom":"Beef";
                    foreach(var node in classModel.GetComponentsInChildren<Transform>(true))
                        if(node.name.StartsWith("NOOKO_") && (node.name.Contains("Spicy")||node.name.Contains("Mushroom")||node.name.Contains("Beef")))node.gameObject.SetActive(node.name.Contains(choice));
                    foreach(var a in classModel.GetComponentsInChildren<Animation>())a.enabled=false;
                    var parts=classModel.GetComponentsInChildren<Renderer>();
                    if(parts.Length>0)
                    {
                        var bounds=parts[0].bounds;
                        foreach(var r in parts)bounds.Encapsulate(r.bounds);
                        classModel.transform.localScale*=1.8f/Mathf.Max(.01f,bounds.size.y);
                        bounds=parts[0].bounds;
                        foreach(var r in parts)bounds.Encapsulate(r.bounds);
                        classModel.transform.position+=transform.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    }
                }
            }
            if(classModel)classModel.SetActive(IsAlive);
            body.SetActive(!local && IsAlive && !classModel);
            if(seenShot!=ShotSerial){seenShot=ShotSerial;if(firstPerson)firstPerson.PlayShot();}
            viewModel.SetActive(local && IsAlive);
            hud.SetActive(local && IsAlive);
            heldPacket.SetActive(!local && IsAlive && HasNoodle);
            if (!local && HasNoodle)
            {
                heldRenderer.GetPropertyBlock(colors);
                colors.SetColor("_BaseColor", NoodleFlavorVisuals.PacketColor(HeldFlavor));
                heldRenderer.SetPropertyBlock(colors);
            }
            NoodleFlavor active = NoodleFlavor.Spicy;
            float remaining = 0f;
            for (int i = 0; i < 5; i++)
            {
                var flavor = (NoodleFlavor)i;
                float seconds = RemainingBoost(flavor);
                if (seconds > remaining) { remaining = seconds; active = flavor; }
            }
            feedback.SetExternalBoost(remaining > 0f, active);
            if (lastEatSerial != EatSerial)
            {
                lastEatSerial = EatSerial;
                if(local && firstPerson)firstPerson.Eat(LastEatenFlavor);
                else if(local) feedback.BeginEat(LastEatenFlavor);
            }
        }
    }
}










