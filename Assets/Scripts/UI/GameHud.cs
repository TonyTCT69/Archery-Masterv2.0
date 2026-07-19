using ArcheryMaster.Core;
using ArcheryMaster.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ArcheryMaster.UI
{
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private BowController bowController;
        [SerializeField] private Text stateLabel;
        [SerializeField] private Slider powerSlider;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private Button replayButton;

        private void OnEnable()
        {
            gameManager.StateChanged += RefreshState;
            replayButton.onClick.AddListener(gameManager.RestartLevel);
            RefreshState(gameManager.State);
        }

        private void OnDisable()
        {
            gameManager.StateChanged -= RefreshState;
            replayButton.onClick.RemoveListener(gameManager.RestartLevel);
        }

        private void Update()
        {
            powerSlider.value = bowController.NormalizedPower;
        }

        private void RefreshState(LevelState state)
        {
            stateLabel.text = GetStateText(state);
            victoryPanel.SetActive(state == LevelState.Won);
            defeatPanel.SetActive(state == LevelState.Lost);
            powerSlider.gameObject.SetActive(state == LevelState.Aiming);
        }

        private static string GetStateText(LevelState state)
        {
            return state switch
            {
                LevelState.Ready => "Prêt",
                LevelState.Aiming => "Visée",
                LevelState.ArrowFlying => "Flèche en vol",
                LevelState.Won => "Victoire !",
                LevelState.Lost => "Échec",
                _ => string.Empty
            };
        }
    }
}
