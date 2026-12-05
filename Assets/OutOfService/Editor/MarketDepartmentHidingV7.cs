using System;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    internal const string MarketHideReach = "Department hiding place interaction reach";
    const string FashionCurtainSite = "2F 여성의류 시착 커튼칸";
    const string CasualCurtainSite = "2F 캐주얼 의류 피팅룸";
    const string FullLengthMirror = "full-length fitting mirror";
    const string FittingMirrors = "2F fitting room mirrors";
    static readonly Vector3 FittingCurtainSize = new(1.65f, 2.19f, 1.39f);

    readonly struct HideSite
    {
        public readonly string Name, Sign;
        public readonly int Floor, Style;
        public readonly float Yaw;
        public readonly Vector3[] Points;

        public HideSite(string name, string sign, int floor, int style, float yaw, params Vector2[] points)
        {
            Name = name;
            Sign = sign;
            Floor = floor;
            Style = style;
            Yaw = yaw;
            Points = Array.ConvertAll(points, point => new Vector3(point.x, floor * 5f, point.y));
        }
    }

    static readonly HideSite[] DepartmentHideSites =
    {
        new("B1 식당가 린넨 보관칸", "린넨 보관", -1, 1, -90,
            new(-11.6f,-7.7f), new(-13.9f,-6.0f), new(-11.1f,12.0f), new(-13.5f,13.7f), new(-11.4f,-25.1f)),
        new("B1 약국·화원 사이 장비 보관함", "장비 보관", -1, 0, 90,
            new(12.1f,-7.7f), new(13.3f,-7.7f), new(10.5f,-5.7f), new(12.4f,-24.4f), new(9.8f,-6.1f)),
        new("B1 세탁소 수선 커튼칸", "수선실", -1, 1, 90,
            new(12.6f,15.8f), new(12.1f,13.9f), new(11.9f,33.4f), new(13.6f,33.5f), new(10.9f,34.5f)),
        new("B1 하역장 입고 보관함", "입고 장비", -1, 2, 0,
            new(-33.4f,12.4f), new(-32.5f,13.5f), new(-37.1f,16.9f), new(-39.2f,12.3f), new(-31.8f,7.9f)),
        new("B1 몰 남쪽 시설 사물함", "시설용품", -1, 2, 180,
            new(24.3f,-43.4f), new(21.9f,-42.9f), new(16.2f,-43.2f), new(31.8f,-43.3f), new(34.8f,-41.5f)),
        new("B1 직원 준비실 청소도구함", "청소도구", -1, 0, 0,
            new(-14.1f,37.9f), new(-20.9f,40.5f), new(-23.9f,43.2f), new(-44.7f,35.5f), new(-34.8f,39.4f)),

        new("1F 정육 옆 위생 장비함", "위생 장비", 0, 0, -90,
            new(-48.7f,30.5f), new(-48.6f,25.4f), new(-48.15f,23.4f), new(-48.3f,20.8f), new(-47.9f,24.6f), new(-46.3f,23.9f),
            new(-44.8f,22.5f), new(-42.9f,24.0f), new(-41.3f,20.8f)),
        new("1F 정육·수산 보충 통로 사물함", "보충 장비", 0, 2, 0,
            new(-34.55f,26.8f), new(-34.80f,24.0f), new(-35.1f,30.57f), new(-33.8f,23.1f), new(-31.6f,25.3f), new(-25.8f,23.7f)),
        new("1F 계산대 뒤 행사 포장칸", "포장 자재", 0, 1, 180,
            new(-22.8f,-41.8f), new(-17.4f,-41.7f), new(-13.2f,-41.6f), new(-25.4f,-40.4f), new(-11.4f,-39.9f)),
        new("1F 가전 포장 자재함", "진열 자재", 0, 0, 90,
            new(48.7f,14.3f), new(48.7f,4.1f), new(48.7f,-8.2f), new(46.9f,-19.1f), new(47.6f,-23.7f)),
        new("1F 냉동식품 뒤 보충 사물함", "냉동 보충", 0, 2, 0,
            new(-9.2f,41.1f), new(-5.6f,41.8f), new(0.6f,42.6f), new(3.8f,39.5f), new(5.6f,42.7f), new(11.8f,42.8f)),

        new(FashionCurtainSite, "시착실", 1, 1, 0,
            new(-33.0f,27.18f), new(-33.0f,26.68f), new(-31.7f,27.10f), new(-30.1f,26.65f),
            new(-36.7f,26.7f), new(-26.0f,27.0f), new(-33.6f,24.5f)),
        new(CasualCurtainSite, "피팅룸", 1, 1, 90,
            new(-40.6f,-20.2f), new(-42.3f,-19.85f), new(-44.6f,-18.4f), new(-44.4f,-13.6f), new(-43.4f,-24.4f)),
        new("2F 아동복 상품 보관함", "재고 보관", 1, 0, -90,
            new(-46.7f,13.4f), new(-46.3f,17.8f), new(-45.9f,23.2f), new(-45.8f,8.5f), new(-45.8f,26.6f)),
        new("2F 여행용품 진열 뒤 보관함", "진열 재고", 1, 2, 90,
            new(48.6f,-18.7f), new(48.3f,-13.5f), new(47.8f,-25.3f), new(47.1f,-28.1f), new(46.1f,-20.6f)),
        new("2F 고객센터 반품 준비칸", "반품 준비", 1, 1, 180,
            new(24.5f,-31.2f), new(26.8f,-31.0f), new(16.2f,-32.1f), new(21.2f,-29.7f), new(11.5f,-31.0f)),
        new("2F 생활서비스 직원 사물함", "직원 물품", 1, 2, 180,
            new(42.25f,-30.8f), new(37.8f,-30.7f), new(31.2f,-30.6f), new(39.5f,-40.7f), new(27.8f,-41.3f))
    };

    static int FitDepartmentHidingSpaces(Transform market, Transform parent, DressingMaterials m)
    {
        int count = 0;
        int[] floorCounts = new int[3];
        foreach (var site in DepartmentHideSites)
        {
            var rotation = Quaternion.Euler(0, site.Yaw, 0);
            Vector3 size = site.Style switch { 1 => FittingCurtainSize, 2 => new(1.45f,2.11f,1.16f), _ => new(1.45f,2.18f,1.23f) };
            var existing = parent.Find(site.Name);
            if (existing)
            {
                if (site.Name == FashionCurtainSite && existing.position.z > 27.43f)
                {
                    if (!TryMoveDepartmentFitting(existing, site.Points, size, true))
                        throw new InvalidOperationException("No clear site for the 2F fitting-room curtain outside the cross aisle.");
                    Debug.Log($"Moved the fitting curtain out of the 2F cross aisle to {existing.position:F2}.");
                }
                floorCounts[site.Floor + 1]++;
                count++;
                continue;
            }
            if (!FindDressingPocket(site.Points, size, rotation, true, out var position))
            {
                Debug.LogWarning($"No unobstructed footprint for {site.Name}");
                continue;
            }
            m ??= new DressingMaterials();
            var installation = DressAt(site.Name, parent, position, rotation,
                fitting => BuildDepartmentShelter(fitting, market, m, site, size));
            Physics.SyncTransforms();
            var spot = installation.GetComponent<HideSpot>();
            if (!DressingGround(spot.exitPoint.position, out var exit) || DressingCapsuleBlocked(exit) ||
                DressingCapsuleBlocked(spot.hidePoint.position))
                throw new InvalidOperationException($"Blocked hiding point or exit for {site.Name}");
            spot.exitPoint.position = exit;
            floorCounts[site.Floor + 1]++;
            count++;
            Debug.Log($"Hiding place {site.Name}: floor {site.Floor}, entry / exit clear at {position:F2}.");
        }
        if (Array.Exists(floorCounts, total => total < 4))
            throw new InvalidOperationException($"Expected at least four hiding places per floor. B1/1F/2F: {string.Join("/", floorCounts)}.");
        foreach (string name in new[] { FashionCurtainSite, CasualCurtainSite })
        {
            var room = parent.Find(name);
            if (room) FitFittingMirror(market, room);
        }
        Debug.Log($"Department hiding places by floor B1/1F/2F: {string.Join("/", floorCounts)}.");
        return count;
    }

    static void FitFittingMirror(Transform market, Transform room)
    {
        var mirrors = market.Find(FittingMirrors);
        if (!mirrors) mirrors = NewDressingGroup(FittingMirrors, market);
        var installed = mirrors.Find(room.name);
        if (installed) return;
        var prior = room.Find(FullLengthMirror);
        if (prior)
        {
            prior.name = room.name;
            prior.SetParent(mirrors, true);
            var surface = prior.Find("recessed full-length reflective glass").GetComponent<Renderer>().sharedMaterial;
            surface.SetFloat("_Metallic", .78f);
            surface.SetFloat("_Smoothness", .92f);
            return;
        }
        // Hang the mirror on the side jamb with clear standing room.
        float side = 1f;
        foreach (float candidate in new[] { 1f, -1f })
        {
            var approach = room.TransformPoint(new(candidate * 1.96f, 0, .035f));
            if (!DressingGround(approach, out var floor) || DressingCapsuleBlocked(floor)) continue;
            side = candidate;
            break;
        }
        var mirror = DressAt(room.name, mirrors, room.TransformPoint(new(side * .862f, 0, .035f)),
            room.rotation * Quaternion.Euler(0, -side * 90f, 0), fitting =>
            {
                var metal = ProductFinish("fitting mirror narrow satin metal frame", new(.19f,.21f,.20f), .32f, "Steel");
                var backing = ProductFinish("fitting mirror black backing", new(.10f,.11f,.105f), .19f, "Polymer");
                var silver = RetailSurface("neutral silvered fitting mirror", new(.74f,.76f,.78f), .78f, .92f);
                MerchBox("fixed mirror mounting block", new(0,1.045f,.024f), new(.655f,1.79f,.056f), backing, fitting, true);
                HandmadeProp("recessed full-length reflective glass", SoftShopEdge(new(.584f,1.68f,.012f)),
                    new(0,1.045f,-.018f), Vector3.one, silver, fitting);
                foreach (float edge in new[] { -.313f, .313f })
                    MerchBox("vertical slim mirror frame", new(edge,1.045f,-.020f), new(.026f,1.78f,.046f), metal, fitting);
                foreach (float y in new[] { .162f, 1.928f })
                    MerchBox("horizontal mirror edge", new(0,y,-.020f), new(.651f,.023f,.046f), metal, fitting);
            });
        Debug.Log($"Fitted full-length mirror beside {room.name} at {mirror.position:F2}.");
    }

    static void BuildDepartmentShelter(Transform shelter, Transform market, DressingMaterials m, HideSite site, Vector3 size)
    {
        bool curtains = site.Style == 1;
        float edge = size.x * .5f, front = -size.z * .5f + .08f;
        var skin = curtains ? m.DarkOak : site.Style == 0 ? m.Green : m.Powder;
        var spot = shelter.gameObject.AddComponent<HideSpot>();
        spot.spotName = site.Sign + " 공간";
        spot.hidePoint = DressingAnchor(shelter, "HidePoint", new(0, .025f, .15f), 180);
        spot.exitPoint = DressingAnchor(shelter, "ExitPoint", new(0, .019f, front - .74f), 180);
        spot.lockLook = false;

        var reach = DressingAnchor(shelter, MarketHideReach, new(0, 1.08f, front - .11f), 0);
        var activation = reach.gameObject.AddComponent<BoxCollider>();
        activation.size = new(size.x - .10f, 1.94f, .15f);
        activation.isTrigger = true;

        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * (edge - .025f);
            MerchBox("opaque service bay side with eased corners", new(x, size.y * .5f, .02f),
                new(.069f, size.y, size.z - .08f), skin, shelter, true);
            MerchBox("fitted enclosure metal leading trim", new(x - side * .044f, size.y * .50f, front + .007f),
                new(.039f, size.y, .083f), m.Frame, shelter);
        }
        MerchBox("solid shelter rear panel", new(0, size.y * .5f, size.z * .5f - .038f),
            new(size.x, size.y, .076f), m.Frame, shelter, true);
        MerchBox("dust canopy above hiding point", new(0, size.y - .03f, 0),
            new(size.x, .065f, size.z), skin, shelter, true);
        MerchBox("shop hiding bay raised fascia", new(0, size.y - .14f, front),
            new(size.x - .13f, .225f, .088f), skin, shelter);
        DressingLabel(shelter, market, m, site.Sign, new(0, size.y-.147f, front-.056f), .68f);
        var visual = shelter.gameObject.AddComponent<LWHideSpotVisual>();
        visual.spot = spot;
        if (curtains)
        {
            RailSegment("closed end curtain track", new(-edge + .11f, size.y - .21f, front + .038f),
                new(edge - .11f, size.y - .21f, front + .038f), .018f, m.Steel, shelter);
            var open = NewDressingGroup("parked folded fitting curtains", shelter);
            var closed = NewDressingGroup("drawn fitting curtains", shelter);
            float height = size.y - .35f;
            foreach (float side in new[] { -1f, 1f })
            {
                HandmadeProp("gathered hanging cotton", DressingCurtain(true), new(side * (edge-.208f),.11f,front+.012f),
                    new(.29f, height,.075f), m.Fabric, open);
                var fabric = HandmadeProp("drawn cloth with eye-level slit", DressingCurtain(false),
                    new(side * (edge*.50f+.028f),.11f,front+.018f), new(edge-.038f,height,.062f), m.Fabric, closed);
                var collider = fabric.AddComponent<BoxCollider>();
                collider.center = new(0,.5f,0);
                collider.size = new(.91f,1,.67f);
            }
            visual.hideWhenHidden = open.gameObject;
            visual.showWhenHidden = closed.gameObject;
            closed.gameObject.SetActive(false);
        }
        else
        {
            float width = size.x - .18f;
            var hinge = DressingAnchor(shelter, "service hiding door hinge", new(-width*.5f,0,front + .025f), 0);
            float slit = 1.64f;
            MerchBox("folded hiding door lower panel", hinge.localPosition + new Vector3(width*.5f,.82f,0),
                new(width,1.54f,.052f),skin,hinge,true);
            MerchBox("folded hiding door top panel", hinge.localPosition + new Vector3(width*.5f,1.88f,0),
                new(width,.30f,.051f),skin,hinge,true);
            foreach (float side in new[] { .045f, width-.045f })
                MerchBox("hiding door visual mullion", hinge.localPosition + new Vector3(side,slit,.0f),
                    new(.098f,.194f,.053f),skin,hinge,true);
            for (int slot = 0; slot < 5; slot++)
            {
                var louver = MerchBox("pressed cabinet ventilation fold",
                    hinge.localPosition + new Vector3(width*.50f,slit + .019f*slot-.036f,.015f),
                    new(width-.18f,.012f,.024f),m.Frame,hinge);
                louver.transform.localRotation = Quaternion.Euler(19,0,0);
            }
            var handle = hinge.localPosition + new Vector3(width-.14f,1.02f,-.045f);
            RailSegment("vertical utility door handle", handle - Vector3.up*.085f, handle + Vector3.up*.085f,
                .019f,m.Steel,hinge);
            hinge.localRotation = Quaternion.Euler(0,14,0);
            visual.doors = new[] { hinge };
            visual.idleYaw = new[] { 14f };
            visual.hiddenYaw = new[] { 0f };
        }
    }

    static Transform DressingAnchor(Transform parent, string name, Vector3 position, float yaw)
    {
        var anchor = NewDressingGroup(name, parent);
        anchor.SetLocalPositionAndRotation(position, Quaternion.Euler(0,yaw,0));
        return anchor;
    }

    static Mesh DressingCurtain(bool gathered)
    {
        return MallMesh("market_fitting_cotton_drape_" + gathered, (v,uv,t) =>
        {
            const int cols = 31, rows = 9;
            for (int row = 0; row <= rows; row++)
            for (int col = 0; col <= cols; col++)
            {
                float u = col/(float)cols, h = row/(float)rows;
                float fold = Mathf.Sin(u*(gathered?24:45) + .32f*h);
                float extra = Mathf.Sin(u*16 + h*7)*.088f;
                v.Add(new((u-.5f)*(.89f+.11f*h),h+.014f*fold*(1-h),fold*.52f+extra));
                uv.Add(new(u,h));
                if (col == cols || row == rows) continue;
                int k = row*(cols+1)+col;
                t.AddRange(new[] { k,k+cols+1,k+1,k+1,k+cols+1,k+cols+2 });
            }
            MallTwoSides(v,uv,t);
        });
    }
}
