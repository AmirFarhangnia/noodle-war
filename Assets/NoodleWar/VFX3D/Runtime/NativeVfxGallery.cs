using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleWar.Vfx3D
{
    public sealed class NativeVfxGallery : MonoBehaviour
    {
        public NativeComicEffect[] examples;
        public Camera view;
        public Transform cup;
        public int selected;
        public bool autoReplay = true;
        public bool orbit;
        private float next;
        private float yaw = 28;
        private GUIStyle title, caption;

        private void Start()
        {
            Application.runInBackground = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Select(selected);
        }

        public void Select(int index)
        {
            if (examples == null || examples.Length == 0) return;
            selected = (index + examples.Length) % examples.Length;
            foreach (var fx in examples) fx.gameObject.SetActive(false);
            examples[selected].gameObject.SetActive(true);
            examples[selected].Play();
            next = Time.time + examples[selected].lifetime + .7f;
            if (cup) cup.gameObject.SetActive((selected >= 7 && selected <= 10) || selected == 14 || selected == 15);
        }

        private void Update()
        {
            if (examples == null || examples.Length == 0) return;
            var keyboard = Keyboard.current;
            if (keyboard?.rightArrowKey.wasPressedThisFrame == true) Select(selected + 1);
            if (keyboard?.leftArrowKey.wasPressedThisFrame == true) Select(selected - 1);
            if (keyboard?.spaceKey.wasPressedThisFrame == true) Replay();
            if (keyboard?.oKey.wasPressedThisFrame == true) orbit = !orbit;
            if (keyboard?.rKey.wasPressedThisFrame == true) Reflect();
            if (autoReplay && !examples[selected].sustained && Time.time >= next) Replay();
            if (orbit) yaw += Time.deltaTime * 16;
            if (selected == 1)
                examples[selected].transform.position = new Vector3(Mathf.Sin(Time.time * 2) * 1.15f, 1 + Mathf.Cos(Time.time * 2) * .25f, 0);
            if (view)
            {
                var target = new Vector3(0, 1, 0);
                view.transform.position = target + Quaternion.Euler(16, yaw, 0) * new Vector3(0, 0, -6.8f);
                view.transform.LookAt(target);
            }
        }

        public void Replay()
        {
            examples[selected].Play();
            next = Time.time + examples[selected].lifetime + .7f;
        }

        public void Reflect()
        {
            examples[selected].Deflect(new Vector3(0, 1.2f, -.85f));
        }

        private void OnGUI()
        {
            if (examples == null || examples.Length == 0) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
                caption = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            }
            GUI.color = new Color(.13f, .17f, .15f);
            GUILayout.BeginArea(new Rect(24, 20, 600, 150));
            GUILayout.Label("NOOKO · Native 3D effects", title);
            GUILayout.Label(examples[selected].displayName + "   " + (selected + 1) + "/" + examples.Length, title);
            GUILayout.Label(examples[selected].purpose, caption);
            GUILayout.EndArea();
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(24, Screen.height - 98, 780, 80), GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous / Left", GUILayout.Height(32))) Select(selected - 1);
            if (GUILayout.Button("Replay / Space", GUILayout.Height(32))) Replay();
            if (GUILayout.Button("Next / Right", GUILayout.Height(32))) Select(selected + 1);
            if (GUILayout.Button("Shield contact / R", GUILayout.Height(32))) Reflect();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            autoReplay = GUILayout.Toggle(autoReplay, "Auto replay");
            orbit = GUILayout.Toggle(orbit, "Orbit camera / O");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
