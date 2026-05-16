using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
///     Online Turn Manager for a multiplayer card game.
///     Controls turn order, timers, round flow, and synchronization.
///     Designed for server-authoritative gameplay.
/// </summary>
public class TurnManager : NetworkBehaviour
{
    public enum GameState
    {
        WaitingForPlayers,
        Starting,
        InGame
    }

    public static TurnManager Instance;

    [Header("Turn Settings")] [SerializeField]
    private float turnDuration = 30f;

    [Header("Debug")] [SerializeField] private bool showLogs = true;

    // Synced current player turn index
    private readonly NetworkVariable<int> currentTurnIndex = new();

    // Synced game started state
    private readonly NetworkVariable<bool> gameStarted = new();

    private readonly NetworkVariable<GameState> gameState = new();

    // Synced turn timer
    private readonly NetworkVariable<float> remainingTime = new();

    public Action OnGameStarted;
    public Action<float> OnTimerUpdated;

    public Action<ulong> OnTurnChanged;
    private NetworkList<ulong> playerIds;

    private Coroutine timerRoutine;

    #region Debug

    private void Log(string msg)
    {
        if (showLogs)
            Debug.Log("[TurnManager] " + msg);
    }

    #endregion

    #region Unity

    private void Awake()
    {
        Instance = this;

        playerIds = new NetworkList<ulong>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        }

        currentTurnIndex.OnValueChanged += OnTurnIndexChanged;
        remainingTime.OnValueChanged += OnTimerChanged;
        gameStarted.OnValueChanged += OnGameStartedChanged;
        gameState.OnValueChanged += OnGameStateChanged;
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        currentTurnIndex.OnValueChanged -= OnTurnIndexChanged;
        remainingTime.OnValueChanged -= OnTimerChanged;
        gameStarted.OnValueChanged -= OnGameStartedChanged;
        gameState.OnValueChanged -= OnGameStateChanged;
    }

    #endregion

    #region Server Logic

    private void OnClientConnected(ulong clientId)
    {
        if (!playerIds.Contains(clientId))
            playerIds.Add(clientId);

        Log($"Player Connected: {clientId}");

        // 🔥 START GAME WHEN ENOUGH PLAYERS CONNECTED
        // if (IsServer && !gameStarted.Value && playerIds.Count >= 2)
        // {
        //     Log("Enough players connected. Starting game...");
        //     StartGame();
        // }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        playerIds.Remove(clientId);

        Log($"Player Disconnected: {clientId}");

        if (playerIds.Count == 0)
            return;

        if (currentTurnIndex.Value >= playerIds.Count)
            currentTurnIndex.Value = 0;
    }

    [ServerRpc(RequireOwnership = false)]
    public void StartGameServerRpc()
    {
        StartGame();
    }

    private void StartGame()
    {
        if (playerIds.Count == 0)
            return;

        currentTurnIndex.Value = 0;
        gameStarted.Value = true;

        StartCoroutine(GameStartRoutine());
    }

    private IEnumerator GameStartRoutine()
    {
        gameState.Value = GameState.Starting;

        Log("Game starting... blocking all inputs");

        // Block all players
        GameInputBlocker.StopCardInputs();

        yield return new WaitForSeconds(3f); // 👈 adjust delay

        gameState.Value = GameState.InGame;

        Log("Game started!");

        StartTurn();
    }

    private void UpdateInputState()
    {
        if (gameState.Value != GameState.InGame)
        {
            GameInputBlocker.StopCardInputs();
            return;
        }

        if (IsMyTurn())
            GameInputBlocker.StartCardInputs();
        else
            GameInputBlocker.StopCardInputs();
    }

    private void StartTurn()
    {
        remainingTime.Value = turnDuration;

        var currentPlayer = GetCurrentPlayerId();

        Log($"Turn Started: {currentPlayer}");

        OnTurnChanged?.Invoke(currentPlayer);

        if (timerRoutine != null)
            StopCoroutine(timerRoutine);

        timerRoutine = StartCoroutine(TurnTimerRoutine());
    }

    private IEnumerator TurnTimerRoutine()
    {
        while (remainingTime.Value > 0)
        {
            yield return new WaitForSeconds(1f);
            remainingTime.Value--;
        }

        EndTurn();
    }

    [ServerRpc(RequireOwnership = false)]
    public void EndTurnServerRpc()
    {
        if (!gameStarted.Value)
            return;

        EndTurn();
    }

    private void EndTurn()
    {
        currentTurnIndex.Value++;

        if (currentTurnIndex.Value >= playerIds.Count)
            currentTurnIndex.Value = 0;

        StartTurn();
    }

    #endregion

    #region Public Helpers

    public ulong GetCurrentPlayerId()
    {
        if (playerIds.Count == 0)
        {
            Debug.Log("Player Ids : " + playerIds.Count);
            return 0;
        }

        return playerIds[currentTurnIndex.Value];
    }

    public bool IsMyTurn()
    {
        return NetworkManager.Singleton.LocalClientId == GetCurrentPlayerId();
    }

    public float GetRemainingTime()
    {
        return remainingTime.Value;
    }

    public bool HasGameStarted()
    {
        return gameStarted.Value;
    }

    #endregion

    #region Callbacks

    private void OnTurnIndexChanged(int oldValue, int newValue)
    {
        Debug.Log("Current Turn Index Changes: " + newValue);
        if (playerIds.Count == 0 || newValue >= playerIds.Count)
            return;
        OnTurnChanged?.Invoke(playerIds[newValue]);
        UpdateInputState(); // 👈 ADD THIS
    }

    private void OnGameStateChanged(GameState oldState, GameState newState)
    {
        UpdateInputState();
    }

    private void OnTimerChanged(float oldValue, float newValue)
    {
        OnTimerUpdated?.Invoke(newValue);
    }

    private void OnGameStartedChanged(bool oldValue, bool newValue)
    {
        if (newValue)
            OnGameStarted?.Invoke();
    }

    #endregion
}