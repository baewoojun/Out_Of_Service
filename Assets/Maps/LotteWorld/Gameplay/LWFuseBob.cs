// LWFuseBob.cs — 퓨즈가 눈에 띄게 천천히 돌며 위아래로 떠 있음 (모양만, 줍기는 MarketInteractable Kind.Fuse)
using UnityEngine;

namespace LotteWorld.Gameplay
{
    public class LWFuseBob : MonoBehaviour
    {
        public Transform visual;
        public float spinSpeed = 60f, bobHeight = 0.08f, bobSpeed = 2f;
        Vector3 basePos;
        void Awake() { if (!visual) visual = transform; basePos = visual.localPosition; }
        void Update()
        {
            visual.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }
    }
}
