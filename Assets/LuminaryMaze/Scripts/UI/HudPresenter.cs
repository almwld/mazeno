using UnityEngine;
using TMPro;

namespace LuminaryMaze
{
    public sealed class HudPresenter : MonoBehaviour
    {
        public TMP_Text timerText, scoreText, gemText, stageText, chaseText, objectiveText, bestText, stateText;
        public GuardianChase guardian;
        public Transform player;

        void OnEnable()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.Changed += Refresh;
            GameManager.Instance.StateChanged += OnState;
            Refresh();
            OnState(GameManager.Instance.State);
        }

        void OnDisable()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.Changed -= Refresh;
            GameManager.Instance.StateChanged -= OnState;
        }

        void Update()
        {
            if (chaseText && guardian && player)
            {
                bool active = GameManager.Instance != null &&
                    GameManager.Instance.State == RunState.Playing &&
                    Vector3.Distance(guardian.transform.position, player.position) <= guardian.detectRange;
                chaseText.gameObject.SetActive(active);
            }
        }

        void Refresh()
        {
            var game = GameManager.Instance;
            if (game == null) return;
            if (timerText) timerText.text = Mathf.CeilToInt(game.TimeLeft).ToString("00");
            if (scoreText) scoreText.text = game.Score.ToString("00000");
            if (gemText) gemText.text = game.GemTarget > 0
                ? "GEMS " + game.Gems.ToString("00") + "/" + game.GemTarget.ToString("00")
                : "GEMS " + game.Gems.ToString("00");
            if (stageText) stageText.text = "STAGE " + game.Stage;
            if (bestText) bestText.text = "BEST " + game.BestScore;
            if (objectiveText)
            {
                objectiveText.text = game.ExitUnlocked
                    ? "PORTAL OPEN  •  REACH THE EXIT"
                    : "COLLECT EVERY GEM TO UNLOCK THE PORTAL";
                objectiveText.gameObject.SetActive(game.State == RunState.Playing);
            }
        }

        void OnState(RunState state)
        {
            Refresh();
            if (!stateText) return;
            stateText.gameObject.SetActive(state != RunState.Playing && state != RunState.Menu);
            switch (state)
            {
                case RunState.Paused:
                    stateText.text = "PAUSED\nTAP Ⅱ TO RESUME";
                    break;
                case RunState.Won:
                    stateText.text = "YOU ESCAPED!\nTAP ANYWHERE TO PLAY AGAIN";
                    break;
                case RunState.Lost:
                    stateText.text = "THE GUARDIAN CAUGHT YOU\nTAP ANYWHERE TO RETRY";
                    break;
                default:
                    stateText.text = string.Empty;
                    break;
            }
        }
    }
}
