using System;
using UnityEngine;

namespace OutOfService
{
    // Authored levels for static Homeway shelf batches. Both share a renderer,
    // original material and bounds. No geometry is generated during play.
    public sealed class MarketClosingStock : ScriptableObject
    {
        [Serializable]
        public struct Level
        {
            public Mesh full, distant;
            public float range;
        }
        public Level[] levels;
        public Level[] apparel;
    }
}
