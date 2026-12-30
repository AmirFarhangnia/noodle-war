using System;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoodleWar.Online
{
    public sealed class OnlineMenu : MonoBehaviour
    {
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private UnityEngine.InputSystem.InputActionAsset inputActions;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button practiceButton;
        [SerializeField] private Button testButton;
        [SerializeField] private InputField codeField;
        [SerializeField] private Text status;
        private bool connecting;
        private string region;
        private string europe = "...", turkey = "...";
        private bool measuring;
        private bool useWss;

        private async void RefreshPing()
        {
            if (measuring || !OnlineSession.HasAppId) return;
            measuring = true;
            europe = turkey = "...";
            try
            {
                using var timeout = new System.Threading.CancellationTokenSource(15000);
                var regions = await NetworkRunner.GetAvailableRegions(null, timeout.Token);
                if (this == null) return;
                europe = turkey = "N/A";
                foreach (var item in regions)
                {
                    string value = item.RegionPing > 0 && item.RegionPing < 4000 ? item.RegionPing + " ms" : "N/A";
                    if (item.RegionCode == "eu") europe = value;
                    if (item.RegionCode == "tr") turkey = value;
                }
            }
            catch (Exception ex)
            {
                europe = turkey = "N/A";
                Debug.LogWarning("Region ping failed: " + ex.Message);
            }
            finally { measuring = false; }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(Mathf.Max(0, Screen.width - 254), 16, 238, 188), GUI.skin.box);
            GUILayout.Label("SERVER REGION");
            GUI.enabled = !connecting;
            if (GUILayout.Toggle(region == "eu", "Europe     " + europe, GUI.skin.button, GUILayout.Height(30))) region = "eu";
            if (GUILayout.Toggle(region == "tr", "Turkey     " + turkey, GUI.skin.button, GUILayout.Height(30))) region = "tr";
            useWss = GUILayout.Toggle(useWss, "Photon lobby via WSS");
            GUI.enabled = !connecting && !measuring;
            if (GUILayout.Button(measuring ? "Measuring..." : "Refresh ping")) RefreshPing();
            GUI.enabled = true;
            GUILayout.Label("Choose the same region as host.");
            GUILayout.EndArea();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            region = PlayerPrefs.GetString("NoodleRegion", "eu") == "tr" ? "tr" : "eu";
            useWss = PlayerPrefs.GetInt("NoodleWss", 0) == 1;
            RefreshPing();
            hostButton.onClick.AddListener(() => StartRoom(GameMode.Host, Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant()));
            joinButton.onClick.AddListener(JoinRoom);
            practiceButton.onClick.AddListener(() => SceneManager.LoadScene("GrayboxArena"));
            testButton.onClick.AddListener(() => StartRoom(GameMode.Single, "LOCAL"));
            status.text = OnlineSession.HasAppId ? "Create a private room or enter an invite code." : "Photon App ID pending. Local network test is available.";
        }

        private void JoinRoom()
        {
            string code = codeField.text.Trim().ToUpperInvariant();
            if (code.Length != 6)
            {
                status.text = "Enter a six-character invite code.";
                return;
            }
            StartRoom(GameMode.Client, code);
        }

        private async void StartRoom(GameMode mode, string code)
        {
            if (connecting) return;
            if (mode != GameMode.Single && !OnlineSession.HasAppId)
            {
                status.text = "Add your Fusion App ID in Photon Fusion Hub first.";
                return;
            }
            PlayerPrefs.SetString("NoodleRegion", region);
            PlayerPrefs.SetInt("NoodleWss", useWss ? 1 : 0);
            connecting = true;
            SetButtons(false);
            status.text = mode == GameMode.Client ? "Joining room " + code + "..." : "Starting room...";
            var sessionObject = new GameObject("Online Session");
            var session = sessionObject.AddComponent<OnlineSession>();
            string error = await session.StartSession(mode, code, playerPrefab, inputActions, region, useWss);
            if (string.IsNullOrEmpty(error)) return;
            if (sessionObject != null) Destroy(sessionObject);
            if (this == null) return;
            connecting = false;
            SetButtons(true);
            status.text = "Connection failed: " + error;
        }

        private void SetButtons(bool enabled)
        {
            hostButton.interactable = joinButton.interactable = practiceButton.interactable = testButton.interactable = enabled;
        }
    }
}



