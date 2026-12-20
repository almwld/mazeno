using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuminaryMaze
{
    public sealed class AutoStartRun : MonoBehaviour
    {
        IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            yield return null;
            if (GameManager.Instance != null && GameManager.Instance.State != RunState.Playing)
                GameManager.Instance.StartRun();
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
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}
