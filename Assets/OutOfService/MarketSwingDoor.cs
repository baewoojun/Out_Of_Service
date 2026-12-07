using UnityEngine;

namespace OutOfService
{
    public class MarketSwingDoor : MonoBehaviour
    {
        public float openAngle = 95f;
        public float speed = 180f;
        public bool isOpen;
        public bool holdForPlayer;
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
            targetRotation = closedRotation * Quaternion.Euler(0f, isOpen ? openAngle : 0f, 0f);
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
                targetRotation = closedRotation * Quaternion.Euler(0f, isOpen ? openAngle : 0f, 0f);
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

        public void Toggle()
        {
            isOpen = !isOpen;
            NoiseEvents.Emit(transform.position, 8f, gameObject);
            MarketDoorSound.Play(transform.position, false);
        }
    }
}
