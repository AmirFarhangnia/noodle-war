using UnityEngine;

namespace NoodleWar
{
    // Local view feedback. Never changes game health or network state.
    public sealed class NookoHitFlash : MonoBehaviour
    {
        private float until;
        private static Texture2D pixel;

        public void Flash() => until = Time.unscaledTime + .42f;

        private void OnGUI()
        {
            float t = Mathf.Clamp01((until - Time.unscaledTime) / .42f);
            if (t <= 0) return;
            if (!pixel)
            {
                pixel = new Texture2D(1, 1);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
            }
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.depth = -90;
            var old = GUI.color;
            GUI.color = new Color(.90f, .08f, .07f, .62f * t);
            float edge = Mathf.Max(24, Mathf.Min(Screen.width, Screen.height) * .075f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, edge), pixel);
            GUI.DrawTexture(new Rect(0, 0, edge, Screen.height), pixel);
            GUI.DrawTexture(new Rect(0, Screen.height - edge, Screen.width, edge), pixel);
            GUI.DrawTexture(new Rect(Screen.width - edge, 0, edge, Screen.height), pixel);
            GUI.color = old;
            GUI.matrix = oldMatrix;
        }
    }
}

