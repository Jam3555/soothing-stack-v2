using UnityEngine;
using UnityEngine.Profiling;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Leaves breadcrumbs in Player.log so a playtest report can be read headlessly: a heartbeat every few seconds
    /// (frame rate, score, debris, memory), focus and pause changes (Unity pauses when the window loses focus,
    /// which can look like a freeze), and a clear marker on any exception.
    /// </summary>
    [RequireComponent(typeof(MonolithGame))]
    public class RunDiagnostics : MonoBehaviour
    {
        [SerializeField] float heartbeatSeconds = 10f;

        MonolithGame game;
        float nextBeat;
        int frames;
        float frameTime, worstFrame;

        void Awake() => game = GetComponent<MonolithGame>();

        void OnEnable() => Application.logMessageReceived += OnLog;

        void OnDisable() => Application.logMessageReceived -= OnLog;

        void Start()
        {
            Debug.Log($"[Run] start: {Application.version}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}");
            nextBeat = Time.unscaledTime + heartbeatSeconds;
        }

        void Update()
        {
            frames++;
            frameTime += Time.unscaledDeltaTime;
            worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
            if (Time.unscaledTime < nextBeat) return;

            int loose = 0, welded = 0;
            foreach (var p in FindObjectsByType<DebrisPiece>(FindObjectsSortMode.None))
            {
                if (p.IsWelded) welded++;
                else loose++;
            }
            float fps = frames / Mathf.Max(0.001f, frameTime);
            Debug.Log($"[Run] t={Time.unscaledTime:0}s fps={fps:0} worst={worstFrame * 1000f:0}ms score={game.Score} " +
                      $"mode={game.Mode} over={game.IsGameOver} faces={game.UnlockedFaces} debris loose={loose} welded={welded} " +
                      $"mem={Profiler.GetTotalAllocatedMemoryLong() / 1048576}MB last='{game.LastEvent}'");
            frames = 0;
            frameTime = 0f;
            worstFrame = 0f;
            nextBeat = Time.unscaledTime + heartbeatSeconds;
        }

        void OnApplicationFocus(bool focus) => Debug.Log($"[Run] window focus {(focus ? "gained" : "lost (game pauses)")} at {Time.unscaledTime:0}s");

        void OnApplicationPause(bool paused) => Debug.Log($"[Run] {(paused ? "paused" : "resumed")} at {Time.unscaledTime:0}s");

        void OnApplicationQuit() => Debug.Log($"[Run] quit at {Time.unscaledTime:0}s, score {game.Score}");

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                Debug.unityLogger.Log(LogType.Log, $"[Run] !!! {type} at {Time.unscaledTime:0}s: {message}");
        }
    }
}
