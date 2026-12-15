using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace OutOfService
{
    internal static class MarketDirectory
    {
        internal const string BasementFuse = "facilities";
        internal const string GroceryFuse = "freezer";
        internal const string FashionFuse = "fitting";

        internal readonly struct Block
        {
            internal readonly string Label;
            internal readonly Rect Bounds;
            internal readonly bool Service;

            internal Block(string label, float x, float z, float width, float depth, bool service = false)
            {
                Label = label;
                Bounds = new Rect(x, z, width, depth);
                Service = service;
            }
        }

        internal readonly struct SearchZone
        {
            internal readonly Block Block;
            internal readonly string Id;

            internal SearchZone(string id, Block block)
            {
                Id = id;
                Block = block;
            }
        }

        internal static readonly string[] Floors = { "B1", "1F", "2F" };

        internal static readonly SearchZone[] Search =
        {
            new(BasementFuse, new("시설 관리실", 32, -23, 16, 14, true)),
            new(GroceryFuse, new("냉동 창고", 34, 32, 15, 12, true)),
            new(FashionFuse, new("의류 · 피팅룸", -46, 15, 28, 23))
        };

        internal static readonly Block[][] Rooms =
        {
            new Block[]
            {
                new("카페", -26, -23, 16, 14), new("식당", -26, -3, 16, 14),
                new("화장실", -26, 17, 16, 14, true), new("약국", 10, -23, 16, 14),
                new("화원", 10, -3, 16, 14), new("세탁·수선", 10, 17, 16, 14),
                new("공동창고", -48, -23, 16, 14, true), new("식음료 입고", -48, -3, 16, 14, true),
                new("매장 비품실", -48, 17, 16, 14, true), new("직원 준비실", 32, 17, 16, 14, true),
                new("뷰티", -37, -44, 14, 16), new("안경", -17, -44, 14, 16),
                new("모바일", 3, -44, 14, 16), new("보관", 23, -44, 14, 16)
            },
            new Block[]
            {
                new("베이커리", -48, -29, 20, 10), new("과일 · 채소", -48, -18, 22, 34),
                new("정육 · 수산", -48, 25, 27, 18), new("라면 · 조미료", -18, -16, 26, 16),
                new("가공식품", -18, 4, 26, 16), new("냉장 · 냉동", -18, 24, 26, 18),
                new("생활용품", 12, -10, 17, 29), new("음료 · 생수", 12, 24, 18, 18),
                new("가전", 32, -26, 16, 15), new("물품창고", 34, 13, 15, 17, true),
                new("계산대", -24, -37, 48, 9)
            },
            new Block[]
            {
                new("의류", -47, -31, 34, 41), new("신발 · 잡화", -15, 15, 28, 23),
                new("고객센터", 11, -30, 18, 16), new("여행용품", 32, -31, 16, 17),
                new("생활 잡화", 30, 12, 18, 25)
            }
        };

        internal static readonly Block[] Stairs =
        {
            new("서쪽 계단", -49, -42, 6, 9, true),
            new("동쪽 계단", 43, -42, 6, 9, true)
        };

        internal static readonly Block Escalators = new("승강", 34, -8, 8, 16);
        internal static readonly Rect Atrium = new(-7, -10, 14, 20);
        internal static int Floor(float feetY) => Mathf.Clamp(Mathf.RoundToInt(feetY / 5f) + 1, 0, 2);
    }
}
