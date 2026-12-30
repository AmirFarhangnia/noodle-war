using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoodleWar
{
    // Small original game effects, generated once and reused without external assets.
    public static class NookoSfx
    {
        private const int Rate = 22050;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static void Play(string cue, Vector3 position)
        {
            if (!Application.isPlaying) return;
            if (!clips.TryGetValue(cue, out var clip)) clips[cue] = clip = Make(cue);
            // The hit confirmation is player feedback, so keep it audible even at long range.
            if (cue == "Hit confirmed" && Camera.main) position = Camera.main.transform.position;
            AudioSource.PlayClipAtPoint(clip, position, cue == "Hit confirmed" ? .5f : .48f);
        }

        private static AudioClip Make(string cue)
        {
            bool shot = cue.Contains("Muzzle");
            bool hit = cue.Contains("hit") || cue.Contains("impact") || cue.Contains("blast") || cue.Contains("splash");
            bool shield = cue.Contains("Shield");
            bool eat = cue.Contains("Eating");
            bool pickup = cue == "Pickup";
            bool melee = cue.Contains("Melee");
            bool confirm = cue == "Hit confirmed";
            float seconds = confirm ? .12f : shot ? .22f : hit ? .24f : shield ? .32f : eat ? .27f : pickup ? .20f : .18f;
            float start = confirm ? 850f : shot ? 350f : hit ? 190f : shield ? 620f : eat ? 420f : pickup ? 610f : melee ? 220f : 400f;
            float end = confirm ? 1100f : shot ? 95f : hit ? 55f : shield ? 290f : eat ? 210f : pickup ? 930f : melee ? 100f : 180f;
            int length = Mathf.CeilToInt(seconds * Rate);
            var samples = new float[length];
            uint noise = 1327;
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                phase += 2f * Mathf.PI * Mathf.Lerp(start, end, t) / Rate;
                noise = noise * 1664525u + 1013904223u;
                float hiss = ((noise >> 16) / 32767f) - 1f;
                float tone = Mathf.Sin(phase) + .25f * Mathf.Sin(phase * 2f);
                float mix = shot || hit ? .65f * tone + .35f * hiss : .85f * tone + .15f * hiss;
                float envelope = Mathf.Min(1f, t * 70f) * (1f - t) * (1f - t);
                samples[i] = mix * envelope * .5f;
            }
            var clip = AudioClip.Create("NOOKO " + cue, length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }

    // A quiet, original loop generated at runtime so builds need no external audio files.
    internal sealed class NookoMusic : MonoBehaviour
    {
        private static NookoMusic instance;
        private AudioSource source;
        private const int MusicRate = 22050;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance) return;
            var root = new GameObject("NOOKO Music");
            DontDestroyOnLoad(root);
            root.AddComponent<NookoMusic>();
        }

        private void Awake()
        {
            instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = MakeLoop();
            source.Play();
            SceneManager.activeSceneChanged += SceneChanged;
            SceneChanged(default, SceneManager.GetActiveScene());
        }

        private void SceneChanged(Scene previous, Scene current)
        {
            RefreshVolume();
        }

        internal static void RefreshVolume()
        {
            if (instance && instance.source)
                instance.source.volume = (SceneManager.GetActiveScene().name == "MainMenu" ? .11f : .065f) * NookoSettings.MusicVolume;
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (instance == this) instance = null;
        }

        private static AudioClip MakeLoop()
        {
            const float beat = .5f;
            const int beats = 16;
            int count = Mathf.RoundToInt(MusicRate * beat * beats);
            var data = new float[count];
            float[] roots = { 146.83f, 130.81f, 98f, 110f };
            int[] notes = { 0, 7, 3, 10, 7, 3, 0, 5, 0, 7, 5, 3, 10, 7, 3, 5 };
            uint noise = 73421;
            for (int i = 0; i < count; i++)
            {
                float time = i / (float)MusicRate;
                int step = Mathf.FloorToInt(time / beat);
                float beatTime = time - step * beat;
                float root = roots[step / 4];
                float lead = root * 2f * Mathf.Pow(2f, notes[step] / 12f);
                float pluckEnv = Mathf.Exp(-beatTime * 10f);
                float pluck = (Mathf.Sin(2f * Mathf.PI * lead * beatTime) +
                               .32f * Mathf.Sin(4f * Mathf.PI * lead * beatTime)) * pluckEnv;
                float bassTime = time % (beat * 2f);
                float bass = Mathf.Sin(2f * Mathf.PI * root * bassTime) * Mathf.Exp(-bassTime * 3f);
                noise = noise * 1664525u + 1013904223u;
                float hiss = ((noise >> 16) / 32767f - 1f);
                float tickTime = time % beat;
                float tick = hiss * Mathf.Exp(-tickTime * 75f);
                data[i] = Mathf.Clamp((pluck * .13f + bass * .17f + tick * .025f) *
                    Mathf.Min(1f, time * 12f) * Mathf.Min(1f, (count-i)/(MusicRate*.05f)), -.8f, .8f);
            }
            var clip = AudioClip.Create("NOOKO Market Loop", count, 1, MusicRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
