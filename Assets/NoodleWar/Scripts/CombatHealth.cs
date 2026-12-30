using UnityEngine;
using UnityEngine.AI;

namespace NoodleWar
{
    public sealed class CombatHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float respawnProtection = 1.5f;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private NoodleInventory inventory;
        private FirstPersonController controller;
        private NavMeshAgent navigator;
        private float protectedUntil;
        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public int Defeats { get; private set; }
        public int Deaths { get; private set; }

        private void Awake()
        {
            maxHealth = ArenaRules.MaxHealth;
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            inventory = GetComponent<NoodleInventory>();
            controller = GetComponent<FirstPersonController>();
            navigator = GetComponent<NavMeshAgent>();
            CurrentHealth = maxHealth;
        }

        public void HealChicken() => CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + 30f);

        public void TakeDamage(float amount, bool heat, CombatHealth source)
        {
            if (amount <= 0f || Time.time < protectedUntil ||
                (inventory != null && inventory.GetBoostRemaining(NoodleFlavor.Mushroom) > 0f)) return;
            if (inventory != null)
            {
                amount *= inventory.DamageMultiplier;
                if (heat) amount *= inventory.HeatDamageMultiplier;
            }
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            if (source != null && source != this)
            {
                var sourceCamera = source.GetComponentInChildren<Camera>();
                if (sourceCamera && sourceCamera.enabled)
                {
                    var marker = sourceCamera.GetComponent<NookoHitMarker>() ??
                        sourceCamera.gameObject.AddComponent<NookoHitMarker>();
                    marker.Flash();
                }
            }
            if (controller != null)
            {
                var eye = GetComponentInChildren<Camera>();
                if (eye)
                {
                    var flash = eye.GetComponent<NookoHitFlash>() ?? eye.gameObject.AddComponent<NookoHitFlash>();
                    flash.Flash();
                }
            }
            if (CurrentHealth > 0f) return;

            Deaths++;
            if (source != null && source != this) source.Defeats++;
            if (controller != null) controller.ResetPose(spawnPosition, spawnRotation);
            else if (navigator != null && navigator.isOnNavMesh)
            {
                navigator.baseOffset = 0f;
                navigator.ResetPath();
                navigator.Warp(spawnPosition);
                transform.rotation = spawnRotation;
            }
            else transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            if (inventory != null) inventory.ResetForRespawn();
            CurrentHealth = maxHealth;
            protectedUntil = Time.time + respawnProtection;
        }
    }
}





