using OutOfService;
using UnityEditor;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    internal const string MarketDirectoryBoards = "Market floor directory boards";
    const string DirectoryRevision = "Legible circulation directory";
    const int DirectoryTextureSize = 512;
    static readonly Vector2 DirectoryPlanSize = new(1.78f, 1.48f);
    static readonly Vector2 DirectoryPlanCenter = new(-.32f, -.095f);
    static readonly Color DirectoryInk = new(.98f, .94f, .87f);
    static readonly Color DirectoryAmber = new(.92f, .58f, .23f);
    static readonly Color DirectoryHere = new(.48f, .84f, .74f);
    static readonly Color DirectoryTransfer = new(.36f, .55f, .58f);
    static readonly string[] DirectoryTitles = { "몰·편의시설", "식품·생활·가전", "패션·고객센터" };

    internal static void FitFloorDirectoryBoards(Transform market)
    {
        var previous = market.Find(MarketDirectoryBoards);
        if (previous && previous.Find(DirectoryRevision)) return;
        if (previous) Object.DestroyImmediate(previous.gameObject);
        var display = NewDressingGroup(MarketDirectoryBoards, market);
        new GameObject(DirectoryRevision).transform.SetParent(display, false);
        var frame = RetailSurface("directory folded dark aluminium", new(.17f, .165f, .16f), .42f, .39f);
        var face = UnlitMat("directory burgundy enamel", new(.51f, .145f, .105f));
        var rule = UnlitMat("directory printed amber key", DirectoryAmber);
        var here = UnlitMat("directory printed here key", DirectoryHere);
        var transfer = UnlitMat("directory printed circulation key", DirectoryTransfer);
        var charts = new Material[MarketDirectory.Floors.Length];
        for (int floor = 0; floor < charts.Length; floor++)
        {
            charts[floor] = UnlitMat(MarketDirectory.Floors[floor] + " backlit directory drawing", Color.white);
            charts[floor].SetTexture("_BaseMap", FloorDirectoryTexture(floor));
        }

        PlaceDirectory(display, 0, "public escalator", new(43.05f, -3.36f, -8.86f), 180, charts[0], frame, face, rule, here, transfer);
        PlaceDirectory(display, 1, "main entrance", new(-10f, 1.63f, -44.71f), 180, charts[1], frame, face, rule, here, transfer);
        PlaceDirectory(display, 2, "east escalator", new(49.71f, 6.63f, 9.8f), 90, charts[2], frame, face, rule, here, transfer);
        PlaceDirectory(display, 2, "west stairs", new(-40f, 6.63f, -29.57f), 180, charts[2], frame, face, rule, here, transfer);
    }

    static void PlaceDirectory(Transform parent, int floor, string landmark, Vector3 position, float yaw,
        Material drawing, Material frame, Material face, Material rule, Material here, Material transfer)
    {
        var board = new GameObject(MarketDirectory.Floors[floor] + " floor plan - " + landmark).transform;
        board.SetParent(parent, false);
        board.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        PuzzlePiece(board, "shallow aluminium directory frame", Vector3.zero, new(2.57f, 1.93f, .12f), frame, false);
        PuzzlePiece(board, "printed burgundy directory face", new(0f, 0f, -.065f), new(2.53f, 1.89f, .014f), face, false);

        var chart = GameObject.CreatePrimitive(PrimitiveType.Quad);
        chart.name = "Floor plan drawing";
        chart.transform.SetParent(board, false);
        chart.transform.localPosition = new(DirectoryPlanCenter.x, DirectoryPlanCenter.y, -.075f);
        chart.transform.localScale = new(DirectoryPlanSize.x, DirectoryPlanSize.y, 1f);
        Object.DestroyImmediate(chart.GetComponent<Collider>());
        var renderer = chart.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = drawing;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        DirectoryLetter(board, MarketDirectory.Floors[floor], new(-1.00f, .783f), .235f, .35f, .185f);
        DirectoryLetter(board, DirectoryTitles[floor], new(-.30f, .773f), .14f, .80f, .14f);
        foreach (var block in MarketDirectory.Rooms[floor])
            DirectoryRoomLabel(board, block);
        foreach (var stair in MarketDirectory.Stairs)
            DirectoryLetter(board, "계단", DirectoryPoint(stair.Bounds.center), .074f, .093f, .10f);
        DirectoryLetter(board, "승강", DirectoryPoint(MarketDirectory.Escalators.Bounds.center), .074f, .115f, .10f);
        if (floor == 1) DirectoryRoomLabel(board, new("정문", -7, -45, 14, 6, true));
        if (floor == 2) DirectoryRoomLabel(board, new("아트리움", -7, -10, 14, 20, true));

        var zone = MarketDirectory.Search[floor].Block;
        DirectoryRoomLabel(board, zone, DirectoryAmber);
        var current = DirectoryPoint(new Vector2(position.x, position.z));
        current.x = Mathf.Clamp(current.x, DirectoryPlanCenter.x - .86f, DirectoryPlanCenter.x + .86f);
        current.y = Mathf.Clamp(current.y, DirectoryPlanCenter.y - .71f, DirectoryPlanCenter.y + .71f);
        DirectorySymbol(board, current, here);
        DirectorySymbol(board, new(.66f, .44f), here);
        DirectoryLetter(board, "현 위치", new(.96f, .44f), .096f, .48f, .09f);
        PuzzlePiece(board, "search-area colour key", new(.66f, .205f, -.079f), new(.054f, .041f, .008f), rule, false);
        DirectoryLetter(board, "퓨즈 탐색 구역", new(.96f, .205f), .096f, .48f, .09f, DirectoryAmber);
        DirectoryLetter(board, zone.Label, new(.96f, .066f), .113f, .48f, .10f);
        DirectoryLetter(board, "현장에서 단서 확인", new(.95f, -.107f), .079f, .47f, .09f);
        PuzzlePiece(board, "vertical circulation key", new(.66f, -.48f, -.079f), new(.054f, .041f, .008f), transfer, false);
        DirectoryLetter(board, "계단·에스컬레이터", new(.96f, -.48f), .086f, .47f, .11f);
    }

    static void DirectorySymbol(Transform board, Vector2 point, Material material)
    {
        var icon = PuzzlePiece(board, "Position diamond", new(point.x, point.y, -.081f), new(.040f, .040f, .01f), material, false);
        icon.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    static void DirectoryRoomLabel(Transform board, MarketDirectory.Block room, Color? colour = null)
    {
        var w = room.Bounds.width / 100f * DirectoryPlanSize.x;
        var h = room.Bounds.height / 90f * DirectoryPlanSize.y;
        var words = room.Label.Replace(" · ", "·");
        DirectoryLetter(board, words, DirectoryPoint(room.Bounds.center), .078f, w - .028f, h - .020f, colour);
    }

    static void DirectoryLetter(Transform board, string words, Vector2 point, float size, float width, float height, Color? colour = null)
    {
        var label = MarketLocalLetter(board, board.parent.parent, words, board.TransformPoint(new(point.x, point.y, -.092f)),
            board.eulerAngles.y, size, colour ?? DirectoryInk);
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial.SetFloat("_MinimumIllumination", 1.3f);
        var localBounds = renderer.localBounds.size;
        if (localBounds.x > .001f && localBounds.y > .001f)
            label.localScale *= Mathf.Min(1f, width / localBounds.x, height / localBounds.y);
    }

    static Vector2 DirectoryPoint(Vector2 world) => DirectoryPlanCenter +
        Vector2.Scale(new(world.x / 100f, world.y / 90f), DirectoryPlanSize);

    static Texture2D FloorDirectoryTexture(int floor)
    {
        var path = $"Assets/OutOfService/Generated/FloorDirectory_{MarketDirectory.Floors[floor]}_v1.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var pixels = new Color32[DirectoryTextureSize * DirectoryTextureSize];
        var corridor = new Color32(145, 107, 84, 255);
        var roomInk = new Color32(100, 42, 39, 255);
        var serviceInk = new Color32(54, 75, 80, 255);
        var line = new Color32(222, 153, 127, 255);
        System.Array.Fill(pixels, line);
        SetDirectoryPixels(pixels, 3, 3, DirectoryTextureSize - 3, DirectoryTextureSize - 3, corridor);
        foreach (var block in MarketDirectory.Rooms[floor])
            DirectoryBlock(pixels, block.Bounds, block.Service ? serviceInk : roomInk, line);
        var travelEdge = new Color32(143, 207, 211, 255);
        foreach (var stair in MarketDirectory.Stairs) DirectoryBlock(pixels, stair.Bounds, serviceInk, travelEdge);
        DirectoryBlock(pixels, MarketDirectory.Escalators.Bounds, serviceInk, travelEdge);
        if (floor == 1) DirectoryBlock(pixels, new Rect(-7, -45, 14, 6), serviceInk, travelEdge);
        if (floor == 2) DirectoryBlock(pixels, MarketDirectory.Atrium, new Color32(44, 42, 42, 255), line);
        DirectoryBlock(pixels, MarketDirectory.Search[floor].Block.Bounds, new(121, 63, 24, 255), new(255, 211, 107, 255), 4);
        var texture = existing ? existing : new Texture2D(DirectoryTextureSize, DirectoryTextureSize, TextureFormat.RGBA32, true)
        {
            name = MarketDirectory.Floors[floor] + " floor directory plan",
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(true);
        if (existing) EditorUtility.SetDirty(texture);
        else AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    static void DirectoryBlock(Color32[] pixels, Rect bounds, Color32 fill, Color32 edge, int border = 2)
    {
        int left = Mathf.RoundToInt((bounds.xMin + 50f) / 100f * DirectoryTextureSize);
        int right = Mathf.RoundToInt((bounds.xMax + 50f) / 100f * DirectoryTextureSize);
        int bottom = Mathf.RoundToInt((bounds.yMin + 45f) / 90f * DirectoryTextureSize);
        int top = Mathf.RoundToInt((bounds.yMax + 45f) / 90f * DirectoryTextureSize);
        SetDirectoryPixels(pixels, left, bottom, right, top, edge);
        SetDirectoryPixels(pixels, left + border, bottom + border, right - border, top - border, fill);
    }

    static void SetDirectoryPixels(Color32[] pixels, int left, int bottom, int right, int top, Color32 color)
    {
        left = Mathf.Clamp(left, 0, DirectoryTextureSize);
        bottom = Mathf.Clamp(bottom, 0, DirectoryTextureSize);
        right = Mathf.Clamp(right, 0, DirectoryTextureSize);
        top = Mathf.Clamp(top, 0, DirectoryTextureSize);
        for (int y = bottom; y < top; y++)
        for (int x = left; x < right; x++) pixels[y * DirectoryTextureSize + x] = color;
    }
}
