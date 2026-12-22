// UniElevatorButton.cs — 엘리베이터 단추. 복도의 부르기 단추와 칸 안의 층 단추에 같이 쓴다.
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniElevatorButton : MonoBehaviour, IInteractable
    {
        public UniElevator elevator;
        [Tooltip("이 단추가 부르는 층 (0 = 지하 1층)")] public int floor;
        [Tooltip("칸 안 단추인지 (안내 문구가 다르다)")] public bool inCar;
        [Tooltip("누르면 밝아지는 숫자판. 없어도 된다")] public Renderer face;
        public Color idle = new Color(0.34f, 0.32f, 0.28f), lit = new Color(1f, 0.62f, 0.16f);
        public AudioClip click;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        bool shown;

        void Start()
        {
            block = new MaterialPropertyBlock();
            if (face) { UniElevator.Cell(face, block, floor); Tint(false); }
        }

        void Update()
        {
            if (!face || !elevator || !elevator.Powered) return;
            bool on = elevator.Requested(floor);
            if (on != shown) Tint(on);
        }

        void Tint(bool on)
        {
            shown = on;
            face.GetPropertyBlock(block);
            block.SetColor(BaseColor, on ? lit : idle);
            block.SetColor(Emission, on ? lit * 1.6f : Color.black);
            face.SetPropertyBlock(block);
        }

        public string GetPrompt(PlayerInteractor interactor)
        {
            if (!inCar) return "[E] 엘리베이터 부르기";
            return "[E] " + elevator.stops[floor].label + "으로 가기";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            var g = MarketGame.Instance;
            return isActiveAndEnabled && elevator && (g == null || (!g.failed && !g.finished));
        }

        public void Interact(PlayerInteractor interactor)
        {
            UniSound.At(click, transform.position, 0.5f, 1f, 8f);
            elevator.Request(floor);
        }
    }
}
