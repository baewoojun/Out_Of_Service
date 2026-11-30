using System.Collections.Generic;
using UnityEngine;

namespace OutOfService
{
    public sealed class MarketEscalator : MonoBehaviour
    {
        public const int TreadCount = 40;
        public const float Pitch = .29f;
        public const float HalfBand = TreadCount * Pitch * .5f;
        public const float Comb = 5.54f;
        public const float HorizontalSpeed = .62f;
        public int direction = 1;
        public Transform[] treads;
        public SkinnedMeshRenderer band;
        static readonly List<MarketEscalator> lanes = new();
        static CharacterController riderController;
        static int lastRideFrame = -1;

        public static float Rise(float z) => Mathf.Clamp((z + 5f) * .5f, 0f, 5f);

        public static Vector3 TreadPosition(int index, float phase)
        {
            float z = -HalfBand + Mathf.Repeat(index * Pitch + phase, 2f * HalfBand);
            return new Vector3(0, Rise(z) + .042f, z);
        }

        void OnEnable() => lanes.Add(this);
        void OnDisable() => lanes.Remove(this);

        void LateUpdate()
        {
            CarryGroundedRider();
            if (!band) return;
            if (!band.isVisible)
            {
                var rider = MarketPlayer.Instance;
                if (!rider || (rider.transform.position - transform.position).sqrMagnitude > 15f * 15f) return;
            }
            float phase = (float)((Time.timeAsDouble * HorizontalSpeed * direction) % (2f * HalfBand));
            for (int i = 0; i < treads.Length; i++)
                treads[i].localPosition = TreadPosition(i, phase);
        }

        // The belt drives its own passengers in the map scene. The existing
        // first-person controller and its input/settings stay independent.
        void CarryGroundedRider()
        {
            var rider = MarketPlayer.Instance;
            var game = MarketGame.Instance;
            if (!rider || !rider.isActiveAndEnabled || !game || game.finished || game.failed ||
                MarketSettings.InputBlocked || Time.deltaTime <= 0 || lastRideFrame == Time.frameCount)
                return;

            if (!riderController || riderController.gameObject != rider.gameObject)
                riderController = rider.GetComponent<CharacterController>();
            if (!riderController || !riderController.enabled || !riderController.isGrounded)
                return;

            var capsule = riderController.bounds;
            var feet = new Vector3(capsule.center.x, capsule.min.y, capsule.center.z);
            var travel = TravelAlongBelt(feet, Time.deltaTime);
            if (travel.sqrMagnitude < .00000001f) return;
            // The walking ramp supplies the vertical rise through collision.
            // Maintain ground contact while a separate move drives the belt.
            float groundContact = Mathf.Max(.008f, 2f * Time.deltaTime);
            riderController.Move(new Vector3(travel.x, -groundContact, travel.z));
            lastRideFrame = Time.frameCount;
        }
        public static Vector3 Travel(Vector3 feet, float seconds)
        {
            foreach (var lane in lanes)
            {
                var travel = lane.TravelAlongBelt(feet, seconds);
                if (travel != Vector3.zero) return travel;
            }
            return Vector3.zero;
        }

        Vector3 TravelAlongBelt(Vector3 feet, float seconds)
        {
            var local = transform.InverseTransformPoint(feet);
            if (Mathf.Abs(local.x) > .72f || Mathf.Abs(local.z) > Comb + .02f ||
                Mathf.Abs(local.y - Rise(local.z)) > .24f)
                return Vector3.zero;
            float end = Mathf.Clamp(local.z + direction * HorizontalSpeed * seconds, -Comb - .03f, Comb + .03f);
            return transform.TransformVector(new Vector3(0, Rise(end) - Rise(local.z), end - local.z));
        }
    }
}
