using System;

namespace OutOfService.AI
{
    /// <summary>
    /// 플레이어가 괴물 눈을 피해 숨었을 때의 행동 규칙 (순수 C#, 단위 테스트 가능).
    /// 1) 놓친 자리 주변을 잠깐 뒤진다. 은신처 바로 앞(StandOffDistance 안)에는 서 있지 않는다.
    /// 2) 시간이 다 되면 은신처에서 LeaveDistance 이상 떨어진 곳으로 떠난다.
    /// 3) 떠난 뒤 IgnoreSeconds 동안은 그 은신처 근처의 힌트·소음에 다시 끌려오지 않는다 (숨으면 확실히 보상).
    /// 플레이어가 은신처에서 나오면 모든 상태를 지운다.
    /// </summary>
    public class HiddenSearchModel
    {
        public float SearchSeconds { get; set; }
        public float StandOffDistance { get; set; }
        public float LeaveDistance { get; set; }
        public float IgnoreSeconds { get; set; }

        /// <summary>숨은 플레이어를 찾느라 주변을 뒤지는 중</summary>
        public bool Active { get; private set; }
        public PatrolMemoryModel.Point2D HidePosition { get; private set; }
        public float SearchUntil { get; private set; }
        public float IgnoreUntil { get; private set; }

        public HiddenSearchModel(float searchSeconds = 9f, float standOffDistance = 3f, float leaveDistance = 16f, float ignoreSeconds = 30f)
        {
            SearchSeconds = searchSeconds;
            StandOffDistance = standOffDistance;
            LeaveDistance = leaveDistance;
            IgnoreSeconds = ignoreSeconds;
            IgnoreUntil = -1f;
        }

        /// <summary>추격 중에 플레이어가 들키지 않고 숨었을 때 호출</summary>
        public void Begin(PatrolMemoryModel.Point2D hidePosition, float now)
        {
            Active = true;
            HidePosition = hidePosition;
            SearchUntil = now + Math.Max(1f, SearchSeconds);
        }

        /// <summary>수색 시간이 끝났고 플레이어가 아직 숨어 있으면 true → <see cref="Leave"/> 호출</summary>
        public bool ShouldLeave(float now, bool targetHidden)
        {
            return Active && targetHidden && now >= SearchUntil;
        }

        public void Leave(float now)
        {
            Active = false;
            IgnoreUntil = now + Math.Max(0f, IgnoreSeconds);
        }

        /// <summary>플레이어가 은신처에서 나왔거나 다른 이유로 숨기 상황이 끝났을 때</summary>
        public void Cancel()
        {
            Active = false;
            IgnoreUntil = -1f;
        }

        /// <summary>
        /// 은신처 근처에서 온 힌트·소음을 무시해야 하면 true.
        /// 떠난 뒤 무시 시간 안일 때, 그리고 숨은 플레이어를 찾는 중일 때도 무시한다
        /// (찾는 중에 힌트가 오면 수색이 새로 시작돼 정해진 수색 시간보다 오래 머물게 되므로).
        /// </summary>
        public bool ShouldIgnoreStimulus(PatrolMemoryModel.Point2D stimulus, float stimulusRadius, float now, bool targetHidden)
        {
            if (!targetHidden || (!Active && now >= IgnoreUntil)) return false;
            float reach = Math.Max(0f, stimulusRadius) + StandOffDistance + 3f;
            return stimulus.DistanceTo(HidePosition) <= reach;
        }

        /// <summary>수색 지점이 은신처 바로 앞이면 바깥(StandOffDistance)으로 밀어낸다. 수색 중이 아니면 그대로.</summary>
        public PatrolMemoryModel.Point2D KeepOutOfHideSpot(PatrolMemoryModel.Point2D candidate, PatrolMemoryModel.Point2D fallbackFrom)
        {
            if (!Active) return candidate;
            float d = candidate.DistanceTo(HidePosition);
            if (d >= StandOffDistance) return candidate;
            float dx = candidate.X - HidePosition.X, dz = candidate.Z - HidePosition.Z;
            if (d < 0.05f)
            {
                // 정확히 은신처 위면 괴물이 있던 쪽으로 밀어낸다
                dx = fallbackFrom.X - HidePosition.X;
                dz = fallbackFrom.Z - HidePosition.Z;
                d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < 0.05f) { dx = 1f; dz = 0f; d = 1f; }
            }
            float s = StandOffDistance / d;
            return new PatrolMemoryModel.Point2D(HidePosition.X + dx * s, HidePosition.Z + dz * s);
        }

        /// <summary>떠날 때 향할 지점: 은신처에서 괴물 쪽 방향으로 LeaveDistance 떨어진 곳</summary>
        public PatrolMemoryModel.Point2D LeaveTarget(PatrolMemoryModel.Point2D monsterPosition)
        {
            float dx = monsterPosition.X - HidePosition.X, dz = monsterPosition.Z - HidePosition.Z;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < 0.05f) { dx = 1f; dz = 0f; d = 1f; }
            float s = LeaveDistance / d;
            return new PatrolMemoryModel.Point2D(HidePosition.X + dx * s, HidePosition.Z + dz * s);
        }

        public bool IsFarEnough(PatrolMemoryModel.Point2D point)
        {
            return point.DistanceTo(HidePosition) >= LeaveDistance * 0.8f;
        }
    }
}
