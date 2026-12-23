using System;
using TMPro;
using UnityEngine;

namespace OutOfService
{
    public sealed class MarketFusePuzzle : MonoBehaviour
    {
        public const int SitesPerFloor = 4;
        const int Floors = 3;
        const string PreviousKey = "market.fuse.previous.v1";
        const string PreviousOrderKey = "market.fuse.clue-order.v1";
        static readonly string[] SitePrefixes = { "fac-", "cold-", "fit-" };

        // 단서(이동 기록·검수 인수표·봉인 띠·매대 표지·N 키 수첩)를 뺐다. true 로 바꾸면 전부 되돌아온다.
        // 원본 코드는 프로젝트의 Docs/ClueBackup 폴더에 있다.
        internal static readonly bool CluesEnabled = false;

        // 퓨즈 보관함(받침대 + 철제 상자)을 보이지 않게 한다. 퓨즈는 보관함이 있던 자리의 바닥에 놓인다.
        // true 로 바꾸면 보관함이 다시 보이고 퓨즈도 상자 위로 돌아간다. 씬 파일은 그대로다.
        internal static readonly bool StorageBoxesVisible = false;

        internal enum Method { Records, Seals, ShelfTags }

        static readonly Method[][] Orders =
        {
            new[] { Method.Records, Method.Seals, Method.ShelfTags },
            new[] { Method.Records, Method.ShelfTags, Method.Seals },
            new[] { Method.Seals, Method.Records, Method.ShelfTags },
            new[] { Method.Seals, Method.ShelfTags, Method.Records },
            new[] { Method.ShelfTags, Method.Records, Method.Seals },
            new[] { Method.ShelfTags, Method.Seals, Method.Records }
        };

        [Serializable]
        public sealed class Site
        {
            public string id, name;
            public int floor;
            public Transform pickupAnchor, lid;
            public GameObject sealTag, intactSeal, cutSeal, shelfTag;
        }

        [Serializable]
        public sealed class Evidence
        {
            public MarketInteractable firstRecord, secondRecord;
            public GameObject notice;
            public TextMeshPro noticeCode, noticeBackCode;
        }

        [Serializable]
        internal sealed class State
        {
            public string[] choices;
            public int variant, opened, notes;
            public bool installed;
            public Method[] methods;
            public int signs, inspected;
        }

        [SerializeField] Site[] sites;
        [SerializeField] MarketInteractable[] fuses;
        [SerializeField] Evidence[] evidence;
        [SerializeField] Light panelStatus;
        State state;

        internal static MarketFusePuzzle Instance { get; private set; }
        internal bool Installed => state?.installed ?? false;
        internal State Snapshot => state;

        public static string SiteId(int floor, int index) => SitePrefixes[floor] + (char)('a' + index);
        public static string ShelfCode(int floor, int index) => $"R-{floor + 1}{index + 1}";

        public void Configure(Site[] storage, MarketInteractable[] pickups, Evidence[] floorEvidence)
        {
            sites = storage;
            fuses = pickups;
            evidence = floorEvidence;
        }

        public void SetPanelStatus(Light light) => panelStatus = light;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        internal void Begin(State restored)
        {
            var panel = panelStatus ? panelStatus.transform.parent : null;
            if (panel && panel.parent && panel.parent.name == "Fuse search fixtures")
                SeatDisplacedFixtureLabels(panel.parent);

            state = Valid(restored, sites) ? restored : NewShift();
            if (!CluesEnabled) state.opened = (1 << Floors) - 1;   // 단서가 없으면 퓨즈를 처음부터 꺼내 놓는다
            if (panelStatus) panelStatus.enabled = state.installed;
            foreach (var storage in sites) if (storage.lid) storage.lid.localRotation = Quaternion.identity;
            if (!StorageBoxesVisible) foreach (var storage in sites) HideStorage(storage);
            for (int floor = 0; floor < fuses.Length; floor++)
            {
                var site = Chosen(floor);
                if (StorageBoxesVisible || site.pickupAnchor.parent == null)
                    fuses[floor].transform.SetPositionAndRotation(site.pickupAnchor.position, site.pickupAnchor.rotation);
                else
                {
                    // 보관함이 없으므로 그 자리 바닥에 내려놓는다 (보관함 루트 = 바닥 높이)
                    Transform station = site.pickupAnchor.parent;
                    float half = fuses[floor].transform.lossyScale.y * 0.5f;
                    fuses[floor].transform.SetPositionAndRotation(station.position + Vector3.up * (half + 0.01f), station.rotation);
                }
                bool opened = (state.opened & (1 << floor)) != 0;
                fuses[floor].gameObject.SetActive(opened);
                if (opened) OpenLid(site);
                ShowEvidence(floor, site);
            }
        }

        internal static int SeatDisplacedFixtureLabels(Transform fixtures)
        {
            int count = 0;
            foreach (Transform fixture in fixtures)
            {
                if (fixture.position.sqrMagnitude < 25f) continue;
                foreach (Transform label in fixture)
                {
                    Vector3 authoredPosition = label.position;
                    if (Mathf.Abs(authoredPosition.x) > .04f || Mathf.Abs(authoredPosition.z) > .25f ||
                        authoredPosition.y < .63f || authoredPosition.y > .95f ||
                        (label.name != "small changeable retail ticket housing" && !label.GetComponent<TextMesh>())) continue;

                    // Older scenes stored fixture-local label coordinates as world coordinates.
                    label.SetLocalPositionAndRotation(authoredPosition, Quaternion.identity);
                    count++;
                }
            }
            return count;
        }

        // 보관함의 겉모습과 충돌을 끈다 (받침대, 상자, 뚜껑, 걸쇠, 이름표, 봉인·번호표). 오브젝트 자체는 남겨서 위치 기준으로 쓴다.
        static void HideStorage(Site storage)
        {
            Transform station = storage.pickupAnchor ? storage.pickupAnchor.parent : null;
            if (station == null) return;
            foreach (var r in station.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var c in station.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }

        void ShowEvidence(int floor, Site chosen)
        {
            Method method = MethodFor(floor);
            var floorEvidence = evidence[floor];
            floorEvidence.firstRecord.gameObject.SetActive(CluesEnabled && method == Method.Records);
            floorEvidence.secondRecord.gameObject.SetActive(CluesEnabled && method == Method.Records);
            floorEvidence.notice.SetActive(CluesEnabled && method != Method.Records);
            // 단서를 빼면 서류를 올려 두던 받침대(나무 상자·이름표·작업등)도 같이 치운다. 서류만 끄면 빈 상자가 바닥에 남는다.
            SetStand(floorEvidence.firstRecord, CluesEnabled);
            SetStand(floorEvidence.secondRecord, CluesEnabled);
            string proof = method == Method.Seals ? "온전한 띠 + 흰색 탭" : ShelfCode(floor, SiteIndex(chosen.id));
            floorEvidence.noticeCode.text = floorEvidence.noticeBackCode.text = proof;
            foreach (var site in sites)
            {
                if (site.floor != floor) continue;
                site.sealTag.SetActive(CluesEnabled && method == Method.Seals);
                site.shelfTag.SetActive(CluesEnabled && method == Method.ShelfTags);
                bool intact = site == chosen && (state.opened & (1 << floor)) == 0;
                site.intactSeal.SetActive(CluesEnabled && intact);
                site.cutSeal.SetActive(CluesEnabled && !intact);
            }
        }

        // 서류(MarketInteractable)의 부모 = 받침대 ("이동 기록 N" / "보관 서류 N")
        static void SetStand(MarketInteractable record, bool visible)
        {
            Transform stand = record ? record.transform.parent : null;
            if (stand != null && stand.GetComponent<MarketFusePuzzle>() == null && stand.gameObject.activeSelf != visible)
                stand.gameObject.SetActive(visible);
        }

        internal static State SharedShift(int seed)
        {
            var random = new System.Random(seed);
            var result = new State
            {
                choices = new string[Floors], variant = random.Next(3),
                methods = (Method[])Orders[random.Next(Orders.Length)].Clone()
            };
            for (int floor = 0; floor < Floors; floor++)
                result.choices[floor] = SiteId(floor, random.Next(SitesPerFloor));
            return result;
        }

        State NewShift()
        {
            var previous = PlayerPrefs.GetString(PreviousKey, "").Split('|');
            int order = PickExcept(Orders.Length, PlayerPrefs.GetInt(PreviousOrderKey, -1));
            var result = new State
            {
                choices = new string[Floors],
                variant = UnityEngine.Random.Range(0, 3),
                methods = (Method[])Orders[order].Clone()
            };
            for (int floor = 0; floor < Floors; floor++)
            {
                int last = floor < previous.Length ? SiteIndex(previous[floor], floor) : -1;
                result.choices[floor] = SiteId(floor, PickExcept(SitesPerFloor, last));
            }
            PlayerPrefs.SetString(PreviousKey, string.Join("|", result.choices));
            PlayerPrefs.SetInt(PreviousOrderKey, order);
            return result;
        }

        static int PickExcept(int count, int previous)
        {
            if (previous < 0 || previous >= count) return UnityEngine.Random.Range(0, count);
            int pick = UnityEngine.Random.Range(0, count - 1);
            return pick < previous ? pick : pick + 1;
        }

        internal static bool Valid(State data, Site[] storage = null)
        {
            if (data == null || data.choices == null || data.choices.Length != Floors ||
                data.variant is < 0 or > 2 || data.opened is < 0 or > 7 ||
                data.notes is < 0 or > 63 || data.signs is < 0 or > 7 ||
                data.inspected is < 0 or >= (1 << (Floors * SitesPerFloor))) return false;
            if (data.methods != null && data.methods.Length != 0 &&
                !Array.Exists(Orders, order => SameOrder(order, data.methods))) return false;
            for (int floor = 0; floor < Floors; floor++)
            {
                string id = data.choices[floor];
                if (SiteIndex(id, floor) < 0) return false;
                int current = floor;
                if (storage != null && !Array.Exists(storage, site => site.id == id && site.floor == current))
                    return false;
            }
            return true;
        }

        static bool SameOrder(Method[] first, Method[] second) =>
            second.Length == Floors && first[0] == second[0] && first[1] == second[1] && first[2] == second[2];

        static int SiteIndex(string id, int floor)
        {
            if (string.IsNullOrEmpty(id) || id.Length != SitePrefixes[floor].Length + 1 ||
                !id.StartsWith(SitePrefixes[floor], StringComparison.Ordinal)) return -1;
            int index = SiteIndex(id);
            return index >= 0 && index < SitesPerFloor ? index : -1;
        }

        static int SiteIndex(string id) => id[id.Length - 1] - 'a';
        static int SiteBit(Site site) => 1 << (site.floor * SitesPerFloor + SiteIndex(site.id));
        Site Chosen(int floor) => Array.Find(sites, site => site.id == state.choices[floor]);

        internal Method MethodFor(int floor) =>
            CluesEnabled && state?.methods is { Length: Floors } ? state.methods[floor] : Method.Records;
        internal bool Seen(int floor, int document) => (state.notes & (1 << (floor * 2 + document))) != 0;
        internal string CurrentSite(int floor) => state.choices[floor];

        internal void Read(int floor, int document)
        {
            if (!CluesEnabled || state == null || MethodFor(floor) != Method.Records) return;
            state.notes |= 1 << (floor * 2 + document);
            PauseMenu.Instance?.ReadMarketClue(floor, document);
        }

        internal string DocumentTitle(int document) => document == 0 ? "퓨즈 이동 기록" :
            state.variant == 0 ? "야간 재고 송장" : state.variant == 1 ? "시설 점검표" : "폐점 인수 메모";

        internal string Document(int floor, int document)
        {
            var correct = Chosen(floor);
            string accepted = Code(correct);
            if (document == 0)
            {
                int index = SiteIndex(correct.id);
                var previous = Array.Find(sites, site => site.id == SiteId(floor, (index + 1) % SitesPerFloor));
                var cancelled = Array.Find(sites, site => site.id == SiteId(floor, (index + 2) % SitesPerFloor));
                return $"22:21  {Code(previous)}에 예비 퓨즈를 맡겼다.\n" +
                       $"22:28  {accepted}로 옮김. 인수 확인 완료.\n" +
                       $"22:34  {Code(cancelled)}로 재이동 요청 → 취소.";
            }

            var lines = Array.FindAll(sites, site => site.floor == floor);
            return "보관 코드 · 보관함 대조\n" + string.Join("\n", Array.ConvertAll(lines, site => $"{Code(site)}   {site.name}"));
        }

        static string Code(Site site) => $"M-{site.floor + 1}{site.id[site.id.Length - 1]}";

        internal string NoticePrompt(int floor) => MethodFor(floor) == Method.Seals ?
            "[E] 봉인 점검 표준 확인" : "[E] 회수 매대 표지 확인";

        internal void InspectNotice(int floor)
        {
            if (state == null || MethodFor(floor) == Method.Records) return;
            state.signs |= 1 << floor;
            HudMessage.Show(MethodFor(floor) == Method.Seals
                ? "온전한 주황색 띠와 흰색 탭이 함께 붙은 상자를 찾자."
                : $"회수 매대 {ShelfCode(floor, SiteIndex(state.choices[floor]))}. 같은 번호의 매대 표지를 찾자.");
        }

        internal void InspectSite(string id)
        {
            if (state == null) return;
            var site = Array.Find(sites, item => item.id == id);
            if (site == null) return;
            Method method = MethodFor(site.floor);
            if (method == Method.Records) return;
            state.inspected |= SiteBit(site);
            if (method == Method.Seals)
                HudMessage.Show(site == Chosen(site.floor) && (state.opened & (1 << site.floor)) != 0
                    ? "이미 개봉한 봉인이다."
                    : site == Chosen(site.floor)
                        ? "주황 띠가 온전하고 흰색 확인 탭이 붙어 있다."
                    : "봉인 띠가 끊어졌고 흰색 확인 탭이 없다.");
            else
                HudMessage.Show($"매대 표지 {ShelfCode(site.floor, SiteIndex(site.id))} · {site.name}");
        }

        internal void OpenStorage(string id, Vector3 position)
        {
            if (state == null) return;
            var site = Array.Find(sites, item => item.id == id);
            if (site == null) return;
            Method method = MethodFor(site.floor);
            if (site != Chosen(site.floor))
            {
                HudMessage.Show(!CluesEnabled ? "비어 있다." : method switch
                {
                    Method.Seals => "빈 상자다. 온전한 띠와 흰색 탭을 대조하자.",
                    Method.ShelfTags => "빈 상자다. 회수 구역 번호와 매대 번호를 대조하자.",
                    _ => "비어 있다. 이동 기록에서 마지막 인수 완료 항목을 확인하자."
                });
                PlayMechanism(position, "2");
                NoiseEvents.Emit(position, 4.5f, MarketPlayer.Instance?.gameObject);
                return;
            }

            int bit = 1 << site.floor;
            if ((state.opened & bit) != 0)
            {
                HudMessage.Show(fuses[site.floor].Collected ? "이 보관함의 퓨즈는 이미 확보했다." : "보관함 위에 퓨즈가 있다.");
                return;
            }

            if (method != Method.Records && ((state.signs & bit) == 0 || (state.inspected & SiteBit(site)) == 0))
            {
                HudMessage.Show(method == Method.Seals
                    ? "점검 표준과 상자 앞 봉인을 먼저 조사하자."
                    : "회수 표지와 보관함 옆 매대 번호를 먼저 조사하자.");
                return;
            }

            state.opened |= bit;
            OpenLid(site);
            site.intactSeal.SetActive(false);
            site.cutSeal.SetActive(CluesEnabled);
            fuses[site.floor].gameObject.SetActive(true);
            PlayMechanism(position, "3");
            NoiseEvents.Emit(position, 2.8f, MarketPlayer.Instance?.gameObject);
            HudMessage.Show("예비 퓨즈를 찾았다. 퓨즈를 조준해 E로 집으세요.");
        }

        static void OpenLid(Site site)
        {
            if (site.lid) site.lid.localRotation = Quaternion.Euler(72f, 0, 0);
        }

        static void PlayMechanism(Vector3 position, string variant)
        {
            var sound = Resources.Load<AudioClip>("LotteWorldSfx/light_click_" + variant);
            if (sound) AudioSource.PlayClipAtPoint(sound, position, .26f);
        }

        internal void Install(Vector3 position)
        {
            var game = MarketGame.Instance;
            if (Installed) { HudMessage.Show("정문 전원이 들어왔다. 정문 셔터를 열 수 있다."); return; }
            if (!game.HasAllFuses)
            {
                HudMessage.Show($"장착할 퓨즈가 {game.fusesNeeded - game.fuses}개 부족하다.");
                return;
            }
            state.installed = true;
            if (panelStatus) panelStatus.enabled = true;
            PlayMechanism(position, "1");
            NoiseEvents.Emit(position, 7f, MarketPlayer.Instance?.gameObject);
            HudMessage.Show("퓨즈 장착 완료. 정문 전원을 복구했다.");
            if (MarketCheckpoint.Instance) MarketCheckpoint.Instance.AutoSave();
        }
    }
}
