// UniFuseSpot.cs — 퓨즈가 놓인 자리. 저장에 쓰는 이름과, 이 퓨즈를 주운 뒤 죽었을 때 다시 시작할 자리를 갖는다.
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniFuseSpot : MonoBehaviour
    {
        [Tooltip("저장에 쓰는 이름 (방 번호). 바꾸면 예전 저장과 이어지지 않는다")] public string id;
        [Tooltip("이 퓨즈를 주운 뒤 다시 시작할 자리 (발 위치와 방향)")] public Transform respawn;

        MarketInteractable fuse;
        public MarketInteractable Fuse { get { if (!fuse) fuse = GetComponentInChildren<MarketInteractable>(true); return fuse; } }

        void OnDrawGizmos()
        {
            if (!respawn) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(respawn.position, 0.2f);
            Gizmos.DrawRay(respawn.position, respawn.forward * 0.6f);
        }
    }
}
