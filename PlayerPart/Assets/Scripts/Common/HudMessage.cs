using System;

namespace OutOfService
{
    /// <summary>
    /// 화면 하단 안내 문구용 이벤트 ("건전지가 없다", "인벤토리가 가득 찼다" 등).
    /// UI 담당이 OnMessage 를 구독해서 표시하면 된다. DebugHUD 도 이걸 표시한다.
    /// </summary>
    public static class HudMessage
    {
        public static event Action<string> OnMessage;

        public static void Show(string message)
        {
            if (OnMessage != null) OnMessage(message);
        }
    }
}
