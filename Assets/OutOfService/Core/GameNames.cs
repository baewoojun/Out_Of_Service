namespace OutOfService
{
    /// <summary>
    /// 화면에 나오는 장소·놀이기구 이름을 한곳에 모은 것. 실제 상표 이름을 쓰지 않기 위해 가상의 이름을 쓴다.
    /// 이름을 바꾸려면 여기만 고치면 된다 (안내 문구·로딩 화면·크레딧·탑승 안내가 모두 이 값을 쓴다).
    /// 씬에 저장된 문구(LWGame.startMessage)와 표지판 글자("매직월드 가는 길")는 따로 고쳐야 한다.
    /// </summary>
    public static class GameNames
    {
        /// <summary>놀이공원 이름</summary>
        public const string Park = "드림랜드";
        /// <summary>실내 구역 (Map3_LotteWorld 씬)</summary>
        public const string Indoor = "실내관";
        /// <summary>야외 구역 (Map3_MagicIsland 씬)</summary>
        public const string Outdoor = "매직월드";
        /// <summary>대학교 이름 (Map4_University 씬)</summary>
        public const string University = "한울대학교";

        // 놀이기구
        public const string CometRide = "유성열차";
        public const string DropTower = "스카이드롭";
        public const string GiantSwing = "자이언트스윙";
        public const string SpinDisc = "스핀디스크";
        public const string KidsCar = "꼬마자동차";
        public const string DreamTrain = "동화열차";
    }
}
