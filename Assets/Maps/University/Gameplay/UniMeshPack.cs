// UniMeshPack.cs — 대학교 맵의 메시를 담는 통. 글자 대신 이진으로 저장돼서 파일이 작다 (메시는 이 파일의 하위 에셋)
using UnityEngine;

namespace Hanul
{
    [PreferBinarySerialization]
    public class UniMeshPack : ScriptableObject { }
}
