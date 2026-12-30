using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoodleWar
{
    public sealed class NookoComicUI : MonoBehaviour
    {
        public static readonly Color Ink = new Color(.12f, .16f, .14f);
        public static readonly Color Red = new Color(.72f, .13f, .13f);
        public static readonly Color Paper = new Color(1f, .97f, .88f);
        public static readonly Color Yellow = new Color(1f, .82f, .24f);
        private static Font displayFont;
        private static Font bodyFont;
        private static GUISkin comicSkin;
        private static Texture2D cardButton;
        private static Texture2D selectedCardButton;
        private bool menuBuilt;
        private float nextStyleUpdate;

        private void OnEnable() => SceneManager.sceneLoaded += StyleLoadedScene;
        private void OnDisable() => SceneManager.sceneLoaded -= StyleLoadedScene;
        private void StyleLoadedScene(Scene scene, LoadSceneMode mode)
        {
            menuBuilt = false;
            nextStyleUpdate = 0f;
            Update();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<NookoComicUI>()) return;
            var instance = new GameObject("NOOKO UI");
            DontDestroyOnLoad(instance);
            instance.AddComponent<NookoComicUI>();
        }

        public static void ApplyGUI()
        {
            if (!comicSkin)
            {
                comicSkin = Instantiate(GUI.skin);
                comicSkin.font = BodyFont;
                comicSkin.label.font = BodyFont;
                comicSkin.label.fontSize = 19;
                comicSkin.label.normal.textColor = Ink;
                comicSkin.label.wordWrap = true;
                comicSkin.box.normal.background = Solid(Paper);
                comicSkin.box.normal.textColor = Ink;
                comicSkin.box.padding = new RectOffset(20, 20, 18, 18);
                comicSkin.button.normal.background = Solid(Yellow);
                comicSkin.button.hover.background = Solid(Paper);
                comicSkin.button.normal.textColor = Red;
                comicSkin.button.hover.textColor = Red;
                comicSkin.button.font = DisplayFont;
                comicSkin.button.fontSize = 25;
                comicSkin.button.fixedHeight = 46;
                comicSkin.button.margin = new RectOffset(3, 3, 7, 7);
            }
            GUI.skin = comicSkin;
            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;
            GUI.contentColor = Color.white;
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static Font DisplayFont => displayFont ? displayFont : displayFont = Resources.Load<Font>("NookoUI/Bangers");
        private static Font BodyFont => bodyFont ? bodyFont : bodyFont = Resources.Load<Font>("NookoUI/Barlow");

        private static void Place(RectTransform rect, float x, float y, float width, float height, bool bottom = false)
        {
            rect.anchorMin = rect.anchorMax = bottom ? Vector2.zero : new Vector2(0, 1);
            rect.pivot = bottom ? Vector2.zero : new Vector2(0, 1);
            rect.anchoredPosition = bottom ? new Vector2(x, y) : new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;
        }

        private static void StylePanel(Image image, Color color)
        {
            image.color = color;
            image.raycastTarget = image.GetComponent<Selectable>() != null;
            var outline = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(3, -3);
        }

        private static Text Label(Transform parent, string name, string content, float x, float y, float width, float height, int size, bool title = false)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var label = obj.GetComponent<Text>();
            label.text = content;
            label.font = title ? DisplayFont : BodyFont;
            label.fontSize = size;
            label.color = title ? Red : Ink;
            label.raycastTarget = false;
            Place(label.rectTransform, x, y, width, height);
            return label;
        }

        private static void Fill(Rect area, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static GUIStyle CopyStyle(GUIStyle source, Font font, int size, Color color, TextAnchor alignment)
        {
            var style = new GUIStyle(source);
            style.font = font;
            style.fontSize = size;
            style.normal.textColor = color;
            style.alignment = alignment;
            style.wordWrap = false;
            return style;
        }

        // Drawn in the same 1600 x 900 coordinate system as the Figma class screen.
        public static int DrawClassSelection(string subtitle, int seconds, int currentClass)
        {
            ApplyGUI();
            Fill(new Rect(0, 0, 1600, 900), new Color(.96f, .95f, .91f));
            var display = CopyStyle(GUI.skin.label, DisplayFont, 76, Red, TextAnchor.MiddleLeft);
            var body = CopyStyle(GUI.skin.label, BodyFont, 26, Ink, TextAnchor.MiddleLeft);
            GUI.Label(new Rect(64, 35, 112, 42), "NOOKO", CopyStyle(body, DisplayFont, 26, Red, TextAnchor.MiddleLeft));
            GUI.Label(new Rect(176, 44, 230, 28), "Noodle War", CopyStyle(body, BodyFont, 20, Ink, TextAnchor.MiddleLeft));
            GUI.Label(new Rect(64, 113, 950, 104), "PICK YOUR CUP", display);
            GUI.Label(new Rect(68, 214, 960, 42), subtitle, body);
            if (seconds >= 0)
            {
                GUI.Label(new Rect(1380, 108, 170, 80), seconds.ToString("00"), CopyStyle(display, DisplayFont, 72, Ink, TextAnchor.MiddleRight));
                GUI.Label(new Rect(1374, 192, 180, 34), "SECONDS LEFT", CopyStyle(body, BodyFont, 21, Ink, TextAnchor.MiddleRight));
            }
            var titles = new[] { "SPICY", "MUSHROOM", "BEEF" };
            var effects = new[] { "Run faster all round", "Press Q to raise your shield", "Fire twice per noodle" };
            var notes = new[] { "Your movement speed is increased.", "Reflect shots. Recharges in 12 seconds.", "Eat beef to heal 30 HP instead." };
            var colors = new[] { new Color(1f, .77f, .68f), new Color(.60f, .78f, .37f), Yellow };
            if (!cardButton) cardButton = Solid(Paper);
            if (!selectedCardButton) selectedCardButton = Solid(new Color(.51f, .72f, .30f));
            var button = CopyStyle(GUI.skin.button, DisplayFont, 30, Ink, TextAnchor.MiddleCenter);
            button.normal.background = cardButton;
            button.hover.background = cardButton;
            button.active.background = cardButton;
            button.hover.textColor = Red;
            int chosen = 0;
            for (int i = 0; i < 3; i++)
            {
                float x = 64 + i * 504;
                Fill(new Rect(x, 296, 472, 416), Ink);
                Fill(new Rect(x + 4, 300, 464, 408), colors[i]);
                Fill(new Rect(x + 24, 320, 424, 8), Ink);
                GUI.Label(new Rect(x + 32, 365, 400, 30), "CLASS " + (i + 1), CopyStyle(body, BodyFont, 22, Ink, TextAnchor.MiddleLeft));
                GUI.Label(new Rect(x + 32, 400, 408, 94), titles[i], CopyStyle(display, DisplayFont, 72, Ink, TextAnchor.MiddleLeft));
                GUI.Label(new Rect(x + 32, 500, 400, 36), effects[i], CopyStyle(body, BodyFont, 29, Ink, TextAnchor.MiddleLeft));
                GUI.Label(new Rect(x + 32, 552, 400, 30), notes[i], CopyStyle(body, BodyFont, 19, Ink, TextAnchor.MiddleLeft));
                Fill(new Rect(x + 32, 616, 408, 64), Ink);
                string caption = currentClass == i + 1 ? "SELECTED" : "CHOOSE " + titles[i];
                button.normal.background = currentClass == i + 1 ? selectedCardButton : cardButton;
                button.hover.background = button.normal.background;
                if (GUI.Button(new Rect(x + 36, 620, 400, 56), caption, button)) chosen = i + 1;
            }
            GUI.Label(new Rect(64, 837, 900, 33), "Your class lasts for this round. Choose freely next round.", CopyStyle(body, BodyFont, 20, Ink, TextAnchor.MiddleLeft));
            return chosen;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextStyleUpdate) return;
            nextStyleUpdate = Time.unscaledTime + .5f;
            bool mainMenu = SceneManager.GetActiveScene().name == "MainMenu";
            if (!mainMenu) menuBuilt = false;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.WorldSpace) continue;
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1600, 900);
                    scaler.matchWidthOrHeight = .5f;
                }
                foreach (var button in canvas.GetComponentsInChildren<Button>(true))
                {
                    if (button.image) StylePanel(button.image, Yellow);
                    var label = button.GetComponentInChildren<Text>(true);
                    if (label)
                    {
                        label.font = DisplayFont;
                        label.fontSize = 27;
                        label.color = Red;
                    }
                }
            }
            if (mainMenu && !menuBuilt && FindFirstObjectByType<UnityOnline.UgsMenu>())
            {
                BuildMenu();
                menuBuilt = true;
            }
        }

        private void BuildMenu()
        {
            var controller = FindFirstObjectByType<UnityOnline.UgsMenu>();
            var canvas = controller.GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            if (!canvas) return;

            foreach (var label in canvas.GetComponentsInChildren<Text>(true))
                if (label.text.Contains("NOODLE WAR") || label.text.Contains("ONLINE ARENA"))
                    label.gameObject.SetActive(false);

            foreach (var oldImage in canvas.GetComponentsInChildren<Image>(true))
                if (!oldImage.GetComponentInParent<Selectable>()) oldImage.enabled = false;

            var imageObject = new GameObject("NOOKO Shop Art", typeof(RectTransform), typeof(RawImage));
            imageObject.transform.SetParent(canvas.transform, false);
            imageObject.transform.SetAsFirstSibling();
            var background = imageObject.GetComponent<RectTransform>();
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            var raw = imageObject.GetComponent<RawImage>();
            raw.texture = Resources.Load<Texture2D>("NookoUI/Shop");
            raw.raycastTarget = false;

            Label(canvas.transform, "NOOKO title", "NOODLE\nWAR", 64, 82, 530, 318, 145, true);
            Label(canvas.transform, "Tagline", "One cup. Two ways to cause trouble.", 68, 440, 520, 40, 26);

            var type = typeof(UnityOnline.UgsMenu);
            T Field<T>(string name) where T : Object =>
                type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(controller) as T;

            string[] names = { "hostButton", "joinButton", "practiceButton", "testButton" };
            string[] labels = { "Create online", "Join room", "Practice", "Host LAN" };
            for (int i = 0; i < names.Length; i++)
            {
                var button = Field<Button>(names[i]);
                button.transform.SetParent(canvas.transform, false);
                Place(button.GetComponent<RectTransform>(), 68 + (i % 2) * 265, 510 + (i / 2) * 74, 250, 58);
                button.GetComponentInChildren<Text>(true).text = labels[i];
            }

            var tutorialSource = Field<Button>("practiceButton");
            var tutorial = Instantiate(tutorialSource, canvas.transform);
            tutorial.name = "Tutorial Button";
            Place(tutorial.GetComponent<RectTransform>(), 618, 584, 250, 58);
            tutorial.GetComponentInChildren<Text>(true).text = "Tutorial";
            tutorial.onClick = new Button.ButtonClickedEvent();
            tutorial.onClick.AddListener(() => { NoodleTutorial.Requested=true; SceneManager.LoadScene("GrayboxArena"); });
            var settingsButton = Instantiate(tutorialSource, canvas.transform);
            settingsButton.name = "Settings Button";
            Place(settingsButton.GetComponent<RectTransform>(), 618, 510, 250, 58);
            settingsButton.GetComponentInChildren<Text>(true).text = "Settings";
            settingsButton.onClick = new Button.ButtonClickedEvent();
            settingsButton.onClick.AddListener(NookoSettings.Open);
            var input = Field<InputField>("codeField");
            input.transform.SetParent(canvas.transform, false);
            Place(input.GetComponent<RectTransform>(), 68, 664, 515, 56);
            if (input.image) StylePanel(input.image, Paper);
            input.textComponent.color = Ink;
            input.textComponent.font = BodyFont;
            if (input.placeholder is Text placeholder)
            {
                placeholder.color = new Color(.44f, .49f, .47f);
                placeholder.font = BodyFont;
                placeholder.text = "Room code or LAN IP";
            }

            var status = Field<Text>("status");
            status.transform.SetParent(canvas.transform, false);
            Place(status.rectTransform, 68, 739, 530, 92);
            status.font = BodyFont;
            status.fontSize = 19;
            status.alignment = TextAnchor.UpperLeft;
            status.color = Red;
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            status.verticalOverflow = VerticalWrapMode.Truncate;
            foreach (var effect in status.GetComponents<BaseMeshEffect>()) effect.enabled = false;
            var vpnNote = Label(canvas.transform, "VPN note", "USE A VPN IF YOU LIVE IN IRAN", 68, 725, 515, 30, 16);
            vpnNote.color = new Color(.72f, .13f, .13f);
            vpnNote.alignment = TextAnchor.MiddleCenter;
            var blockerObject = new GameObject("NOOKO Settings Modal Blocker",
                typeof(RectTransform), typeof(Image));
            blockerObject.transform.SetParent(canvas.transform, false);
            var blockerRect = blockerObject.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = blockerRect.offsetMax = Vector2.zero;
            var blocker = blockerObject.GetComponent<Image>();
            blocker.color = Color.clear;
            NookoSettings.RegisterMenuBlocker(blocker);

            var lanOverlay = new GameObject("LAN connection guide", typeof(RectTransform), typeof(Image));
            lanOverlay.transform.SetParent(canvas.transform, false);
            var overlayRect = lanOverlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
            var overlayImage = lanOverlay.GetComponent<Image>();
            overlayImage.color = new Color(0, 0, 0, .68f);
            overlayImage.raycastTarget = true;

            var guidePanel = new GameObject("LAN guide card", typeof(RectTransform), typeof(Image));
            guidePanel.transform.SetParent(lanOverlay.transform, false);
            Place(guidePanel.GetComponent<RectTransform>(), 465, 208, 670, 485);
            StylePanel(guidePanel.GetComponent<Image>(), Paper);
            Label(guidePanel.transform, "Heading", "PLAY TOGETHER ON LAN", 34, 24, 605, 58, 38, true);
            var steps = Label(guidePanel.transform, "Steps",
                "1  Connect all PCs to the same Wi-Fi or local network.\n\n" +
                "2  One player selects HOST LAN below.\n\n" +
                "3  Others enter the host PC's local IP in the room field, then select JOIN ROOM.\n\n" +
                "Port: 7777  |  If joining fails, allow the game through Windows Firewall.",
                35, 101, 600, 263, 21);
            steps.alignment = TextAnchor.UpperLeft;
            steps.horizontalOverflow = HorizontalWrapMode.Wrap;
            steps.verticalOverflow = VerticalWrapMode.Overflow;

            Button GuideButton(string name, string text, float x, System.Action action)
            {
                var button = Instantiate(tutorialSource, guidePanel.transform);
                button.name = name;
                Place(button.GetComponent<RectTransform>(), x, 395, 185, 56);
                button.GetComponentInChildren<Text>(true).text = text;
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => action());
                return button;
            }
            GuideButton("Host LAN", "HOST LAN", 35, () => { lanOverlay.SetActive(false); controller.HostLan(); });
            GuideButton("Enter IP", "ENTER IP", 242, () => { lanOverlay.SetActive(false); input.ActivateInputField(); });
            GuideButton("Close guide", "BACK", 449, () => lanOverlay.SetActive(false));
            lanOverlay.SetActive(false);
            var lanButton = Field<Button>("testButton");
            lanButton.onClick.RemoveAllListeners();
            lanButton.onClick.AddListener(() => lanOverlay.SetActive(true));

            var creditsButton = Instantiate(tutorialSource, canvas.transform);
            creditsButton.name = "Credits Button";
            Place(creditsButton.GetComponent<RectTransform>(), 1370, 824, 165, 48, true);
            creditsButton.GetComponentInChildren<Text>(true).text = "Credits";

            var creditsOverlay = new GameObject("Credits overlay", typeof(RectTransform), typeof(Image));
            creditsOverlay.transform.SetParent(canvas.transform, false);
            var creditsRect = creditsOverlay.GetComponent<RectTransform>();
            creditsRect.anchorMin = Vector2.zero;
            creditsRect.anchorMax = Vector2.one;
            creditsRect.offsetMin = creditsRect.offsetMax = Vector2.zero;
            var creditsShade = creditsOverlay.GetComponent<Image>();
            creditsShade.color = new Color(0, 0, 0, .68f);
            creditsShade.raycastTarget = true;

            var creditsCard = new GameObject("Credits card", typeof(RectTransform), typeof(Image));
            creditsCard.transform.SetParent(creditsOverlay.transform, false);
            Place(creditsCard.GetComponent<RectTransform>(), 490, 285, 620, 330);
            StylePanel(creditsCard.GetComponent<Image>(), Paper);
            var creditsTitle = Label(creditsCard.transform, "Credits title", "CREDITS", 35, 32, 550, 55, 42, true);
            creditsTitle.alignment = TextAnchor.MiddleCenter;
            var creator = Label(creditsCard.transform, "Creator name", "AMIR HOSSEIN FARHANGNIA", 40, 115, 540, 42, 27, true);
            creator.alignment = TextAnchor.MiddleCenter;
            var profile = Label(creditsCard.transform, "LinkedIn profile", "LINKEDIN PROFILE", 40, 175, 540, 35, 20);
            profile.alignment = TextAnchor.MiddleCenter;
            var profileButton = Instantiate(tutorialSource, creditsCard.transform);
            profileButton.name = "Open LinkedIn";
            Place(profileButton.GetComponent<RectTransform>(), 172, 218, 276, 52);
            profileButton.GetComponentInChildren<Text>(true).text = "OPEN LINKEDIN";
            profileButton.onClick = new Button.ButtonClickedEvent();
            profileButton.onClick.AddListener(() => Application.OpenURL("https://www.linkedin.com/in/amir-hossein-farhangnia-6465ab215"));
            var creditsBack = Instantiate(tutorialSource, creditsCard.transform);
            creditsBack.name = "Credits back";
            Place(creditsBack.GetComponent<RectTransform>(), 172, 272, 276, 42);
            creditsBack.GetComponentInChildren<Text>(true).text = "BACK";
            creditsBack.onClick = new Button.ButtonClickedEvent();
            creditsBack.onClick.AddListener(() => creditsOverlay.SetActive(false));
            creditsOverlay.SetActive(false);
            creditsButton.onClick.RemoveAllListeners();
            creditsButton.onClick.AddListener(() => creditsOverlay.SetActive(true));
        }

        private void OnGUI()
        {
            if (!NookoSettings.Visible || SceneManager.GetActiveScene().name != "MainMenu") return;
            ApplyGUI();
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, .66f));
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * scale) / 2,
                (Screen.height - 900 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            NookoSettings.DrawPanel();
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private static Image EnsurePanel(Canvas canvas, string name, float x, float y, float width, float height, bool bottom)
        {
            var existing = canvas.transform.Find(name);
            if (!existing)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(canvas.transform, false);
                existing = obj.transform;
            }
            var image = existing.GetComponent<Image>();
            StylePanel(image, Paper);
            Place((RectTransform)existing, x, y, width, height, bottom);
            return image;
        }

        private static Text HudLabel(Canvas canvas, string name, string value, float x, float y, float width, float height, int size, Color color, bool bottom = false)
        {
            var existing = canvas.transform.Find(name);
            var label = existing ? existing.GetComponent<Text>() : Label(canvas.transform, name, value, x, y, width, height, size);
            label.text = value;
            label.font = size >= 30 ? DisplayFont : BodyFont;
            label.fontSize = size;
            label.color = color;
            label.raycastTarget = false;
            label.alignment = TextAnchor.MiddleLeft;
            Place(label.rectTransform, x, y, width, height, bottom);
            return label;
        }

        private static Sprite ringSprite;

        private static void EnsureCrosshair(Canvas canvas)
        {
            if (canvas.transform.Find("NOOKO Circular Crosshair")) return;
            foreach (var image in canvas.GetComponentsInChildren<Image>(true))
                if (image.name.StartsWith("Crosshair ")) image.enabled = false;
            if (!ringSprite)
            {
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                texture.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    Color color = Mathf.Abs(radius - 23f) < 1.5f ? Ink :
                        Mathf.Abs(radius - 20.5f) < 1.7f ? Color.white :
                        radius < 2.4f ? Red : Color.clear;
                    texture.SetPixel(x, y, color);
                }
                texture.Apply();
                ringSprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
            }
            var item = new GameObject("NOOKO Circular Crosshair", typeof(RectTransform), typeof(Image));
            item.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(48, 48);
            var imageView = item.GetComponent<Image>();
            imageView.sprite = ringSprite;
            imageView.raycastTarget = false;
        }

        private static readonly Sprite[] flavorIcons = new Sprite[5];

        private static void Oval(Texture2D texture, float cx, float cy, float rx, float ry, Color color)
        {
            for (int y = Mathf.Max(0, Mathf.FloorToInt(cy - ry)); y <= Mathf.Min(63, Mathf.CeilToInt(cy + ry)); y++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(cx - rx)); x <= Mathf.Min(63, Mathf.CeilToInt(cx + rx)); x++)
                    if (Mathf.Pow((x - cx) / rx, 2) + Mathf.Pow((y - cy) / ry, 2) <= 1f)
                        texture.SetPixel(x, y, color);
        }

        private static void Brush(Texture2D texture, Vector2 from, Vector2 to, float radius, Color color)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(from, to) * 2f);
            for (int i = 0; i <= steps; i++)
            {
                var at = Vector2.Lerp(from, to, i / (float)steps);
                Oval(texture, at.x, at.y, radius, radius, color);
            }
        }

        private static void Polygon(Texture2D texture, Vector2[] points, Color color)
        {
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                    {
                        if ((points[i].y > y) != (points[j].y > y) &&
                            x < (points[j].x - points[i].x) * (y - points[i].y) /
                                (points[j].y - points[i].y) + points[i].x)
                            inside = !inside;
                    }
                    if (inside) texture.SetPixel(x, y, color);
                }
        }

        private static Sprite FlavorIcon(NoodleFlavor flavor)
        {
            int index = (int)flavor;
            if (flavorIcons[index]) return flavorIcons[index];
            var atlas = Resources.Load<Texture2D>("NookoUI/FlavorIconAtlas");
            if (atlas)
            {
                float cell = atlas.width / 5f;
                float size = Mathf.Min(cell, atlas.height);
                var crop = new Rect(index * cell + (cell - size) * .5f,
                    (atlas.height - size) * .5f, size, size);
                flavorIcons[index] = Sprite.Create(atlas, crop, new Vector2(.5f, .5f), 100);
                return flavorIcons[index];
            }
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) texture.SetPixel(x, y, clear);
            switch (flavor)
            {
                case NoodleFlavor.Spicy:
                    Polygon(texture, new[] { new Vector2(14, 43), new Vector2(20, 51), new Vector2(31, 50),
                        new Vector2(41, 45), new Vector2(48, 36), new Vector2(49, 28), new Vector2(44, 21),
                        new Vector2(34, 10), new Vector2(32, 19), new Vector2(34, 29), new Vector2(23, 32) }, Ink);
                    Polygon(texture, new[] { new Vector2(18, 43), new Vector2(23, 47), new Vector2(31, 46),
                        new Vector2(39, 42), new Vector2(45, 35), new Vector2(45, 28), new Vector2(41, 22),
                        new Vector2(36, 16), new Vector2(37, 29), new Vector2(32, 34), new Vector2(23, 36) },
                        new Color(.94f, .17f, .12f));
                    Brush(texture, new Vector2(19, 44), new Vector2(15, 54), 4, Ink);
                    Brush(texture, new Vector2(19, 44), new Vector2(15, 54), 2, new Color(.22f, .65f, .29f));
                    Polygon(texture, new[] { new Vector2(17, 52), new Vector2(27, 55), new Vector2(28, 50),
                        new Vector2(21, 47) }, new Color(.26f, .73f, .34f));
                    Brush(texture, new Vector2(22, 42), new Vector2(31, 42), 1.5f, Paper);
                    break;
                case NoodleFlavor.Chicken:
                    Brush(texture, new Vector2(15, 17), new Vector2(31, 33), 7, Ink);
                    Brush(texture, new Vector2(15, 17), new Vector2(31, 33), 5, Paper);
                    Oval(texture, 13, 16, 6, 6, Ink);
                    Oval(texture, 22, 10, 6, 6, Ink);
                    Oval(texture, 13, 16, 4, 4, Paper);
                    Oval(texture, 22, 10, 4, 4, Paper);
                    Polygon(texture, new[] { new Vector2(27, 29), new Vector2(37, 24), new Vector2(47, 28),
                        new Vector2(54, 35), new Vector2(54, 44), new Vector2(47, 52), new Vector2(38, 53),
                        new Vector2(29, 48), new Vector2(24, 39) }, Ink);
                    Polygon(texture, new[] { new Vector2(29, 33), new Vector2(37, 28), new Vector2(46, 31),
                        new Vector2(50, 37), new Vector2(50, 43), new Vector2(45, 48), new Vector2(38, 49),
                        new Vector2(32, 45), new Vector2(28, 39) }, new Color(1f, .72f, .13f));
                    Brush(texture, new Vector2(35, 44), new Vector2(43, 46), 2, new Color(1f, .91f, .50f));
                    break;
                case NoodleFlavor.Beef:
                    Oval(texture, 32, 32, 23, 19, Ink);
                    Oval(texture, 32, 32, 20, 16, new Color(.78f, .27f, .20f));
                    Brush(texture, new Vector2(20, 35), new Vector2(27, 38), 2, Paper);
                    Brush(texture, new Vector2(27, 38), new Vector2(31, 30), 2, Paper);
                    Brush(texture, new Vector2(35, 25), new Vector2(44, 30), 2, Paper);
                    break;
                case NoodleFlavor.Mushroom:
                    Oval(texture, 32, 25, 10, 17, Ink);
                    Oval(texture, 32, 25, 7, 14, Paper);
                    Oval(texture, 32, 39, 25, 14, Ink);
                    Oval(texture, 32, 40, 22, 11, new Color(.31f, .76f, .37f));
                    Oval(texture, 21, 43, 3, 3, Paper);
                    Oval(texture, 39, 46, 4, 3, Paper);
                    break;
                case NoodleFlavor.Squid:
                    Brush(texture, new Vector2(21, 30), new Vector2(16, 15), 3, new Color(.25f, .80f, .87f));
                    Brush(texture, new Vector2(30, 30), new Vector2(28, 12), 3, new Color(.25f, .80f, .87f));
                    Brush(texture, new Vector2(39, 30), new Vector2(47, 15), 3, new Color(.25f, .80f, .87f));
                    Oval(texture, 32, 38, 19, 19, Ink);
                    Oval(texture, 32, 39, 16, 16, new Color(.25f, .80f, .87f));
                    Oval(texture, 25, 38, 3, 4, Paper);
                    Oval(texture, 39, 38, 3, 4, Paper);
                    break;
            }
            texture.Apply(false, true);
            flavorIcons[index] = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
            return flavorIcons[index];
        }

        private static Image HudImage(Canvas canvas, string name, float x, float y, float width, float height, Color color)
        {
            var node = canvas.transform.Find(name);
            if (!node)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(canvas.transform, false);
                node = obj.transform;
            }
            var image = node.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Place((RectTransform)node, x, y, width, height);
            return image;
        }

        private static string ShootHint(NoodleFlavor flavor)
        {
            switch (flavor)
            {
                case NoodleFlavor.Spicy: return "Blast area · 50 damage";
                case NoodleFlavor.Chicken: return "Direct hit · 55 damage";
                case NoodleFlavor.Beef: return "Heavy hit · 45 damage";
                case NoodleFlavor.Mushroom: return "Direct hit · 40 damage";
                default: return "Ink hit · 35 damage";
            }
        }

        private static string EatHint(NoodleFlavor flavor, int classId)
        {
            switch (flavor)
            {
                case NoodleFlavor.Spicy: return "Move 1.5× faster · 10s";
                case NoodleFlavor.Chicken: return "Restore 30 health";
                case NoodleFlavor.Beef: return classId == 3 ? "Restore 30 health" : "Next pickup: 2 shots";
                case NoodleFlavor.Mushroom: return "Reflect shots · 5s";
                default: return "See rivals through walls · 7s";
            }
        }

        private static void DrawNoodlePanel(Canvas canvas, NoodleFlavor? held, int ammo, int classId)
        {
            EnsurePanel(canvas, "NOOKO Noodle Panel", 1150, 18, 410, 168, false);
            HudLabel(canvas, "NOOKO Noodle Title", "YOUR NOODLE", 1165, 23, 235, 27, 22, Red);
            var previous = canvas.transform.Find("NOOKO Noodle Value");
            if (previous) previous.gameObject.SetActive(false);
            var flavor = held.GetValueOrDefault();
            var badge = HudImage(canvas, "NOOKO Flavor Badge", 1165, 53, 61, 61,
                held.HasValue ? Color.Lerp(NoodleFlavorVisuals.PacketColor(flavor), Paper, .38f) :
                new Color(.84f, .82f, .74f));
            badge.enabled = true;
            var icon = HudImage(canvas, "NOOKO Flavor Icon", 1169, 57, 53, 53, Color.white);
            icon.enabled = held.HasValue;
            if (held.HasValue) icon.sprite = FlavorIcon(flavor);
            icon.preserveAspect = true;
            HudLabel(canvas, "NOOKO Flavor Empty", held.HasValue ? "" : "?", 1174, 59, 42, 48, 34, Ink);
            HudLabel(canvas, "NOOKO Flavor Name", held.HasValue ? flavor.ToString().ToUpperInvariant() : "EMPTY",
                1235, 56, 215, 36, 27, Ink);
            HudLabel(canvas, "NOOKO Flavor Ammo", held.HasValue ? (ammo == 1 ? "1 SHOT" : ammo + " SHOTS") : "",
                1450, 25, 94, 24, 18, Red);
            HudImage(canvas, "NOOKO Shoot Key", 1165, 120, 55, 22, Yellow).enabled = held.HasValue;
            HudImage(canvas, "NOOKO Eat Key", 1165, 146, 55, 22, Yellow).enabled = held.HasValue;
            var shootKey = HudLabel(canvas, "NOOKO Shoot Key Text", held.HasValue ? "LMB" : "",
                1165, 120, 55, 22, 18, Red);
            shootKey.alignment = TextAnchor.MiddleCenter;
            var eatKey = HudLabel(canvas, "NOOKO Eat Key Text", held.HasValue ? "E" : "",
                1165, 146, 55, 22, 18, Red);
            eatKey.alignment = TextAnchor.MiddleCenter;
            HudLabel(canvas, "NOOKO Shoot Hint", held.HasValue ? ShootHint(flavor) : "Collect a noodle packet",
                held.HasValue ? 1228 : 1165, 118, held.HasValue ? 315 : 375, 24, 19, Ink);
            HudLabel(canvas, "NOOKO Eat Hint", held.HasValue ? EatHint(flavor, classId) : "Then shoot or eat it",
                held.HasValue ? 1228 : 1165, 144, held.HasValue ? 315 : 375, 24, 19, Ink);
        }

        public struct PowerState
        {
            public float Spicy, Shield, Squid, ShieldCooldown;
            public bool ShieldFromClass, MushroomClass, DoubleReady;
        }

        private static void PowerRow(Canvas canvas, int index, string title, float seconds, float fraction, Color color)
        {
            float y = 225 + index * 38;
            HudLabel(canvas, "NOOKO Power Name " + index, title, 1165, y, 275, 24, 19, Ink);
            var value = HudLabel(canvas, "NOOKO Power Time " + index,
                seconds < -1f ? "WAIT" : seconds < 0 ? "READY" : seconds.ToString("0.0") + "s",
                1445, y - 1, 98, 27, 23, Red);
            value.alignment = TextAnchor.MiddleRight;
            HudImage(canvas, "NOOKO Power Track " + index, 1165, y + 27, 378, 4,
                new Color(.78f, .77f, .68f)).enabled = true;
            HudImage(canvas, "NOOKO Power Fill " + index, 1165, y + 27,
                378 * Mathf.Clamp01(fraction), 4, color).enabled = true;
        }

        private static void DrawPowerPanel(Canvas canvas, PowerState power)
        {
            int rows = (power.Spicy > 0 ? 1 : 0) + (power.Shield > 0 ? 1 : 0) +
                (power.Squid > 0 ? 1 : 0) + (power.MushroomClass ? 1 : 0) +
                (power.DoubleReady ? 1 : 0);
            var panel = canvas.transform.Find("NOOKO Power Panel");
            if (rows == 0)
            {
                if (panel) panel.gameObject.SetActive(false);
                var heading = canvas.transform.Find("NOOKO Power Title");
                if (heading) heading.GetComponent<Text>().text = "";
                for (int i = 0; i < 5; i++)
                {
                    var name = canvas.transform.Find("NOOKO Power Name " + i);
                    var time = canvas.transform.Find("NOOKO Power Time " + i);
                    var track = canvas.transform.Find("NOOKO Power Track " + i);
                    var fill = canvas.transform.Find("NOOKO Power Fill " + i);
                    if (name) name.GetComponent<Text>().text = "";
                    if (time) time.GetComponent<Text>().text = "";
                    if (track) track.GetComponent<Image>().enabled = false;
                    if (fill) fill.GetComponent<Image>().enabled = false;
                }
                return;
            }
            panel = EnsurePanel(canvas, "NOOKO Power Panel", 1150, 191, 410,
                42 + rows * 38, false).transform;
            panel.gameObject.SetActive(true);
            HudLabel(canvas, "NOOKO Power Title", "ACTIVE POWERS", 1165, 195, 370, 25, 20, Red);
            int row = 0;
            if (power.Spicy > 0)
                PowerRow(canvas, row++, "SPICY SPEED", power.Spicy, power.Spicy / 10f,
                    NoodleFlavorVisuals.PacketColor(NoodleFlavor.Spicy));
            if (power.Shield > 0)
                PowerRow(canvas, row++, power.ShieldFromClass ? "Q SHIELD ACTIVE" : "NOODLE SHIELD",
                    power.Shield, power.Shield / (power.ShieldFromClass ? 2f : 5f),
                    NoodleFlavorVisuals.PacketColor(NoodleFlavor.Mushroom));
            if (power.Squid > 0)
                PowerRow(canvas, row++, "SQUID VISION", power.Squid, power.Squid / 7f,
                    NoodleFlavorVisuals.PacketColor(NoodleFlavor.Squid));
            if (power.MushroomClass)
            {
                if (power.ShieldCooldown > 0)
                    PowerRow(canvas, row++, "Q SHIELD RECHARGE", power.ShieldCooldown,
                        1f - power.ShieldCooldown / 12f, Yellow);
                else if (power.Shield > 0)
                    PowerRow(canvas, row++, "Q AFTER SHIELD", -2f, 1f, Yellow);
                else
                    PowerRow(canvas, row++, "Q SHIELD", -1f, 1f,
                        NoodleFlavorVisuals.PacketColor(NoodleFlavor.Mushroom));
            }
            if (power.DoubleReady)
                PowerRow(canvas, row++, "DOUBLE SHOT ARMED", -1f, 1f, Yellow);
            for (int i = row; i < 5; i++)
            {
                var name = canvas.transform.Find("NOOKO Power Name " + i);
                var time = canvas.transform.Find("NOOKO Power Time " + i);
                var track = canvas.transform.Find("NOOKO Power Track " + i);
                var fill = canvas.transform.Find("NOOKO Power Fill " + i);
                if (name) name.GetComponent<Text>().text = "";
                if (time) time.GetComponent<Text>().text = "";
                if (track) track.GetComponent<Image>().enabled = false;
                if (fill) fill.GetComponent<Image>().enabled = false;
            }
        }

        public static void Hud(Text health, Text flavor, Text boost, Text rival, Image slot, NoodleFlavor? held, int ammo, int classId, PowerState power)
        {
            if (!health) return;
            var canvas = health.GetComponentInParent<Canvas>();
            if (!canvas) return;
            EnsureCrosshair(canvas);
            var healthValue = Regex.Match(health.text, @"HEALTH\s+(\d+)");
            string value = healthValue.Success ? healthValue.Groups[1].Value : ArenaRules.MaxHealth.ToString();
            health.enabled = false;
            if (flavor) flavor.enabled = false;
            if (boost) boost.enabled = false;
            if (rival) rival.enabled = false;

            if (slot)
            {
                slot.enabled = false;
                foreach (var image in slot.GetComponentsInChildren<Image>(true)) image.enabled = false;
            }
            EnsurePanel(canvas, "NOOKO Health Panel", 32, 30, 252, 90, true);
            HudLabel(canvas, "NOOKO Health Title", "HEALTH", 50, 95, 220, 20, 19, Red, true);
            HudLabel(canvas, "NOOKO Health Value", value + " / " + ArenaRules.MaxHealth, 50, 51, 220, 43, 37, Ink, true);
            var bar = canvas.transform.Find("NOOKO Health Bar");
            if (!bar)
            {
                var obj = new GameObject("NOOKO Health Bar", typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(canvas.transform, false);
                bar = obj.transform;
                bar.GetComponent<Image>().raycastTarget = false;
            }
            bar.GetComponent<Image>().color = Red;
            int amount;
            int.TryParse(value, out amount);
            Place((RectTransform)bar, 50, 42, 216 * Mathf.Clamp01(amount / ArenaRules.MaxHealth), 5, true);
            DrawNoodlePanel(canvas, held, ammo, classId);
            DrawPowerPanel(canvas, power);
            if (boost)
            {
                EnsurePanel(canvas, "NOOKO Boost Panel", 32, 139, 560, 50, true);
                HudLabel(canvas, "NOOKO Boost Value", boost.text, 48, 148, 530, 31, 19, Ink, true);
            }
            if (rival)
            {
                bool practice = SceneManager.GetActiveScene().name == "GrayboxArena";
                HudLabel(canvas, "NOOKO Match Value", rival.text, 32, 30, 600, 46, 20, Ink);
            }
        }
    }
}





