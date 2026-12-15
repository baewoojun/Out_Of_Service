using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    /// <summary>
    /// 플레이어 PC 에서 난 오류를 한 파일에 모아 둔다 (버그 신고 때 이 파일 하나만 받으면 되게).
    /// 파일: (저장 폴더)/error-log.txt — 게임 버전·PC 사양을 맨 위에 적고, 예외·오류가 날 때마다 시각·씬·내용을 덧붙인다.
    /// 같은 오류가 매 프레임 반복돼도 파일이 커지지 않게 같은 내용은 한 번만, 한 번 실행에 최대 200건, 파일은 1 MB 넘으면 새로 시작.
    /// 씬에 붙일 필요 없음 (실행 때 자동 시작). 에디터에서는 Console 이 있으므로 기록하지 않는다.
    /// </summary>
    public static class ErrorLog
    {
        const string FileName = "error-log.txt";
        const int MaxPerRun = 200;
        const long MaxBytes = 1024 * 1024;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        static readonly System.Collections.Generic.HashSet<int> seen = new System.Collections.Generic.HashSet<int>();
        static int written;
        static bool headerDone;
        static readonly object gate = new object();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            seen.Clear(); written = 0; headerDone = false;
            Application.logMessageReceivedThreaded -= OnLog;
            if (Application.isEditor) return;
            Application.logMessageReceivedThreaded += OnLog;
        }

        static void OnLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            lock (gate)
            {
                if (written >= MaxPerRun) return;
                int key = (message + "\n" + stackTrace).GetHashCode();
                if (!seen.Add(key)) return;
                written++;
                try
                {
                    string path = FilePath;
                    if (!headerDone)
                    {
                        headerDone = true;
                        if (File.Exists(path) && new FileInfo(path).Length > MaxBytes) File.Delete(path);
                        File.AppendAllText(path, Header());
                    }
                    string scene = "?";
                    try { scene = SceneManager.GetActiveScene().name; } catch { /* 다른 스레드에서 불렸을 때 */ }
                    File.AppendAllText(path,
                        $"[{DateTime.Now:HH:mm:ss}] {type} · 씬 {scene}\n{message}\n{stackTrace}\n");
                    if (written == MaxPerRun) File.AppendAllText(path, "(이번 실행에서는 더 기록하지 않음)\n");
                }
                catch { /* 기록 실패가 게임을 멈추면 안 됨 */ }
            }
        }

        static string Header()
        {
            return "\n==== " + Application.productName + " " + Application.version + " · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ====\n"
                + "OS " + SystemInfo.operatingSystem + "\n"
                + "CPU " + SystemInfo.processorType + " (" + SystemInfo.processorCount + ") · RAM " + SystemInfo.systemMemorySize + " MB\n"
                + "GPU " + SystemInfo.graphicsDeviceName + " · VRAM " + SystemInfo.graphicsMemorySize + " MB · " + SystemInfo.graphicsDeviceVersion + "\n"
                + "화면 " + Screen.width + "x" + Screen.height + "\n\n";
        }
    }
}
