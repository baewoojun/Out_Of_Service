using UnityEngine;

namespace OutOfService
{
    public class MarketSwingDoor : MonoBehaviour
    {
        public float openAngle = 95f;
        public float speed = 180f;
        public bool isOpen;
        public bool holdForPlayer;
        [Tooltip("켜면 플레이어 반대쪽으로 열린다 (앞에서 열면 뒤로, 뒤에서 열면 앞으로). openAngle 의 크기만 쓴다")]
        public bool awayFromPlayer;
        [Tooltip("켜면 피벗의 로컬 Y 대신 세상 위쪽을 경첩 축으로 쓴다. 블렌더 FBX 처럼 피벗이 X 로 90° 누워 있으면 로컬 Y 가 수평이라 문짝이 제자리에서 옆으로 굴러가듯 돈다")]
        public bool worldUpHinge;
        [Tooltip("비워 두면 합성 '철컥 끼이익'. 넣으면 열 때 이 소리")] public AudioClip openClip;
        [Tooltip("비워 두면 합성 '철컥 끼이익'. 넣으면 닫을 때 이 소리")] public AudioClip closeClip;
        float openSign = 1f;
        Quaternion closedRotation;
        Quaternion targetRotation;
        bool previousOpen, moving;
        bool clearanceShown;
        BoxCollider[] movingBoxes;
        MarketPlayer lastPlayer;
        CharacterController playerBody;

        void Awake()
        {
            closedRotation = transform.localRotation;
            previousOpen = isOpen;
            targetRotation = closedRotation * Swing(isOpen ? openAngle * openSign : 0f);
            moving = Quaternion.Angle(closedRotation, targetRotation) > .001f;
            if (holdForPlayer) movingBoxes = GetComponentsInChildren<BoxCollider>();
        }

        void Update()
        {
            // Keep direct state changes working as well as Toggle(), including
            // reversing a door in mid-swing. Resting doors do not dirty transforms
            // and collider poses every frame.
            if (previousOpen != isOpen)
            {
                previousOpen = isOpen;
                targetRotation = closedRotation * Swing(isOpen ? openAngle * openSign : 0f);
                moving = true;
                clearanceShown = false;
            }
            if (!moving) return;
            var current = transform.localRotation;
            var rotation = Quaternion.RotateTowards(current, targetRotation, speed * Time.deltaTime);
            if (holdForPlayer && PlayerNearDoor())
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Quaternion.Angle(current, rotation) / 5f));
                for (int i = 1; i <= steps; i++)
                {
                    var next = Quaternion.Slerp(current, rotation, (float)i / steps);
                    if (TouchesPlayer(next))
                    {
                        if (isOpen && !clearanceShown)
                        {
                            clearanceShown = true;
                            HudMessage.Show("방화문이 열리는 쪽에서 조금 물러나세요.");
                        }
                        return;
                    }
                    transform.localRotation = next;
                }
            }
            moving = Quaternion.Angle(rotation, targetRotation) > .001f;
            transform.localRotation = moving ? rotation : targetRotation;
        }

        // 닫힌 자세 기준 로컬 회전: 경첩 축(로컬 Y, 또는 세상 위쪽을 로컬로 옮긴 것)으로 a 도
        Quaternion Swing(float a)
        {
            if (!worldUpHinge) return Quaternion.Euler(0f, a, 0f);
            var parentRot = transform.parent ? transform.parent.rotation : Quaternion.identity;
            return Quaternion.AngleAxis(a, Quaternion.Inverse(parentRot * closedRotation) * Vector3.up);
        }

        // 두 방향으로 돌려 봐서 문짝 가운데가 플레이어에게서 더 멀어지는 쪽을 고른다 (경첩 방향·좌우 대칭 문 모두 맞음)
        float SignAwayFromPlayer(Vector3? actor = null)
        {
            var player = MarketPlayer.Instance;
            if (!player) return 1f;
            var rends = GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return 1f;
            var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
            var parentRot = transform.parent ? transform.parent.rotation : Quaternion.identity;
            var closedWorld = parentRot * closedRotation;
            // 지금(닫힌) 자세 기준 문짝 가운데를 경첩에서 본 벡터
            var leaf = Quaternion.Inverse(transform.rotation) * (b.center - transform.position);
            Vector3 p = actor ?? player.transform.position;
            Vector3 plus = transform.position + closedWorld * (Swing(Mathf.Abs(openAngle)) * leaf);
            Vector3 minus = transform.position + closedWorld * (Swing(-Mathf.Abs(openAngle)) * leaf);
            float s = (plus - p).sqrMagnitude >= (minus - p).sqrMagnitude ? 1f : -1f;
            return openAngle < 0f ? -s : s;   // openAngle * openSign 이 고른 방향이 되게
        }

        bool PlayerNearDoor()
        {
            var player = MarketPlayer.Instance;
            if (!player || (player.transform.position - transform.position).sqrMagnitude > 9f) return false;
            if (player != lastPlayer)
            {
                lastPlayer = player;
                playerBody = player.GetComponent<CharacterController>();
            }
            return playerBody && playerBody.enabled;
        }

        bool TouchesPlayer(Quaternion localRotation)
        {
            var pivot = transform.position;
            var desiredRotation = transform.parent ? transform.parent.rotation * localRotation : localRotation;
            var delta = desiredRotation * Quaternion.Inverse(transform.rotation);
            // The controller depenetrates against moving boxes with its skin width.
            // Test its upright footprint plus that margin before advancing a stair door.
            var playerBounds = playerBody.bounds;
            float clearance = playerBounds.extents.x + playerBody.skinWidth;
            foreach (var box in movingBoxes)
            {
                if (!box || !box.enabled || box.isTrigger) continue;
                var boxTransform = box.transform;
                var center = pivot + delta * (boxTransform.TransformPoint(box.center) - pivot);
                var rotation = delta * boxTransform.rotation;
                var offset = Quaternion.Inverse(rotation) * (playerBounds.center - center);
                var scale = boxTransform.lossyScale;
                var half = Vector3.Scale(box.size * .5f,
                    new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                if (Mathf.Abs(offset.y) > half.y + playerBounds.extents.y) continue;
                float x = Mathf.Max(0f, Mathf.Abs(offset.x) - half.x);
                float z = Mathf.Max(0f, Mathf.Abs(offset.z) - half.z);
                if (x * x + z * z < clearance * clearance) return true;
            }
            return false;
        }

        /// <summary>다른 스크립트가 문짝을 직접 돌려 연 뒤 부른다 (롯데월드 스폰 성문 연출). 지금 자세를 "열림"으로 받아서 [E] 한 번이면 닫힌다.</summary>
        public void MarkOpened()
        {
            var now = transform.localRotation;
            float plus = Quaternion.Angle(closedRotation * Swing(openAngle), now);
            float minus = Quaternion.Angle(closedRotation * Swing(-openAngle), now);
            openSign = plus <= minus ? 1f : -1f;
            isOpen = previousOpen = true;
            targetRotation = now;
            moving = false;
        }

        internal int OpeningDirection(Vector3 actor) => awayFromPlayer && SignAwayFromPlayer(actor) < 0f ? -1 : 1;

        public void Toggle() => ToggleFrom(null);

        internal void ToggleFrom(int? direction)
        {
            if (!isOpen && awayFromPlayer) openSign = direction ?? SignAwayFromPlayer();
            isOpen = !isOpen;
            NoiseEvents.Emit(transform.position, 8f, gameObject);
            var clip = isOpen ? openClip : closeClip;
            if (clip) MarketDoorSound.Play(transform.position, clip);
            else MarketDoorSound.Play(transform.position, false);
        }
    }
}
