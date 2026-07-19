using ArcheryMaster.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcheryMaster.UI
{
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text stateLabel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private Button replayButton;

        private void OnEnable()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }

            gameManager.StateChanged += RefreshState;
            replayButton.onClick.AddListener(gameManager.RestartLevel);
            RefreshState(gameManager.State);
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.StateChanged -= RefreshState;
            if (replayButton != null && gameManager != null)
            {
                replayButton.onClick.RemoveListener(gameManager.RestartLevel);
            }
        }

        private void RefreshState(LevelState state)
        {
            stateLabel.text = state switch
            {
                LevelState.Won => "Tir réussi !",
                LevelState.Lost => "Tir manqué",
                LevelState.ArrowFlying => "Flèche en vol",
                _ => "Visez et tirez"
            };
            victoryPanel.SetActive(state == LevelState.Won);
            defeatPanel.SetActive(state == LevelState.Lost);
        }

        private bool ValidateReferences()
        {
            if (gameManager != null && stateLabel != null && victoryPanel != null &&
                defeatPanel != null && replayButton != null) return true;

            Debug.LogError("GameHud requires a GameManager, status TMP text, both result panels, and a replay button.", this);
            return false;
        }
    }
}
