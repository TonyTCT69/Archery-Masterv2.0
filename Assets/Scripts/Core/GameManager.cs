using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcheryMaster.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private LevelState initialState = LevelState.Ready;

        public LevelState State { get; private set; }
        public bool CanAim => State == LevelState.Ready;

        public event Action<LevelState> StateChanged;

        private void Awake()
        {
            State = initialState;
        }

        private void Start()
        {
            StateChanged?.Invoke(State);
        }

        public bool TryBeginAiming()
        {
            if (!CanAim)
            {
                return false;
            }

            SetState(LevelState.Aiming);
            return true;
        }

        public void CancelAiming()
        {
            if (State == LevelState.Aiming)
            {
                SetState(LevelState.Ready);
            }
        }

        public bool TryLaunchArrow()
        {
            if (State != LevelState.Aiming)
            {
                return false;
            }

            SetState(LevelState.ArrowFlying);
            return true;
        }

        public void Win()
        {
            if (State == LevelState.ArrowFlying)
            {
                SetState(LevelState.Won);
            }
        }

        public void Lose()
        {
            if (State == LevelState.ArrowFlying)
            {
                SetState(LevelState.Lost);
            }
        }

        public void RestartLevel()
        {
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
        }

        private void SetState(LevelState newState)
        {
            if (State == newState)
            {
                return;
            }

            State = newState;
            StateChanged?.Invoke(State);
        }
    }
}
