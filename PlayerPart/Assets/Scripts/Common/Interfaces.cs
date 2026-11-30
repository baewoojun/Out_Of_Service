using System;
using UnityEngine;

namespace OutOfService
{
    /// <summary>E 키로 상호작용할 수 있는 오브젝트 (아이템, 숨기 장소, 문 등)</summary>
    public interface IInteractable
    {
        /// <summary>HUD에 띄울 문구. 예: "[E] 바나나우유 줍기"</summary>
        string GetPrompt(PlayerInteractor interactor);
        bool CanInteract(PlayerInteractor interactor);
        void Interact(PlayerInteractor interactor);
    }

    /// <summary>괴물 공격 등 데미지를 받을 수 있는 대상. 괴물 AI 담당(배우준)과의 연동 지점.</summary>
    public interface IDamageable
    {
        void TakeDamage(float amount, GameObject source);
    }

    /// <summary>
    /// 소음 이벤트 버스. 소음 시스템(배우준) 쪽 괴물 AI 가 OnNoise 를 구독하면 된다.
    /// 플레이어 발소리(달리기), 아이템 낙하 등에서 Emit 호출.
    /// </summary>
    public static class NoiseEvents
    {
        /// <summary>(발생 위치, 들리는 반경, 발생 주체)</summary>
        public static event Action<Vector3, float, GameObject> OnNoise;

        public static void Emit(Vector3 position, float radius, GameObject source)
        {
            if (OnNoise != null) OnNoise(position, radius, source);
        }
    }
}
