using System;
using UnityEngine;

namespace OutOfService
{
    // 괴물에게 잡혔을 때의 1인칭 점프스케어 컷신 (시안 A, 약 3초).
    //   0.00 잡힘: 조작 잠금, 손전등 깜빡, 심장 소리
    //   0.15 괴물 쪽으로 카메라가 홱 돌아감
    //   0.45 비명 (Scream)
    //   1.35 덮침 (Attack, 0.5초 뒤 타격: 붉은 플래시 + 강한 흔들림)
    //   1.85 바닥으로 쓰러짐, 손전등 꺼짐
    //   2.55 암전 → 3.25 onFinished (사망 화면)
    // 입 위치를 아는 괴물(토끼·거북이)은 쓰러지는 대신 입속으로 삼켜진다:
    //   1.10 비명으로 벌린 입 쪽으로 시야가 끌려 들어감 (괴물도 덮쳐 옴, 시야각이 넓어짐)
    //   1.74 (시야가 입 안에 들어간 뒤) 이빨이 위아래에서 맞물리며 닫힘 → 1.95 완전히 닫힘 (씹는 소리, 암전)
    //   2.25 삼키는 소리 → 3.25 onFinished
    // 시식 아줌마는 입 앞까지 끌려가 입안을 들여다보다가, 물어뜯긴 뒤 시야가 바닥으로 툭 떨어진다:
    //   1.10 일어선 아줌마의 벌린 입으로 끌려 올라감 → 1.95 물림 (붉은 플래시) → 2.05 툭 떨어짐 → 2.43 바닥에 부딪혀 구름
    //   3.00 암전 → 3.60 onFinished
    // 괴물 모델은 Resources/OutOfServiceCutscene/CaughtMonster 프리팹을 쓰고, 없으면 잡은 괴물(attacker)을 그대로 쓴다.
    // 메뉴 Out Of Service ▸ Cutscene ▸ Build Caught Monster 로 프리팹을 만든다.
    public sealed class CaughtCutscene : MonoBehaviour
    {
        public const string MonsterResource = "OutOfServiceCutscene/CaughtMonster";

        public static bool Playing { get; private set; }

        public const float TurnStart = 0.15f, TurnEnd = 0.42f;
        public const float ScreamAt = 0.45f;
        public const float SwallowStart = 1.10f, SwallowEnd = 2.00f;
        public const float JawStart = 1.74f, JawEnd = 1.95f;
        public const float LungeTime = 0.5f;
        public const float SwallowFovKick = 12f;
        const float GulpAt = 2.25f;
        // 물어뜯긴 뒤 시야가 떨어지는 연출 (MouthRig.drop)
        public const float DropAt = 2.05f, DropLand = DropAt + 0.38f;
        const float DropFadeStart = 3.0f, DropFadeEnd = 3.4f, DropDoneAt = 3.6f;
        const float ScreamClipLength = 2f;
        const string ScreamResource = "CaughtScream";
        const float ScreamVolume = 1f;
        const float AttackAt = 1.35f;
        const float HitAt = AttackAt + 0.5f;
        const float FallEnd = HitAt + 0.55f;
        const float FadeStart = 2.55f, FadeEnd = 3.05f;
        const float DoneAt = 3.25f;
        const float OverlayLinger = 0.6f;

        static readonly int ScreamId = Animator.StringToHash("Scream");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int SpeedId = Animator.StringToHash("Speed");

        Camera cam;
        Transform camT;
        Light flashlight;
        bool flashlightWasOn;
        Action onFinished;

        Transform monster;
        Animator monsterAnim;
        Renderer[] hiddenAttackerRenderers;
        bool spawnedMonster;
        float monsterScaleFactor = 1f;
        bool swallow;
        MouthRig rig;
        float baseFov, baseNear;
        bool gulped, dropped, landed;
        Vector3 dropFrom, dropDir;
        Quaternion dropRot;
        AudioClip gulp;
        Vector3 monsterStart, monsterLunge;
        Light faceLight;
        Light mouthLight;

        Vector3 startPos;
        Quaternion startRot, lookRot;
        Vector3 floorPos;
        Quaternion floorRot;

        AudioSource audioSource;
        AudioClip heartbeat, scream, hit;
        bool screamSynth;   // 합성한 비명일 때만 지운다 (Resources 에서 불러온 파일은 지우면 안 됨)

        float t;
        bool screamed, attacked, struck, done;
        float doneAt = -1f;
        float shake;
        float redFlash;
        float black;

        // 컷신을 시작한다. 카메라가 없으면 false 를 돌려주고 아무것도 하지 않는다.
        public static bool Play(MarketPlayer player, Transform attacker, Action onFinished)
        {
            if (Playing || !player || !player.viewCamera) return false;
            var go = new GameObject("CaughtCutscene");
            var cutscene = go.AddComponent<CaughtCutscene>();
            cutscene.Begin(player, attacker, onFinished);
            return true;
        }

        void Begin(MarketPlayer player, Transform attacker, Action finished)
        {
            Playing = true;
            onFinished = finished;
            cam = player.viewCamera;
            camT = cam.transform;
            flashlight = player.flashlight;
            flashlightWasOn = flashlight && flashlight.enabled;
            player.SuspendInspection();

            startPos = camT.position;
            startRot = camT.rotation;

            Vector3 dir = attacker ? attacker.position - startPos : -camT.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -camT.forward;
            dir.y = 0f;
            dir.Normalize();

            float floorY = FindFloor(player, startPos);
            monsterScaleFactor = attacker ? Mathf.Clamp(attacker.lossyScale.y, 1f, 3f) : 1f;
            float distance = 1.25f * Mathf.Lerp(1f, monsterScaleFactor, 0.7f);
            float wallMargin = 0.4f * Mathf.Lerp(1f, monsterScaleFactor, 0.5f);
            if (Physics.Raycast(startPos, dir, out RaycastHit wall, distance + wallMargin, ~0, QueryTriggerInteraction.Ignore)
                && !wall.collider.transform.IsChildOf(player.transform)
                && (!attacker || !wall.collider.transform.IsChildOf(attacker)))
                distance = Mathf.Max(0.8f * Mathf.Lerp(1f, monsterScaleFactor, 0.5f), wall.distance - wallMargin);

            Vector3 flatCam = new Vector3(startPos.x, floorY, startPos.z);
            monsterStart = flatCam + dir * distance;
            float lungeMinDist = 0.7f * Mathf.Lerp(1f, monsterScaleFactor, 0.65f);
            monsterLunge = flatCam + dir * Mathf.Max(lungeMinDist, distance - 0.45f * monsterScaleFactor);

            SetupMonster(attacker, dir);

            headBone = FindHeadBone();
            swallow = headBone && TryGetMouthRig(monster, out rig);
            if (swallow)
            {
                // 입 안까지 들어가야 하므로 가까운 면이 잘리지 않게 한다. 끝나면 되돌린다.
                baseFov = cam.fieldOfView;
                baseNear = cam.nearClipPlane;
                cam.nearClipPlane = Mathf.Min(baseNear, 0.03f);

                // 입 안을 고르게 비추는 붉은 빛. 시야가 입에 가까워질수록 켜지고, 입이 닫히면 꺼진다.
                mouthLight = new GameObject("CutsceneMouthLight").AddComponent<Light>();
                mouthLight.type = LightType.Point;
                mouthLight.range = MouthLightRange * Mathf.Max(0.01f, monster.lossyScale.y);
                mouthLight.color = MouthLightColor;
                mouthLight.intensity = 0f;
                mouthLight.shadows = LightShadows.None;
                mouthLight.transform.SetParent(camT, false);
            }
            Vector3 head = HeadPoint(dir);
            lookRot = Quaternion.LookRotation(head - startPos, Vector3.up);

            // 쓰러진 자세: 바닥 가까이, 옆으로 누운 채 괴물 쪽을 올려다본다.
            floorPos = new Vector3(startPos.x, floorY + 0.22f, startPos.z) - dir * 0.25f;
            Quaternion lookUp = Quaternion.LookRotation((head - floorPos).normalized, Vector3.up);
            floorRot = lookUp * Quaternion.Euler(0f, 0f, 72f);

            faceLight = new GameObject("CutsceneFaceLight").AddComponent<Light>();
            faceLight.type = LightType.Spot;
            faceLight.spotAngle = 55f;
            faceLight.range = 6f * monsterScaleFactor;
            faceLight.intensity = 0f;
            faceLight.color = new Color(1f, 0.93f, 0.82f);
            faceLight.shadows = LightShadows.None;
            faceLight.transform.SetParent(camT, false);
            faceLight.transform.localPosition = new Vector3(0.12f, -0.12f, 0f);

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            audioSource.playOnAwake = false;
            heartbeat = MakeHeartbeat();
            // 잡힘 비명: Resources/CaughtScream (로봇 비명 효과음). 없으면 예전 합성음으로 대신한다.
            scream = Resources.Load<AudioClip>(ScreamResource);
            if (scream)
            {
                if (scream.loadState != AudioDataLoadState.Loaded) scream.LoadAudioData();
                Debug.Log("[CaughtCutscene] 비명: " + scream.name + " (" + scream.length.ToString("0.0") + "초, " + scream.loadState + ")");
            }
            else
            {
                Debug.LogWarning("[CaughtCutscene] Resources/" + ScreamResource + " 을 불러오지 못해 예전 합성 비명을 씁니다. "
                    + "Assets/OutOfService/Cutscene/Resources/CaughtScream.ogg 가 오디오로 임포트됐는지 확인하세요 (오른쪽 클릭 > Reimport).");
                scream = MakeScream();
                screamSynth = true;
            }
            hit = MakeHit();
            if (swallow) gulp = MakeGulp();
            audioSource.PlayOneShot(heartbeat, 0.9f);
            dropDir = -dir;                 // 떨어질 때는 괴물 반대쪽(서 있던 쪽)으로 조금 밀려난다
        }

        void SetupMonster(Transform attacker, Vector3 dir)
        {
            // 잡은 괴물이 ICaughtCutsceneActor 이면 공용 프리팹을 쓰지 않고 본인이 직접 덮친다.
            // 마트를 돌아다니는 아줌마(MarketThreat + MarketAjummaVisual)도 본인이 나온다.
            MarketAjummaVisual roaming = attacker ? attacker.GetComponent<MarketAjummaVisual>() : null;
            bool selfActor = attacker && (attacker.GetComponent<ICaughtCutsceneActor>() != null || roaming != null);
            if (roaming != null)
            {
                // 컷신이 몸을 옮기는 것을 "걷는 중"으로 보고 걷기 동작을 틀지 않도록 끈다 (게임은 여기서 끝난다).
                roaming.enabled = false;
                var threat = attacker.GetComponent<MarketThreat>();
                if (threat) threat.enabled = false;
            }
            GameObject prefab = null;
            if (!selfActor)
            {
                // 잡은 괴물과 같은 종류가 나오게 한다. 종류별 프리팹이 없으면 공용 프리팹을 쓴다.
                string own = ResourceFor(attacker);
                if (own != null) prefab = Resources.Load<GameObject>(own);
                if (!prefab) prefab = Resources.Load<GameObject>(MonsterResource);
            }
            if (prefab)
            {
                var go = Instantiate(prefab, monsterStart, Quaternion.LookRotation(-dir, Vector3.up));
                go.name = "CaughtMonster";
                float currentScale = Mathf.Max(0.01f, go.transform.lossyScale.y);
                if (monsterScaleFactor > currentScale * 1.01f)
                    go.transform.localScale = go.transform.localScale * (monsterScaleFactor / currentScale);
                foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                var cc = go.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                var lod = go.GetComponentInChildren<LODGroup>();
                if (lod) lod.ForceLOD(0);
                monster = go.transform;
                monsterAnim = go.GetComponentInChildren<Animator>();
                if (monsterAnim)
                {
                    monsterAnim.applyRootMotion = false;
                    monsterAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    monsterAnim.SetFloat(SpeedId, 0f);
                }
                spawnedMonster = true;

                if (attacker)
                {
                    hiddenAttackerRenderers = attacker.GetComponentsInChildren<Renderer>();
                    foreach (var r in hiddenAttackerRenderers) r.enabled = false;
                }
            }
            else if (attacker)
            {
                monster = attacker;
                monsterStart = new Vector3(monsterStart.x, attacker.position.y, monsterStart.z);
                monsterLunge = new Vector3(monsterLunge.x, attacker.position.y, monsterLunge.z);
                monster.SetPositionAndRotation(monsterStart, Quaternion.LookRotation(-dir, Vector3.up));
                // 본인이 나올 때도 비명·덮침 애니메이션이 나오도록 한다.
                monsterAnim = attacker.GetComponentInChildren<Animator>();
                if (monsterAnim)
                {
                    monsterAnim.applyRootMotion = false;
                    monsterAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    monsterAnim.SetFloat(SpeedId, 0f);
                }
            }
        }

        Transform headBone;
        // 비명 상태 이름이 따로 있는 괴물(아줌마)은 모델이 루트의 자식으로 높이를 맞춰 붙어 있을 수 있어서 애니메이터가 붙은 곳을 기준으로 한다.
        Transform MouthSpace => !rig.rootSpace ? headBone : rig.state != null && monsterAnim ? monsterAnim.transform : monster;
        bool frozen;

        Transform FindHeadBone()
        {
            if (!monster) return null;
            foreach (var t in monster.GetComponentsInChildren<Transform>())
                if (t.name.EndsWith("Head", StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        // 카메라가 바라볼 괴물 얼굴 위치. 머리 뼈가 있으면 애니메이션을 따라간다.
        Vector3 HeadPoint(Vector3 fallbackDir)
        {
            if (swallow) return MouthSpace.TransformPoint(rig.center);
            if (headBone) return headBone.position + Vector3.up * (0.12f * monsterScaleFactor);
            if (monster) return monster.position + Vector3.up * (1.5f * monsterScaleFactor);
            return startPos + fallbackDir;
        }

        static float FindFloor(MarketPlayer player, Vector3 from)
        {
            float best = float.MaxValue, y = from.y - 1.6f;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(player.transform)) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return y;
        }

        void Update()
        {
            t += Time.deltaTime;

            if (!screamed && t >= ScreamAt)
            {
                screamed = true;
                if (monsterAnim)
                {
                    // 비명 상태 이름이 따로 있는 괴물은 지금 어떤 상태에 있든 그 상태로 바로 넘긴다
                    if (swallow && rig.state != null) monsterAnim.CrossFadeInFixedTime(rig.state, 0.1f);
                    else monsterAnim.SetTrigger(ScreamId);
                }
                PlayDetached(scream, ScreamVolume);   // 컷신이 끝나 이 오브젝트가 사라져도 끝까지 울리며 잦아든다
                shake = 0.35f;
            }
            if (!attacked && t >= AttackAt)
            {
                attacked = true;
                // 삼켜질 때는 비명으로 벌린 입을 그대로 둔다 (덮침 동작은 입이 아래를 향한다).
                if (monsterAnim && !swallow) monsterAnim.SetTrigger(AttackId);
            }
            if (!struck && t >= (swallow ? JawEnd : HitAt))
            {
                struck = true;
                if (!swallow)
                {
                    Vector3 head = HeadPoint(camT.forward);
                    floorRot = Quaternion.LookRotation((head - floorPos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 72f);
                    redFlash = 1f;
                }
                if (swallow && rig.drop) redFlash = 1f;         // 물어뜯김
                audioSource.PlayOneShot(hit, 1f);
                shake = 1f;
            }
            if (swallow && rig.drop && !landed && t >= DropLand)
            {
                // 바닥에 툭
                landed = true;
                audioSource.PlayOneShot(hit, 0.55f);
                audioSource.PlayOneShot(heartbeat, 0.5f);
                shake = 0.7f;
            }
            if (swallow && !frozen && rig.freezeAt >= 0f && t >= ScreamAt + rig.freezeAt && monsterAnim)
            {
                // 입 위치를 잰 자세에서 멈춘다. 이때 시야는 아직 입 앞까지 오지 않았다.
                frozen = true;
                monsterAnim.Play(rig.state != null ? Animator.StringToHash(rig.state) : ScreamId, 0, rig.freezeAt / ScreamClipLength);
                monsterAnim.Update(0f);
                monsterAnim.speed = 0f;
            }
            if (swallow && !rig.drop && !gulped && t >= GulpAt)
            {
                gulped = true;
                audioSource.PlayOneShot(gulp, 1f);
                audioSource.PlayOneShot(heartbeat, 0.45f);
            }

            UpdateMonster();
            UpdateCamera();
            UpdateLights();

            shake = Mathf.MoveTowards(shake, struck ? 0.15f : 0.12f, Time.deltaTime * 1.4f);
            redFlash = Mathf.MoveTowards(redFlash, 0f, Time.deltaTime * 1.6f);
            black = swallow && rig.drop
                ? Mathf.Clamp01(Mathf.InverseLerp(DropFadeStart, DropFadeEnd, t))
                : swallow
                ? Mathf.Clamp01(Mathf.InverseLerp(JawEnd - 0.05f, JawEnd + 0.06f, t))
                : Mathf.Clamp01(Mathf.InverseLerp(FadeStart, FadeEnd, t));

            if (!done && t >= (swallow && rig.drop ? DropDoneAt : DoneAt))
            {
                done = true;
                doneAt = t;
                Playing = false;
                var cb = onFinished;
                onFinished = null;
                cb?.Invoke();
            }
            if (done && t >= doneAt + OverlayLinger) Destroy(gameObject);
        }

        void UpdateMonster()
        {
            if (!monster) return;
            float k = swallow ? Mathf.InverseLerp(SwallowStart, SwallowStart + LungeTime, t) : Mathf.InverseLerp(AttackAt + 0.2f, HitAt, t);
            k = k * k * (3f - 2f * k);
            monster.position = Vector3.Lerp(monsterStart, monsterLunge, k);
        }

        void UpdateCamera()
        {
            Vector3 pos;
            Quaternion rot;
            if (swallow && rig.drop && t >= DropAt)
            {
                // 입에서 놓여나 바닥으로 떨어진다: 중력으로 떨어지며 옆으로 돌고, 바닥에서 한 번 튄 뒤 구르다 멈춘다.
                if (!dropped)
                {
                    dropped = true;
                    dropFrom = camT.position;
                    dropRot = camT.rotation;
                    cam.fieldOfView = baseFov;
                }
                float k = Mathf.InverseLerp(DropAt, DropLand, t);
                Vector3 land = new Vector3(dropFrom.x, floorPos.y - 0.08f, dropFrom.z) + dropDir * 0.45f;
                pos = Vector3.Lerp(dropFrom, land, k);
                pos.y = Mathf.Lerp(dropFrom.y, land.y, k * k);
                // 떨어지는 동안 반 바퀴쯤 돌아서, 바닥에 옆으로 누운 채 괴물 쪽을 올려다본다
                Vector3 toMonster = monster ? HeadPoint(camT.forward) - land : -dropDir;
                Quaternion lying = Quaternion.LookRotation(toMonster.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 84f);
                rot = Quaternion.Slerp(dropRot, lying, Mathf.Clamp01(k * 1.15f));
                if (k >= 1f)
                {
                    float after = t - DropLand;
                    pos += Vector3.up * (Mathf.Abs(Mathf.Sin(after * 9f)) * 0.07f * Mathf.Exp(-after * 6f));   // 툭, 툭
                    pos += dropDir * (0.12f * (1f - Mathf.Exp(-after * 3f)));                                    // 조금 굴러간다
                    rot = rot * Quaternion.Euler(0f, 0f, 14f * (1f - Mathf.Exp(-after * 3f)));
                }
            }
            else if (swallow && t >= SwallowStart)
            {
                // 입속으로 끌려 들어간다. 머리 뼈를 따라가므로 괴물이 움직여도 입 안으로 들어간다.
                float u = Mathf.InverseLerp(SwallowStart, SwallowEnd, t);
                SwallowPose(startPos, lookRot, MouthSpace, rig, u, out pos, out rot);
                cam.fieldOfView = baseFov + SwallowFovKick * u;
            }
            else if (t < HitAt)
            {
                float k = Mathf.InverseLerp(TurnStart, TurnEnd, t);
                k = 1f - Mathf.Pow(1f - k, 3f);
                pos = startPos;
                // 비명·덮침 동작 중에도 얼굴을 계속 따라간다 (부드럽게).
                Quaternion live = Quaternion.LookRotation(HeadPoint(camT.forward) - startPos, Vector3.up);
                lookRot = Quaternion.Slerp(lookRot, live, 1f - Mathf.Exp(-10f * Time.deltaTime));
                rot = Quaternion.Slerp(startRot, lookRot, k);
                // 덮치기 직전 살짝 뒤로 젖혀진다.
                float lean = Mathf.InverseLerp(AttackAt, HitAt, t);
                rot = rot * Quaternion.Euler(-6f * lean, 0f, 3f * lean);
            }
            else
            {
                float k = Mathf.InverseLerp(HitAt, FallEnd, t);
                float fall = k * k;
                pos = Vector3.Lerp(startPos, floorPos, fall);
                if (k >= 1f) pos += Vector3.up * Mathf.Sin(Mathf.Clamp01((t - FallEnd) * 6f) * Mathf.PI) * 0.03f;
                rot = Quaternion.Slerp(lookRot, floorRot, 1f - Mathf.Pow(1f - k, 2f));
            }

            float s = shake * shake * MarketSettings.ShakeScale;
            float n = t * 38f;
            Vector3 offset = new Vector3(Mathf.PerlinNoise(n, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, n) - 0.5f, 0f) * 0.09f * s;
            Quaternion jitter = Quaternion.Euler(
                (Mathf.PerlinNoise(n, 1.7f) - 0.5f) * 9f * s,
                (Mathf.PerlinNoise(2.9f, n) - 0.5f) * 9f * s,
                (Mathf.PerlinNoise(n, 4.3f) - 0.5f) * 6f * s);
            camT.SetPositionAndRotation(pos + rot * offset, rot * jitter);
        }

        void UpdateLights()
        {
            bool flicker = Mathf.PerlinNoise(t * 22f, 0.5f) > (struck ? 0.75f : 0.38f);
            if (flashlight && flashlightWasOn) flashlight.enabled = t < (swallow ? JawEnd : FallEnd + 0.2f) && flicker;
            if (swallow && rig.drop && t >= DropAt)
            {
                // 떨어진 뒤: 입 안의 빛은 꺼지고, 얼굴 빛만 희미하게 남아 내려다보는 괴물이 보인다
                if (mouthLight) mouthLight.intensity = 0f;
                if (faceLight)
                {
                    faceLight.intensity = 1.6f * (flicker ? 1f : 0.3f);
                    if (monster) faceLight.transform.rotation = Quaternion.LookRotation(HeadPoint(camT.forward) - faceLight.transform.position);
                }
                return;
            }


            if (faceLight)
            {
                float on = t < TurnEnd ? 0f : swallow ? FaceLightFactor(t) : t < FallEnd ? 1f : Mathf.Clamp01(1f - (t - FallEnd) * 1.5f);
                float flick = flicker ? 1f : 0.25f;
                faceLight.intensity = 3.2f * on * flick;
                if (monster) faceLight.transform.rotation = Quaternion.LookRotation(HeadPoint(camT.forward) - faceLight.transform.position);
            }
            if (mouthLight) mouthLight.intensity = MouthLightIntensity(t);
        }

        void OnGUI()
        {
            GUI.depth = -1000;
            float w = Screen.width, h = Screen.height;
            var prev = GUI.color;

            float pulse = 0.18f + 0.12f * Mathf.Sin(t * 9f);
            float vignette = done ? 0f : Mathf.Clamp01(pulse + redFlash * 0.5f);
            GUI.color = new Color(0.45f, 0f, 0f, vignette);
            float edge = Mathf.Min(w, h) * 0.14f;
            GUI.DrawTexture(new Rect(0, 0, w, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, h - edge, w, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, edge, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w - edge, 0, edge, h), Texture2D.whiteTexture);

            if (redFlash > 0f)
            {
                GUI.color = new Color(0.85f, 0.04f, 0.03f, redFlash * 0.55f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            }

            if (swallow && !rig.drop && !done && Event.current.type == EventType.Repaint)
                DrawJaws(w, h, JawClose(t), Mathf.Clamp01(Mathf.InverseLerp(SwallowStart + 0.25f, JawEnd, t)) * 0.35f);

            float a = black;
            if (done) a = 1f - Mathf.Clamp01((t - doneAt) / OverlayLinger);
            if (a > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, a);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            }
            GUI.color = prev;
        }

        void OnDestroy()
        {
            if (Playing && !done) Playing = false;
            if (swallow && cam)
            {
                cam.fieldOfView = baseFov;
                cam.nearClipPlane = baseNear;
            }
            if (gulp) Destroy(gulp);
            if (faceLight) Destroy(faceLight.gameObject);
            if (mouthLight) Destroy(mouthLight.gameObject);
            if (spawnedMonster && monster) Destroy(monster.gameObject);
            if (hiddenAttackerRenderers != null)
                foreach (var r in hiddenAttackerRenderers) if (r) r.enabled = true;
            if (heartbeat) Destroy(heartbeat);
            if (scream && screamSynth) Destroy(scream);   // 파일 비명은 따로 재생 중이라 남겨 둔다
            if (hit) Destroy(hit);
        }

        // ---- 입속으로 삼켜지는 연출

        // 머리 뼈 기준 입 위치. center: 입 한가운데, outward: 입이 벌어진 방향, approach: 입 앞 얼마에서 축에 올라타는지, depth: 입 안으로 얼마나 들어가는지 (m).
        // depth 가 음수면 입 안이 없는 모델이라는 뜻: 그만큼 이빨 앞에서 멈추고, 이빨이 화면을 가득 채운 채 닫힌다 (거북이).
        // rootSpace: 머리 뼈가 아니라 괴물 루트 기준으로 잰 값 (머리를 흔드는 괴물용). 이때 freezeAt(비명 시작 뒤 초)에 자세를 멈춰서
        // 잰 자세와 실제 자세가 같게 하고, up 으로 입의 위쪽(기울기)을 알려 준다.
        public readonly struct MouthRig
        {
            public readonly Vector3 center, outward, up;
            public readonly float approach, depth, freezeAt;
            public readonly bool rootSpace;
            // drop: 이빨이 닫히며 암전되는 대신, 물린 뒤 시야가 바닥으로 떨어진다.  state: 비명 상태 이름이 "Scream" 이 아닐 때.
            public readonly bool drop;
            public readonly string state;
            public MouthRig(Vector3 center, Vector3 outward, float approach, float depth)
            {
                this.center = center; this.outward = outward.normalized; this.approach = approach; this.depth = depth;
                up = Vector3.zero; freezeAt = -1f; rootSpace = false; drop = false; state = null;
            }
            public MouthRig(Vector3 center, Vector3 outward, Vector3 up, float approach, float depth, float freezeAt, bool drop = false, string state = null)
            {
                this.center = center; this.outward = outward.normalized; this.up = up.normalized; this.approach = approach; this.depth = depth;
                this.freezeAt = freezeAt; rootSpace = true; this.drop = drop; this.state = state;
            }
        }

        // 기본 자세(좌우 대칭)의 옆·앞모습에서 입 한가운데와 입이 향한 방향을 재서 머리 뼈 좌표로 옮긴 값.
        static readonly MouthRig BunnyMouth = new MouthRig(new Vector3(0.010f, 0.055f, 0.230f), new Vector3(0.055f, -0.318f, 0.946f), 0.55f, 0.10f);
        // 거북이는 비명을 지르며 머리를 좌우로 크게 흔들어서, 비명 1.0초 자세에서 루트 기준으로 재고 그 자세로 멈춘다.
        static readonly MouthRig TurtleMouth = new MouthRig(new Vector3(0.065f, 1.824f, 0.25f), new Vector3(0f, 0.2f, 0.98f), new Vector3(0.21f, 0.98f, 0f), 0.6f, -0.15f, 1.0f);
        // 시식 아줌마(괴물 모습)는 비명을 지르며 몸을 일으켜 입을 위로 쳐든다. 비명 0.3초 자세(M_Scream 10프레임, 고개가 정면)에서 루트 기준으로 쟀다.
        // 입이 작아서(폭 7cm) 안으로 들어가지 않고 이빨 9cm 앞에서 멈춘다: 벌린 입이 화면을 가득 채운다.
        static readonly MouthRig AjummaMouth = new MouthRig(new Vector3(0.016f, 1.502f, 0.261f), new Vector3(-0.061f, 0.743f, 0.667f), new Vector3(0.005f, 0.668f, -0.744f), 0.6f, -0.09f, 0.3f, true, "M_Scream");
        public const string TurtleResource = "OutOfServiceCutscene/CaughtTurtle";

        static string Kind(Transform root)
        {
            if (!root) return null;
            // 시식 아줌마와 마트를 돌아다니는 아줌마: 같은 뼈대 · 같은 M_Scream 동작
            if (root.GetComponent<BunnyMonsterKit.AjummaSampler>() != null || root.GetComponent<MarketAjummaVisual>() != null) return "Ajumma";
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.name.IndexOf("Turtle", StringComparison.OrdinalIgnoreCase) >= 0) return "Turtle";
                if (smr.name.IndexOf("Bunny", StringComparison.OrdinalIgnoreCase) >= 0) return "Bunny";
            }
            return null;
        }

        static string ResourceFor(Transform attacker) => Kind(attacker) == "Turtle" ? TurtleResource : null;

        public static bool TryGetMouthRig(Transform monsterRoot, out MouthRig mouth)
        {
            switch (Kind(monsterRoot))
            {
                case "Bunny": mouth = BunnyMouth; return true;
                case "Turtle": mouth = TurtleMouth; return true;
                case "Ajumma": mouth = AjummaMouth; return true;
                default: mouth = default; return false;
            }
        }

        // u: 0(끌려가기 시작) ~ 1(입 안 깊숙이). 처음에는 서 있던 자리에서 입 앞 축으로 올라타고, 그대로 입 안으로 빨려 든다.
        // space: 입 위치의 기준이 되는 것 (MouthRig.rootSpace 면 괴물 루트, 아니면 머리 뼈).
        public static void SwallowPose(Vector3 startPos, Quaternion startLook, Transform space, MouthRig mouth, float u, out Vector3 pos, out Quaternion rot)
        {
            Transform head = space;
            float scale = Mathf.Max(0.01f, head.lossyScale.y);
            Vector3 center = head.TransformPoint(mouth.center);
            Vector3 outward = head.TransformDirection(mouth.outward).normalized;
            // 입 앞까지 끌려가서(u 0.6 에서 이빨을 지난다), 입 안에서는 천천히 미끄러져 들어간다.
            float teeth = Mathf.Max(0f, -mouth.depth);
            float along = u < 0.6f
                ? Mathf.Lerp(mouth.approach, teeth, Mathf.Pow(u / 0.6f, 1.3f))
                : Mathf.Lerp(teeth, -mouth.depth, (u - 0.6f) / 0.4f);
            Vector3 onAxis = center + outward * (along * scale);
            float join = Mathf.Clamp01(u / 0.4f);
            join = join * join * (3f - 2f * join);
            pos = Vector3.Lerp(startPos, onAxis, join);
            // 입의 위아래가 화면의 위아래와 맞도록 머리 방향에 맞춰 돌린다.
            Vector3 up = mouth.rootSpace
                ? head.TransformDirection(mouth.up)
                : Vector3.Slerp(Vector3.up, head.TransformDirection(Vector3.up), 0.8f);
            rot = Quaternion.Slerp(startLook, Quaternion.LookRotation(-outward, up), join);
        }

        public const float MouthLightRange = 1.1f;
        public static readonly Color MouthLightColor = new Color(1f, 0.5f, 0.4f);

        // 얼굴을 비추던 빛은 입에 가까워지면서 줄어든다 (가까이서는 한쪽만 하얗게 타 버린다).
        public static float FaceLightFactor(float time)
        {
            float u = Mathf.InverseLerp(SwallowStart, SwallowEnd, time);
            return (1f - JawClose(time)) * Mathf.Clamp01(1f - u * 1.8f);
        }

        public static float MouthLightIntensity(float time)
        {
            float u = Mathf.InverseLerp(SwallowStart, SwallowEnd, time);
            // 입 안에 들어가면 벽이 바로 코앞이라 빛을 크게 줄인다.
            float inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.7f, u));
            return Mathf.Lerp(0.8f, 0.16f, inside) * Mathf.Clamp01((u - 0.15f) * 3f) * (1f - JawClose(time));
        }

        public static float JawClose(float time)
        {
            float c = Mathf.InverseLerp(JawStart, JawEnd, time);
            return c * c * (3f - 2f * c);
        }

        static Material jawMaterial;

        // 화면 위아래에서 이빨이 맞물리며 닫히는 그림자. close 0(열림)~1(닫힘), red: 입 안의 붉은 기운.
        // 지금 그리는 대상(화면 또는 RenderTexture)에 픽셀 좌표로 그린다.
        public static void DrawJaws(float w, float h, float close, float red)
        {
            if (close <= 0f && red <= 0f) return;
            if (!jawMaterial)
            {
                jawMaterial = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                jawMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                jawMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                jawMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                jawMaterial.SetInt("_ZWrite", 0);
                jawMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            GL.PushMatrix();
            jawMaterial.SetPass(0);
            GL.LoadPixelMatrix(0f, w, h, 0f);
            GL.Begin(GL.QUADS);

            if (red > 0f)
            {
                GL.Color(new Color(0.05f, 0f, 0f, red));
                GL.Vertex3(0, 0, 0); GL.Vertex3(w, 0, 0); GL.Vertex3(w, h, 0); GL.Vertex3(0, h, 0);
            }

            if (close > 0f)
            {
                const int Teeth = 13;
                var gum = new Color(0.006f, 0f, 0f, 1f);
                float grow = Mathf.Clamp01(close * 3f);
                for (int jaw = 0; jaw < 2; jaw++)
                {
                    bool top = jaw == 0;
                    float step = w / Teeth;
                    // 아랫니는 반 칸 어긋나서 윗니 사이에 맞물린다.
                    float shift = top ? 0f : -step * 0.5f;
                    for (int i = 0; i <= Teeth; i++)
                    {
                        float x0 = shift + i * step, x1 = x0 + step;
                        // 이빨마다 길이와 끝 위치가 조금씩 다르다.
                        float vary = Mathf.Abs(Mathf.Sin(i * 12.9898f + jaw * 4.1f));
                        float xm = Mathf.Lerp(x0, x1, 0.35f + 0.3f * Mathf.Abs(Mathf.Sin(i * 7.31f + jaw * 1.7f)));
                        float len = h * 0.2f * grow * (0.45f + 0.55f * vary);
                        float g0 = GumLine(x0, w, h, close), g1 = GumLine(x1, w, h, close), gm = GumLine(xm, w, h, close);
                        float e = top ? 0f : h;
                        float s = top ? 1f : -1f;
                        GL.Color(gum);
                        // 잇몸 띠
                        GL.Vertex3(x0, e, 0); GL.Vertex3(x1, e, 0); GL.Vertex3(x1, e + s * g1, 0); GL.Vertex3(x0, e + s * g0, 0);
                        // 이빨 (삼각형을 사각형으로 그린다)
                        GL.Vertex3(x0, e + s * g0, 0); GL.Vertex3(x1, e + s * g1, 0); GL.Vertex3(xm, e + s * (gm + len), 0); GL.Vertex3(xm, e + s * (gm + len), 0);
                    }
                }
            }
            GL.End();
            GL.PopMatrix();
        }

        // 잇몸 선이 화면 가장자리에서 얼마나 내려왔는지. 양 끝이 먼저 닫히는 입 모양.
        static float GumLine(float x, float w, float h, float close)
        {
            float side = Mathf.Clamp01(Mathf.Abs(x - w * 0.5f) / (w * 0.5f));
            return h * 0.5f * close * (1f + 0.45f * side * side) - h * 0.02f * (1f - close);
        }

        // ---- 효과음은 코드로 합성한다 (별도 오디오 파일 없음).

        const int Rate = 44100;

        static AudioClip MakeHeartbeat()
        {
            float len = 1.1f;
            var data = new float[(int)(Rate * len)];
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                data[i] = Thump(x, 0f, 0.9f) + Thump(x, 0.24f, 0.65f);
            }
            return Clip("CutsceneHeartbeat", data);
        }

        static float Thump(float x, float at, float amp)
        {
            float d = x - at;
            if (d < 0f) return 0f;
            float env = Mathf.Exp(-d * 18f) * Mathf.Clamp01(d * 400f);
            float f = 46f + 30f * Mathf.Exp(-d * 30f);
            return amp * env * Mathf.Sin(2f * Mathf.PI * f * d);
        }

        static AudioClip MakeScream()
        {
            float len = 1.6f;
            var data = new float[(int)(Rate * len)];
            var rng = new System.Random(7);
            float p1 = 0f, p2 = 0f, p3 = 0f, low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float env = Mathf.Clamp01(x * 30f) * Mathf.Clamp01((len - x) * 2.2f);
                float pitch = 520f + 260f * Mathf.Sin(x * 3.1f) + 90f * Mathf.Sin(x * 41f) - 120f * x;
                p1 += pitch / Rate;
                p2 += pitch * 1.497f / Rate;
                p3 += pitch * 0.503f / Rate;
                float saw = (p1 % 1f) * 2f - 1f;
                float saw2 = (p2 % 1f) * 2f - 1f;
                float saw3 = (p3 % 1f) * 2f - 1f;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.25f;
                float v = saw * 0.35f + saw2 * 0.22f + saw3 * 0.3f + low * 0.55f;
                v = (float)Math.Tanh(v * 2.6f);
                data[i] = v * env * 0.55f;
            }
            return Clip("CutsceneScream", data);
        }

        static AudioClip MakeHit()
        {
            float len = 0.9f;
            var data = new float[(int)(Rate * len)];
            var rng = new System.Random(3);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.12f;
                float crack = noise * Mathf.Exp(-x * 40f) * 0.6f;
                float body = low * Mathf.Exp(-x * 7f) * 1.4f;
                float boom = Thump(x, 0f, 1f) * 1.2f;
                data[i] = (float)Math.Tanh((crack + body + boom) * 1.8f) * 0.8f;
            }
            return Clip("CutsceneHit", data);
        }

        // 삼키는 소리: 낮게 떨어지는 울림 두 번과 젖은 잡음.
        static AudioClip MakeGulp()
        {
            float len = 0.8f;
            var data = new float[(int)(Rate * len)];
            var rng = new System.Random(11);
            float low = 0f, phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float v = 0f;
                foreach (float at in new[] { 0f, 0.3f })
                {
                    float d = x - at;
                    if (d < 0f) continue;
                    float env = Mathf.Exp(-d * 9f) * Mathf.Clamp01(d * 120f);
                    float f = 150f * Mathf.Exp(-d * 6f) + 45f;
                    phase += f / Rate;
                    v += env * Mathf.Sin(2f * Mathf.PI * phase);
                }
                float noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.06f;
                v += low * 1.6f * Mathf.Exp(-x * 5f);
                data[i] = (float)Math.Tanh(v * 1.5f) * 0.8f;
            }
            return Clip("CutsceneGulp", data);
        }

        // 컷신 오브젝트와 따로 재생한다. 컷신은 3초쯤에 사라지지만 비명은 사망 화면까지 이어지며 잦아든다.
        static void PlayDetached(AudioClip clip, float volume)
        {
            if (!clip) return;
            var go = new GameObject("CaughtScreamAudio");
            var src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            src.clip = clip;
            src.volume = volume;
            src.Play();
            Destroy(go, clip.length + 0.1f);
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    // 공용 CaughtMonster 프리팹 대신 자기 모습 그대로 컷신에 나와야 하는 괴물(시식 아줌마 등)이 붙이는 표시.
    // 이 인터페이스를 단 컴포넌트가 잡은 괴물의 루트에 있으면, 컷신은 그 괴물 본인을 움직여서 덮치게 한다.
    public interface ICaughtCutsceneActor { }
}
