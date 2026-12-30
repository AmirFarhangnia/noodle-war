using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleWar
{
    [RequireComponent(typeof(PlayerInput))]
    public sealed class PrototypeBlaster : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform muzzle;
        [SerializeField] private PrototypeProjectile projectilePrefab;
        [SerializeField] private PrototypeProjectile chickenProjectilePrefab;
        [SerializeField] private PrototypeProjectile beefProjectilePrefab;
        [SerializeField, Min(0.1f)] private float shotsPerSecond = 4f;
        [SerializeField, Min(1f)] private float aimRange = 80f;

        public PrototypeProjectile TutorialProjectilePrefab => projectilePrefab;
        public event System.Action MeleeHit;
        private InputAction attack;
        private NoodleInventory inventory;
        private float nextShotTime;
        private bool waitForRelease;
        private float nextMeleeTime;

        private void Start()
        {
            attack = GetComponent<PlayerInput>().actions.FindAction("Player/Attack", true);
            inventory = GetComponent<NoodleInventory>();
        }

        private void LateUpdate()
        {
            if (Cursor.lockState != CursorLockMode.Locked ||
                (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                waitForRelease = true;
                return;
            }

            if (Keyboard.current?.fKey.wasPressedThisFrame == true && Time.time >= nextMeleeTime && Time.time >= nextShotTime)
            {
                nextMeleeTime = Time.time + 2f;
                nextShotTime = Mathf.Max(nextShotTime, Time.time + .6f);
                GetComponent<NWPracticeArt>()?.PlayMelee();
                var hit = NookoMelee.FirstHit(view.transform.position, view.transform.forward, transform);
                var target = hit ? hit.GetComponentInParent<CombatHealth>() : null;
                var source = GetComponent<CombatHealth>();
                if (target && target != source)
                {
                    target.TakeDamage(ArenaRules.MeleeDamage, false, source);
                    NookoSfx.Play("Melee hit", hit.ClosestPoint(view.transform.position));
                    MeleeHit?.Invoke();
                }
            }

            if (!attack.IsPressed())
            {
                waitForRelease = false;
                return;
            }

            if (waitForRelease || !attack.WasPressedThisFrame() || Time.time < nextShotTime)
                return;

            if (inventory == null || !inventory.TryShoot(out NoodleFlavor flavor)) return;
            nextShotTime = Time.time + 1f / shotsPerSecond;
            
            Shoot(GetSelectedProjectile(flavor), flavor);
            GetComponent<NWPracticeArt>()?.PlayShot();
        }

        private PrototypeProjectile GetSelectedProjectile(NoodleFlavor flavor)
        {
            switch (flavor)
            {
                case NoodleFlavor.Chicken: return chickenProjectilePrefab;
                case NoodleFlavor.Beef: return beefProjectilePrefab;
                default: return projectilePrefab;
            }
        }

        private void Shoot(PrototypeProjectile selectedProjectile, NoodleFlavor flavor)
        {
            Transform eye = view.transform;
            Vector3 eyeToMuzzle = muzzle.position - eye.position;
            if (PrototypeProjectile.TryFindHit(eye.position, eyeToMuzzle.normalized,
                    eyeToMuzzle.magnitude, selectedProjectile.Radius, transform, out RaycastHit blocked))
            {
                selectedProjectile.ApplyImpact(blocked.collider, blocked.point, transform, flavor);
                return;
            }

            Vector3 aimPoint = eye.position + eye.forward * aimRange;
            if (PrototypeProjectile.TryFindHit(eye.position, eye.forward, aimRange,
                    0f, transform, out RaycastHit aimHit))
            {
                aimPoint = aimHit.point;
                if (Vector3.Dot(aimPoint - muzzle.position, eye.forward) <= 0f)
                {
                    selectedProjectile.ApplyImpact(aimHit.collider, aimHit.point, transform, flavor);
                    return;
                }
            }

            Vector3 direction = (aimPoint - muzzle.position).normalized;
            var projectile = Instantiate(selectedProjectile, muzzle.position, Quaternion.LookRotation(direction));
            projectile.Flavor = flavor;
            projectile.Launch(transform, aimPoint);
        }
    }
}








