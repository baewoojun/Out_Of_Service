// UniNav.cs — 미리 구운 길찾기 바닥(NavMeshData)을 씬이 열려 있는 동안 얹어 둔다. 괴물이 NavMeshAgent 로 다닐 바닥이다.
//   다시 굽기: 메뉴 Tools > University > 길찾기 바닥 다시 굽기 (Editor/UniTools.cs)
using UnityEngine;
using UnityEngine.AI;

namespace Hanul
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]   // NavMeshAgent 가 켜지기 전에
    public sealed class UniNav : MonoBehaviour
    {
        public NavMeshData data;
        [Tooltip("길찾기 바닥을 굽지 않을 상자(월드). 셔터 밖 현관이나 막아 둔 계단참처럼 아무도 못 가는 곳이다. 굽는 도구(Editor/UniTools.cs)만 읽는다")]
        public Bounds[] noWalk = System.Array.Empty<Bounds>();
        NavMeshDataInstance instance;

        void OnEnable() { if (data) instance = NavMesh.AddNavMeshData(data); }
        void OnDisable() { instance.Remove(); }
    }
}
