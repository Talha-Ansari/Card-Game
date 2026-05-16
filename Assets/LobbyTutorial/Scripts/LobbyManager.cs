using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using UnityEngine;

public class LobbyManager : MonoBehaviour
{
    public enum GameMode
    {
        CaptureTheFlag,
        Conquest
    }

    public enum PlayerCharacter
    {
        Marine,
        Ninja,
        Zombie
    }

    public enum StartCondition
    {
        FullLobby,
        MinimumPlayers
    }

    public const string KEY_PLAYER_NAME = "PlayerName";
    public const string KEY_PLAYER_CHARACTER = "Character";
    public const string KEY_GAME_MODE = "GameMode";

    public const string KEY_START_GAME = "StartGame";

    // NEW
    public const string KEY_RELAY_JOIN_CODE = "RelayJoinCode";
    [SerializeField] private StartCondition startCondition = StartCondition.MinimumPlayers;
    [SerializeField] private int minimumPlayersToStart = 2;
    [SerializeField] private bool useRelay = true;
    private float heartbeatTimer;

    private Lobby joinedLobby;
    private float lobbyPollTimer;
    private string playerName;
    private float refreshLobbyListTimer = 5f;
    public static LobbyManager Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        HandleLobbyHeartbeat();
        HandleLobbyPolling();
    }

    public event EventHandler OnLeftLobby;

    public event EventHandler<LobbyEventArgs> OnJoinedLobby;
    public event EventHandler<LobbyEventArgs> OnJoinedLobbyUpdate;
    public event EventHandler<LobbyEventArgs> OnKickedFromLobby;
    public event EventHandler<LobbyEventArgs> OnLobbyGameModeChanged;
    public event EventHandler OnGameStarted;

    public event EventHandler<OnLobbyListChangedEventArgs> OnLobbyListChanged;

    public async void Authenticate(string playerName)
    {
        this.playerName = playerName;

        var initializationOptions = new InitializationOptions();
        initializationOptions.SetProfile(playerName);

        await UnityServices.InitializeAsync(initializationOptions);

        AuthenticationService.Instance.SignedIn += () =>
        {
            Debug.Log("Signed in! " + AuthenticationService.Instance.PlayerId);
            RefreshLobbyList();
        };

        await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private async void HandleLobbyHeartbeat()
    {
        if (IsLobbyHost())
        {
            heartbeatTimer -= Time.deltaTime;

            if (heartbeatTimer < 0f)
            {
                heartbeatTimer = 15f;
                await LobbyService.Instance.SendHeartbeatPingAsync(joinedLobby.Id);
            }
        }
    }

    public bool CanStartGame()
    {
        if (joinedLobby == null) return false;

        var currentPlayers = joinedLobby.Players.Count;
        var maxPlayers = joinedLobby.MaxPlayers;

        switch (startCondition)
        {
            case StartCondition.FullLobby:
                return currentPlayers >= maxPlayers;

            case StartCondition.MinimumPlayers:
                return currentPlayers >= minimumPlayersToStart;
        }

        return false;
    }

    private async void HandleLobbyPolling()
    {
        if (joinedLobby != null)
        {
            lobbyPollTimer -= Time.deltaTime;

            if (lobbyPollTimer < 0f)
            {
                lobbyPollTimer = 1.1f;

                try
                {
                    joinedLobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);

                    OnJoinedLobbyUpdate?.Invoke(this,
                        new LobbyEventArgs { lobby = joinedLobby });

                    // Detect if player got kicked
                    if (!IsPlayerInLobby())
                    {
                        OnKickedFromLobby?.Invoke(this,
                            new LobbyEventArgs { lobby = joinedLobby });

                        joinedLobby = null;
                        return;
                    }

                    // ============================
                    // START GAME DETECTION (SAFE)
                    // ============================
                    if (joinedLobby.Data != null &&
                        joinedLobby.Data.ContainsKey(KEY_START_GAME) &&
                        joinedLobby.Data[KEY_START_GAME].Value == "1")
                    {
                        // Prevent multiple triggers
                        // Clear key locally after triggering
                        OnGameStarted?.Invoke(this, EventArgs.Empty);

                        // Optional: avoid repeated calls
                        gameObject.SetActive(false);
                    }
                }
                catch (LobbyServiceException e)
                {
                    Debug.Log(e);
                }
            }
        }
    }

    public Lobby GetJoinedLobby()
    {
        return joinedLobby;
    }

    public bool IsLobbyHost()
    {
        return joinedLobby != null &&
               joinedLobby.HostId == AuthenticationService.Instance.PlayerId;
    }

    private bool IsPlayerInLobby()
    {
        if (joinedLobby != null && joinedLobby.Players != null)
            foreach (var player in joinedLobby.Players)
                if (player.Id == AuthenticationService.Instance.PlayerId)
                    return true;

        return false;
    }

    private Player GetPlayer()
    {
        return new Player(
            AuthenticationService.Instance.PlayerId,
            null,
            new Dictionary<string, PlayerDataObject>
            {
                {
                    KEY_PLAYER_NAME,
                    new PlayerDataObject(
                        PlayerDataObject.VisibilityOptions.Public,
                        playerName)
                },
                {
                    KEY_PLAYER_CHARACTER,
                    new PlayerDataObject(
                        PlayerDataObject.VisibilityOptions.Public,
                        PlayerCharacter.Marine.ToString())
                }
            });
    }

    // ==========================================================
    // RELAY HOST CREATE
    // ==========================================================
    private async Task<string> CreateRelay(int maxPlayers)
    {
        var allocation =
            await RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);

        var joinCode =
            await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

        var transport =
            NetworkManager.Singleton.GetComponent<UnityTransport>();

        transport.SetRelayServerData(
            allocation.RelayServer.IpV4,
            (ushort)allocation.RelayServer.Port,
            allocation.AllocationIdBytes,
            allocation.Key,
            allocation.ConnectionData,
            allocation.ConnectionData,
            true
        );

        NetworkManager.Singleton.StartHost();

        Debug.Log("Relay Host Started: " + joinCode);

        return joinCode;
    }

    // ==========================================================
    // RELAY CLIENT JOIN
    // ==========================================================
    private async Task<bool> JoinRelayWithRetry(string joinCode)
    {
        for (var i = 0; i < 5; i++)
            try
            {
                var allocation =
                    await RelayService.Instance.JoinAllocationAsync(joinCode);

                var transport =
                    NetworkManager.Singleton.GetComponent<UnityTransport>();

                transport.SetRelayServerData(
                    allocation.RelayServer.IpV4,
                    (ushort)allocation.RelayServer.Port,
                    allocation.AllocationIdBytes,
                    allocation.Key,
                    allocation.ConnectionData,
                    allocation.HostConnectionData,
                    true
                );

                NetworkManager.Singleton.StartClient();

                Debug.Log("Relay Client Connected");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"JoinRelay retry {i} failed: {e.Message}");
                await Task.Delay(500);
            }

        Debug.LogError("JoinRelay completely failed");
        return false;
    }

    public void ChangeGameMode()
    {
        if (IsLobbyHost())
        {
            var gameMode =
                Enum.Parse<GameMode>(joinedLobby.Data[KEY_GAME_MODE].Value);

            switch (gameMode)
            {
                default:
                case GameMode.CaptureTheFlag:
                    gameMode = GameMode.Conquest;
                    break;

                case GameMode.Conquest:
                    gameMode = GameMode.CaptureTheFlag;
                    break;
            }

            UpdateLobbyGameMode(gameMode);
        }
    }

    // ==========================================================
    // CREATE LOBBY + RELAY
    // ==========================================================
    public async void CreateLobby(string lobbyName, int maxPlayers, bool isPrivate, GameMode gameMode)
    {
        try
        {
            var player = GetPlayer();

            string relayCode = null;

            if (useRelay)
            {
                relayCode = await CreateRelay(maxPlayers);
            }
            else
            {
                NetworkManager.Singleton.StartHost();
                Debug.Log("Host started WITHOUT Relay");
            }

            var options = new CreateLobbyOptions
            {
                Player = player,
                IsPrivate = isPrivate,
                Data = new Dictionary<string, DataObject>
                {
                    {
                        KEY_GAME_MODE,
                        new DataObject(
                            DataObject.VisibilityOptions.Public,
                            gameMode.ToString())
                    }
                }
            };
            if (useRelay)
                options.Data.Add(
                    KEY_RELAY_JOIN_CODE,
                    new DataObject(
                        DataObject.VisibilityOptions.Member,
                        relayCode)
                );
            var lobby =
                await LobbyService.Instance.CreateLobbyAsync(
                    lobbyName,
                    maxPlayers,
                    options);

            joinedLobby = lobby;

            OnJoinedLobby?.Invoke(this,
                new LobbyEventArgs { lobby = lobby });

            Debug.Log("Created Lobby " + lobby.Name);
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }

    public async void RefreshLobbyList()
    {
        try
        {
            var options = new QueryLobbiesOptions();
            options.Count = 25;

            options.Filters = new List<QueryFilter>
            {
                new(
                    QueryFilter.FieldOptions.AvailableSlots,
                    "0",
                    QueryFilter.OpOptions.GT)
            };

            options.Order = new List<QueryOrder>
            {
                new(
                    false,
                    QueryOrder.FieldOptions.Created)
            };

            var response =
                await LobbyService.Instance.QueryLobbiesAsync(options);

            OnLobbyListChanged?.Invoke(this,
                new OnLobbyListChangedEventArgs
                {
                    lobbyList = response.Results
                });
        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }

    // ==========================================================
    // JOIN BY CODE + RELAY
    // ==========================================================
    public async void JoinLobbyByCode(string lobbyCode)
    {
        try
        {
            var player = GetPlayer();

            var lobby =
                await LobbyService.Instance.JoinLobbyByCodeAsync(
                    lobbyCode,
                    new JoinLobbyByCodeOptions
                    {
                        Player = player
                    });

            joinedLobby = lobby;

            var relayCode =
                joinedLobby.Data[KEY_RELAY_JOIN_CODE].Value;

            var success = await JoinRelayWithRetry(relayCode);

            if (!success)
            {
                Debug.LogError("Relay join failed even after retries");
                return;
            }

            OnJoinedLobby?.Invoke(this,
                new LobbyEventArgs { lobby = lobby });
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }

    // ==========================================================
    // JOIN BY LIST + RELAY
    // ==========================================================
    public async void JoinLobby(Lobby lobby)
    {
        try
        {
            var player = GetPlayer();

            joinedLobby =
                await LobbyService.Instance.JoinLobbyByIdAsync(
                    lobby.Id,
                    new JoinLobbyByIdOptions
                    {
                        Player = player
                    });

            // // ✅ WAIT for relay code (CRITICAL FIX)
            // var relayCode = await WaitForRelayCode();
            //
            // if (string.IsNullOrEmpty(relayCode))
            // {
            //     Debug.LogError("Relay code not found after waiting!");
            //     return;
            // }
            //
            // Debug.Log("Relay Code From Lobby: " + relayCode);
            // var success = await JoinRelayWithRetry(relayCode);
            //
            // if (!success)
            // {
            //     Debug.LogError("Relay join failed even after retries");
            //     return;
            // }

            if (useRelay)
            {
                var relayCode = await WaitForRelayCode();

                if (string.IsNullOrEmpty(relayCode))
                {
                    Debug.LogError("Relay code not found!");
                    return;
                }

                Debug.Log("Relay Code From Lobby: " + relayCode);

                var success = await JoinRelayWithRetry(relayCode);

                if (!success)
                {
                    Debug.LogError("Relay join failed");
                    return;
                }
            }
            else
            {
                NetworkManager.Singleton.StartClient();
                Debug.Log("Client started WITHOUT Relay");
            }

            OnJoinedLobby?.Invoke(this,
                new LobbyEventArgs { lobby = joinedLobby });
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }

    public async void QuickJoinLobby()
    {
        try
        {
            var options = new QuickJoinLobbyOptions();

            var lobby = await LobbyService.Instance.QuickJoinLobbyAsync(options);
            joinedLobby = lobby;

            // 🔥 WAIT until relay code exists
            var relayCode = await WaitForRelayCode();

            if (string.IsNullOrEmpty(relayCode))
            {
                Debug.LogError("Relay code not found after waiting!");
                return;
            }

            Debug.Log("Relay Code From Lobby: " + relayCode);

            var success = await JoinRelayWithRetry(relayCode);

            if (!success)
            {
                Debug.LogError("Relay join failed even after retries");
                return;
            }

            OnJoinedLobby?.Invoke(this,
                new LobbyEventArgs { lobby = lobby });
        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }

    private async Task<string> WaitForRelayCode()
    {
        for (var i = 0; i < 10; i++) // try for ~5 seconds
        {
            // refresh lobby data
            joinedLobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);

            if (joinedLobby.Data != null &&
                joinedLobby.Data.ContainsKey(KEY_RELAY_JOIN_CODE))
            {
                var code = joinedLobby.Data[KEY_RELAY_JOIN_CODE].Value;

                if (!string.IsNullOrEmpty(code))
                {
                    Debug.Log("Joing Code : " + code);
                    return code;
                }
            }

            await Task.Delay(500);
        }

        return null;
    }

    public async void LeaveLobby()
    {
        if (joinedLobby != null)
            try
            {
                await LobbyService.Instance.RemovePlayerAsync(
                    joinedLobby.Id,
                    AuthenticationService.Instance.PlayerId);

                joinedLobby = null;

                if (NetworkManager.Singleton != null)
                    NetworkManager.Singleton.Shutdown();

                OnLeftLobby?.Invoke(this, EventArgs.Empty);
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
    }

    public async void KickPlayer(string playerId)
    {
        if (IsLobbyHost())
            try
            {
                await LobbyService.Instance.RemovePlayerAsync(
                    joinedLobby.Id,
                    playerId);
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
    }

    public async void UpdateLobbyGameMode(GameMode gameMode)
    {
        try
        {
            var lobby =
                await LobbyService.Instance.UpdateLobbyAsync(
                    joinedLobby.Id,
                    new UpdateLobbyOptions
                    {
                        Data = new Dictionary<string, DataObject>
                        {
                            {
                                KEY_GAME_MODE,
                                new DataObject(
                                    DataObject.VisibilityOptions.Public,
                                    gameMode.ToString())
                            }
                        }
                    });

            joinedLobby = lobby;

            OnLobbyGameModeChanged?.Invoke(this,
                new LobbyEventArgs { lobby = joinedLobby });
        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }

    public async void UpdatePlayerName(string playerName)
    {
        this.playerName = playerName;

        if (joinedLobby != null)
            try
            {
                var options =
                    new UpdatePlayerOptions();

                options.Data =
                    new Dictionary<string, PlayerDataObject>
                    {
                        {
                            KEY_PLAYER_NAME,
                            new PlayerDataObject(
                                PlayerDataObject.VisibilityOptions.Public,
                                playerName)
                        }
                    };

                var playerId =
                    AuthenticationService.Instance.PlayerId;

                var lobby =
                    await LobbyService.Instance.UpdatePlayerAsync(
                        joinedLobby.Id,
                        playerId,
                        options);

                joinedLobby = lobby;

                OnJoinedLobbyUpdate?.Invoke(this,
                    new LobbyEventArgs { lobby = joinedLobby });
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
    }

    public async void UpdatePlayerCharacter(PlayerCharacter playerCharacter)
    {
        if (joinedLobby != null)
            try
            {
                var options =
                    new UpdatePlayerOptions();

                options.Data =
                    new Dictionary<string, PlayerDataObject>
                    {
                        {
                            KEY_PLAYER_CHARACTER,
                            new PlayerDataObject(
                                PlayerDataObject.VisibilityOptions.Public,
                                playerCharacter.ToString())
                        }
                    };

                var playerId =
                    AuthenticationService.Instance.PlayerId;

                var lobby =
                    await LobbyService.Instance.UpdatePlayerAsync(
                        joinedLobby.Id,
                        playerId,
                        options);

                joinedLobby = lobby;

                OnJoinedLobbyUpdate?.Invoke(this,
                    new LobbyEventArgs { lobby = joinedLobby });
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
    }

    public async void StartGame()
    {
        if (!IsLobbyHost()) return;

        if (!CanStartGame())
        {
            Debug.LogWarning("Cannot start game: conditions not met");
            return;
        }

        try
        {
            var lobby =
                await LobbyService.Instance.UpdateLobbyAsync(
                    joinedLobby.Id,
                    new UpdateLobbyOptions
                    {
                        Data = new Dictionary<string, DataObject>
                        {
                            {
                                KEY_START_GAME,
                                new DataObject(
                                    DataObject.VisibilityOptions.Member,
                                    "1")
                            }
                        }
                    });

            joinedLobby = lobby;

            OnGameStarted?.Invoke(this, EventArgs.Empty);

            Debug.Log("Game Started");
            TurnManager.Instance.StartGameServerRpc();
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }

    public class LobbyEventArgs : EventArgs
    {
        public Lobby lobby;
    }

    public class OnLobbyListChangedEventArgs : EventArgs
    {
        public List<Lobby> lobbyList;
    }
}