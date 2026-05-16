using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

/// <summary>
/// UI Controller for TurnManager.
/// Shows current turn player, timer, your turn state,
/// and End Turn button.
/// </summary>
public class TurnManagerUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text turnText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private Button endTurnButton;
    [SerializeField] private Image timerFill;

    private TurnManager turnManager;

    private void Start()
    {
        turnManager = TurnManager.Instance;

        if (turnManager == null)
        {
            Debug.LogError("TurnManager not found.");
            return;
        }

        turnManager.OnTurnChanged += UpdateTurnUI;
        turnManager.OnTimerUpdated += UpdateTimerUI;
        turnManager.OnGameStarted += OnGameStarted;

        endTurnButton.onClick.AddListener(OnClickEndTurn);

        RefreshAll();
        Hide();
    }

    private void OnDestroy()
    {
        if (turnManager == null)
            return;

        turnManager.OnTurnChanged -= UpdateTurnUI;
        turnManager.OnTimerUpdated -= UpdateTimerUI;
        turnManager.OnGameStarted -= OnGameStarted;
    }

    private void RefreshAll()
    {
        if (!turnManager.HasGameStarted())
        {
            turnText.text = "Waiting Players...";
            timerText.text = "";
            stateText.text = "";
            endTurnButton.interactable = false;
            return;
        }

        UpdateTurnUI(turnManager.GetCurrentPlayerId());
        UpdateTimerUI(turnManager.GetRemainingTime());
    }

    private void OnGameStarted()
    {
        RefreshAll();
        Show();
    }

    private void UpdateTurnUI(ulong playerId)
    {
        bool myTurn = turnManager.IsMyTurn();

        turnText.text = "Current Turn: Player " + playerId;

        if (myTurn)
        {
            stateText.text = "Your Turn";
            endTurnButton.interactable = true;
        }
        else
        {
            stateText.text = "Opponent Turn";
            endTurnButton.interactable = false;
        }
        
    }

    private void UpdateTimerUI(float time)
    {
        timerText.text = "Time: " + Mathf.CeilToInt(time).ToString();

        if (timerFill != null)
        {
            timerFill.fillAmount = time / 30f;
        }
    }

    private void OnClickEndTurn()
    {
        if (turnManager == null)
            return;

        if (!turnManager.IsMyTurn())
            return;

        turnManager.EndTurnServerRpc();
    }
    
    public void Show()
    {
        gameObject.SetActive(true);
    }
    public void Hide()
    {
        gameObject.SetActive(false);
        
        
    }
}