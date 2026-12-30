using System.Collections.Generic;
using UnityEngine;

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
            AudioSource.PlayClipAtPoint(clip, position, cue == "Hit confirmed" ? .25f : .38f);
        }

        private static AudioClip Make(string cue)
        {
            bool shot = cue.Contains("Muzzle");
            bool hit = cue.Contains("hit") || cue.Contains("impact") || cue.Contains("blast") || cue.Contains("splash");
            bool shield = cue.Contains("Shield");
            bool eat = cue.Contains("Eating");
            bool confirm = cue == "Hit confirmed";
            float seconds = confirm ? .10f : shot ? .18f : hit ? .22f : shield ? .28f : eat ? .26f : .18f;
            float start = confirm ? 850f : shot ? 310f : hit ? 180f : shield ? 560f : eat ? 420f : 400f;
            float end = confirm ? 1100f : shot ? 105f : hit ? 65f : shield ? 300f : eat ? 210f : 180f;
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
}
