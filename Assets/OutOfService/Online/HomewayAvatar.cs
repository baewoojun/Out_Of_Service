using UnityEngine;
using UnityEngine.Rendering;

namespace OutOfService
{
    internal sealed class HomewayAvatar
    {
        internal readonly Transform Root;
        internal readonly MarketThreat Pursuer;
        readonly Animator rig;
        readonly Light lamp;
        Vector3 last;
        float speed;

        internal HomewayAvatar(int id, bool monster, Animator human, MarketThreat original, Vector3 p)
        {
            Root = new GameObject("온라인 " + (monster ? "추격자 " : "생존자 ") + (id + 1)).transform;
            last = Root.position = p;
            if (monster)
            {
                Pursuer = Object.Instantiate(original, Root);
                Pursuer.applyScaleOnAwake = false;
                Pursuer.enabled = false;
                Pursuer.transform.localPosition = Vector3.up * .9f;
                Pursuer.transform.localRotation = Quaternion.identity;
                foreach (var c in Pursuer.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                Pursuer.gameObject.SetActive(true);
            }
            else
            {
                // Only the full third-person rig is copied. No player input, inventory or cameras.
                rig = Object.Instantiate(human, Root);
                rig.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var first = rig.GetComponent<FirstPersonBody>();
                if (first) first.enabled = false;
                rig.gameObject.SetActive(true);
                rig.applyRootMotion = false;
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.On;
                lamp = new GameObject("동료 손전등").AddComponent<Light>();
                lamp.transform.SetParent(Root, false);
                lamp.transform.localRotation = Quaternion.Euler(9, 0, 0);
                lamp.type = LightType.Spot;
                lamp.range = 11f;
                lamp.spotAngle = 47;
                lamp.intensity = 5f;
                lamp.color = new Color(1, .92f, .78f);
                lamp.shadows = LightShadows.None;
                lamp.enabled = false;
            }
        }

        internal void Display(Vector3 target, float yaw, bool low, bool lightOn, bool conceal)
        {
            if (Root.gameObject.activeSelf == conceal) Root.gameObject.SetActive(!conceal);
            if (conceal) return;
            float dt = Time.unscaledDeltaTime;
            float t = 1 - Mathf.Exp(-16f * dt);
            Root.position = (target - Root.position).sqrMagnitude > 5f ? target : Vector3.Lerp(Root.position, target, t);
            Root.rotation = Quaternion.Slerp(Root.rotation, Quaternion.Euler(0, yaw, 0), t);
            if (!rig || dt <= .0001f) return;
            Vector3 velocity = Root.InverseTransformDirection((Root.position - last) / dt);
            last = Root.position;
            velocity.y = 0;
            velocity = Vector3.ClampMagnitude(velocity, 6);
            speed = Mathf.Lerp(speed, velocity.magnitude, t);
            rig.SetBool("Grounded", true);
            rig.SetBool("Crouch", low);
            rig.SetFloat("Speed", speed);
            rig.SetFloat("MoveX", velocity.x);
            rig.SetFloat("MoveY", velocity.z);
            lamp.enabled = lightOn;
            lamp.transform.localPosition = new Vector3(.22f, low ? .78f : 1.28f, .34f);
        }

        internal void Remove() { if (Root) Object.Destroy(Root.gameObject); }
    }
}
