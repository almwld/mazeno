using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LuminaryMaze
{
    public sealed class TouchInput : MonoBehaviour
    {
        public static TouchInput Instance { get; private set; }
        public Vector2 Move { get; private set; }
        public float deadZone = .12f;
        public float joystickRadius = 100f;
        [Range(.02f,.4f)] public float dodgeSwipeThreshold = .12f;

        bool jump;
        bool dodge;
        float dodgeSide = 1f;
        int moveFinger = -1;
        Vector2 moveOrigin;
        int actionFinger = -1;
        Vector2 actionOrigin;
        RectTransform joystickKnob;
        Transform controlsRoot;
        CanvasGroup controlsCanvasGroup;\n        bool subscribed;
        const float JoystickVisualRadius = 54f;

        void Awake()
        {
            Instance = this;
            BuildTouchControls();
        }

        void OnEnable()
        {
            SubscribeGameManager();
        }

        void Start()
        {
            SubscribeGameManager();
        }

        void SubscribeGameManager()
        {
            if (subscribed || GameManager.Instance == null) return;
            GameManager.Instance.StateChanged += OnGameStateChanged;
            subscribed = true;
            OnGameStateChanged(GameManager.Instance.State);
        }

        void OnGameStateChanged(RunState state)
        {
            bool visible = state == RunState.Playing || state == RunState.Paused;
            if (controlsCanvasGroup)
            {
                controlsCanvasGroup.alpha = visible ? 1f : 0f;
                controlsCanvasGroup.interactable = visible;
                controlsCanvasGroup.blocksRaycasts = visible;
            }
            if (!visible)
            {
                Move = Vector2.zero;
                jump = false;
                dodge = false;
                moveFinger = -1;
                actionFinger = -1;
            }
        }

        public bool ConsumeJump()
        {
            bool value = jump;
            jump = false;
            return value;
        }

        public bool ConsumeDodge()
        {
            bool value = dodge;
            dodge = false;
            return value;
        }

        public float ConsumeDodgeSide()
        {
            float value = dodgeSide;
            dodgeSide = 1f;
            return value;
        }

        public void QueueJump()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != RunState.Playing) return;
            jump = true;
        }

        public void QueueDodge(float side)
        {
            if (GameManager.Instance == null || GameManager.Instance.State != RunState.Playing) return;
            dodgeSide = Mathf.Sign(side == 0f ? 1f : side);
            dodge = true;
        }

        public void TogglePause()
        {
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.State == RunState.Playing) GameManager.Instance.Pause();
            else if (GameManager.Instance.State == RunState.Paused) GameManager.Instance.Resume();
        }

        void Update()
        {
            Move = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                bool overUi = EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject(touch.fingerId);
                if (touch.phase == TouchPhase.Began && overUi) continue;

                if (touch.phase == TouchPhase.Began && GameManager.Instance != null &&
                    (GameManager.Instance.State == RunState.Won || GameManager.Instance.State == RunState.Lost))
                {
                    AutoStartRun.RestartCurrentRun();
                    return;
                }

                if (touch.phase == TouchPhase.Began)
                {
                    bool leftSide = touch.position.x < Screen.width * .52f;
                    bool pauseArea = touch.position.x > Screen.width * .82f &&
                        touch.position.y < Screen.height * .2f;
                    if (leftSide && moveFinger == -1)
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    else if (!leftSide && pauseArea) TogglePause();
                    else if (!leftSide && actionFinger == -1)
                    {
                        actionFinger = touch.fingerId;
                        actionOrigin = touch.position;
                    }
                }

                if (touch.fingerId == moveFinger)
                {
                    Vector2 delta = (touch.position - moveOrigin) / Mathf.Max(1f, joystickRadius);
                    Move = Vector2.ClampMagnitude(delta, 1f);
                    if (Move.magnitude < deadZone) Move = Vector2.zero;
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        moveFinger = -1;
                        Move = Vector2.zero;
                    }
                }

                if (touch.fingerId == actionFinger)
                {
                    if (touch.phase == TouchPhase.Ended)
                    {
                        float swipe = touch.position.x - actionOrigin.x;
                        if (Mathf.Abs(swipe) >= Screen.width * dodgeSwipeThreshold)
                        {
                            QueueDodge(Mathf.Sign(swipe));
                        }
                        else QueueJump();
                        actionFinger = -1;
                    }
                    else if (touch.phase == TouchPhase.Canceled) actionFinger = -1;
                }
            }

            if (joystickKnob) joystickKnob.anchoredPosition = Move * JoystickVisualRadius;
        }

        void BuildTouchControls()
        {
            var canvasObject = new GameObject("TouchControls", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            controlsRoot = canvasObject.transform;
            controlsCanvasGroup = canvasObject.AddComponent<CanvasGroup>();
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            if (EventSystem.current == null)
            {
                var eventObject = new GameObject("TouchControlsEventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                eventObject.transform.SetParent(transform, false);
            }

            var stickBase = MakeImage("JoystickBase", controlsRoot, new Vector2(.105f, .19f),
                new Vector2(190f, 190f), new Color(.12f, .3f, .42f, .32f));
            stickBase.GetComponent<Image>().raycastTarget = false;
            joystickKnob = MakeImage("JoystickKnob", stickBase, new Vector2(.5f, .5f),
                new Vector2(78f, 78f), new Color(.35f, .86f, 1f, .78f));
            joystickKnob.anchorMin = joystickKnob.anchorMax = new Vector2(.5f, .5f);
            joystickKnob.pivot = new Vector2(.5f, .5f);
            joystickKnob.GetComponent<Image>().raycastTarget = false;

            MakeButton("JUMP", new Vector2(.91f, .2f), new Vector2(142f, 142f),
                new Color(.08f, .55f, .78f, .76f), QueueJump);
            MakeButton("DODGE", new Vector2(.79f, .13f), new Vector2(116f, 116f),
                new Color(.42f, .25f, .72f, .78f), () => QueueDodge(1f));
            MakeButton("Ⅱ", new Vector2(.955f, .12f), new Vector2(82f, 82f),
                new Color(.08f, .12f, .2f, .72f), TogglePause);
        }

        static RectTransform MakeImage(string name, Transform parent, Vector2 anchor,
            Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rect;
        }

        void MakeButton(string label, Vector2 anchor, Vector2 size, Color color,
            UnityEngine.Events.UnityAction action)
        {
            var rect = MakeImage(label + "Button", controlsRoot, anchor, size, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(action);
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(rect, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var text = labelObject.GetComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = label == "Ⅱ" ? 42 : 25;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.raycastTarget = false;
        }

        void OnDisable()
        {
            if (subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= OnGameStateChanged;
                subscribed = false;
            }
            Move = Vector2.zero;
            moveFinger = -1;
            actionFinger = -1;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
