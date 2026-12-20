using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace LuminaryMaze
{
    public sealed class HudPresenter : MonoBehaviour
    {
        public TMP_Text timerText, scoreText, gemText, stageText, chaseText, objectiveText, bestText, stateText, touchGuide;
        public TMP_Text resultTitle, resultSummary, titleStats;
        public GameObject menuRoot, resultRoot;
        public Button startButton, retryButton, menuButton;
        public GuardianChase guardian;
        public Transform player;
        public RectTransform minimapRect, scorePanel, timerPanel, gemPanel;

        bool subscribed;
        int layoutWidth;
        int layoutHeight;

        void OnEnable()
        {
            SubscribeGameManager();
            if (startButton) startButton.onClick.AddListener(StartRun);
            if (retryButton) retryButton.onClick.AddListener(RestartRun);
            if (menuButton) menuButton.onClick.AddListener(ReturnToMenu);
            ApplyLayout();
            if (GameManager.Instance != null) OnState(GameManager.Instance.State);
        }

        void Start()
        {
            SubscribeGameManager();
            ApplyLayout();
            Refresh();
        }

        void SubscribeGameManager()
        {
            if (subscribed || GameManager.Instance == null) return;
            GameManager.Instance.Changed += Refresh;
            GameManager.Instance.StateChanged += OnState;
            subscribed = true;
            OnState(GameManager.Instance.State);
        }

        void OnDisable()
        {
            if (subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.Changed -= Refresh;
                GameManager.Instance.StateChanged -= OnState;
                subscribed = false;
            }
            if (startButton) startButton.onClick.RemoveListener(StartRun);
            if (retryButton) retryButton.onClick.RemoveListener(RestartRun);
            if (menuButton) menuButton.onClick.RemoveListener(ReturnToMenu);
        }

        void StartRun()
        {
            if (GameManager.Instance != null) GameManager.Instance.StartRun();
        }

        void RestartRun()
        {
            AutoStartRun.RestartCurrentRun();
        }

        void ReturnToMenu()
        {
            AutoStartRun.ReturnToTitle();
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

            PlacePanel(scorePanel, new Vector2(.12f, .94f), new Vector2(250f, 62f));
            PlacePanel(timerPanel, new Vector2(.5f, .94f), new Vector2(190f, 72f));
            PlacePanel(gemPanel, new Vector2(.78f, .94f), new Vector2(250f, 62f));

            Place(scoreText, new Vector2(.12f, .94f), new Vector2(250f, 62f), 28f);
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
            if (titleStats) titleStats.text = "BEST SCORE  " + game.BestScore + "    •    STAGE  " + game.Stage;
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
            if (menuRoot) menuRoot.SetActive(state == RunState.Menu);
            if (resultRoot) resultRoot.SetActive(state == RunState.Won || state == RunState.Lost);

            if (resultTitle)
            {
                resultTitle.text = state == RunState.Won ? "MAZE CONQUERED" : "THE GUARDIAN FOUND YOU";
                resultTitle.color = state == RunState.Won
                    ? new Color(.42f, 1f, .86f)
                    : new Color(1f, .38f, .34f);
            }
            if (retryButton)
            {
                var retryLabel = retryButton.GetComponentInChildren<TMP_Text>();
                if (retryLabel) retryLabel.text = state == RunState.Won ? "NEXT STAGE" : "TRY AGAIN";
            }
            if (resultSummary && GameManager.Instance != null)
            {
                var game = GameManager.Instance;
                resultSummary.text = state == RunState.Won
                    ? "STAGE CLEARED  •  NEXT STAGE " + game.Stage + "\nSCORE  " + game.Score + "     BEST  " + game.BestScore
                    : "SCORE  " + game.Score + "     BEST  " + game.BestScore + "\nRETRY TO TAKE ANOTHER PATH";
            }

            if (!stateText) return;
            stateText.gameObject.SetActive(state == RunState.Paused);
            stateText.text = state == RunState.Paused ? "PAUSED\nTAP Ⅱ TO RESUME" : string.Empty;
        }
    }
}
