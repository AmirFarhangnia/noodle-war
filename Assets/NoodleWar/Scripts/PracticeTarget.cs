using UnityEngine;

namespace NoodleWar
{
    [RequireComponent(typeof(Renderer))]
    public sealed class PracticeTarget : MonoBehaviour
    {
        [SerializeField] private Color hitColor = new Color(0.3f, 1f, 0.35f);
        [SerializeField, Min(0.01f)] private float flashDuration = 0.3f;
        [SerializeField] private int hitCount;

        private Renderer targetRenderer;
        private MaterialPropertyBlock properties;
        private Color normalColor;
        private float flashUntil;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public int HitCount => hitCount;

        private void Awake()
        {
            targetRenderer = GetComponent<Renderer>();
            properties = new MaterialPropertyBlock();
            normalColor = targetRenderer.sharedMaterial.GetColor(BaseColor);
        }

        public void RegisterHit()
        {
            hitCount++;
            flashUntil = Time.time + flashDuration;
            SetColor(hitColor);
        }

        private void Update()
        {
            if (flashUntil > 0f && Time.time >= flashUntil)
            {
                flashUntil = 0f;
                SetColor(normalColor);
            }
        }

        private void SetColor(Color color)
        {
            targetRenderer.GetPropertyBlock(properties);
            properties.SetColor(BaseColor, color);
            targetRenderer.SetPropertyBlock(properties);
        }
    }
}
