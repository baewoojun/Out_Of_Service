using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    internal static void CleanDetachedMarketFixtures(Transform market)
    {
        int removed = RemoveLegacyFloorSigns(market);
        removed += RemoveDetachedFittingHooks(market);
        removed += RemoveObsoleteStorefrontCoffers(market);
        var florist = market.Find("B1 florist concourse pop up");
        if (florist)
            foreach (var flower in florist.Cast<Transform>().Where(node => node.name == "layered daisy flower" &&
                (node.position - new Vector3(6.262f, -4.11f, 12.316f)).sqrMagnitude < .028f).ToArray())
            {
                Object.DestroyImmediate(flower.gameObject);
                removed++;
            }
        int batches = TrimDetachedRetailBatches(market);

        var mountings = market.Find("Market fixture mountings");
        if (!mountings)
        {
            mountings = NewDressingGroup("Market fixture mountings", market);
            AddMissingShelfUprights(market, mountings);
            SupportMenswearTables(market, mountings);
            SeatLoungeSign(market);
            AnchorOverheadFixtures(market, mountings);
        }
        SeatChangingTables(market);
        SecureRemainingWallFixtures(market, mountings);
        MountStaffRoomPrint(market, mountings);
        BatchFixtureMountings(mountings);

        if (removed + batches > 0)
            Debug.Log($"{market.gameObject.scene.name}: removed {removed} detached props and trimmed {batches} batches with isolated geometry.");
    }

    static int RemoveLegacyFloorSigns(Transform market)
    {
        int removed = 0;
        foreach (var node in market.Cast<Transform>().ToArray())
        {
            Vector3 p = node.position;
            bool stairs = Mathf.Abs(Mathf.Abs(p.x) - 39f) < .02f && Mathf.Abs(p.z + 33.9f) < .09f;
            bool legacyStairBoard = stairs && (node.name is "B1 stair direction board" or
                "1F stair direction board" or "2F stair direction board");
            bool legacyStairText = stairs && node.TryGetComponent<TextMesh>(out var label) &&
                (label.text is "← 비상계단  B1 · 1F · 2F" or "B1 · 1F · 2F  비상계단 →");
            bool oldEscalatorText = node.name == "Sign - 1F  식품 · 생활 · 가전" &&
                (p - new Vector3(38f, -1.6f, -8f)).sqrMagnitude < .02f;
            bool temporaryNote = node.name == "story note - E" &&
                (p - new Vector3(4f, 1.25f, -36f)).sqrMagnitude < .02f;
            if (!(legacyStairBoard || legacyStairText || oldEscalatorText || temporaryNote)) continue;
            Object.DestroyImmediate(node.gameObject);
            removed++;
        }
        return removed;
    }

    static void BatchFixtureMountings(Transform mountings)
    {
        var pieces = mountings.Cast<Transform>().Where(t => t.TryGetComponent<MeshRenderer>(out _)).ToArray();
        if (pieces.Length == 0) return;
        var metal = ProductFinish("charcoal overhead mounting hardware", new(.16f,.175f,.177f), .45f, "Steel");
        foreach (var piece in pieces)
            if (piece.name is "fixture drop rod" or "ceiling mounting collar" or "stair lamp wall conduit")
                piece.GetComponent<MeshRenderer>().sharedMaterial = metal;

        var sectors = pieces.GroupBy(piece => new Vector3Int(Mathf.FloorToInt(piece.position.x / 20f),
            Mathf.FloorToInt((piece.position.y + 5.04f) / 5f), Mathf.FloorToInt(piece.position.z / 20f)));
        foreach (var sector in sectors)
        {
            var cell = sector.Key;
            string key = $"{cell.x}_{cell.y}_{cell.z}";
            string label = "Hardware sector " + key;
            var group = mountings.Find(label);
            if (!group) group = NewDressingGroup(label, mountings);
            foreach (var piece in sector) piece.SetParent(group, true);
            MergeMapStock(group, "MarketFixtureHardware_" + key);
        }
    }

    static void SecureRemainingWallFixtures(Transform market, Transform mountings)
    {
        if (mountings.Find("Wall fixture placement")) return;
        NewDressingGroup("Wall fixture placement", mountings);

        var roof = market.Find("roof");
        var display = market.Find("Market department displays and service recesses/2F 가디건 independent display/" +
            "clothing directional display light linear aisle practical/folded steel driver housing");
        if (display && roof && roof.TryGetComponent<MeshRenderer>(out var roofMesh) &&
            display.TryGetComponent<MeshRenderer>(out var lamp))
        {
            var b = lamp.bounds;
            foreach (int side in new[] {-1, 1})
            {
                var start = new Vector3(b.center.x + side * b.extents.x * .75f, b.max.y - .01f, b.center.z);
                var end = new Vector3(start.x, roofMesh.bounds.min.y + .008f, start.z);
                if (end.y > start.y && end.y - start.y < 1.5f)
                    RailSegment("fixture drop rod", start, end, .013f, lamp.sharedMaterial, mountings);
            }
        }

        var pilasters = market.Cast<Transform>().Where(t => t.name == "produce oak bay pilaster")
            .OrderBy(t => t.position.z).ToArray();
        for (int i = 0; i + 1 < pilasters.Length; i += 2)
        {
            var a = pilasters[i];
            var b = pilasters[i + 1];
            float span = b.position.z - a.position.z;
            if (span < 3f || span > 11f || !a.TryGetComponent<MeshRenderer>(out var finish)) continue;
            Decor("produce fascia mounting rail", PrimitiveType.Cube,
                new(-46.345f, 3.636f, (a.position.z + b.position.z) * .5f), new(.091f, .05f, span),
                finish.sharedMaterial, mountings);
        }

        var toilets = market.Find("B1 tenant - 화장실");
        if (!toilets) return;
        var bracketFinish = ProductFinish("sanitary brushed holder mounts", new(.52f,.55f,.55f), .63f, "Steel");
        foreach (var stall in toilets.Cast<Transform>().Where(node => node.name.StartsWith("B1 women stall ") ||
            node.name is "B1 men stall 0" or "B1 men stall 1"))
        {
            bool left = stall.name.StartsWith("B1 men ", StringComparison.Ordinal);
            var side = stall.Cast<Transform>().Where(node => node.name == "B1 cubicle privacy side")
                .OrderBy(node => left ? node.position.x : -node.position.x).FirstOrDefault();
            if (!side || !side.TryGetComponent<MeshRenderer>(out var panel)) continue;
            float x = left ? panel.bounds.max.x + .095f : panel.bounds.min.x - .095f;
            float z = panel.bounds.center.z + (left ? .45f : -.45f);
            Decor("cubicle tissue holder mounting arm", PrimitiveType.Cube, new(x, -4.315f, z),
                new(.205f, .044f, .055f), bracketFinish, mountings);
        }
    }

    static void MountStaffRoomPrint(Transform market, Transform mountings)
    {
        if (mountings.Find("Staff room print mounts") || !market.Find("Three-floor retail wall and fixture refit")) return;
        var holder = NewDressingGroup("Staff room print mounts", mountings);
        var clock = market.Find("staff clock rim");
        if (clock && clock.TryGetComponent<MeshRenderer>(out var rim))
            Decor("clock wall standoff", PrimitiveType.Cube, new(18.90f, 7.33f, 44.63f),
                new(.20f, .20f, .217f), rim.sharedMaterial, holder);

        var board = market.Find("staff notice cork board");
        if (board && board.TryGetComponent<MeshRenderer>(out var backing))
            foreach (float x in new[] {21.80f, 23f})
                Decor("notice board wall cleat", PrimitiveType.Cube, new(x, 7.23f, 44.65f),
                    new(.11f, .97f, .176f), backing.sharedMaterial, holder);
    }

    static int RemoveDetachedFittingHooks(Transform market)
    {
        var fitout = market.Find("Market fitting and concourse fitout");
        if (!fitout) return 0;
        int removed = 0;
        foreach (string name in new[] {"2F 여성의류 시착 커튼칸 출입구", "2F 캐주얼 의류 피팅룸 출입구"})
        {
            var entry = fitout.Find(name);
            if (!entry) continue;
            foreach (var part in entry.Cast<Transform>().Where(t => t.name is
                "short fitting room coat-hook backing" or "rounded fitting room bag hook").ToArray())
            {
                Object.DestroyImmediate(part.gameObject);
                removed++;
            }
        }
        return removed;
    }

    static int RemoveObsoleteStorefrontCoffers(Transform market)
    {
        int removed = 0;
        foreach (var shop in market.Cast<Transform>().Where(node =>
            node.name.StartsWith("B1 tenant - ", StringComparison.Ordinal) &&
            node.Find("floor-to-ceiling retail side glazing")))
        {
            // The glazing refit keeps its own frame and fascia. The earlier
            // deep window boxes project through the new open storefronts.
            foreach (var part in shop.Cast<Transform>().Where(node =>
                (node.name is "shop window coffer" or "window transom internal return") &&
                node.childCount == 0 && node.GetComponents<Component>().Length == 3 &&
                node.TryGetComponent<MeshRenderer>(out _)).ToArray())
            {
                Object.DestroyImmediate(part.gameObject);
                removed++;
            }
        }
        return removed;
    }

    static int TrimDetachedRetailBatches(Transform market)
    {
        // These fragments remained in material batches after the original
        // escalator newels, clothing racks, retail labels and planter were replaced.
        var stock = market.Cast<Transform>().Where(n => n.name.StartsWith("Stock silhouette sector ", StringComparison.Ordinal)).ToArray();
        var small = market.Cast<Transform>().Where(n => n.name.StartsWith("Small props sector ", StringComparison.Ordinal)).ToArray();
        var trim = market.Cast<Transform>().Where(n => n.name.StartsWith("Fixture structure sector ", StringComparison.Ordinal)).ToArray();

        var oldButtons = new[]
        {
            new Vector3(33.68f, -4.57f, -6.32f), new Vector3(35.32f, .43f, 6.32f),
            new Vector3(33.68f, .43f, -6.32f), new Vector3(35.32f, 5.43f, 6.32f)
        };
        int count = ClipRemnants(stock, "DetachedEscalatorCaps", "dark ceiling", oldButtons, new(.169f, .169f, .084f));
        count += ClipRemnants(stock, "DetachedApparelDome", "Evening retail fixture - shelf charcoal",
            new[] {new Vector3(-34.353f, 8.215f, 8.501f)}, new(.324f, .095f, .324f));
        count += ClipRemnants(small, "DetachedApparelHooks", "Evening retail fixture - food prep satin stainless",
            new[] {new Vector3(-34.091f, 6.755f, -23.5f), new Vector3(-34.091f, 6.755f, 9.5f)},
            new(.226f, .155f, .053f));
        count += ClipRemnants(small, "DetachedApparelTrim", "warm shop fixtures display finish",
            new[] {new Vector3(-7.247f, 5.224f, -28.067f), new Vector3(-7.443f, 5.246f, -29.786f)},
            new(.326f, .15f, .447f));
        var aisleCasters = new[]
        {
            new Vector3(-38.05f, 5.08f, 12.95f), new Vector3(-36.95f, 5.08f, 12.95f),
            new Vector3(-38.05f, 5.08f, 17.05f), new Vector3(-36.95f, 5.08f, 17.05f)
        };
        var feet = market.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.name == "low T foot")
            .Select(renderer => renderer.bounds).ToArray();
        count += ClipRemnants(small, "DetachedRackCasters", "dark ceiling",
            aisleCasters.Where(caster => feet.All(foot => foot.SqrDistance(caster) > .0064f)).ToArray(),
            new(.108f, .108f, .078f));
        count += ClipRemnants(trim, "DetachedDenimTags", "shop ink upper_denim_tag_",
            new[] {new Vector3(-13.37f, 6.152f, 10.175f), new Vector3(-12.5f, 6.152f, 10.175f),
                new Vector3(-13.37f, 6.152f, 8.825f), new Vector3(-12.5f, 6.152f, 8.825f),
                new Vector3(-11.63f, 6.152f, 8.825f)},
            new(.124f, .05f, .008f));
        var lily = new[] {new Vector3(-5.285f, -4.305f, 14.255f)};
        foreach (string material in new[] {"florist leaf satin 0", "peace lily ivory spathe", "warm shop fixtures display finish"})
            count += ClipRemnants(small, "DetachedLilyStems", material, lily, new(.11f, .36f, .12f));
        return count;
    }

    static int ClipRemnants(Transform[] candidates, string stamp, string material, Vector3[] centers, Vector3 size)
    {
        var boxes = centers.Select(center => new Bounds(center, size)).ToArray();
        var sources = candidates.Where(n => n.TryGetComponent<MeshRenderer>(out var renderer) &&
            boxes.Any(box => box.Intersects(renderer.bounds)));
        return ClipStoredTriangles(sources, stamp, point => boxes.Any(box => box.Contains(point)),
            m => m.name.StartsWith(material, StringComparison.Ordinal));
    }

    static void AddMissingShelfUprights(Transform market, Transform mountings)
    {
        AddUprights("B1 tenant - 바른 안경", "optical wall presentation shelf");
        AddUprights("B1 tenant - 모아 뷰티", "beauty perimeter shelf");

        void AddUprights(string tenant, string fixture)
        {
            var shop = market.Find(tenant);
            if (!shop) return;
            var bays = shop.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.name == fixture &&
                renderer.bounds.size.z > 1.8f && renderer.bounds.size.x < 1f)
                .GroupBy(renderer => (Mathf.RoundToInt(renderer.bounds.center.x * 10f),
                    Mathf.RoundToInt(renderer.bounds.center.z * 10f)));
            foreach (var bay in bays)
            {
                var shelf = bay.First();
                var bounds = shelf.bounds;
                float top = bay.Max(renderer => renderer.bounds.max.y);
                if (top < -4.5f || top > -2.55f) continue;
                float back = bounds.center.x > shop.position.x ? bounds.max.x - .055f : bounds.min.x + .055f;
                foreach (float end in new[] {-.83f, .83f})
                    Decor("floor-standing display upright", PrimitiveType.Cube, new(back, (top - 5f) * .5f, bounds.center.z + end),
                        new(.075f, top + 5f, .074f), shelf.sharedMaterial, mountings);
            }
        }
    }

    static void SupportMenswearTables(Transform market, Transform mountings)
    {
        var rack = market.Find("남성의류 rack");
        if (!rack) return;
        foreach (var top in rack.GetComponentsInChildren<MeshRenderer>().Where(renderer =>
            renderer.name == "veneered nesting table top" && Mathf.Abs(renderer.bounds.center.x + 7.5f) < .23f &&
            renderer.bounds.center.z > -27.5f && renderer.bounds.center.z < -24f))
        {
            Bounds bounds = top.bounds;
            float height = bounds.min.y - 5f + .015f;
            foreach (int x in new[] {-1, 1})
                foreach (int z in new[] {-1, 1})
                    Decor("nesting table floor-standing leg", PrimitiveType.Cube,
                        new(bounds.center.x + x * (bounds.extents.x - .066f), 5f + height * .5f,
                            bounds.center.z + z * (bounds.extents.z - .066f)),
                        new(.05f, height, .05f), top.sharedMaterial, mountings);
        }
    }

    static void SeatLoungeSign(Transform market)
    {
        var lounge = market.Find("B1 north waiting lounge");
        if (!lounge) return;
        var sign = lounge.Cast<Transform>().FirstOrDefault(node =>
            node.name == "map finish plaque - B1  쉼터  /  카페 · 편의시설");
        var wall = market.Find("B1 north lounge timber ceiling/fixed acoustic timber lounge wall");
        if (!sign || !wall || !wall.TryGetComponent<MeshRenderer>(out var backing)) return;
        var frame = sign.Find("thin framed wayfinding plate");
        if (!frame || !frame.TryGetComponent<MeshRenderer>(out var front)) return;
        Vector3 offset = new(0, backing.bounds.max.y - front.bounds.max.y - .03f,
            backing.bounds.min.z - front.bounds.max.z + .003f);
        if (offset.sqrMagnitude <= 2.25f) sign.position += offset;
    }

    static void SeatChangingTables(Transform market)
    {
        foreach (string floor in new[] {"1F", "2F"})
        {
            var suite = market.Find(floor + " public restroom suite");
            if (!suite) continue;
            var table = suite.Find("folded family changing table");
            var divider = suite.Find("Two public restroom entrances/restroom back cubicle divider");
            if (!table || !divider || !table.TryGetComponent<MeshRenderer>(out var front) ||
                !divider.TryGetComponent<MeshRenderer>(out var wall)) continue;

            float z = Mathf.Min(front.bounds.center.z, wall.bounds.max.z - front.bounds.extents.z - .09f);
            float x = wall.bounds.min.x - front.bounds.max.x + .003f;
            var offset = new Vector3(x, 0, z - front.bounds.center.z);
            if (offset.sqrMagnitude > .000001f && offset.sqrMagnitude < 1.7f) table.position += offset;
        }
    }

    static void AnchorOverheadFixtures(Transform market, Transform mountings)
    {
        var renderers = market.GetComponentsInChildren<MeshRenderer>();
        Bounds[] ceilings = renderers.Where(renderer => renderer.enabled &&
            (renderer.name == "roof" || renderer.name == "plain slab soffit" ||
                renderer.name.Contains("ceiling", StringComparison.OrdinalIgnoreCase)))
            .Select(renderer => renderer.bounds)
            .Where(b => b.size.x >= .65f && b.size.z >= .65f && b.size.y <= .45f).ToArray();

        foreach (var renderer in renderers)
        {
            string name = renderer.name;
            var bounds = renderer.bounds;
            bool linear = name is "suspended fitted bulkhead between retail bays" or
                "정육 prep room fluorescent light aluminium channel" or "수산 prep room fluorescent light aluminium channel" or
                "recessed accessory bay display strip aluminium channel" or
                "recessed travel storage shelf display strip aluminium channel" or "customer reception inset strip aluminium channel";
            bool fitting = name.EndsWith(" recessed fitting", StringComparison.Ordinal) ||
                name is "showroom reflector lens" or "upper floor night lamp suspended fitting" or
                "night light at central aisle crossing housing" or "customer service closing lamp housing" or
                "orchard track lamp suspended fitting" or "meat counter closing lamp warm diffuser" or
                "appliance night display opal diffuser" or "book stall reading pool opal diffuser";
            fitting |= name == "north lounge night pool opal diffuser" && bounds.center.x < 0f;
            bool overheadPin = name is "butcher wall rail top saddle" or "restroom sign suspension plate" or "fixture suspension stem";
            if (!(linear || fitting || overheadPin) || !renderer.enabled || !renderer.sharedMaterial) continue;

            // Use each fixture's top face and only slabs above the same floor.
            // Across atrium and escalator openings there is no local slab to mount to.
            Vector3 span = bounds.size.x >= bounds.size.z ? Vector3.right * bounds.extents.x :
                Vector3.forward * bounds.extents.z;
            Vector3 top = new(bounds.center.x, bounds.max.y, bounds.center.z);
            if (linear && span.sqrMagnitude > .25f)
            {
                AddAnchor(top - span * .69f, renderer.sharedMaterial, .011f);
                AddAnchor(top + span * .69f, renderer.sharedMaterial, .011f);
            }
            else
            {
                if (AddAnchor(top, renderer.sharedMaterial, overheadPin ? .015f : .021f)) continue;
                var tower = renderer.transform.parent;
                if (tower.name.EndsWith(" emergency stairs B1-1F-2F", StringComparison.Ordinal) &&
                    (name.Contains(" stair lamp ", StringComparison.Ordinal) || name.Contains(" mid landing practical ", StringComparison.Ordinal)))
                    MountStairLamp(renderer, top, tower, mountings);
            }
        }

        bool AddAnchor(Vector3 from, Material material, float radius)
        {
            if (from.y > 0f && Mathf.Abs(from.x) < 7.1f && Mathf.Abs(from.z) < 10.1f) return true;
            float ceiling = float.PositiveInfinity;
            foreach (var bounds in ceilings)
                if (from.x > bounds.min.x + .025f && from.x < bounds.max.x - .025f &&
                    from.z > bounds.min.z + .025f && from.z < bounds.max.z - .025f &&
                    bounds.max.y >= from.y - .05f)
                    ceiling = Mathf.Min(ceiling, bounds.min.y);

            float gap = ceiling - from.y;
            if (gap < .065f) return true;
            if (gap > 1.95f) return false;
            var end = new Vector3(from.x, ceiling, from.z);
            RailSegment("fixture drop rod", from - Vector3.up * .009f, end + Vector3.up * .006f,
                radius, material, mountings);
            Decor("ceiling mounting collar", PrimitiveType.Cube, end - Vector3.up * .011f,
                new(radius * 5f, .028f, radius * 5f), material, mountings);
            return true;
        }
    }

    static void MountStairLamp(MeshRenderer lamp, Vector3 origin, Transform tower, Transform mountings)
    {
        foreach (var member in tower.Cast<Transform>())
        {
            if (!(member.name.EndsWith(" stair back enclosure", StringComparison.Ordinal) ||
                member.name.EndsWith(" entry lintel", StringComparison.Ordinal)) ||
                !member.TryGetComponent<MeshRenderer>(out var wall)) continue;
            var bounds = wall.bounds;
            if (origin.x < bounds.min.x || origin.x > bounds.max.x || origin.y < bounds.min.y || origin.y > bounds.max.y) continue;
            float z = Mathf.Clamp(origin.z, bounds.min.z, bounds.max.z);
            if (Mathf.Abs(origin.z - z) > 1.15f || Mathf.Abs(origin.z - z) < .15f) continue;
            var wallEnd = new Vector3(origin.x, origin.y, z);
            RailSegment("stair lamp wall conduit", origin - Vector3.up * .013f, wallEnd, .028f,
                lamp.sharedMaterial, mountings);
            return;
        }
    }
}
