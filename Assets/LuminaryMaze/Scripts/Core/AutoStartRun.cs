using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuminaryMaze
{
    public sealed class AutoStartRun : MonoBehaviour
    {
        public static bool StartImmediatelyOnLoad { get; set; }

        void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            if (StartImmediatelyOnLoad && GameManager.Instance != null)
            {
                StartImmediatelyOnLoad = false;
                GameManager.Instance.StartRun();
            }
        }

        public static void RestartCurrentRun()
        {
            StartImmediatelyOnLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void ReturnToTitle()
        {
            StartImmediatelyOnLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Update()
        {
            if (GameManager.Instance == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (GameManager.Instance.State == RunState.Playing) GameManager.Instance.Pause();
                else if (GameManager.Instance.State == RunState.Paused) GameManager.Instance.Resume();
            }

            if (Input.GetKeyDown(KeyCode.R) &&
                (GameManager.Instance.State == RunState.Won || GameManager.Instance.State == RunState.Lost))
                RestartCurrentRun();
        }
    }
}
