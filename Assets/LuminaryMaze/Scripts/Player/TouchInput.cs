using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuminaryMaze
{
    public sealed class TouchInput : MonoBehaviour
    {
        public static TouchInput Instance { get; private set; }
        public Vector2 Move { get; private set; }
        public float deadZone = .12f;
        public float joystickRadius = 100f;
        bool jump;
        bool dodge;
        float dodgeSide = 1f;
        int moveFinger = -1;
        Vector2 moveOrigin;
        int actionFinger = -1;
        Vector2 actionOrigin;

        void Awake() { Instance = this; }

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

        void Update()
        {
            Move = Vector2.zero;
            if (Input.touchCount == 0)
            {
                moveFinger = -1;
                actionFinger = -1;
                return;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && GameManager.Instance != null &&
                    (GameManager.Instance.State == RunState.Won || GameManager.Instance.State == RunState.Lost))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    return;
                }
                if (touch.position.x < Screen.width * .52f)
                {
                    if (touch.phase == TouchPhase.Began)
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    if (touch.fingerId == moveFinger)
                    {
                        Vector2 delta = (touch.position - moveOrigin) / Mathf.Max(1f, joystickRadius);
                        Move = Vector2.ClampMagnitude(delta, 1f);
                        if (Move.magnitude < deadZone) Move = Vector2.zero;
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                            moveFinger = -1;
                    }
                }
                else
                {
                    bool pauseArea = touch.position.x > Screen.width * .82f && touch.position.y < Screen.height * .2f;
                    if (touch.phase == TouchPhase.Began && pauseArea)
                    {
                        actionFinger = -1;
                        if (GameManager.Instance != null)
                        {
                            if (GameManager.Instance.State == RunState.Playing) GameManager.Instance.Pause();
                            else if (GameManager.Instance.State == RunState.Paused) GameManager.Instance.Resume();
                        }
                    }
                    else if (touch.phase == TouchPhase.Began)
                    {
                        actionFinger = touch.fingerId;
                        actionOrigin = touch.position;
                    }
                    else if (touch.fingerId == actionFinger && touch.phase == TouchPhase.Ended)
                    {
                        float swipe = touch.position.x - actionOrigin.x;
                        if (Mathf.Abs(swipe) > 75f)
                        {
                            dodgeSide = Mathf.Sign(swipe);
                            dodge = true;
                        }
                        else jump = true;
                        actionFinger = -1;
                    }
                    else if (touch.fingerId == actionFinger && touch.phase == TouchPhase.Canceled)
                    {
                        actionFinger = -1;
                    }
                }
            }
        }

        void OnDisable()
        {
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