using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NoodleWar.Online
{
    public sealed class OnlineSession : MonoBehaviour, INetworkRunnerCallbacks
    {
        private const string ArenaPath = "Assets/Scenes/OnlineArena.unity";
        public const int MaxPlayers = 4;
        private readonly Dictionary<PlayerRef, int> slots = new Dictionary<PlayerRef, int>();
        private NetworkRunner runner;
        private NetworkObject playerPrefab;
        private bool arenaReady;
        private bool leaving;
        private bool matchEntered;
        private Vector2 accumulatedLook;
        private Vector2 sampledMove;
        private bool jumpHeld, sprintHeld, shootHeld, eatHeld;
        private InputActionAsset controls;
        private bool playingRound;
        internal OnlinePlayer LocalAvatar { get; set; }
        private InputAction moveAction, lookAction, jumpAction, sprintAction, shootAction, eatAction;
        private bool jumpPressed, shootPressed, eatPressed;
        public static OnlineSession Current { get; private set; }
        public string RoomCode { get; private set; }
        public bool IsLocalTest { get; private set; }

        public static bool HasAppId => PhotonAppSettings.TryGetGlobal(out var settings)
            && !string.IsNullOrWhiteSpace(settings.AppSettings.AppIdFusion);

        public static Vector3 SpawnPosition(int slot)
        {
            switch (slot)
            {
                case 1: return new Vector3(15f, .04f, 13.5f);
                case 2: return new Vector3(-15f, .04f, 13.5f);
                case 3: return new Vector3(15f, .04f, -13.5f);
                default: return new Vector3(-15f, .04f, -13.5f);
            }
        }

        public static Quaternion SpawnRotation(int slot)
        {
            Vector3 position = SpawnPosition(slot);
            position.y = 0f;
            return Quaternion.LookRotation(-position);
        }

        public async Task<string> StartSession(GameMode mode, string code, NetworkObject prefab, InputActionAsset inputAsset, string region = "eu", bool useWss = false)
        {
            Current = this;
            DontDestroyOnLoad(gameObject);
            RoomCode = code;
            playerPrefab = prefab;
            IsLocalTest = mode == GameMode.Single;
            controls = Instantiate(inputAsset);
            controls.FindActionMap("Player", true).Enable();
            moveAction = controls.FindAction("Player/Move", true);
            lookAction = controls.FindAction("Player/Look", true);
            jumpAction = controls.FindAction("Player/Jump", true);
            sprintAction = controls.FindAction("Player/Sprint", true);
            shootAction = controls.FindAction("Player/Attack", true);
            eatAction = controls.FindAction("Player/Interact", true);
            runner = gameObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            var sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();
            runner.AddCallbacks(this);
            int index = SceneUtility.GetBuildIndexByScenePath(ArenaPath);
            if (index < 0) return "Online arena is not in the build scene list.";
            var scenes = new NetworkSceneInfo();
            scenes.AddSceneRef(SceneRef.FromIndex(index), LoadSceneMode.Single);
            var args = new StartGameArgs
            {
                GameMode = mode,
                SessionName = code,
                PlayerCount = MaxPlayers,
                IsOpen = true,
                IsVisible = false,
                EnableClientSessionCreation = false,
                Scene = scenes,
                SceneManager = sceneManager
            };
            if (!IsLocalTest)
            {
                var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
                // Every copy of the game uses the same region so invite codes work across networks.
                settings.FixedRegion = region;
                if (useWss) settings.Protocol = Photon.Client.ConnectionProtocol.WebSocketSecure;
                Application.runInBackground = true;
                args.DisableNATPunchthrough = true;
                args.CustomPhotonAppSettings = settings;
            }
            try
            {
                var result = await runner.StartGame(args);
                if (!result.Ok)
                {
                    Debug.LogWarning("Fusion connection failed: " + result.ShutdownReason);
                    return result.ShutdownReason.ToString();
                }
                matchEntered = true;
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return exception.Message;
            }
        }

        private void Update()
        {
            if (runner == null || !runner.IsRunning || !arenaReady) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                menuOpen = !menuOpen;
            var local = LocalAvatar;
            playingRound = local != null && local.Object != null && local.Object.IsValid && local.Phase == 2 && local.IsAlive;
            bool capture = playingRound && !menuOpen && Application.isFocused;
            if (Cursor.lockState != (capture ? CursorLockMode.Locked : CursorLockMode.None) || Cursor.visible == capture)
                SetCursor(capture);
            if (!capture)
            {
                sampledMove = accumulatedLook = Vector2.zero;
                jumpPressed = shootPressed = eatPressed = false;
                jumpHeld = sprintHeld = shootHeld = eatHeld = false;
                return;
            }
            sampledMove = moveAction.ReadValue<Vector2>();
            float lookScale = lookAction.activeControl?.device is Pointer ? .12f : 140f * Time.deltaTime;
            accumulatedLook += lookAction.ReadValue<Vector2>() * lookScale;
            jumpPressed |= jumpAction.WasPressedThisFrame();
            shootPressed |= shootAction.WasPressedThisFrame();
            eatPressed |= eatAction.WasPressedThisFrame();
            jumpHeld = jumpAction.IsPressed();
            sprintHeld = sprintAction.IsPressed();
            shootHeld = shootAction.IsPressed();
            eatHeld = eatAction.IsPressed();
        }

        public void OnInput(NetworkRunner networkRunner, NetworkInput networkInput)
        {
            var data = new NoodleInput();
            if (playingRound && !menuOpen && Application.isFocused)
            {
                data.Buttons.Set(NoodleButton.Shield,Keyboard.current?.qKey.isPressed==true);
                data.Buttons.Set(NoodleButton.Drop,Keyboard.current?.gKey.isPressed==true);
                data.Move = Vector2.ClampMagnitude(sampledMove, 1f);
                data.Look = accumulatedLook;
                data.Buttons.Set(NoodleButton.Jump, jumpPressed || jumpHeld);
                data.Buttons.Set(NoodleButton.Sprint, sprintHeld);
                data.Buttons.Set(NoodleButton.Eat, eatPressed || eatHeld);
                data.Buttons.Set(NoodleButton.Shoot, shootPressed || shootHeld);
            }
            accumulatedLook = Vector2.zero;
            jumpPressed = shootPressed = eatPressed = false;
            networkInput.Set(data);
        }
        public void OnPlayerJoined(NetworkRunner networkRunner, PlayerRef player)
        {
            if (arenaReady && networkRunner.IsServer) SpawnPlayer(networkRunner, player);
        }

        private void SpawnPlayer(NetworkRunner networkRunner, PlayerRef player)
        {
            if (slots.ContainsKey(player) || networkRunner.TryGetPlayerObject(player, out _)) return;
            int slot = 0;
            while (slot < MaxPlayers && slots.ContainsValue(slot)) slot++;
            if (slot >= MaxPlayers) return;
            slots[player] = slot;
            var avatar = networkRunner.Spawn(playerPrefab, SpawnPosition(slot), SpawnRotation(slot), player,
                (r, obj) => obj.GetComponent<OnlinePlayer>().SpawnSlot = slot);
            if (avatar != null) networkRunner.SetPlayerObject(player, avatar);
            else slots.Remove(player);
        }

        public void OnPlayerLeft(NetworkRunner networkRunner, PlayerRef player)
        {
            if (!networkRunner.IsServer) return;
            if (networkRunner.TryGetPlayerObject(player, out var avatar)) networkRunner.Despawn(avatar);
            slots.Remove(player);
        }

        public void OnSceneLoadDone(NetworkRunner networkRunner)
        {
            arenaReady = true;
            if (!networkRunner.IsServer) return;
            foreach (var player in networkRunner.ActivePlayers) SpawnPlayer(networkRunner, player);
        }

        public void OnSceneLoadStart(NetworkRunner networkRunner) => arenaReady = false;
        public void OnShutdown(NetworkRunner networkRunner, ShutdownReason reason)
        {
            arenaReady = false;
            SetCursor(false);
            if (matchEntered && !leaving) SceneManager.LoadScene("MainMenu");
        }

        private async void LeaveRoom()
        {
            if (leaving) return;
            leaving = true;
            SetCursor(false);
            if (runner != null && runner.IsRunning) await runner.Shutdown();
            SceneManager.LoadScene("MainMenu");
        }

        private bool menuOpen;
        private void OnGUI()
        {
            if (!arenaReady || runner == null || !runner.IsRunning || leaving) return;
            if (!IsLocalTest && runner.LocalPlayer.IsRealPlayer && !runner.IsServer)
                GUI.Label(new Rect(12, 12, 220, 32), "Host RTT: " + Mathf.RoundToInt((float)runner.GetPlayerRtt(runner.LocalPlayer) * 1000f) + " ms");
            if (menuOpen) PracticeReturn.DrawMenu(() => { menuOpen = false; SetCursor(true); }, LeaveRoom);
        }

        private static void SetCursor(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
        private void OnDestroy() { if (controls != null) { controls.Disable(); Destroy(controls); } if (Current == this) Current = null; }

        public void OnInputMissing(NetworkRunner r, PlayerRef p, NetworkInput i) { }
        public void OnConnectedToServer(NetworkRunner r) { }
        public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner r, NetAddress address, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner r, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> list) { }
        public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner r, HostMigrationToken token) { }
        public void OnReliableDataReceived(NetworkRunner r, PlayerRef p, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner r, PlayerRef p, ReliableKey key, float progress) { }
        public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) { }
        public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) { }
    }
}








