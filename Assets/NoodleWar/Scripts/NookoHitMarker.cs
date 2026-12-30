using UnityEngine;

namespace NoodleWar
{
    // Confirmation for damage that actually passed health and protection checks.
    public sealed class NookoHitMarker : MonoBehaviour
    {
        private float until;
        private static Texture2D pixel;

        public void Flash()
        {
            until = Time.unscaledTime + .22f;
            NookoSfx.Play("Hit confirmed", transform.position);
        }

        private void OnGUI()
        {
            float opacity = Mathf.Clamp01((until - Time.unscaledTime) / .22f);
            if (opacity <= 0f) return;
            if (!pixel)
            {
                pixel = new Texture2D(1, 1);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
            }
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            var oldDepth = GUI.depth;
            GUI.matrix = Matrix4x4.identity;
            GUI.depth = -100;
            GUI.color = new Color(1f, .82f, .24f, opacity);
            float x = Screen.width * .5f, y = Screen.height * .5f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                GUI.DrawTexture(new Rect(x + sx * 10f - 2f, y + sy * 10f - 2f, 4f, 9f), pixel);
            GUI.depth = oldDepth;
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }
    }
}
