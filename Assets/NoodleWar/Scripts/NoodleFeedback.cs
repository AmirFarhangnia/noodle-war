using UnityEngine;

namespace NoodleWar
{
    public sealed class NoodleFeedback : MonoBehaviour
    {
        [SerializeField] private NoodleInventory inventory;
        [SerializeField] private Transform eatVisual;
        [SerializeField] private Transform packetVisual;
        [SerializeField] private Renderer packetBody;
        [SerializeField] private CanvasGroup heatOverlay;
        [SerializeField] private ParticleSystem heatAura;
        [SerializeField, Min(.1f)] private float eatDuration = .65f;

        private readonly Vector3 loweredPosition = new Vector3(-.34f, -.47f, .52f);
        private readonly Vector3 mouthPosition = new Vector3(-.07f, -.18f, .33f);
        private readonly Quaternion loweredRotation = Quaternion.Euler(12f, -12f, 18f);
        private readonly Quaternion mouthRotation = Quaternion.Euler(-28f, -15f, -10f);
        private float eatStartedAt = -1f;
        private bool boostVisible;
        private NoodleFlavor boostFlavor;
        private MaterialPropertyBlock packetProperties;
        private UnityEngine.UI.RawImage overlayImage;

        private void Awake()
        {
            packetProperties = new MaterialPropertyBlock();
            overlayImage = heatOverlay.GetComponent<UnityEngine.UI.RawImage>();
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.Eaten += BeginEat;
            eatVisual.gameObject.SetActive(false);
            SetBoostVisible(false);
        }

        public bool UseCustomMeal { get; set; }
        public void BeginEat(NoodleFlavor flavor)
        {
            if (UseCustomMeal) return;
            packetBody.GetPropertyBlock(packetProperties);
            packetProperties.SetColor("_BaseColor", NoodleFlavorVisuals.PacketColor(flavor));
            packetBody.SetPropertyBlock(packetProperties);
            eatStartedAt = Time.time;
            eatVisual.localPosition = loweredPosition;
            eatVisual.localRotation = loweredRotation;
            packetVisual.localScale = Vector3.one;
            eatVisual.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (inventory != null) SetExternalBoost(inventory.BoostRemaining > 0f, inventory.ActiveBoostFlavor);
            if (boostVisible) heatOverlay.alpha = .72f + .18f * Mathf.Sin(Time.time * 4f);
            if (!boostVisible && eatStartedAt >= 0f) EndEat();
            if (eatStartedAt >= 0f) AnimateEat();
        }

        private void AnimateEat()
        {
            float progress = (Time.time - eatStartedAt) / eatDuration;
            if (progress >= 1f)
            {
                EndEat();
                return;
            }

            if (progress < .38f)
            {
                float raise = Mathf.SmoothStep(0f, 1f, progress / .38f);
                eatVisual.localPosition = Vector3.Lerp(loweredPosition, mouthPosition, raise);
                eatVisual.localRotation = Quaternion.Slerp(loweredRotation, mouthRotation, raise);
            }
            else if (progress < .66f)
            {
                float bite = (progress - .38f) / .28f;
                eatVisual.localPosition = mouthPosition + Vector3.up * (.025f * Mathf.Sin(bite * Mathf.PI));
                eatVisual.localRotation = mouthRotation;
                packetVisual.localScale = Vector3.one * Mathf.Lerp(1f, .35f, bite);
            }
            else
            {
                float lower = Mathf.SmoothStep(0f, 1f, (progress - .66f) / .34f);
                eatVisual.localPosition = Vector3.Lerp(mouthPosition, loweredPosition, lower);
                eatVisual.localRotation = Quaternion.Slerp(mouthRotation, loweredRotation, lower);
                packetVisual.localScale = Vector3.one * Mathf.Lerp(.35f, 0f, lower);
            }
        }

        private void EndEat()
        {
            eatStartedAt = -1f;
            eatVisual.gameObject.SetActive(false);
            packetVisual.localScale = Vector3.one;
        }

        public void SetExternalBoost(bool active, NoodleFlavor flavor)
        {
            if (active && flavor != boostFlavor)
            {
                boostFlavor = flavor;
                UpdateBoostColor();
            }
            if (active != boostVisible) SetBoostVisible(active);
        }

        private void SetBoostVisible(bool visible)
        {
            boostVisible = visible;
            heatOverlay.alpha = visible ? .9f : 0f;
            if (visible)
            {
                UpdateBoostColor();
                heatAura.Play();
            }
            else heatAura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void UpdateBoostColor()
        {

            Color color = NoodleFlavorVisuals.EffectColor(boostFlavor);
            overlayImage.color = color;
            var main = heatAura.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, .4f));
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.Eaten -= BeginEat;
            EndEat();
            SetBoostVisible(false);
        }
    }
}




