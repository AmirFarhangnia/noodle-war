using UnityEngine;

namespace NoodleWar.Vfx3D
{
    /// <summary>Reusable visual prefab. Gameplay decides when and where to play it.</summary>
    public sealed class NativeComicEffect : MonoBehaviour
    {
        public string displayName;
        public string purpose;
        public float lifetime = .8f;
        public bool sustained;
        public ParticleSystem[] particles;
        public Transform shockwave;
        public Vector3 waveEnd = new Vector3(3, .04f, 3);
        public Renderer shield;
        public Transform[] orbitPieces;

        private MaterialPropertyBlock block;
        private float age;
        private float hitAge = 10;
        private Vector3 hitDirection = Vector3.forward;
        private bool running;

        public bool IsRunning => running;

        private void Awake() { block = new MaterialPropertyBlock(); }
        private void OnEnable() { Play(); }

        public void Play()
        {
            if (block == null) block = new MaterialPropertyBlock();
            age = 0;
            hitAge = 10;
            running = true;
            gameObject.SetActive(true);
            if (shockwave) shockwave.localScale = Vector3.one * .001f;
            if (particles != null)
                foreach (var system in particles)
                {
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    system.Play(true);
                }
        }

        public void Deflect(Vector3 point)
        {
            hitAge = 0;
            hitDirection = transform.InverseTransformPoint(point).normalized;
        }

        public void Stop()
        {
            running = false;
            if (particles != null)
                foreach (var system in particles)
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!running) return;
            age += Time.deltaTime;
            hitAge += Time.deltaTime;
            float t = Mathf.Clamp01(age / Mathf.Max(.05f, lifetime));
            if (shockwave)
            {
                float grow = 1 - Mathf.Pow(1 - t, 3);
                shockwave.localScale = Vector3.Lerp(Vector3.one * .01f, waveEnd, grow);
                var renderer = shockwave.GetComponent<Renderer>();
                renderer.GetPropertyBlock(block);
                block.SetFloat("_Opacity", Mathf.Clamp01((1 - t) * 2));
                renderer.SetPropertyBlock(block);
            }
            if (shield)
            {
                shield.GetPropertyBlock(block);
                block.SetFloat("_Age", age);
                block.SetFloat("_Hit", Mathf.Clamp01(1 - hitAge / .3f));
                block.SetVector("_HitDirection", new Vector4(hitDirection.x, hitDirection.y, hitDirection.z, 0));
                shield.SetPropertyBlock(block);
            }
            if (orbitPieces != null)
                for (int i = 0; i < orbitPieces.Length; i++)
                    orbitPieces[i].localRotation = Quaternion.Euler(0, age * (i % 2 == 0 ? 44 : -35), i * 18);
            if (!sustained && age >= lifetime) Stop();
        }
    }
}
