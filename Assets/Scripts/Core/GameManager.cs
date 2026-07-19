using System;
using ArcheryMaster.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcheryMaster.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private LevelState initialState = LevelState.Ready;
        [SerializeField] private BowController bowController;

        public LevelState State { get; private set; }
        public bool CanAim => State == LevelState.Ready;
        public bool IsFinished => State == LevelState.Won || State == LevelState.Lost;

        public event Action<LevelState> StateChanged;
        public event Action LevelWon;
        public event Action LevelLost;

        private bool resultResolved;

        private void Awake()
        {
            State = initialState;
            resultResolved = IsFinished;
            if (bowController == null)
            {
                Debug.LogError("GameManager requires a BowController reference to disable input when the level ends.", this);
            }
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
            if (TryResolveResult(LevelState.Won))
            {
                LevelWon?.Invoke();
            }
        }

        public void Lose()
        {
            if (TryResolveResult(LevelState.Lost))
            {
                LevelLost?.Invoke();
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

        private bool TryResolveResult(LevelState result)
        {
            if (resultResolved || State != LevelState.ArrowFlying)
            {
                return false;
            }

            resultResolved = true;
            SetState(result);
            if (bowController != null)
            {
                bowController.SetControlEnabled(false);
            }

            return true;
        }
    }
}
