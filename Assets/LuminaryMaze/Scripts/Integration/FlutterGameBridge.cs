using UnityEngine;
using System;
using System.Reflection;

namespace LuminaryMaze
{
    // Optional reflection-based bridge: standalone Unity builds do not depend on the Flutter package.
    public sealed class FlutterGameBridge : MonoBehaviour
    {
        [Serializable] sealed class BridgeCommand { public string action; }
        [Serializable] sealed class BridgePayload
        {
            public string eventName;
            public string state;
            public int score;
            public int gems;
            public int stage;
            public float timeLeft;
        }

        public static FlutterGameBridge Instance { get; private set; }
        public event Action<string> MessageReceived;
        float lastStateSentAt;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnEnable()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.Changed += OnGameChanged;
            GameManager.Instance.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.Changed -= OnGameChanged;
            GameManager.Instance.StateChanged -= OnStateChanged;
        }

        void Start()
        {
            if (GameManager.Instance != null) OnStateChanged(GameManager.Instance.State);
        }

        public void ReceiveFromFlutter(string json)
        {
            MessageReceived?.Invoke(json);
            if (string.IsNullOrWhiteSpace(json)) return;
            BridgeCommand command;
            try { command = JsonUtility.FromJson<BridgeCommand>(json); }
            catch (Exception exception) { Debug.LogWarning("Invalid Flutter command: " + exception.Message); return; }
            if (command == null) return;
            switch (command.action)
            {
                case "start": GameManager.Instance?.StartRun(); break;
                case "pause": GameManager.Instance?.Pause(); break;
                case "resume": GameManager.Instance?.Resume(); break;
                case "restart":
                    Time.timeScale = 1f;
                    UnityEngine.SceneManagement.SceneManager.LoadScene(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                    break;
            }
        }

        void OnStateChanged(RunState state)
        {
            lastStateSentAt = Time.unscaledTime;
            SendPayload("state", state.ToString());
        }

        void OnGameChanged()
        {
            if (Time.unscaledTime - lastStateSentAt < .25f) return;
            lastStateSentAt = Time.unscaledTime;
            SendPayload("snapshot", GameManager.Instance != null ? GameManager.Instance.State.ToString() : "Unavailable");
        }

        void SendPayload(string eventName, string state)
        {
            var game = GameManager.Instance;
            var payload = new BridgePayload
            {
                eventName = eventName,
                state = state,
                score = game != null ? game.Score : 0,
                gems = game != null ? game.Gems : 0,
                stage = game != null ? game.Stage : 0,
                timeLeft = game != null ? game.TimeLeft : 0f
            };
            SendToFlutter(JsonUtility.ToJson(payload));
        }

        public void SendToFlutter(string json)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Type managerType = Type.GetType("FlutterUnityIntegration.UnityMessageManager");
                if (managerType == null)
                {
                    foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        managerType = assembly.GetType("FlutterUnityIntegration.UnityMessageManager");
                        if (managerType != null) break;
                    }
                }
                if (managerType == null)
                {
                    Debug.LogWarning("flutter_unity_widget message manager is not present.");
                    return;
                }

                object instance = managerType.GetProperty("Instance",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
                var method = managerType.GetMethod("SendMessageToFlutter",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static,
                    null, new[] { typeof(string) }, null);
                if (method == null)
                {
                    Debug.LogWarning("SendMessageToFlutter(string) was not found in the installed Flutter bridge.");
                    return;
                }
                method.Invoke(method.IsStatic ? null : instance, new object[] { json });
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Flutter bridge send failed: " + exception.Message);
            }
#else
            Debug.Log("LuminaryMaze → Flutter: " + json);
#endif
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
