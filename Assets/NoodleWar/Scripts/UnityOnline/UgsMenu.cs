using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoodleWar.UnityOnline
{
    public sealed class UgsMenu : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button practiceButton;
        [SerializeField] private Button testButton;
        [SerializeField] private InputField codeField;
        [SerializeField] private Text status;
        private bool connecting;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            codeField.contentType = InputField.ContentType.Standard;
            codeField.characterLimit = 32;
            hostButton.onClick.AddListener(() => StartRoom(true, codeField.text.Trim().ToUpperInvariant() == "DTLS" ? "DTLS" : null, false));
            joinButton.onClick.AddListener(JoinRoom);
            practiceButton.onClick.AddListener(() => SceneManager.LoadScene("GrayboxArena"));
            testButton.onClick.AddListener(() => StartRoom(true, "LAN", false));
            status.text = UgsSession.LastFailure ?? "Online: create a room or enter its code. LAN: host on one PC, enter its local IP on the others.";
        }

        private void JoinRoom()
        {
            var code = codeField.text.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                status.text = "Enter the host's invite code.";
                return;
            }
            StartRoom(false, code, false);
        }

        public void HostLan() => StartRoom(true, "LAN", false);

        private async void StartRoom(bool host, string code, bool localTest)
        {
            if (connecting) return;
            UgsSession.LastFailure = null;
            connecting = true;
            SetButtons(false);
            status.text = host && code == "LAN" ? "Starting LAN host on port 7777..." : host && code == "DTLS" ? "Connecting to Europe via DTLS..." : host ? "Creating Unity Relay room..." : code.Contains(".") ? "Joining LAN host..." : "Joining room...";
            var holder = new GameObject("Unity Online Session");
            var session = holder.AddComponent<UgsSession>();
            var error = await session.StartRoomAsync(host, code, localTest, inputActions);
            if (string.IsNullOrEmpty(error)) return;
            bool retry = session && session.RetryRelay;
            if (holder != null) Destroy(holder);
            if (retry)
            {
                await System.Threading.Tasks.Task.Yield();
                if (!this) return;
                connecting = false;
                StartRoom(true, "DTLS", false);
                return;
            }
            if (this == null) return;
            connecting = false;
            SetButtons(true);
            status.text = "Connection failed: " + error;
        }

        private void SetButtons(bool active)
        {
            // Keep the menu at full opacity during a connection attempt. StartRoom's
            // connecting guard already prevents duplicate requests.
            hostButton.interactable = joinButton.interactable = practiceButton.interactable = testButton.interactable = true;
        }
    }
}

