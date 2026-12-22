using System.Collections;
using UnityEngine;

namespace OutOfService
{
    internal sealed class MarketRestroomAmbience : MonoBehaviour
    {
        const string AudioPath = "MarketRestroomAudio/";
        const float UpdateInterval = .15f;
        const float FanRange = 10f;
        const float DripRange = 8.5f;

        // Positions are local to the restroom suites built by MarketThreeFloorsV7
        // and MarketPublicRestroomsV7. Only the listener's side of a suite plays.
        sealed class Suite
        {
            public Transform root;
            public bool basement;

            public int RoomAt(Vector3 point)
            {
                float left = basement ? -6.9f : -6.2f;
                float right = basement ? 6.9f : 2.04f;
                float back = basement ? 15.9f : 8.55f;
                if (point.x < left || point.x > right || point.z < 0 || point.z > back ||
                    point.y < .1f || point.y > 4.2f)
                    return -1;

                return point.x < (basement ? 0f : -2.1f) ? 0 : 1;
            }

            public Vector3 FanPosition(int room)
            {
                // B1 has a shared ceiling return above the privacy divider.
                Vector3 point = basement
                    ? new Vector3(0, 3.80f, 11)
                    : new Vector3(room == 0 ? -4.2f : 0, 3.54f, 7.1f);
                return root.TransformPoint(point);
            }

            public Vector3 DripPosition(int room)
            {
                Vector3 point = basement
                    ? new Vector3(room == 0 ? -1.8f : 1.8f, 1.03f, 10)
                    : new Vector3(room == 0 ? -5.86f : -1.66f, 1.01f, 4.15f);
                return root.TransformPoint(point);
            }
        }

        readonly System.Random random = new System.Random();
        readonly AudioClip[] drips = new AudioClip[3];
        Suite[] suites;
        Suite currentSuite;
        int currentRoom = -1;
        int lastDrip = -1;
        int occlusionMask;
        AudioSource fan;
        AudioSource drip;
        AudioLowPassFilter fanFilter;
        AudioLowPassFilter dripFilter;
        float nextCheck;
        float nextDrip;
        float fanTarget;
        float dripTarget;
        float fanGain;
        float dripGain;

        internal static void Install(MarketAmbience ambience)
        {
            foreach (GameObject root in ambience.gameObject.scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<MarketDetailVisibility>(out _)) continue;

                var basement = root.transform.Find("B1 tenant - 화장실");
                var first = root.transform.Find("1F public restroom suite");
                var second = root.transform.Find("2F public restroom suite");
                if (!basement && !first && !second) return;

                var sourceRoot = new GameObject("Market restroom audio");
                sourceRoot.transform.SetParent(ambience.transform, false);
                var sound = sourceRoot.AddComponent<MarketRestroomAmbience>();
                sound.suites = new[]
                {
                    new Suite { root = basement, basement = true },
                    new Suite { root = first },
                    new Suite { root = second }
                };
                return;
            }
        }

        IEnumerator Start()
        {
            var fanRequest = Resources.LoadAsync<AudioClip>(AudioPath + "exhaust");
            var dripRequests = new ResourceRequest[drips.Length];
            for (int i = 0; i < drips.Length; i++)
                dripRequests[i] = Resources.LoadAsync<AudioClip>(AudioPath + "drip_" + (i + 1));

            yield return fanRequest;
            for (int i = 0; i < drips.Length; i++)
            {
                yield return dripRequests[i];
                drips[i] = dripRequests[i].asset as AudioClip;
            }

            fan = CreateSource("Ceiling exhaust", 1.4f, FanRange, out fanFilter);
            fan.clip = fanRequest.asset as AudioClip;
            fan.loop = true;
            drip = CreateSource("Basin water drip", 1.1f, DripRange, out dripFilter);
            occlusionMask = Physics.DefaultRaycastLayers &
                ~LayerMask.GetMask("Player", "FirstPerson", "Monster", "TransparentFX", "Water", "UI");
        }

        AudioSource CreateSource(string label, float minDistance, float maxDistance, out AudioLowPassFilter filter)
        {
            var emitter = new GameObject(label);
            emitter.transform.SetParent(transform, false);
            var source = emitter.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.volume = 0f;
            source.priority = 180;
            filter = emitter.AddComponent<AudioLowPassFilter>();
            return source;
        }

        void Update()
        {
            if (!fan || AudioListener.pause || !MarketRenderPreparation.IsReady || GameFlow.IsLoading) return;

            float now = Time.time;
            var player = MarketPlayer.Instance;
            var settings = MarketSettings.Instance;
            float level = settings && settings.Current != null ? settings.Current.ambienceVolume : 1f;
            if (now >= nextCheck)
            {
                nextCheck = now + UpdateInterval;
                SampleRoom(player ? player.viewCamera : null);
            }

            float step = 6f * Time.deltaTime;
            fanGain = Mathf.MoveTowards(fanGain, fanTarget, step);
            dripGain = Mathf.MoveTowards(dripGain, dripTarget, step);
            fan.volume = .22f * level * fanGain;
            drip.volume = .65f * level * dripGain;

            if (fan.volume > .001f)
            {
                if (!fan.isPlaying && fan.clip)
                {
                    fan.timeSamples = random.Next(fan.clip.samples);
                    fan.Play();
                }
            }
            else if (fan.isPlaying)
                fan.Stop();

            if (drip.volume <= .005f || dripTarget <= 0 || now < nextDrip) return;

            // Avoid repeating the same transient on consecutive drops.
            int clipIndex = lastDrip < 0 ? random.Next(drips.Length) : random.Next(drips.Length - 1);
            if (lastDrip >= 0 && clipIndex >= lastDrip) clipIndex++;
            lastDrip = clipIndex;
            drip.pitch = Mathf.Lerp(.93f, 1.07f, (float)random.NextDouble());
            if (drips[clipIndex])
                drip.PlayOneShot(drips[clipIndex], Mathf.Lerp(.75f, 1f, (float)random.NextDouble()));
            nextDrip = now + Mathf.Lerp(1.7f, 4.25f, (float)random.NextDouble());
        }

        void SampleRoom(Camera camera)
        {
            fanTarget = 0f;
            dripTarget = 0f;
            if (!camera)
            {
                SetRoom(null, -1);
                return;
            }

            Vector3 ear = camera.transform.position;
            foreach (Suite suite in suites)
            {
                if (!suite.root || !suite.root.gameObject.activeInHierarchy) continue;

                Vector3 local = suite.root.InverseTransformPoint(ear);
                int room = suite.RoomAt(local);
                if (room < 0) continue;

                SetRoom(suite, room);
                float privacyWall = suite.basement ? 3f : 2.3f;
                float entryGain = Mathf.Lerp(.16f, 1f, Mathf.InverseLerp(0f, privacyWall, local.z));
                float fanEntryGain = Mathf.SmoothStep(.4f, 1f,
                    Mathf.InverseLerp(privacyWall, privacyWall + 1.4f, local.z));
                fanTarget = Attenuation(ear, fan, fanFilter, entryGain * fanEntryGain);
                dripTarget = Attenuation(ear, drip, dripFilter, entryGain);
                return;
            }

            SetRoom(null, -1);
        }

        void SetRoom(Suite suite, int room)
        {
            if (currentSuite == suite && currentRoom == room) return;

            currentSuite = suite;
            currentRoom = room;
            if (suite == null) return;

            // One emitter per sound keeps adjoining rooms from playing over one another.
            fan.transform.position = suite.FanPosition(room);
            drip.transform.position = suite.DripPosition(room);
            drip.Stop();
            dripGain = 0f;
            nextDrip = Time.time + Mathf.Lerp(.60f, 1.2f, (float)random.NextDouble());
        }

        float Attenuation(Vector3 ear, AudioSource source, AudioLowPassFilter filter, float entryGain)
        {
            Vector3 position = source.transform.position;
            if ((position - ear).sqrMagnitude > source.maxDistance * source.maxDistance) return 0f;

            bool blocked = Physics.Linecast(ear, position, occlusionMask, QueryTriggerInteraction.Ignore);
            filter.cutoffFrequency = blocked ? 1250f : 22000f;
            return entryGain * (blocked ? .35f : 1f);
        }
    }
}
