using UnityEngine;
using TMPro;

namespace LuminaryMaze
{
    public sealed class HudPresenter : MonoBehaviour
    {
        public TMP_Text timerText, scoreText, gemText, stageText, chaseText, objectiveText, bestText, stateText, touchGuide;
        public GuardianChase guardian;
        public Transform player;
        public RectTransform minimapRect, scorePanel, timerPanel, gemPanel;

        int layoutWidth;
        int layoutHeight;

        void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Changed += Refresh;
                GameManager.Instance.StateChanged += OnState;
                Refresh();
                OnState(GameManager.Instance.State);
            }
            ApplyLayout();
        }

        void Start()\n        {\n            ApplyLayout();\n            Refresh();\n        }\n\n        void OnDisable()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.Changed -= Refresh;
            GameManager.Instance.StateChanged -= OnState;
        }

        void Update()
        {
            if (Screen.width != layoutWidth || Screen.height != layoutHeight)
                ApplyLayout();

            if (chaseText && guardian && player)
            {
                bool active = GameManager.Instance != null &&
                    GameManager.Instance.State == RunState.Playing &&
                    Vector3.Distance(guardian.transform.position, player.position) <= guardian.detectRange;
                chaseText.gameObject.SetActive(active);
            }
        }

        void ApplyLayout()
        {
            layoutWidth = Screen.width;
            layoutHeight = Screen.height;

            PlacePanel(scorePanel, new Vector2(.12f, .94f), new Vector2(250f, 62f));\n            PlacePanel(timerPanel, new Vector2(.5f, .94f), new Vector2(190f, 72f));\n            PlacePanel(gemPanel, new Vector2(.78f, .94f), new Vector2(250f, 62f));\n\n            Place(scoreText, new Vector2(.12f, .94f), new Vector2(250f, 62f), 28f);
            Place(timerText, new Vector2(.5f, .94f), new Vector2(190f, 72f), 48f);
            Place(gemText, new Vector2(.78f, .94f), new Vector2(250f, 62f), 26f);
            Place(stageText, new Vector2(.5f, .855f), new Vector2(240f, 46f), 21f);
            Place(objectiveText, new Vector2(.5f, .785f), new Vector2(720f, 48f), 19f);
            Place(chaseText, new Vector2(.5f, .69f), new Vector2(620f, 58f), 28f);
            Place(bestText, new Vector2(.5f, .055f), new Vector2(260f, 48f), 19f);
            Place(stateText, new Vector2(.5f, .5f), new Vector2(780f, 230f), 38f);

            if (minimapRect)
            {
                minimapRect.anchorMin = minimapRect.anchorMax = new Vector2(.975f, .79f);
                minimapRect.pivot = new Vector2(1f, 1f);
                minimapRect.anchoredPosition = new Vector2(-22f, -104f);
                float side = Mathf.Clamp(Screen.height * .19f, 132f, 184f);
                minimapRect.sizeDelta = new Vector2(side, side);
            }

            // The buttons carry their own labels; remove the old full-width instruction strip.
            if (touchGuide) touchGuide.gameObject.SetActive(false);
        }

        static void PlacePanel(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            if (!rect) return;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }

        static void Place(TMP_Text text, Vector2 anchor, Vector2 size, float fontSize)
        {
            if (!text) return;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(13f, fontSize * .72f);
            text.fontSizeMax = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.margin = new Vector4(8f, 4f, 8f, 4f);
            text.outlineWidth = .18f;
            text.outlineColor = new Color(.015f, .025f, .06f, .95f);
        }

        void Refresh()
        {
            var game = GameManager.Instance;
            if (game == null) return;
            if (timerText)
            {
                timerText.text = Mathf.CeilToInt(game.TimeLeft).ToString("00");
                timerText.color = game.TimeLeft <= 15f
                    ? new Color(1f, .32f, .28f)
                    : Color.white;
            }
            if (scoreText) scoreText.text = "SCORE  " + game.Score.ToString("00000");
            if (gemText)
            {
                gemText.text = game.GemTarget > 0
                    ? "GEMS  " + game.Gems.ToString("00") + "/" + game.GemTarget.ToString("00")
                    : "GEMS  " + game.Gems.ToString("00");
                gemText.color = game.ExitUnlocked
                    ? new Color(.45f, 1f, .78f)
                    : Color.white;
            }
            if (stageText) stageText.text = "STAGE  " + game.Stage;
            if (bestText) bestText.text = "BEST  " + game.BestScore;
            if (objectiveText)
            {
                objectiveText.text = game.ExitUnlocked
                    ? "PORTAL OPEN  •  REACH THE EXIT"
                    : "COLLECT EVERY GEM TO UNLOCK THE PORTAL";
                objectiveText.color = game.ExitUnlocked
                    ? new Color(.55f, 1f, .8f)
                    : new Color(.62f, .88f, 1f);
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
