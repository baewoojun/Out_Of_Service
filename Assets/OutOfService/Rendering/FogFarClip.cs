// FogFarClip.cs - 플레이어 카메라가 그리는 끝(far)을, 안개가 화면을 다 가리는 거리보다 멀지 않게 둔다.
//
// 왜: 롯데월드는 전원이 들어오기 전 밤 안개(지수제곱, 짙기 .075)가 약 37 m 에서 빛을 거의 다(99.95%) 가리는데,
//     카메라는 120 m 까지 그려서 어차피 안개색으로 칠해질 건물·놀이기구를 GPU 가 다 그리고 있었다.
//     (12-22 측정, 인텔 내장 GPU 1080p: 무거운 방향 네 곳 평균 9.7 ms 줄어듦, 스크린숏은 8비트에서 같음)
// 어떻게: 매 프레임 지금 안개 짙기로 '다 가려지는 거리'를 셈해 far 를 그 거리로 줄인다.
//   - 장면에 저장된 far 보다 길게 늘리지는 않는다.
//   - 40 m 보다 짧게는 줄이지 않는다 (안개를 안 받는 투명 재질이 있어서, 화면이 같은 것을 확인한 거리까지만).
//   - 전원이 들어와 안개가 옅어지면(ParkPowerOn, 짙기 .0225) 다 가려지는 거리가 122 m 가 되어 far 는 원래 120 m 로 돌아간다.
//   그래서 지금 바뀌는 곳은 '전원 전 롯데월드·매직아일랜드' 하나뿐이다 (마트는 안개 짙기 .038 이면 72 m 까지 보이므로 장면 far 54 m 그대로).
// 끄려면 이 파일을 지우면 된다.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    [DisallowMultipleComponent]
    public sealed class FogFarClip : MonoBehaviour
    {
        const float ExpSquaredHidden = 2.75f;   // 지수제곱 안개: exp(-(2.75)²) ≈ 0.05% 만 남는 거리 = 2.75 / 짙기
        const float ExpHidden = 7.6f;           // 지수 안개: exp(-7.6) ≈ 0.05%
        const float MinFar = 40f;

        Camera view;
        float sceneFar;          // 장면에 저장된 far (다른 코드가 far 를 바꾸면 그 값으로 바뀜)
        float lastSet = -1f;     // 이 컴포넌트가 마지막으로 넣은 값

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var player = MarketPlayer.Instance;
            if (player && player.viewCamera && !player.viewCamera.TryGetComponent<FogFarClip>(out _))
                player.viewCamera.gameObject.AddComponent<FogFarClip>();
        }

        void Awake()
        {
            view = GetComponent<Camera>();
            sceneFar = view.farClipPlane;
        }

        void LateUpdate()
        {
            // 다른 코드(벤치마크 -lwfar 등)가 far 를 직접 바꿨으면 그 값을 새 기준으로 삼는다
            if (!Mathf.Approximately(view.farClipPlane, lastSet)) sceneFar = view.farClipPlane;
            float far = sceneFar;
            if (RenderSettings.fog)
            {
                float density = RenderSettings.fogDensity;
                switch (RenderSettings.fogMode)
                {
                    case FogMode.ExponentialSquared: if (density > 0f) far = ExpSquaredHidden / density; break;
                    case FogMode.Exponential: if (density > 0f) far = ExpHidden / density; break;
                    case FogMode.Linear: far = RenderSettings.fogEndDistance; break;
                }
            }
            view.farClipPlane = lastSet = Mathf.Min(sceneFar, Mathf.Max(MinFar, far));
        }
    }
}
