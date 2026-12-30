using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Networking.Transport.Relay;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NoodleWar.UnityOnline
{
    public sealed class UgsSession : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        public static UgsSession Current { get; private set; }
        public string RoomCode { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool LocalTest { get; private set; }
        public UgsPlayer LocalPlayer { get; internal set; }
        public NetworkManager Manager { get; private set; }

        private GameObject networkRoot;
        private InputActionAsset controls;
        private InputAction move, look, jump, sprint, shoot, eat;
        private GameObject playerPrefab;
        private bool arenaLoaded;
        private bool leaving;
        private bool binding;
        private bool bindFailed;
        internal bool RetryRelay { get; private set; }
        internal static string LastFailure;
        private float joinDeadline;
        private bool joined;
        private readonly Dictionary<ulong, int> slots = new Dictionary<ulong, int>();

        public Vector2 Move => move == null ? Vector2.zero : move.ReadValue<Vector2>();
        public Vector2 Look => look == null ? Vector2.zero : look.ReadValue<Vector2>();
        public bool Jump => jump != null && jump.WasPressedThisFrame();
        public bool Sprint => sprint != null && sprint.IsPressed();
        public bool Shoot => shoot != null && shoot.WasPressedThisFrame();
        public bool Eat => eat != null && eat.WasPressedThisFrame();
        public bool CanControl => !MenuOpen && Application.isFocused && LocalPlayer != null && LocalPlayer.CanPlay;

        public async Task<string> StartRoomAsync(bool host, string code, bool localTest, InputActionAsset inputAsset)
        {
            Current = this;
            DontDestroyOnLoad(gameObject);
            LocalTest = localTest;
            playerPrefab = Resources.Load<GameObject>("UgsOnline/UgsPlayer");
            var projectile = Resources.Load<GameObject>("UgsOnline/UgsProjectile");
            if (!playerPrefab || !projectile) return "Unity online prefabs are missing.";
            try
            {
                controls = Instantiate(inputAsset);
                controls.FindActionMap("Player", true).Enable();
                move = controls.FindAction("Player/Move", true);
                look = controls.FindAction("Player/Look", true);
                jump = controls.FindAction("Player/Jump", true);
                sprint = controls.FindAction("Player/Sprint", true);
                shoot = controls.FindAction("Player/Attack", true);
                eat = controls.FindAction("Player/Interact", true);

                networkRoot = new GameObject("Unity Network Manager");
                DontDestroyOnLoad(networkRoot);
                var transport = networkRoot.AddComponent<UnityTransport>();
                transport.UseWebSockets = false;
                Manager = networkRoot.AddComponent<NetworkManager>();
                if (Manager.NetworkConfig == null) Manager.NetworkConfig = new NetworkConfig();
                Manager.NetworkConfig.NetworkTransport = transport;
                Manager.NetworkConfig.EnableSceneManagement = true;
                Manager.NetworkConfig.PlayerPrefab = null;
                Manager.AddNetworkPrefab(playerPrefab);
                Manager.AddNetworkPrefab(projectile);
                Manager.OnClientConnectedCallback += ClientConnected;
                Manager.OnClientDisconnectCallback += ClientDisconnected;
                Manager.OnTransportFailure += TransportFailed;
                Application.runInBackground = true;

                if (localTest)
                {
                    RoomCode = "127.0.0.1";
                    transport.SetConnectionData("127.0.0.1", 7777, "0.0.0.0");
                    if (!Manager.StartHost()) throw new InvalidOperationException("Could not start local host.");
                }
                else if (host && string.Equals(code, "LAN", StringComparison.OrdinalIgnoreCase))
                {
                    LocalTest = true;
                    RoomCode = LanAddress();
                    transport.SetConnectionData("127.0.0.1", 7777, "0.0.0.0");
                    if (!Manager.StartHost()) throw new InvalidOperationException("Could not start LAN host on port 7777.");
                }
                else if (!host && code.Contains(".") && IPAddress.TryParse(code, out var address) && address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    RoomCode = code;
                    transport.SetConnectionData(code, 7777);
                    if (!Manager.StartClient()) throw new InvalidOperationException("Could not connect to direct host.");
                }
                else
                {
                    var dtls = host ? code == "DTLS" : code.StartsWith("D-", StringComparison.OrdinalIgnoreCase);
                    var udp = host ? code == "UDP" : code.StartsWith("U-", StringComparison.OrdinalIgnoreCase);
                    transport.UseWebSockets = !dtls && !udp;
                    var protocol = udp ? "udp" : dtls ? "dtls" : "wss";
                    Debug.Log($"[NoodleWar] Relay {protocol} host={host}");
                    await UnityServices.InitializeAsync();
                    if (!AuthenticationService.Instance.IsSignedIn)
                        await AuthenticationService.Instance.SignInAnonymouslyAsync();
                    if (host)
                    {
                        binding = true;
                        var allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1, dtls ? "europe-west4" : null);
                        Debug.Log($"[NoodleWar] Relay region={allocation.Region} protocol={protocol}");
                        transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, protocol));
                        if (!Manager.StartHost()) throw new InvalidOperationException("Could not start Relay host.");
                        float deadline = Time.realtimeSinceStartup + 20f;
                        while (!bindFailed && !leaving && Manager && Manager.IsListening &&
                               transport.GetNetworkDriver().GetRelayConnectionStatus() != RelayConnectionStatus.Established)
                        {
                            if (Time.realtimeSinceStartup >= deadline)
                                throw new TimeoutException("Relay connection timed out (" + protocol.ToUpperInvariant() + ", " + allocation.Region + ", status=" + transport.GetNetworkDriver().GetRelayConnectionStatus() + "). Check VPN/firewall or use LAN.");
                            await Task.Delay(100);
                        }
                        if (bindFailed || leaving || !Manager || !Manager.IsListening) throw new InvalidOperationException("Relay disconnected during setup.");
                        RoomCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                        if (bindFailed || leaving || !Manager || !Manager.IsListening) throw new InvalidOperationException("Relay disconnected during setup.");
                        binding = false;
                        if (dtls) RoomCode = "D-" + RoomCode;
                        if (udp) RoomCode = "U-" + RoomCode;
                        Debug.Log("[NoodleWar] Relay bound and invite ready.");
                    }
                    else
                    {
                        RoomCode = code.Trim().ToUpperInvariant();
                        var allocation = await RelayService.Instance.JoinAllocationAsync((dtls || udp) ? RoomCode.Substring(2) : RoomCode);
                        transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, protocol));
                        if (!Manager.StartClient()) throw new InvalidOperationException("Could not start Relay client.");
                    }
                }
                if (!host && !localTest) joinDeadline = Time.realtimeSinceStartup + 45f;
                Manager.SceneManager.OnLoadEventCompleted += SceneLoaded;
                if (host || localTest)
                {
                    if (Manager.SceneManager.LoadScene("UnityArena", LoadSceneMode.Single) != SceneEventProgressStatus.Started)
                        throw new InvalidOperationException("Could not load UnityArena through Netcode.");
                }
                return null;
            }
            catch (Exception ex)
            {
                RetryRelay = binding && code != "DTLS" && !leaving;
                binding = false;
                Debug.LogWarning("[NoodleWar] " + ex.GetType().Name + ": " + ex.Message);
                await CleanupAsync();
                return ex.Message;
            }
        }

        private static string LanAddress()
        {
            foreach (var adapter in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                foreach (var item in adapter.GetIPProperties().UnicastAddresses)
                {
                    var ip = item.Address;
                    if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
                    var bytes = ip.GetAddressBytes();
                    if (bytes[0] == 192 && bytes[1] == 168 ||
                        bytes[0] == 10 ||
                        bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return ip.ToString();
                }
            }
            return "127.0.0.1";
        }
        private void SceneLoaded(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (sceneName != "UnityArena" || Manager == null || !Manager.IsServer) return;
            arenaLoaded = true;
            foreach (var id in Manager.ConnectedClientsIds) SpawnPlayer(id);
        }

        private void ClientConnected(ulong id)
        {
            if (Manager != null && Manager.IsServer && arenaLoaded) SpawnPlayer(id);
        }

        private void SpawnPlayer(ulong id)
        {
            if (!Manager.ConnectedClients.TryGetValue(id, out var client) || client.PlayerObject != null) return;
            if (UgsMatch.Instance && UgsMatch.Instance.Phase.Value != 0)
            {
                Manager.DisconnectClient(id, "Match already started.");
                return;
            }
            int slot = 0;
            while (slot < MaxPlayers && slots.ContainsValue(slot)) slot++;
            if (slot == MaxPlayers) { Manager.DisconnectClient(id); return; }
            slots[id] = slot;
            var avatar = Instantiate(playerPrefab, SpawnPosition(slot), SpawnRotation(slot));
            var obj = avatar.GetComponent<NetworkObject>();
            obj.SpawnAsPlayerObject(id, true);
            avatar.GetComponent<UgsPlayer>().SetSlotServer(slot);
        }

        private void FailRoom(string message)
        {
            if (leaving) return;
            LastFailure = message;
            Debug.LogWarning("[NoodleWar] " + message);
            _ = LeaveAsync();
        }

        private void TransportFailed()
        {
            if (binding) { bindFailed = true; return; }
            FailRoom("Transport failed. Create a fresh room. Try DTLS if WSS fails.");
        }

        private void ClientDisconnected(ulong id)
        {
            slots.Remove(id);
            if (Manager != null && id == Manager.LocalClientId && !Manager.IsServer && !leaving)
                FailRoom(joined ? "Host disconnected." : "Join failed. Check host and retry with a fresh code.");
        }

        public static Vector3 SpawnPosition(int slot)
        {
            switch (slot)
            {
                case 0: return new Vector3(-15f, .04f, -13.5f);
                case 1: return new Vector3(15f, .04f, 13.5f);
                case 2: return new Vector3(-15f, .04f, 13.5f);
                default: return new Vector3(15f, .04f, -13.5f);
            }
        }

        public static Quaternion SpawnRotation(int slot)
        {
            var position = SpawnPosition(slot);
            position.y = 0f;
            return Quaternion.LookRotation(-position);
        }

        private void Update()
        {
            if (Manager == null || leaving) return;
            if (LocalPlayer != null) joined = true;
            if (!joined && joinDeadline > 0 && Time.realtimeSinceStartup > joinDeadline)
            {
                FailRoom("Join timed out while loading the arena. Check the host connection.");
                return;
            }
            if (!Manager.IsListening) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) MenuOpen = !MenuOpen;
            bool capture = CanControl;
            if (Cursor.visible == capture || Cursor.lockState != (capture ? CursorLockMode.Locked : CursorLockMode.None))
            {
                Cursor.visible = !capture;
                Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            }
        }

        private void OnGUI() {
 NoodleWar.NookoComicUI.ApplyGUI();
            if (!MenuOpen || leaving) return;
            NoodleWar.Online.PracticeReturn.DrawMenu(
                () => MenuOpen = false,
                () => _ = LeaveAsync());
        }

        public async Task LeaveAsync()
        {
            if (leaving) return;
            leaving = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            await CleanupAsync();
            if (this != null)
            {
                SceneManager.LoadScene("MainMenu");
                Destroy(gameObject);
            }
        }

        private async Task CleanupAsync()
        {
            await Task.CompletedTask;
            if (Manager != null)
            {
                Manager.OnClientConnectedCallback -= ClientConnected;
                Manager.OnClientDisconnectCallback -= ClientDisconnected;
                Manager.OnTransportFailure -= TransportFailed;
                if (Manager.SceneManager != null) Manager.SceneManager.OnLoadEventCompleted -= SceneLoaded;
                if (Manager.IsListening) Manager.Shutdown();
            }
            if (networkRoot != null) Destroy(networkRoot);
        }

        private void OnDestroy()
        {
            if (controls != null) { controls.Disable(); Destroy(controls); }
            if (Current == this) Current = null;
        }
    }
}





