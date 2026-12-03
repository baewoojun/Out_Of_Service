using System.Collections.Generic;
using UnityEngine;

namespace OutOfService.AI
{
    /// <summary>
    /// 맵의 구역(섹터)을 정의하는 컴포넌트.
    /// 예: "열차 주변", "정문 로비", "2층 의류매장", "회전목마 광장", "지하 창고"
    /// 관찰자 AI(ObserverDirectorAI)가 이 구역 이름을 사용해
    /// "열차 주변에서 큰 소음 감지됨" 같은 대략적인 힌트를 괴물에게 전달한다.
    /// </summary>
    public class MapZone : MonoBehaviour
    {
        public static readonly List<MapZone> All = new List<MapZone>();

        [Header("구역 정보")]
        [Tooltip("관찰자 AI가 힌트 문구로 사용할 구역 이름 (예: 열차 주변, 정문 로비)")]
        public string zoneName = "열차 주변";

        [Tooltip("BoxCollider가 없을 때 사용할 구역 반경(m)")]
        public float radius = 14f;

        [Tooltip("같은 층으로 판정할 높이 허용 오차(m)")]
        public float floorTolerance = 3.2f;

        [Header("수색·순찰 거점 (선택)")]
        [Tooltip("비워 두면 구역 중심과 주변 반경을 자동으로 수색 지점으로 사용")]
        public Transform[] searchPoints;

        [Header("에디터 기즈모")]
        public Color gizmoColor = new Color(0.2f, 0.85f, 1f, 0.25f);

        private BoxCollider _box;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
        }

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public Vector3 Center
        {
            get
            {
                if (_box != null) return _box.bounds.center;
                return transform.position;
            }
        }

        public float EffectiveRadius
        {
            get
            {
                if (_box != null)
                {
                    Vector3 ext = _box.bounds.extents;
                    return Mathf.Max(4f, Mathf.Sqrt(ext.x * ext.x + ext.z * ext.z));
                }
                return Mathf.Max(4f, radius);
            }
        }

        public bool Contains(Vector3 worldPos)
        {
            if (_box != null)
            {
                Bounds b = _box.bounds;
                return worldPos.x >= b.min.x && worldPos.x <= b.max.x
                    && worldPos.z >= b.min.z && worldPos.z <= b.max.z
                    && Mathf.Abs(worldPos.y - b.center.y) <= Mathf.Max(floorTolerance, b.extents.y + 1f);
            }

            Vector3 diff = worldPos - transform.position;
            if (Mathf.Abs(diff.y) > floorTolerance) return false;
            diff.y = 0f;
            return diff.sqrMagnitude <= radius * radius;
        }

        public float HorizontalDistanceTo(Vector3 worldPos)
        {
            Vector3 c = Center;
            Vector3 diff = worldPos - c;
            float verticalPenalty = Mathf.Abs(diff.y) > floorTolerance ? Mathf.Abs(diff.y) * 4f : 0f;
            diff.y = 0f;
            return diff.magnitude + verticalPenalty;
        }

        /// <summary>
        /// 구역 내 괴물 순찰/수색에 쓸 대표 지점들을 수집한다.
        /// </summary>
        public void CollectPatrolPoints(List<Vector3> results)
        {
            if (results == null) return;
            bool addedAny = false;
            if (searchPoints != null && searchPoints.Length > 0)
            {
                for (int i = 0; i < searchPoints.Length; i++)
                {
                    if (searchPoints[i] != null)
                    {
                        results.Add(searchPoints[i].position);
                        addedAny = true;
                    }
                }
            }
            if (!addedAny)
            {
                results.Add(Center);
            }
        }

        /// <summary>
        /// 플레이어 정확한 좌표를 숨기고 "이 구역 대략 어딘가" 좌표를 생성한다.
        /// </summary>
        public Vector3 GetFuzzyHintPoint(Vector3 eventPos, float minJitter = 3.5f, float maxJitter = 7.5f)
        {
            Vector3 c = Center;
            // 구역 중심과 실제 이벤트 위치를 45:55로 섞고 랜덤 오차를 추가해 정확한 위치 노출 방지
            Vector3 blended = Vector3.Lerp(c, eventPos, 0.55f);
            blended.y = eventPos.y;

            Vector2 dir = Random.insideUnitCircle;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
            dir.Normalize();
            float jitter = Random.Range(minJitter, maxJitter);
            Vector3 candidate = blended + new Vector3(dir.x * jitter, 0f, dir.y * jitter);

            // 구역 반경 밖으로 너무 벗어나지 않도록 보정
            Vector3 fromCenter = candidate - c;
            fromCenter.y = 0f;
            float maxR = Mathf.Max(3f, EffectiveRadius * 0.85f);
            if (fromCenter.magnitude > maxR)
            {
                fromCenter = fromCenter.normalized * maxR;
                candidate = new Vector3(c.x + fromCenter.x, eventPos.y, c.z + fromCenter.z);
            }
            return candidate;
        }

        public static MapZone FindZoneFor(Vector3 worldPos, out float distance)
        {
            MapZone containing = null;
            float bestContainDist = float.MaxValue;
            MapZone nearest = null;
            float bestNearestDist = float.MaxValue;

            for (int i = 0; i < All.Count; i++)
            {
                MapZone z = All[i];
                if (z == null || !z.isActiveAndEnabled) continue;
                float d = z.HorizontalDistanceTo(worldPos);
                if (z.Contains(worldPos) && d < bestContainDist)
                {
                    bestContainDist = d;
                    containing = z;
                }
                if (d < bestNearestDist)
                {
                    bestNearestDist = d;
                    nearest = z;
                }
            }

            if (containing != null)
            {
                distance = bestContainDist;
                return containing;
            }
            distance = bestNearestDist;
            return nearest;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = gizmoColor;
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(box.center, box.size);
                Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.85f);
                Gizmos.DrawWireCube(box.center, box.size);
                Gizmos.matrix = Matrix4x4.identity;
            }
            else
            {
                Gizmos.DrawWireSphere(transform.position, radius);
            }

            if (searchPoints != null)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
                for (int i = 0; i < searchPoints.Length; i++)
                {
                    if (searchPoints[i] != null)
                    {
                        Gizmos.DrawSphere(searchPoints[i].position, 0.35f);
                    }
                }
            }
        }
    }
}
