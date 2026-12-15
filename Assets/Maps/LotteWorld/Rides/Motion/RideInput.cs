// RideInput.cs - 놀이기구 탑승의 E 키를 한곳에서 판단 (MagicIslandRides · CometExpressRide · RideSeats 공용)
//   탑승 안내 문구도 여기에 넘기면 게임 HUD(GameHUD)가 줍기·문 안내와 같은 모양([E] 키 + 글자)으로 그린다.
//   일시정지·쪽지·안내도·로딩·사망 중에는 타거나 내리지 않고, 조준한 물건이나 문이 있으면 그쪽에 E 를 양보한다.
using OutOfService;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LotteWorld.Rides
{
    public static class RideInput
    {
        /// <summary>메뉴가 떠 있거나 게임이 끝나 E 를 받으면 안 되는 때</summary>
        public static bool Blocked
        {
            get
            {
                if (PauseMenu.IsOpen || PauseMenu.IsReading || CaughtCutscene.Playing || GameFlow.IsLoading) return true;
                var game = MarketGame.Instance;
                if (game && (game.failed || game.finished)) return true;
                var reader = Reader;
                return reader && !reader.InputEnabled;   // 안내도 등 화면을 띄운 동안
            }
        }

        static MarketPlayer readerOwner; static PlayerInputReader reader;
        static PlayerInputReader Reader
        {
            get
            {
                var p = MarketPlayer.Instance;
                if (p != readerOwner) { readerOwner = p; reader = p ? p.GetComponent<PlayerInputReader>() : null; }
                return reader;
            }
        }

        /// <summary>이번 프레임에 상호작용 키를 눌렀는지 (설정에서 바꾼 키·게임패드 X 포함)</summary>
        public static bool Pressed
        {
            get
            {
                if (Blocked) return false;
#if ENABLE_INPUT_SYSTEM
                return MarketControls.Pressed(MarketAction.Interact);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.E);
#else
                return false;
#endif
            }
        }

        static string prompt; static int promptFrame = -10;

        /// <summary>이번 프레임에 띄울 안내 (한국어, "[E] ○○ 탑승" 꼴. 키가 없으면 흐리게 나옴). 매 프레임 부른다</summary>
        public static void ShowPrompt(string text) { prompt = text; promptFrame = Time.frameCount; }

        /// <summary>GameHUD 가 읽는 안내 (없으면 null)</summary>
        public static string Prompt => Time.frameCount == promptFrame && !Blocked ? prompt : null;

        /// <summary>이름 + 이/가 (받침에 맞춰)</summary>
        public static string IGa(string name)
        {
            char c = string.IsNullOrEmpty(name) ? ' ' : name[name.Length - 1];
            return name + (c >= '가' && c <= '힣' && (c - '가') % 28 != 0 ? "이" : "가");
        }

        /// <summary>ride 의 좌석 옆에서 E 를 탑승으로 써도 되는지</summary>
        public static bool CanBoard(Transform ride)
        {
            if (Blocked) return false;
            var p = MarketPlayer.Instance;
            return !p || p.CanTakeSeat(ride);
        }
    }
}
