using UnityEngine;

namespace OutOfService
{
    internal static class MarketExterior
    {
        internal const string CollisionName = "Market exterior collision backing";
        const float HalfWidth = 50.02f;
        const float HalfDepth = 45.02f;
        const float FloorBackingTop = -5.40f;
        const float RoofBackingBottom = 10.10f;
        const float Thickness = .34f;
        const float BackupCenterY = (FloorBackingTop + RoofBackingBottom) * .5f;
        const float FullWidth = (HalfWidth + Thickness) * 2f;
        const float FullDepth = (HalfDepth + Thickness) * 2f;
        const float FullHeight = RoofBackingBottom - FloorBackingTop + Thickness * 2f;

        // The visible walls and slabs remain the primary collision surfaces.
        // These six boxes overlap behind them, including the floor and roof joints.
        internal static readonly Bounds[] CollisionBoxes =
        {
            new(new Vector3(-HalfWidth - Thickness * .5f, BackupCenterY, 0), new Vector3(Thickness, FullHeight, FullDepth)),
            new(new Vector3(HalfWidth + Thickness * .5f, BackupCenterY, 0), new Vector3(Thickness, FullHeight, FullDepth)),
            new(new Vector3(0, BackupCenterY, -HalfDepth - Thickness * .5f), new Vector3(FullWidth, FullHeight, Thickness)),
            new(new Vector3(0, BackupCenterY, HalfDepth + Thickness * .5f), new Vector3(FullWidth, FullHeight, Thickness)),
            new(new Vector3(0, FloorBackingTop - Thickness * .5f, 0), new Vector3(FullWidth, Thickness, FullDepth)),
            new(new Vector3(0, RoofBackingBottom + Thickness * .5f, 0), new Vector3(FullWidth, Thickness, FullDepth))
        };

        // A player who reaches the underside backing must be moved to a usable floor.
        internal static bool IsOutside(Vector3 feet) =>
            Mathf.Abs(feet.x) > HalfWidth || Mathf.Abs(feet.z) > HalfDepth ||
            feet.y < FloorBackingTop + .15f || feet.y > RoofBackingBottom - .06f;
    }
}
