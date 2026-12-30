using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoodleWar
{
    public static class NookoSettings
    {
        const string SensKey = "Nooko.MouseSensitivity";
        const string VolumeKey = "Nooko.MasterVolume";
        const string FovKey = "Nooko.FieldOfView";
        const string InvertKey = "Nooko.InvertY";
        const string FullscreenKey = "Nooko.Fullscreen";
        public static bool Visible { get; private set; }
        static Image menuBlocker;
        public static float MouseSensitivity => PlayerPrefs.GetFloat(SensKey, .12f);
        public static bool InvertY => PlayerPrefs.GetInt(InvertKey, 0) != 0;
        public static float Volume => PlayerPrefs.GetFloat(VolumeKey, 1f);
        public static float FieldOfView => PlayerPrefs.GetFloat(FovKey, 75f);
        public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, 1) != 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Visible = false;
            AudioListener.volume = Volume;
            if (!Application.isEditor) Screen.fullScreen = Fullscreen;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Close();
            ApplyCameras();
        }
        public static void RegisterMenuBlocker(Image blocker)
        {
            menuBlocker = blocker;
            if (menuBlocker) menuBlocker.raycastTarget = Visible;
        }
        public static void Open()
        {
            Visible = true;
            if (menuBlocker) menuBlocker.raycastTarget = true;
        }
        public static void Close()
        {
            Visible = false;
            if (menuBlocker) menuBlocker.raycastTarget = false;
        }
        public static void ApplyCamera(Camera camera)
        {
            if (camera && !camera.orthographic) camera.fieldOfView = FieldOfView;
        }
        static void ApplyCameras()
        {
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                ApplyCamera(camera);
        }
        static void SetFloat(string key, float value)
        {
            if (Mathf.Abs(PlayerPrefs.GetFloat(key, value) - value) < .001f) return;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            if (key == VolumeKey) AudioListener.volume = value;
            if (key == FovKey) ApplyCameras();
        }
        static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
            if (key == FullscreenKey && !Application.isEditor) Screen.fullScreen = value;
        }
        static void Fill(Rect area, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }
        static bool Button(Rect area, string caption)
        {
            Fill(area, NookoComicUI.Ink);
            Fill(new Rect(area.x + 3, area.y + 3, area.width - 6, area.height - 6), NookoComicUI.Yellow);
            var style = new GUIStyle(GUI.skin.button)
            {
                font = Resources.Load<Font>("NookoUI/Bangers"),
                fontSize = 25,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.background = null;
            style.hover.background = null;
            style.active.background = null;
            style.normal.textColor = NookoComicUI.Red;
            style.hover.textColor = NookoComicUI.Red;
            style.active.textColor = NookoComicUI.Red;
            return GUI.Button(area, caption, style);
        }
        public static void DrawPanel()
        {
            NookoComicUI.ApplyGUI();
            Fill(new Rect(425, 123, 750, 654), NookoComicUI.Ink);
            Fill(new Rect(430, 128, 740, 644), NookoComicUI.Paper);
            var title = new GUIStyle(GUI.skin.label)
            {
                font = Resources.Load<Font>("NookoUI/Bangers"),
                fontSize = 55,
                alignment = TextAnchor.MiddleLeft
            };
            title.normal.textColor = NookoComicUI.Red;
            var text = new GUIStyle(GUI.skin.label) { fontSize = 24 };
            text.normal.textColor = NookoComicUI.Ink;
            GUI.Label(new Rect(475, 155, 640, 75), "SETTINGS", title);
            GUI.Label(new Rect(475, 239, 470, 36), "MOUSE SENSITIVITY", text);
            GUI.Label(new Rect(995, 239, 130, 36), MouseSensitivity.ToString("0.00"), text);
            SetFloat(SensKey, GUI.HorizontalSlider(new Rect(475, 285, 640, 28), MouseSensitivity, .04f, .35f));
            GUI.Label(new Rect(475, 337, 470, 36), "MASTER VOLUME", text);
            GUI.Label(new Rect(995, 337, 130, 36), Mathf.RoundToInt(Volume * 100) + "%", text);
            SetFloat(VolumeKey, GUI.HorizontalSlider(new Rect(475, 383, 640, 28), Volume, 0f, 1f));
            GUI.Label(new Rect(475, 435, 470, 36), "FIELD OF VIEW", text);
            GUI.Label(new Rect(995, 435, 130, 36), Mathf.RoundToInt(FieldOfView).ToString(), text);
            SetFloat(FovKey, GUI.HorizontalSlider(new Rect(475, 481, 640, 28), FieldOfView, 70f, 100f));
            if (Button(new Rect(475, 542, 305, 55), "INVERT Y: " + (InvertY ? "ON" : "OFF")))
                SetBool(InvertKey, !InvertY);
            if (Button(new Rect(810, 542, 305, 55), "FULLSCREEN: " + (Fullscreen ? "ON" : "OFF")))
                SetBool(FullscreenKey, !Fullscreen);
            if (Button(new Rect(475, 665, 640, 65), "BACK")) Close();
        }
    }
}
