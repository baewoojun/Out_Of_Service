using System;

namespace OutOfService
{
    /// <summary>
    /// 화면 하단 안내 문구용 이벤트 ("건전지가 없다", "인벤토리가 가득 찼다" 등).
    /// UI 담당이 OnMessage 를 구독해서 표시하면 된다. DebugHUD 도 이걸 표시한다.
    /// 띄워 둘 시간까지 받으려면 OnTimedMessage 를 구독한다 (seconds 가 0 이하면 기본 시간).
    /// </summary>
    public static class HudMessage
    {
        public static event Action<string> OnMessage;
        public static event Action<string, float> OnTimedMessage;

        public static void Show(string message) { Show(message, 0f); }

        public static void Show(string message, float seconds)
        {
            if (OnMessage != null) OnMessage(message);
            if (OnTimedMessage != null) OnTimedMessage(message, seconds);
        }
    }
}
