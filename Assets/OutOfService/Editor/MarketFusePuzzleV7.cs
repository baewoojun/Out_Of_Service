using System;
using System.Linq;
using OutOfService;
using TMPro;
using UnityEditor;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    const string PuzzleFixtureGroup = "Fuse search fixtures";
    const string PuzzleRevision = "Four storage sites with separate chase-readable evidence";

    internal static void SeatFuseFixtureLabels(Transform market)
    {
        var fixtures = market.Find(PuzzleFixtureGroup);
        if (!fixtures) return;
        int count = MarketFusePuzzle.SeatDisplacedFixtureLabels(fixtures);
        if (count != 0) Debug.Log($"{market.gameObject.scene.name}: mounted {count} displaced fuse labels and housings on their fixtures.");
    }

    internal static void ApplyMarketFusePuzzle(Transform market)
    {
        var game = market.gameObject.scene.GetRootGameObjects().Select(node => node.GetComponent<MarketGame>())
            .FirstOrDefault(game => game);
        if (!game) return;
        var previousGroup = market.Find(PuzzleFixtureGroup);
        if (previousGroup && previousGroup.Find(PuzzleRevision)) return;
        if (previousGroup) UnityEngine.Object.DestroyImmediate(previousGroup.gameObject);

        var fuses = market.GetComponentsInChildren<MarketInteractable>(true)
            .Where(item => item.kind == MarketInteractable.Kind.Fuse).OrderBy(item => item.name).ToArray();
        if (fuses.Length != 3) throw new InvalidOperationException("The market expects three fuse pickup objects.");
        string[] ids = { "facilities", "freezer", "fitting" };
        for (int i = 0; i < ids.Length; i++)
        {
            var fuse = fuses[i];
            fuse.SetCheckpointId(ids[i]);
            fuse.transform.localScale = new Vector3(.25f, .13f, .17f);
            if (fuse.GetComponentInChildren<Light>() is Light indicator)
            {
                indicator.range = 1f;
                indicator.intensity = .75f;
            }
        }

        var dressing = new DressingMaterials();
        var group = NewDressingGroup(PuzzleFixtureGroup, market);
        var sites = new[]
        {
            FitFuseStorage(group, dressing, 0, 0, "관리실 입구 예비함", 90,
                new(34.4f,-5,-17.7f), new(34.3f,-5,-15.6f), new(35.4f,-5,-14.7f)),
            FitFuseStorage(group, dressing, 0, 1, "관리실 안쪽 공구함", 90,
                new(41.3f,-5,-17.0f), new(41.4f,-5,-15.4f), new(43.2f,-5,-16.4f)),
            FitFuseStorage(group, dressing, 0, 2, "배선 점검함", 90,
                new(35.4f,-5,-20.7f), new(36.4f,-5,-19.8f), new(38.3f,-5,-19.5f), new(36.8f,-5,-17.6f)),
            FitFuseStorage(group, dressing, 0, 3, "관리실 부품 반납함", 90,
                new(43.3f,-5,-11.6f), new(39.7f,-5,-11.1f), new(38.4f,-5,-11.1f), new(44.6f,-5,-12.6f)),
            FitFuseStorage(group, dressing, 1, 0, "냉동창고 입고함", 0,
                new(40.7f,0,37.0f), new(40.6f,0,35.3f), new(37.3f,0,36.8f), new(43.3f,0,34.4f)),
            FitFuseStorage(group, dressing, 1, 1, "냉동창고 검수함", 0,
                new(42.6f,0,41.0f), new(42.7f,0,38.7f), new(46.2f,0,40.0f), new(46.1f,0,35.4f)),
            FitFuseStorage(group, dressing, 1, 2, "냉동 설비 예비함", 0,
                new(45.5f,0,35.3f), new(45.4f,0,37.7f), new(47.0f,0,35.5f), new(44.2f,0,37.5f)),
            FitFuseStorage(group, dressing, 1, 3, "냉동 출고 반납함", 0,
                new(36.5f,0,37.7f), new(35.7f,0,39.5f), new(37.0f,0,41.7f), new(39.7f,0,41.0f)),
            FitFuseStorage(group, dressing, 2, 0, "피팅룸 반납함", 0,
                new(-38.1f,5,22.6f), new(-39.9f,5,24.5f), new(-33.0f,5,23.8f), new(-30.7f,5,24.9f)),
            FitFuseStorage(group, dressing, 2, 1, "의류 매장 뒤 비품함", 0,
                new(-39.7f,5,29.5f), new(-37.1f,5,31.6f), new(-33.4f,5,32.6f), new(-26.2f,5,30.3f)),
            FitFuseStorage(group, dressing, 2, 2, "수선용품 회수함", 0,
                new(-29.0f,5,28.4f), new(-32.2f,5,28.0f), new(-30.4f,5,33.5f), new(-33.0f,5,26.7f)),
            FitFuseStorage(group, dressing, 2, 3, "의류 비품 검수함", 0,
                new(-23.3f,5,25.9f), new(-22.6f,5,31.0f), new(-26.2f,5,32.4f), new(-24.8f,5,22.8f))
        };

        var evidence = new[]
        {
            FuseEvidence(
                FitFuseRecord(group, dressing, 0, 0, 90, new(28.2f,-5,-16.5f), new(28,-5,-14.4f), new(27.4f,-5,-15.5f)),
                FitFuseRecord(group, dressing, 0, 1, 90, new(33.5f,-5,-16.7f), new(33.5f,-5,-15.0f), new(35.0f,-5,-12.8f)), dressing, 0),
            FuseEvidence(
                FitFuseRecord(group, dressing, 1, 0, 0, new(32.7f,0,31.1f), new(33.3f,0,30.4f), new(30.6f,0,33.2f)),
                FitFuseRecord(group, dressing, 1, 1, 0, new(38.7f,0,33.2f), new(37.7f,0,35.0f), new(39.1f,0,33.3f)), dressing, 1),
            FuseEvidence(
                FitFuseRecord(group, dressing, 2, 0, 0, new(-24.0f,5,15.1f), new(-22.2f,5,16.0f), new(-27.1f,5,17.8f)),
                FitFuseRecord(group, dressing, 2, 1, 0, new(-31.3f,5,20.1f), new(-31.3f,5,19.2f), new(-26.5f,5,24.7f)), dressing, 2)
        };

        Transform panel = FitFuseFixture(group, "정문 배전반", 180, new(.75f,1.48f,.35f),
            new(7.5f,0,-41.1f), new(8.1f,0,-39.1f), new(-8.0f,0,-40.8f), new(9.2f,0,-37.7f));
        var control = PuzzlePiece(panel, "정문 배전반", new(0,.72f,0), new(.65f,1.42f,.26f), dressing.Steel, true);
        control.AddComponent<MarketInteractable>().kind = MarketInteractable.Kind.Install;
        PuzzlePiece(panel, "recessed breaker slot", new(0,1.18f,-.138f), new(.39f,.25f,.025f), dressing.Frame, false);
        for (int i = -1; i <= 1; i++)
            PuzzlePiece(panel, "ceramic fuse socket", new(i*.11f,1.18f,-.154f), new(.057f,.11f,.03f), dressing.Paper, false);
        foreach (var fuse in fuses) fuse.gameObject.SetActive(false);
        if (!game.TryGetComponent<MarketCheckpoint>(out var checkpoint))
            checkpoint = game.gameObject.AddComponent<MarketCheckpoint>();
        checkpoint.Configure(fuses);
        if (!game.TryGetComponent<MarketFusePuzzle>(out var puzzle))
            puzzle = game.gameObject.AddComponent<MarketFusePuzzle>();
        puzzle.Configure(sites, fuses, evidence);
        AddPuzzleTaskLights(market, puzzle);
        new GameObject(PuzzleRevision).transform.SetParent(group, false);
    }

    static void AddPuzzleTaskLights(Transform market, MarketFusePuzzle puzzle)
    {
        var group = market.Find(PuzzleFixtureGroup);
        if (!group || group.Find("Puzzle fixture lights fitted")) return;
        var materials = new DressingMaterials();
        new GameObject("Puzzle fixture lights fitted").transform.SetParent(group, false);
        foreach (Transform fixture in group)
        {
            bool panel = fixture.name == "정문 배전반";
            if (!panel && !fixture.name.StartsWith("이동 기록", StringComparison.Ordinal)) continue;
            float height = panel ? 1.62f : 1.40f;
            PuzzlePiece(fixture, "document task light metal shade", new(0,height,0), new(.27f,.07f,.14f),
                materials.Frame, false);
            PuzzlePiece(fixture, "task light stem", new(.14f,height*.77f,.06f), new(.028f,height*.47f,.036f),
                materials.Frame, false);
            var light = new GameObject("Shielded puzzle task light", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(fixture, false);
            light.transform.localPosition = new(0,height-.045f,-.035f);
            light.transform.localRotation = Quaternion.Euler(73f, 180f, 0);
            light.type = LightType.Spot;
            light.range = 2.8f;
            light.intensity = 1.25f;
            light.spotAngle = 76f;
            light.color = new(.98f, .83f, .61f);
            if (!panel) continue;
            var status = new GameObject("Restored panel status", typeof(Light)).GetComponent<Light>();
            status.transform.SetParent(fixture, false);
            status.transform.localPosition = new(.23f,1.34f,-.16f);
            status.type = LightType.Point;
            status.range = .57f;
            status.intensity = .55f;
            status.color = new(.26f,.97f,.62f);
            status.enabled = false;
            puzzle.SetPanelStatus(status);
        }
    }

    static MarketFusePuzzle.Site FitFuseStorage(Transform group, DressingMaterials m, int floor, int index,
        string label, float yaw, params Vector3[] points)
    {
        string id = MarketFusePuzzle.SiteId(floor, index);
        var station = FitFuseFixture(group, id + " " + label, yaw, new(.84f,1.12f,.50f), points);
        PuzzlePiece(station, "storage stand", new(0,.31f,0), new(.42f,.62f,.38f), m.Frame, true);
        var chest = PuzzlePiece(station, "steel fuse case", new(0,.72f,0), new(.49f,.22f,.39f), m.Steel, true);
        var interaction = chest.AddComponent<MarketInteractable>();
        interaction.kind = MarketInteractable.Kind.Storage;
        interaction.note = label;
        interaction.SetCheckpointId(id);

        var lid = new GameObject("fuse case hinge").transform;
        lid.SetParent(station, false);
        lid.localPosition = new(0,.84f,.18f);
        PuzzlePiece(lid, "folded case cover", new(0,0,-.17f), new(.51f,.035f,.37f), m.Frame, false);
        PuzzlePiece(station, "steel latch", new(0,.78f,-.202f), new(.11f,.095f,.033f), m.Paper, false);
        var anchor = new GameObject("fuse pickup anchor").transform;
        anchor.SetParent(station, false);
        anchor.localPosition = new(0,.92f,-.055f);
        var site = new MarketFusePuzzle.Site { id = id, name = label, floor = floor, pickupAnchor = anchor, lid = lid };
        FitPhysicalClues(station, m, site, index);
        DressingLabel(station, group.parent, m, "M-" + (floor + 1) + id[id.Length - 1], new(0,.66f,-.202f), .33f);
        return site;
    }

    static void FitPhysicalClues(Transform station, DressingMaterials m, MarketFusePuzzle.Site site, int index)
    {
        var tape = RetailSurface("inspection orange security tape", new Color(.88f,.28f,.045f), 0, .28f);
        var seals = new GameObject("Visible case seal").transform;
        seals.SetParent(station, false);
        var sealTarget = PuzzlePiece(seals, "case seal inspection plate", new(-.15f,.825f,-.213f),
            new(.19f,.10f,.016f), m.Frame, true);
        InspectionAction(sealTarget, site.id, "상자 봉인");

        var intact = new GameObject("Uncut orange seal and white tab").transform;
        intact.SetParent(seals, false);
        PuzzlePiece(intact, "full orange security strip", new(-.164f,.825f,-.224f), new(.142f,.036f,.007f), tape, false);
        PuzzlePiece(intact, "white verification tab", new(-.108f,.836f,-.229f), new(.027f,.043f,.008f), m.Paper, false);
        var cut = new GameObject("Torn seal without tab").transform;
        cut.SetParent(seals, false);
        PuzzlePiece(cut, "left cut tape", new(-.207f,.823f,-.224f), new(.050f,.030f,.008f), tape, false)
            .transform.localRotation = Quaternion.Euler(0, 0, -12);
        PuzzlePiece(cut, "right cut tape", new(-.103f,.827f,-.224f), new(.052f,.031f,.008f), tape, false)
            .transform.localRotation = Quaternion.Euler(0, 0, 20);

        var rack = new GameObject("Tagged storage rack").transform;
        rack.SetParent(station, false);
        PuzzlePiece(rack, "rack label post", new(.319f,.475f,-.09f), new(.037f,.93f,.035f), m.Steel, false);
        var plate = PuzzlePiece(rack, "rack number plate", new(.32f,.94f,-.113f),
            new(.216f,.17f,.028f), m.Frame, true);
        InspectionAction(plate, site.id, "매대 번호표");
        string code = MarketFusePuzzle.ShelfCode(site.floor, index);
        WorldEvidenceText(rack, code, new(.32f,.94f,-.13f), .20f, .13f, 3f);
        WorldEvidenceText(rack, code, new(.32f,.94f,-.096f), .20f, .13f, 3f, true);

        site.sealTag = seals.gameObject;
        site.intactSeal = intact.gameObject;
        site.cutSeal = cut.gameObject;
        site.shelfTag = rack.gameObject;
        site.sealTag.SetActive(false);
        site.shelfTag.SetActive(false);
    }

    static void InspectionAction(GameObject plate, string id, string prompt)
    {
        var interaction = plate.AddComponent<MarketInteractable>();
        interaction.kind = MarketInteractable.Kind.PuzzleInspection;
        interaction.note = prompt;
        interaction.SetCheckpointId(id);
    }

    static MarketFusePuzzle.Evidence FuseEvidence(MarketInteractable first, MarketInteractable second,
        DressingMaterials m, int floor)
    {
        var stand = first.transform.parent;
        var notice = new GameObject("Shift evidence notice " + floor).transform;
        notice.SetParent(stand, false);
        var board = PuzzlePiece(notice, "inspection notice board", new(0,1.05f,-.037f), new(.50f,.30f,.035f), m.Frame, true);
        var interaction = board.AddComponent<MarketInteractable>();
        interaction.kind = MarketInteractable.Kind.PuzzleNotice;
        interaction.SetPuzzleRecord(floor, 0);
        WorldEvidenceText(notice, "검수 인수표", new(0,1.125f,-.057f), .46f, .085f, 3f);
        var number = WorldEvidenceText(notice, "", new(0,1.017f,-.057f), .46f, .10f, 3.6f);
        WorldEvidenceText(notice, "검수 인수표", new(0,1.125f,-.017f), .46f, .085f, 3f, true);
        var backNumber = WorldEvidenceText(notice, "", new(0,1.017f,-.017f), .46f, .10f, 3.6f, true);
        notice.gameObject.SetActive(false);
        return new MarketFusePuzzle.Evidence
        {
            firstRecord = first, secondRecord = second, notice = notice.gameObject, noticeCode = number, noticeBackCode = backNumber
        };
    }

    static TextMeshPro WorldEvidenceText(Transform parent, string text, Vector3 localPosition, float width,
        float height, float size, bool reverse = false)
    {
        var label = new GameObject("Printed inspection text", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = localPosition;
        if (reverse) label.transform.localRotation = Quaternion.Euler(0, 180, 0);
        label.transform.localScale = Vector3.one * .1f;
        label.rectTransform.sizeDelta = new Vector2(width * 10, height * 10);
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/OutOfService/UI/Fonts/NotoSansKR SDF.asset");
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = new Color(.95f,.92f,.79f);
        label.text = text;
        return label;
    }

    static MarketInteractable FitFuseRecord(Transform group, DressingMaterials m, int floor, int document, float yaw, params Vector3[] points)
    {
        string title = document == 0 ? "이동 기록" : "보관 서류";
        var pedestal = FitFuseFixture(group, title + " " + floor, yaw, new(.42f,1.25f,.33f), points);
        PuzzlePiece(pedestal, "document stand", new(0,.43f,0), new(.34f,.86f,.29f), m.DarkOak, true);
        var board = PuzzlePiece(pedestal, "clipboard and clipped paper", new(0,1.00f,-.014f), new(.37f,.25f,.061f),
            m.Paper, true);
        board.transform.localRotation = Quaternion.Euler(25, 0, 0);
        var spring = PuzzlePiece(pedestal, "metal clipboard spring", new(0,1.105f,-.021f),
            new(.13f,.035f,.075f), m.Steel, false);
        spring.transform.SetParent(board.transform, true);
        var reader = board.AddComponent<MarketInteractable>();
        reader.kind = MarketInteractable.Kind.Record;
        reader.note = title;
        reader.SetPuzzleRecord(floor, document);
        DressingLabel(pedestal, group.parent, m, title, new(0,.74f,-.153f), .35f);
        return reader;
    }

    static Transform FitFuseFixture(Transform parent, string name, float yaw, Vector3 size, params Vector3[] sites)
    {
        Quaternion rotation = Quaternion.Euler(0, yaw, 0);
        if (!FindDressingPocket(sites, size, rotation, false, out var feet))
            throw new InvalidOperationException("No accessible floor position for " + name);
        var fixture = new GameObject(name).transform;
        fixture.SetParent(parent);
        fixture.SetPositionAndRotation(feet, rotation);
        Debug.Log($"Fitted puzzle fixture {name}: {feet:F2} yaw {yaw:F0}");
        return fixture;
    }

    static GameObject PuzzlePiece(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid)
    {
        var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = size;
        piece.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
        return piece;
    }
}
