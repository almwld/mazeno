using UnityEngine;
using System;

namespace LuminaryMaze
{
    public enum RunState { Menu, Playing, Paused, Won, Lost }

    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        [SerializeField] float roundSeconds = 60f;
        public RunState State { get; private set; } = RunState.Menu;
        public float TimeLeft { get; private set; }
        public float RoundDuration => Mathf.Max(35f, roundSeconds - Mathf.Max(0, Stage - 1) * 2f);
        public int Score { get; private set; }
        public int Gems { get; private set; }
        public int GemTarget { get; private set; }
        public bool ExitUnlocked => Gems >= GemTarget;
        public int Stage { get; private set; }
        public event Action Changed;
        public event Action<RunState> StateChanged;

        const string StageKey = "LM.Stage";
        const string BestKey = "LM.Best";
        public int BestScore => PlayerPrefs.GetInt(BestKey, 0);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Stage = Mathf.Max(1, PlayerPrefs.GetInt(StageKey, 1));
            TimeLeft = RoundDuration;
            Time.timeScale = 0f;
        }

        void Update()
        {
            if (State != RunState.Playing) return;
            TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
            Changed?.Invoke();
            if (TimeLeft <= 0f) End(false);
        }

        public void StartRun()
        {
            // Keep the launcher/title scene lightweight. Build the procedural maze only
            // after the player explicitly starts a run, not during Android app startup.
            var maze = FindFirstObjectByType<MazeGenerator>();
            if (maze != null && !maze.Ready)
                maze.Generate();

            Score = 0;
            Gems = 0;
            TimeLeft = RoundDuration;
            SetState(RunState.Playing);
        }

        public void Pause()
        {
            if (State == RunState.Playing) SetState(RunState.Paused);
        }

        public void Resume()
        {
            if (State == RunState.Paused) SetState(RunState.Playing);
        }

        public void ReturnToMenu()
        {
            Score = 0;
            Gems = 0;
            TimeLeft = RoundDuration;
            SetState(RunState.Menu);
        }

        public void SetGemTarget(int target)
        {
            GemTarget = Mathf.Max(0, target);
            Changed?.Invoke();
        }

        public void AddGem(int value = 10)
        {
            if (State != RunState.Playing) return;
            Gems++;
            Score += value;
            Changed?.Invoke();
        }

        public void AddScore(int value)
        {
            if (State != RunState.Playing) return;
            Score = Mathf.Max(0, Score + value);
            Changed?.Invoke();
        }

        public void End(bool won)
        {
            if (State != RunState.Playing) return;
            if (won)
            {
                Score += Mathf.CeilToInt(TimeLeft) * 2;
                Stage++;
                PlayerPrefs.SetInt(StageKey, Stage);
            }
            PlayerPrefs.SetInt(BestKey, Mathf.Max(BestScore, Score));
            PlayerPrefs.Save();
            SetState(won ? RunState.Won : RunState.Lost);
        }

        void SetState(RunState state)
        {
            State = state;
            Time.timeScale = state == RunState.Playing ? 1f : 0f;
            StateChanged?.Invoke(state);
            Changed?.Invoke();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && State == RunState.Playing) Pause();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && State == RunState.Playing) Pause();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }
    }
}
