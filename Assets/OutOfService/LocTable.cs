using System.Collections.Generic;

namespace OutOfService
{
    /// <summary>
    /// 한국어 → 영어 번역표. Loc.T 가 쓴다.
    ///   Exact    : 통째로 같은 문구.
    ///   Patterns : 숫자·이름이 끼는 문구 (정규식, $1 $2 … 로 끼워 넣음. 끼운 값이 Exact 에 있으면 그것도 번역됨).
    /// 번역이 빠진 문구는 에디터·개발 빌드에서 (저장 폴더)/untranslated.txt 에 적히니 여기에 채워 넣으면 된다.
    /// </summary>
    internal static class LocTable
    {
        internal static readonly Dictionary<string, string> Exact = new Dictionary<string, string>
        {
            // ---- 이름 ----
            { GameNames.Park, "Dreamland" }, { GameNames.Indoor, "Indoor Park" }, { GameNames.Outdoor, "Magic World" },
            { GameNames.CometRide, "Meteor Train" }, { GameNames.DropTower, "Sky Drop" }, { GameNames.GiantSwing, "Giant Swing" },
            { GameNames.SpinDisc, "Spin Disc" }, { GameNames.KidsCar, "Kiddie Cars" }, { GameNames.DreamTrain, "Storybook Train" },
            { "에오스타워", "Eos Tower" }, { "아크", "Arc" }, { "스톤익스프레스", "Stone Express" },
            { "후룸라이드", "Log Flume" }, { "회전목마", "Carousel" }, { "해적선", "Pirate Ship" }, { "바구니", "Spinning Baskets" },
            { "놀이기구", "the ride" }, { "홈웨이", "Homeway" }, { "홈웨이 마트", "Homeway Mart" },

            // ---- 타이틀 · 일시정지 · 결과 화면 ----
            { "게임 시작", "New Game" }, { "게임 종료", "Quit" }, { "계속하기", "Resume" }, { "다시 시작", "Retry" },
            { "닫기", "Close" }, { "설정", "Settings" }, { "조작 안내", "Controls" }, { "처음부터 다시", "Start Over" },
            { "타이틀로", "Main Menu" }, { "계속", "Continue" }, { "사망", "You Died" }, { "탈출 성공", "Escaped" }, { "잡혔다", "Caught" },
            { "저장한 마트 이어하기", "Continue: Mart" }, { "층별 지도", "Floor Map" }, { "마트 진행 저장", "Save Mart Progress" },
            { "●  매장 방송", "●  Store Announcement" }, { "●  불러오는 중", "●  Loading" }, { "다음 구역", "NEXT AREA" },
            { "구역 불러오는 중", "Loading area" },
            { "마감 방송은 아직 끝나지 않았다.", "The closing announcement is not over yet." },
            { "셔터가 올라가고, 반복되던 마감 방송이 멈췄다.", "The shutter rises, and the looping closing announcement finally stops." },
            { "“…오늘도 저희 매장을 찾아주셔서 감사합니다.”", "“…Thank you for shopping with us today.”" },
            { "고객 여러분, 오늘도 저희 매장을 찾아주셔서 감사합니다. 영업이 모두 종료되었습니다…", "Dear customers, thank you for shopping with us today. The store is now closed…" },
            { "잠시 후 서쪽 성문이 열립니다. 일행의 손을 놓지 마시고, 뒤를 돌아보지 마십시오…", "The west gate will open shortly. Hold on to your companions, and do not look back…" },
            { "Esc  계속하기      ↑ ↓  선택      Enter  확인", "Esc  Resume      ↑ ↓  Select      Enter  Confirm" },
            { "SW프로젝트 응용  ·  프로토타입", "Prototype" },
            { "목표  ·  정문 배전반에 퓨즈를 장착한다", "Objective  ·  Install the fuses in the panel by the front gate" },
            { "목표  ·  정문으로 돌아가 셔터를 연다", "Objective  ·  Return to the front gate and open the shutter" },
            { "Space  건너뛰기", "Space  Skip" }, { "서비스가 종료되었습니다.", "Service has ended." },

            // ---- 조작 이름 (타이틀 조작 안내 · 설정 메뉴) ----
            { "이동", "Move" }, { "일시정지", "Pause" },
            { "앞으로", "Forward" }, { "뒤로", "Back" }, { "왼쪽", "Left" }, { "오른쪽", "Right" }, { "달리기", "Sprint" }, { "점프", "Jump" },
            { "상호작용 · 집기", "Interact · Pick up" }, { "손전등 켜기 / 끄기", "Flashlight On / Off" }, { "맨손", "Empty Hands" },
            { "손전등 들기", "Hold Flashlight" }, { "물품 돌려보기 (누르고 유지)", "Inspect Item (hold)" }, { "실패 후 다시 시작", "Retry After Failing" },
            { "앉기 (누르고 유지)", "Crouch (hold)" }, { "아이템 사용", "Use Item" },
            { "앞으로 이동", "Move Forward" }, { "뒤로 이동", "Move Back" }, { "왼쪽 이동", "Move Left" }, { "오른쪽 이동", "Move Right" },
            { "상호작용 · 집기 · 놓기", "Interact · Pick up · Drop" }, { "맨손 선택", "Select Empty Hands" }, { "손전등 선택", "Select Flashlight" },
            { "키는 게임 중 Esc → 설정에서 바꿀 수 있습니다.", "Keys can be changed in-game: Esc → Settings." },
            { "마우스 왼쪽", "Left Mouse" }, { "마우스 오른쪽", "Right Mouse" }, { "마우스 가운데", "Middle Mouse" }, { "마우스 뒤로", "Mouse Back" }, { "마우스 앞으로", "Mouse Forward" },
            { "왼쪽 Shift", "Left Shift" }, { "오른쪽 Shift", "Right Shift" }, { "왼쪽 Ctrl", "Left Ctrl" }, { "오른쪽 Ctrl", "Right Ctrl" }, { "왼쪽 Alt", "Left Alt" }, { "오른쪽 Alt", "Right Alt" },
            { "왼쪽 스틱 ↑", "Left Stick ↑" }, { "왼쪽 스틱 ↓", "Left Stick ↓" }, { "왼쪽 스틱 ←", "Left Stick ←" }, { "왼쪽 스틱 →", "Left Stick →" },
            { "십자키 ←", "D-pad ←" }, { "십자키 →", "D-pad →" },

            // ---- 설정 메뉴 ----
            { "OUT OF SERVICE  /  설정", "OUT OF SERVICE  /  Settings" },
            { "일시정지  ·  변경 후 적용하면 다음 실행에도 유지됩니다", "Paused  ·  Apply your changes to keep them for the next launch" },
            { "화면 · 그래픽", "Display · Graphics" }, { "마우스 · 조작", "Mouse · Controls" }, { "소리 · 기타", "Audio · Other" },
            { "해상도", "Resolution" }, { "화면 모드", "Display Mode" }, { "창 모드", "Windowed" }, { "테두리 없는 전체 화면", "Borderless Fullscreen" }, { "전체 화면", "Fullscreen" },
            { "렌더링 해상도", "Render Scale" }, { "그림자 품질", "Shadow Quality" }, { "낮음", "Low" }, { "보통", "Medium" }, { "높음", "High" },
            { "텍스처 품질", "Texture Quality" }, { "높음 · 원본", "High · Original" }, { "가장자리 다듬기", "Anti-aliasing" }, { "끄기", "Off" }, { "켜기", "On" },
            { "SMAA · 높음", "SMAA · High" }, { "수직 동기화", "V-Sync" }, { "프레임 제한", "Frame Limit" }, { "제한 없음", "Unlimited" },
            { "화면 모드·해상도 변경 후 15초 안에 유지하지 않으면 이전 설정으로 복구됩니다.", "After changing display mode or resolution, the previous setting is restored unless you confirm within 15 seconds." },
            { "마우스 감도", "Mouse Sensitivity" }, { "시야각", "Field of View" }, { "마우스 상하 반전", "Invert Mouse Y" }, { "입력 대기…", "Press a key…" },
            { "Esc: 메뉴 / 키 변경 취소 (고정)  ·  중복 키는 등록되지 않습니다.\n게임패드: 왼쪽 스틱 이동 · 오른쪽 스틱 시점 · A 점프 · X 상호작용 · Y 손전등 · B 앉기 · L3 달리기 · Start 일시정지 (고정)",
              "Esc: menu / cancel rebinding (fixed)  ·  Duplicate keys are not allowed.\nGamepad: Left stick move · Right stick look · A jump · X interact · Y flashlight · B crouch · L3 sprint · Start pause (fixed)" },
            { "전체 음량", "Master Volume" }, { "환경음", "Ambience" }, { "다른 창 사용 시 일시정지", "Pause When Unfocused" }, { "언어", "Language" }, { "한국어", "한국어" },
            { "설정을 저장했습니다.", "Settings saved." }, { "난이도", "Difficulty" }, { "쉬움", "Easy" }, { "어려움", "Hard" },
            { "난이도: 괴물 속도·시야·수색 시간은 바로, 달리기·건전지는 맵을 다시 시작하면 적용됩니다.", "Difficulty: monster speed, senses and search time apply at once; sprint and battery apply after restarting the map." },
            { "전체 음량과 환경음은 게임으로 돌아가면 적용된 크기로 재생됩니다.", "Master and ambience volume take effect when you return to the game." },
            { "처음부터 다시 시작", "Restart From the Beginning" },
            { "기본값 불러오기", "Restore Defaults" }, { "적용 · 저장", "Apply · Save" }, { "게임으로 돌아가기", "Back to Game" },
            { "이 화면 설정을 유지할까요?", "Keep these display settings?" }, { "유지 · 저장", "Keep · Save" }, { "이전 화면으로 되돌리기", "Revert to Previous" },
            { "새 키 또는 마우스 버튼 입력", "Press a new key or mouse button" },
            { "키가 변경되었습니다. 적용을 눌러 저장하세요.", "Key changed. Press Apply to save." },
            { "설정 파일을 읽지 못해 기본값을 불러왔습니다. 적용하면 새로 저장됩니다.", "The settings file could not be read, so defaults were loaded. Apply to save a new one." },
            { "설정을 저장하지 못했습니다. 변경 전 상태로 돌아갑니다.", "Settings could not be saved. Reverting to the previous state." },

            // ---- HUD ----
            { "스태미나", "Stamina" }, { "숨이 차다", "Out of breath" }, { "빈 손", "Empty Hands" }, { "갈아입는 중", "Changing clothes" },
            { "손전등 배터리", "Flashlight Battery" }, { "영업 종료", "CLOSED" },

            // ---- 줍기 · 상호작용 ----
            { "전원 퓨즈 줍기", "Pick up power fuse" }, { "출구 확인", "Check the exit" }, { "메모 읽기", "Read the memo" }, { "건전지 줍기", "Pick up battery" },
            { "정문 배전반", "Front gate power panel" }, { "봉인 점검 표준 확인", "Check the seal inspection standard" }, { "회수 매대 표지 확인", "Check the returns shelf sign" },
            { "매대 아래", "Under the shelf" }, { "출구", "Exit" }, { "직원 사물함", "Staff locker" }, { "아이템", "Item" }, { "옷", "Outfit" },

            // ---- 안내 메시지 ----
            { "마감 방송이 반복된다. 출구를 열 방법을 찾아라.", "The closing announcement keeps looping. Find a way to open the exit." },
            { "건전지가 없다.", "No batteries." }, { "건전지를 교체했다.", "Battery replaced." },
            { "건전지를 주웠다.  [R] 손전등 건전지 교체", "Picked up a battery.  [R] Replace flashlight battery" },
            { "배터리가 없다. [R] 건전지 교체", "The battery is dead. [R] Replace battery" }, { "배터리가 충분하다.", "The battery is fine." },
            { "손전등 배터리가 다 됐다. [R] 건전지 교체", "The flashlight battery is dead. [R] Replace battery" },
            { "기록을 조사하면 메모장에 보관된다.", "Records you examine are kept in your notebook." },
            { "무언가가 바로 뒤에 있다!", "Something is right behind you!" },
            { "방화문이 열리는 쪽에서 조금 물러나세요.", "Step back a little from the side the fire door opens toward." },
            { "예비 퓨즈를 찾았다. 퓨즈를 조준해 E로 집으세요.", "You found a spare fuse. Aim at it and press E to pick it up." },
            { "끼었을 때 빠져나오기", "Unstuck" }, { "조금 뒤에 다시 쓸 수 있다.", "You can use this again shortly." },
            { "조금 전에 서 있던 곳으로 돌아왔다.", "Returned to where you were standing a moment ago." },
            { "바닥 아래로 빠져서 조금 전 자리로 돌아왔다.", "You fell through the floor and were returned to where you stood." },
            { "인벤토리가 가득 찼다.", "Your inventory is full." }, { "지금은 필요 없다.", "You don't need that right now." },
            { "정문 옆 배전반에 퓨즈를 장착해야 한다.", "The fuses must be installed in the panel beside the front gate." },
            { "정문 전원이 들어왔다. 정문 셔터를 열 수 있다.", "Power is back at the front gate. The shutter can be opened." },
            { "퓨즈 장착 완료. 정문 전원을 복구했다.", "Fuses installed. Front gate power restored." },
            { "안전바가 내려온다…", "The safety bar comes down…" }, { "운행 중", "Ride in motion" },
            { "물에 빠졌다.", "You fell into the water." }, { "높은 곳에서 떨어졌다.", "You fell from a great height." },
            { "아직 열리지 않는다.", "It won't open yet." }, { "셔터가 열렸다. 계단 아래로 내려가라.", "The shutter is open. Go down the stairs." },
            { "모든 놀이기구가 움직인다… 지하 통로 셔터가 열린다!", "Every ride is moving… The underground passage shutter is opening!" },
            { "비상 전원 퓨즈 3개를 모두 모으면 놀이기구가 움직이고 지하 통로 셔터가 열린다.", "Collect all 3 emergency power fuses and the rides will start, opening the underground passage shutter." },
            { "보관함 위에 퓨즈가 있다.", "There is a fuse on top of the locker." }, { "비어 있다.", "It's empty." },
            { "이 보관함의 퓨즈는 이미 확보했다.", "You already took the fuse from this locker." }, { "이미 개봉한 봉인이다.", "This seal has already been opened." },

            // ---- 탑승 ----
            { "E : 탑승", "E : Board" }, { "E : 내리기", "E : Get off" }, { "E : 내리기 (출발 전)", "E : Get off (before departure)" },

            // ---- 엔딩 ----
            { "지하 통로 끝의 철문을 밀자, 차가운 새벽 공기가 들어왔다.", "At the end of the underground passage you pushed the steel door open, and cold dawn air rushed in." },
            { "등 뒤에서 퍼레이드 음악이 한 번 늘어지듯 울리고는 뚝 끊겼다.", "Behind you the parade music dragged out one last warped note, then cut off." },
            { "마트의 마감 방송도, 놀이공원의 불빛도 더는 따라오지 않았다.", "Neither the mart's closing announcement nor the lights of the park followed you any further." },
            { "아침이 되면 사람들은 이곳을 '서비스 종료'라고 부를 것이다.", "Come morning, people will call this place 'out of service.'" },
            { "그 안에서 무엇이 아직 손님을 기다리고 있는지는 아무도 모른 채.", "None of them knowing what is still inside, waiting for customers." },
            { "<size=80%>기획 · 개발</size>", "<size=80%>Design · Development</size>" }, { "OUT OF SERVICE 팀", "Team OUT OF SERVICE" },
            { "<size=80%>맵</size>", "<size=80%>Maps</size>" }, { "<size=80%>괴물</size>", "<size=80%>Monsters</size>" },
            { "시식 코너 아줌마 · 토끼 · 거북이 · 마네킹", "The Sample Lady · Rabbit · Turtle · Mannequin" },
            { "플레이해 주셔서 감사합니다.", "Thank you for playing." },
        };

        internal static readonly Loc.Pattern[] Patterns =
        {
            new Loc.Pattern(@"^퓨즈 (\d+) / (\d+)  ·  출구로$", "Fuses $1 / $2  ·  Head for the exit"),
            new Loc.Pattern(@"^퓨즈 (\d+) / (\d+)  ·  놀이기구 (\d+) / (\d+)$", "Fuses $1 / $2  ·  Rides $3 / $4"),
            new Loc.Pattern(@"^퓨즈 (\d+) ?/ ?(\d+)$", "Fuses $1/$2"),
            new Loc.Pattern(@"^전원 퓨즈 (\d+)/(\d+) 확보\.?$", "Power fuse $1/$2 secured."),
            new Loc.Pattern(@"^전원 퓨즈 (\d+)/(\d+) 확보\. 정문으로 돌아가라\.$", "Power fuse $1/$2 secured. Return to the front gate."),
            new Loc.Pattern(@"^출구 전원 부족\. 퓨즈가 (\d+)개 더 필요하다\.$", "Not enough power for the exit. $1 more fuse(s) needed."),
            new Loc.Pattern(@"^장착할 퓨즈가 (\d+)개 부족하다\.$", "$1 more fuse(s) needed to install."),
            new Loc.Pattern(@"^저장된 (.+) 진행을 불러왔습니다\. 퓨즈 (\d+)/(\d+)$", "Loaded saved $1 progress. Fuses $2/$3"),
            new Loc.Pattern(@"^목표  ·  전원 퓨즈를 찾는다  \((\d+)/(\d+)\)$", "Objective  ·  Find the power fuses  ($1/$2)"),
            new Loc.Pattern(@"^버틴 시간  (\S+)      전원 퓨즈  (\d+)/(\d+)$", "Time survived  $1      Power fuses  $2/$3"),
            new Loc.Pattern(@"^버틴 시간  (\S+)$", "Time survived  $1"),
            new Loc.Pattern(@"^서비스가 종료되었습니다\.      총 플레이 시간  (\S+)$", "Service has ended.      Total play time  $1"),
            new Loc.Pattern(@"^(.+) 이어하기$", "Continue: $1"),
            new Loc.Pattern(@"^(.+) 불러오는 중$", "Loading $1"),
            new Loc.Pattern(@"^(.+) (.+) 안내도  ·  비상 전원 퓨즈 위치$", "$1 $2 Guide Map  ·  Emergency Power Fuse Locations"),
            new Loc.Pattern(@"^E : (.+) 탑승$", "E : Board $1"),
            new Loc.Pattern(@"^E : (.+) \(전원 꺼짐\)$", "E : $1 (no power)"),
            new Loc.Pattern(@"^전원이 들어오지 않았다\. (.+?)(이\(가\)|이|가) 움직이지 않는다\.$", "No power. $1 will not move."),
            new Loc.Pattern(@"^(.+?)(이\(가\)|이|가) 멈췄다\.$", "$1 has stopped."),
            new Loc.Pattern(@"^(.+?)(이|가) 승강장에 멈췄다\. 안전바가 올라간다\.$", "$1 stops at the platform. The safety bar lifts."),
            new Loc.Pattern(@"^퓨즈 (\d+)/(\d+)\. 놀이기구가 저절로 움직이기 시작했다… 지하 통로 셔터가 열린다!$", "Fuses $1/$2. The rides have started moving on their own… The underground passage shutter is opening!"),
            new Loc.Pattern(@"^마트를 빠져나왔더니 (.+) (.+) 서쪽 성문 안이다\. 육중한 문이 저절로 열린다… 전원 퓨즈 3개를 찾아 지하 통로로 빠져나가라\. 퓨즈 위치는 옆 게시판에 있다\.$",
                "You escaped the mart, only to find yourself inside the west gate of $1 $2. The heavy doors swing open on their own… Find 3 power fuses and escape through the underground passage. The board beside you shows where the fuses are."),
            new Loc.Pattern(@"^셔터를 지나 어두운 통로를 걸었다… (.+) (.+) 서쪽 성문이 보인다\.$", "Past the shutter you walked down a dark passage… The west gate of $1 $2 comes into view."),
            new Loc.Pattern(@"^\[(.+)\]  다시 시작$", "[$1]  Retry"),
            new Loc.Pattern(@"^(.+)\(으\)로 갈아입는 중$", "Changing into $1"),
            new Loc.Pattern(@"^이미 '(.+)'에 사용 중입니다.*$", "Already used by '$1'."),
            new Loc.Pattern(@"^(\d+)초 후 자동으로 이전 화면으로 돌아갑니다\.$", "Reverting to the previous display in $1 second(s)."),
            new Loc.Pattern(@"^(.+)  ·  Esc로 취소$", "$1  ·  Esc to cancel"),
            new Loc.Pattern(@"^(\d+ × \d+) · (.+)$", "$1 · $2"),
            // 크레딧의 "공원 구역 · 구역" (이름만 바꿔 끼움) — 범위가 넓으니 맨 끝에 둔다
            new Loc.Pattern(@"^(\S+) (\S+) · (\S+)$", "$1 $2 · $3"),
        };
    }
}
