using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleWar
{
    public sealed class NoodleInventory : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float boostDuration = 6f;
        [SerializeField, Min(1f)] private float boostedSpeed = 1.3f;
        [SerializeField, Range(0f, 1f)] private float boostedHeatDamage = .25f;
        [SerializeField, Min(1f)] private float boostedJump = 1.6f;
        [SerializeField, Range(0f, 1f)] private float boostedDefense = .55f;

        public event System.Action<NoodleFlavor> Eaten;
        private InputAction eatAction;
        private readonly float[] boostedUntil = new float[5];
        public bool HasNoodle { get; private set; }
        public NoodleFlavor HeldFlavor { get; private set; }
        public float HeldSince { get; private set; }
        public int Count => HasNoodle ? 1 : 0;
        public float BoostRemaining => GetBoostRemaining(ActiveBoostFlavor);
        public int ClassId { get; set; }
        public bool MushroomShieldFromClass { get; private set; }
        public void ActivateShield() { boostedUntil[3] = Mathf.Max(boostedUntil[3], Time.time + 2f); MushroomShieldFromClass = true; }
        public float SpeedMultiplier => ArenaRules.Speed(ClassId,GetBoostRemaining(NoodleFlavor.Spicy)>0f);
        public float HeatDamageMultiplier => GetBoostRemaining(NoodleFlavor.Spicy) > 0f ? boostedHeatDamage : 1f;
        public float JumpMultiplier => GetBoostRemaining(NoodleFlavor.Chicken) > 0f ? boostedJump : 1f;
        public float DamageMultiplier => GetBoostRemaining(NoodleFlavor.Beef) > 0f ? boostedDefense : 1f;
        public NoodleFlavor ActiveBoostFlavor
        {
            get
            {
                int latest = 0;
                for (int i = 1; i < boostedUntil.Length; i++)
                    if (boostedUntil[i] > boostedUntil[latest]) latest = i;
                return (NoodleFlavor)latest;
            }
        }

        private void Awake() => ResetForRespawn();

        private void Start()
        {
            var playerInput = GetComponent<PlayerInput>();
            if (playerInput != null) eatAction = playerInput.actions.FindAction("Player/Interact", true);
        }

        private void Update()
        {
            if (eatAction != null && Cursor.lockState == CursorLockMode.Locked && eatAction.WasPressedThisFrame())
                TryEat();
        }

        public float GetBoostRemaining(NoodleFlavor flavor) => Mathf.Max(0f, boostedUntil[(int)flavor] - Time.time);

        public bool DoubleReady { get; private set; }
        public int Ammo { get; private set; }
        public int ShotsFired { get; private set; }
        public bool TryShoot(out NoodleFlavor flavor)
        {
            flavor = HeldFlavor;
            if (!HasNoodle) return false;
            DoubleReady = false;
            ShotsFired++;
            if (--Ammo <= 0) HasNoodle = false;
            return true;
        }

        public bool TryConsume(out NoodleFlavor flavor)
        {
            flavor = HeldFlavor;
            if (!HasNoodle) return false;
            Ammo = 0;
            HasNoodle = false;
            return true;
        }

        public bool TryEat()
        {
            if (!TryConsume(out NoodleFlavor flavor)) return false;
            if (flavor == NoodleFlavor.Chicken) GetComponent<CombatHealth>()?.HealChicken();
            if (flavor == NoodleFlavor.Beef)
            {
                DoubleReady = ClassId != 3;
                if (ClassId == 3) GetComponent<CombatHealth>()?.HealChicken();
            }
            if (flavor == NoodleFlavor.Spicy) boostedUntil[0] = Time.time + 10f;
            if (flavor == NoodleFlavor.Mushroom || flavor == NoodleFlavor.Squid)
            {
                boostedUntil[3] = boostedUntil[4] = 0;
                boostedUntil[(int)flavor] = Time.time + (flavor == NoodleFlavor.Mushroom ? 5 : 7);
                if (flavor == NoodleFlavor.Mushroom) MushroomShieldFromClass = false;
            }
            Eaten?.Invoke(flavor);
            return true;
        }

        public bool TryCollect(NoodleFlavor flavor)
        {
            if (HasNoodle) return false;
            HeldFlavor = flavor;
            HasNoodle = true;
            Ammo = ArenaRules.Shots(ClassId,flavor,DoubleReady);

            HeldSince = Time.time;
            return true;
        }

        public void ResetForRespawn()
        {
            Ammo = 0;
            HasNoodle = false;
            HeldFlavor = NoodleFlavor.Spicy;
            DoubleReady = false;
            MushroomShieldFromClass = false;
            HeldSince = 0f;
            for (int i = 0; i < boostedUntil.Length; i++) boostedUntil[i] = 0f;
        }
    }
}







