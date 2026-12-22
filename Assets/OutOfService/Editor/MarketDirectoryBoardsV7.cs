using OutOfService;
using UnityEditor;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    internal const string MarketDirectoryBoards = "Market floor directory boards";
    const string DirectoryRevision = "Matte store directory with glare-controlled print";
    const string BasementDirectoryRevision = "B1 concourse plan with public amenities";
    const string BasementDirectoryBoard = "B1 floor plan - public escalator";
    const int DirectoryTextureSize = 512;
    static readonly Vector2 DirectoryPlanSize = new(1.78f, 1.48f);
    static readonly Vector2 DirectoryPlanCenter = new(-.32f, -.095f);
    const float DirectoryInkDepth = -.078f;
    const float DirectoryPrintLightCeiling = .52f;
    static readonly Color DirectoryInk = new(.15f, .18f, .185f);
    static readonly Color DirectoryHeaderInk = new(.93f, .92f, .86f);
    static readonly Color DirectoryCorridor = new(.83f, .80f, .74f);
    static readonly Color DirectoryHere = new(.57f, .19f, .15f);
    static readonly Color DirectoryTransfer = new(.51f, .62f, .62f);
    static readonly Color32 BasementConcourseInk = new(242,239,222,255);
    static readonly Color32 BasementStaffInk = new(170,190,181,255);
    static readonly Color32 BasementCirculationInk = new(153,182,187,255);
    static readonly string[] DirectoryTitles = { "몰·편의시설", "식품·생활·가전", "패션·고객센터" };

    internal static void FitFloorDirectoryBoards(Transform market)
    {
        var previous = market.Find(MarketDirectoryBoards);
        bool renewBasementOnly = previous && previous.Find(DirectoryRevision);
        if (renewBasementOnly)
        {
            var basement = previous.Find(BasementDirectoryBoard);
            if (basement && basement.Find(BasementDirectoryRevision)) return;
            if (basement) Object.DestroyImmediate(basement.gameObject);
        }
        else if (previous) Object.DestroyImmediate(previous.gameObject);
        var display = renewBasementOnly ? previous : NewDressingGroup(MarketDirectoryBoards, market);
        if (!renewBasementOnly) new GameObject(DirectoryRevision).transform.SetParent(display, false);
        var frame = RetailSurface("directory folded dark aluminium", new(.17f, .165f, .16f), .42f, .39f);
        var printShader = Shader.Find("OutOfService/WorldText");
        var face = DirectoryPrintMaterial(printShader, "directory warm matte laminated print", new(.85f, .83f, .77f));
        var header = DirectoryPrintMaterial(printShader, "directory burgundy printed header", new(.35f, .115f, .092f));
        var corridor = DirectoryPrintMaterial(printShader, "directory printed public corridor key", DirectoryCorridor);
        var here = DirectoryPrintMaterial(printShader, "directory printed here key", DirectoryHere);
        var transfer = DirectoryPrintMaterial(printShader, "directory printed circulation key", DirectoryTransfer);
        var charts = new Material[MarketDirectory.Floors.Length];
        for (int floor = 0; floor < (renewBasementOnly ? 1 : charts.Length); floor++)
        {
            charts[floor] = DirectoryPrintMaterial(printShader, MarketDirectory.Floors[floor] + " matte directory ink on paper", Color.white);
            charts[floor].mainTexture = FloorDirectoryTexture(floor);
        }

        var basementCorridor = DirectoryPrintMaterial(printShader, "B1 printed public corridor key", BasementConcourseInk);
        var basementTransfer = DirectoryPrintMaterial(printShader, "B1 printed circulation key", BasementCirculationInk);
        PlaceDirectory(display, 0, "public escalator", new(43.05f, -3.36f, -8.86f), 180, charts[0], frame, face, header, basementCorridor, here, basementTransfer, true);
        new GameObject(BasementDirectoryRevision).transform.SetParent(display.Find(BasementDirectoryBoard), false);
        if (renewBasementOnly) return;
        PlaceDirectory(display, 1, "main entrance", new(-10f, 1.63f, -44.71f), 180, charts[1], frame, face, header, corridor, here, transfer);
        PlaceDirectory(display, 2, "east escalator", new(49.71f, 6.63f, 9.8f), 90, charts[2], frame, face, header, corridor, here, transfer);
        PlaceDirectory(display, 2, "west stairs", new(-40f, 6.63f, -29.57f), 180, charts[2], frame, face, header, corridor, here, transfer, true);
    }

    static Material DirectoryPrintMaterial(Shader shader, string name, Color colour)
    {
        var mat = new Material(shader)
        {
            name = name,
            color = colour,
            renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry + 1
        };
        mat.SetFloat("_PrintFace", 1f);
        mat.SetFloat("_PrintDepth", 1f);
        mat.SetFloat("_MaximumIllumination", DirectoryPrintLightCeiling);
        return mat;
    }

    static void PlaceDirectory(Transform parent, int floor, string landmark, Vector3 position, float yaw,
        Material drawing, Material frame, Material face, Material header, Material corridor, Material here, Material transfer,
        bool freestanding = false)
    {
        var board = new GameObject(MarketDirectory.Floors[floor] + " floor plan - " + landmark).transform;
        board.SetParent(parent, false);
        board.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        if (floor == 0)
        {
            var casework = HandmadeProp("rounded aluminium directory frame",SoftShopEdge(new(2.57f,1.93f,.12f)),
                board.position,Vector3.one,frame,board);
            casework.transform.rotation = board.rotation;
        }
        else PuzzlePiece(board, "shallow aluminium directory frame", Vector3.zero, new(2.57f, 1.93f, .12f), frame, false);
        DirectoryPrint(board, "matte printed directory face", Vector2.zero, new(2.53f, 1.89f), face, -.003f);
        DirectoryPrint(board, "printed floor header", new(0f, .794f), new(2.516f, .287f), header);
        if (freestanding)
        {
            float foot = (floor - 1) * 5f - position.y;
            float height = -.91f - foot;
            foreach (float x in new[] { -.92f, .92f })
            {
                PuzzlePiece(board, "directory floor-mounted post", new(x, foot + height * .5f, .035f),
                    new(.066f, height, .074f), frame, false);
                PuzzlePiece(board, "directory floor anchor plate", new(x, foot + .015f, .035f),
                    new(.14f, .024f, .18f), frame, false);
            }
        }
        else
        {
            foreach (float x in new[] { -.90f, .90f })
                PuzzlePiece(board, "directory wall fixing rail", new(x, 0f, .17f), new(.077f, 1.48f, .25f), frame, false);
        }

        DirectoryPrint(board, "Floor plan drawing", DirectoryPlanCenter, DirectoryPlanSize, drawing);

        DirectoryLetter(board, MarketDirectory.Floors[floor], new(-.99f, .79f), .235f, .35f, .185f, DirectoryHeaderInk);
        DirectoryLetter(board, DirectoryTitles[floor], new(-.28f, .786f), .135f, .84f, .14f, DirectoryHeaderInk);
        DirectoryLetter(board, "매장 안내", new(.96f, .788f), .107f, .47f, .12f, DirectoryHeaderInk);
        foreach (var block in MarketDirectory.Rooms[floor])
            DirectoryRoomLabel(board, block);
        if (floor == 0)
        {
            var routeInk = new Color(.20f,.30f,.28f);
            DirectoryLetter(board, "중앙 통로", DirectoryPoint(new(0f, 8f)), .062f, .30f, .075f, routeInk);
            DirectoryLetter(board, "공용 통로", DirectoryPoint(new(0f, 34.6f)), .062f, .30f, .075f, routeInk);
        }
        foreach (var stair in MarketDirectory.Stairs)
            DirectoryLetter(board, "계단", DirectoryPoint(stair.Bounds.center), .074f, .093f, .10f);
        DirectoryLetter(board, "승강", DirectoryPoint(MarketDirectory.Escalators.Bounds.center), .074f, .115f, .10f);
        if (floor == 1) DirectoryRoomLabel(board, new("정문", -7, -45, 14, 6, true));
        if (floor == 2) DirectoryRoomLabel(board, new("아트리움", -7, -10, 14, 20, true));

        var current = DirectoryPoint(new Vector2(position.x, position.z));
        current.x = Mathf.Clamp(current.x, DirectoryPlanCenter.x - .86f, DirectoryPlanCenter.x + .86f);
        current.y = Mathf.Clamp(current.y, DirectoryPlanCenter.y - .71f, DirectoryPlanCenter.y + .71f);
        DirectorySymbol(board, current, here);
        DirectorySymbol(board, new(.66f, .44f), here);
        DirectoryLetter(board, "현 위치", new(.96f, .44f), .096f, .48f, .09f);
        DirectoryPrint(board, "public corridor key", new(.66f, .205f), new(.054f, .041f), corridor);
        DirectoryLetter(board, "공용 통로", new(.96f, .205f), .096f, .48f, .09f);
        DirectoryPrint(board, "vertical circulation key", new(.66f, -.03f), new(.054f, .041f), transfer);
        DirectoryLetter(board, "계단·에스컬레이터", new(.96f, -.03f), .086f, .47f, .11f);
        if (floor == 0)
        {
            var staff = DirectoryPrintMaterial(face.shader,"B1 printed staff area key",BasementStaffInk);
            DirectoryPrint(board,"staff area key",new(.66f,-.265f),new(.054f,.041f),staff);
            DirectoryLetter(board,"직원 공간",new(.96f,-.265f),.096f,.48f,.09f);
        }
    }

    static Transform DirectoryPrint(Transform board, string name, Vector2 at, Vector2 size, Material material, float offset = 0f)
    {
        var print = GameObject.CreatePrimitive(PrimitiveType.Quad);
        print.name = name;
        print.transform.SetParent(board, false);
        print.transform.localPosition = new(at.x, at.y, DirectoryInkDepth - offset);
        print.transform.localScale = new(size.x, size.y, 1f);
        Object.DestroyImmediate(print.GetComponent<Collider>());
        var renderer = print.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return print.transform;
    }

    static void DirectorySymbol(Transform board, Vector2 point, Material material)
    {
        var icon = DirectoryPrint(board, "printed position diamond", point, new(.040f, .040f), material, .001f);
        icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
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
        var label = MarketLocalLetter(board, board.parent.parent, words, board.TransformPoint(new(point.x, point.y, DirectoryInkDepth - .002f)),
            board.eulerAngles.y, size, colour ?? DirectoryInk);
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial.SetFloat("_MaximumIllumination", DirectoryPrintLightCeiling);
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
        var corridor = (Color32)DirectoryCorridor;
        var roomInk = new Color32(213, 169, 152, 255);
        var serviceInk = (Color32)DirectoryTransfer;
        var line = new Color32(240, 232, 214, 255);
        System.Array.Fill(pixels, line);
        SetDirectoryPixels(pixels, 3, 3, DirectoryTextureSize - 3, DirectoryTextureSize - 3, corridor);
        var travelEdge = new Color32(100, 126, 130, 255);
        if (floor == 0) PaintBasementPlan(pixels);
        else
        {
            foreach (var block in MarketDirectory.Rooms[floor])
                DirectoryBlock(pixels, block.Bounds, block.Service ? serviceInk : roomInk, line);
            foreach (var stair in MarketDirectory.Stairs) DirectoryBlock(pixels, stair.Bounds, serviceInk, travelEdge);
            DirectoryBlock(pixels, MarketDirectory.Escalators.Bounds, serviceInk, travelEdge);
        }
        if (floor == 1) DirectoryBlock(pixels, new Rect(-7, -45, 14, 6), serviceInk, travelEdge);
        if (floor == 2) DirectoryBlock(pixels, MarketDirectory.Atrium, new Color32(169, 165, 152, 255), line);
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

    static void PaintBasementPlan(Color32[] pixels)
    {
        var paper = new Color32(225,223,211,255);
        var building = new Color32(209,207,194,255);
        var outline = new Color32(130,141,132,255);
        var route = BasementConcourseInk;
        var shops = new Color32(223,188,163,255);
        var backOfHouse = BasementStaffInk;
        var transfer = BasementCirculationInk;
        var treads = new Color32(206,219,216,255);
        System.Array.Fill(pixels,paper);
        Basin(new Rect(-49.5f,-44.5f,99f,89f),2.2f,outline);
        Basin(new Rect(-49f,-44f,98f,88f),1.9f,building);

        // The openings at z=-6 and z=14 link the main concourse to the side passages.
        Basin(new Rect(-9.8f,-27.7f,19.6f,65.5f),2.1f,route);
        Basin(new Rect(-42f,-27.7f,84f,4.65f),1.55f,route);
        Basin(new Rect(-42f,31f,84f,7.1f),2.6f,route);
        foreach (int side in new[] {-1,1})
        {
            Basin(new Rect(side*29f-3f,-26.3f,6f,61.9f),1.35f,route);
            foreach (float z in new[] {-6f,14f})
                Basin(new Rect(side*18f-9.8f,z-1.51f,19.6f,3.02f),1.0f,route);
        }
        Basin(new Rect(28f,-12.3f,18.8f,4.8f),1.75f,route);
        Basin(new Rect(28f,8.05f,18.8f,5.95f),1.8f,route);

        foreach (var block in MarketDirectory.Rooms[0])
        {
            var b = block.Bounds;
            bool staffOnly = block.Service && block.Label != "화장실";
            Basin(b,1.55f,outline);
            Basin(new Rect(b.x+.37f,b.y+.37f,b.width-.74f,b.height-.74f),1.25f,
                staffOnly ? backOfHouse : shops);
            // Interrupt the outline at the entrance so the unit reads as part
            // of the circulation plan. The capped edge elsewhere is the wall.
            Rect entrance;
            if (b.yMin < -40f)
                entrance = new Rect(b.center.x-2.4f,b.yMax-.61f,4.8f,1.15f);
            else
            {
                bool rightEdge = b.center.x < 0f;
                float edge = rightEdge ? b.xMax : b.xMin;
                float opening = block.Service ? 2.72f : 6f;
                entrance = new Rect(edge-.67f,b.center.y-opening*.5f,1.34f,opening);
            }
            Basin(entrance,.25f,route);
        }

        foreach (var stair in MarketDirectory.Stairs) Travel(stair.Bounds,1);
        Travel(MarketDirectory.Escalators.Bounds,2);

        void Travel(Rect bounds,int lanes)
        {
            Basin(bounds,.85f,outline);
            Basin(new Rect(bounds.x+.32f,bounds.y+.32f,bounds.width-.64f,bounds.height-.64f),.60f,transfer);
            float width = (bounds.width-.95f) / lanes;
            for (int lane=0;lane<lanes;lane++)
                for (float z=bounds.yMin+1.0f;z<bounds.yMax-1.0f;z+=.76f)
                {
                    if (Mathf.Abs(z-bounds.center.y)<2.35f) continue;
                    Basin(new Rect(bounds.x+.49f+lane*width,z,width-.27f,.20f),.01f,treads);
                }
        }

        void Basin(Rect rect,float radius,Color32 fill)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt((rect.xMin+50f)*DirectoryTextureSize/100f),0,DirectoryTextureSize);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((rect.xMax+50f)*DirectoryTextureSize/100f),0,DirectoryTextureSize);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((rect.yMin+45f)*DirectoryTextureSize/90f),0,DirectoryTextureSize);
            int y1 = Mathf.Clamp(Mathf.CeilToInt((rect.yMax+45f)*DirectoryTextureSize/90f),0,DirectoryTextureSize);
            for (int row=y0;row<y1;row++)
            for (int col=x0;col<x1;col++)
            {
                float x = (col+.5f)*100f/DirectoryTextureSize-50f;
                float y = (row+.5f)*90f/DirectoryTextureSize-45f;
                float dx = x-Mathf.Clamp(x,rect.xMin+radius,rect.xMax-radius);
                float dy = y-Mathf.Clamp(y,rect.yMin+radius,rect.yMax-radius);
                if (dx*dx+dy*dy<=radius*radius) pixels[row*DirectoryTextureSize+col] = fill;
            }
        }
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
