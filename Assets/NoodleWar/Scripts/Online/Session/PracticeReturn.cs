using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoodleWar.Online
{
    public sealed class PracticeReturn : MonoBehaviour
    {
        public static bool Open { get; private set; }

        public static void Toggle()
        {
            Open = !Open;
            Cursor.lockState = Open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Open;
        }

        private void OnDestroy() => Open = false;

        private void OnGUI() {
 NoodleWar.NookoComicUI.ApplyGUI();
            if (Open) DrawMenu(Toggle, () => { Open = false; SceneManager.LoadScene("MainMenu"); });
        }

        internal static void DrawMenu(System.Action resume, System.Action leave)
        {
            NoodleWar.NookoComicUI.ApplyGUI();
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(0,0,0,.62f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1600*scale)/2,(Screen.height-900*scale)/2,0), Quaternion.identity, Vector3.one*scale);
            GUI.color = NoodleWar.NookoComicUI.Ink;
            GUI.DrawTexture(new Rect(550,278,500,344),Texture2D.whiteTexture);
            GUI.color = NoodleWar.NookoComicUI.Paper;
            GUI.DrawTexture(new Rect(554,282,492,336),Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (NookoSettings.Visible)
            {
                NookoSettings.DrawPanel();
                GUI.matrix=oldMatrix;
                GUI.color=oldColor;
                return;
            }
            var title = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, font=Resources.Load<Font>("NookoUI/Bangers"), fontSize=40 };
            title.normal.textColor=NoodleWar.NookoComicUI.Red;
            GUI.Label(new Rect(578,305,444,65),"NOODLE WAR",title);
            if(MenuButton(new Rect(582,375,436,56),"RESUME")) { NookoSettings.Close(); resume(); }
            if(MenuButton(new Rect(582,447,436,56),"SETTINGS")) NookoSettings.Open();
            if(MenuButton(new Rect(582,519,436,56),"LEAVE MATCH")) { NookoSettings.Close(); leave(); }
            GUI.matrix=oldMatrix;
            GUI.color=oldColor;
        }

        private static bool MenuButton(Rect rect, string label)
        {
            GUI.color = NoodleWar.NookoComicUI.Ink;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = NoodleWar.NookoComicUI.Yellow;
            GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var style = new GUIStyle(GUI.skin.button);
            style.normal.background = null;
            style.hover.background = null;
            style.active.background = null;
            style.focused.background = null;
            style.normal.textColor = NoodleWar.NookoComicUI.Red;
            style.hover.textColor = NoodleWar.NookoComicUI.Red;
            style.active.textColor = NoodleWar.NookoComicUI.Red;
            return GUI.Button(rect, label, style);
        }
    }
}





