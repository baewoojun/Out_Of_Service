using System;
using System.Collections.Generic;

namespace OutOfService.AI
{
    /// <summary>
    /// 순찰 지점 방문 이력을 관리하여 괴물이 "계속 같은 지점만 배회"하는 문제를 방지하는 순수 C# 모델.
    /// - 최근에 방문한 지점과 현재 위치에서 너무 가까운 지점을 기피한다.
    /// - 오래 방문하지 않은 구역을 우선 선택해 맵 전체를 골고루 순찰하게 만든다.
    /// </summary>
    public class PatrolMemoryModel
    {
        public struct Point2D
        {
            public float X;
            public float Z;
            public Point2D(float x, float z) { X = x; Z = z; }
            public float DistanceTo(Point2D other)
            {
                float dx = X - other.X;
                float dz = Z - other.Z;
                return (float)Math.Sqrt(dx * dx + dz * dz);
            }
        }

        private readonly List<Point2D> _points = new List<Point2D>();
        private readonly List<float> _lastVisited = new List<float>();
        private readonly List<int> _visitCounts = new List<int>();
        private int _lastSelectedIndex = -1;

        public int Count { get { return _points.Count; } }

        public void SetPoints(IList<Point2D> points)
        {
            _points.Clear();
            _lastVisited.Clear();
            _visitCounts.Clear();
            _lastSelectedIndex = -1;
            if (points == null) return;
            for (int i = 0; i < points.Count; i++)
            {
                _points.Add(points[i]);
                _lastVisited.Add(-999f);
                _visitCounts.Add(0);
            }
        }

        public void AddPoint(float x, float z)
        {
            _points.Add(new Point2D(x, z));
            _lastVisited.Add(-999f);
            _visitCounts.Add(0);
        }

        public void MarkVisited(int index, float currentTime)
        {
            if (index < 0 || index >= _points.Count) return;
            _lastVisited[index] = currentTime;
            _visitCounts[index]++;
        }

        /// <summary>
        /// 다음 순찰 지점 인덱스를 고른다.
        /// </summary>
        /// <param name="currentPos">괴물 현재 위치</param>
        /// <param name="currentTime">현재 시간</param>
        /// <param name="minHopDistance">최소 이동 거리 (이보다 가까운 제자리 맴돌기 지점 감점)</param>
        /// <param name="avoidPos">기피할 위치 (Relief 단계에서 플레이어 반대편으로 보낼 때 사용)</param>
        /// <param name="avoidWeight">avoidPos에서 멀어지려는 가중치 (0이면 무시)</param>
        /// <param name="rng">무작위 다양성용 난수</param>
        public int SelectNextIndex(
            Point2D currentPos,
            float currentTime,
            float minHopDistance,
            Point2D avoidPos,
            float avoidWeight,
            Random rng)
        {
            int n = _points.Count;
            if (n == 0) return -1;
            if (n == 1)
            {
                _lastSelectedIndex = 0;
                return 0;
            }

            int bestIndex = -1;
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < n; i++)
            {
                float dist = currentPos.DistanceTo(_points[i]);
                float staleness = Math.Min(180f, currentTime - _lastVisited[i]); // 오래 안 간 곳일수록 가산
                float score = staleness * 1.4f - _visitCounts[i] * 8f;

                // 직전에 고른 지점은 강한 감점
                if (i == _lastSelectedIndex) score -= 200f;

                // 너무 가까운 지점(같은 자리 맴돌기)은 감점
                if (dist < minHopDistance)
                {
                    score -= (minHopDistance - dist) * 14f + 40f;
                }
                else
                {
                    // 적당히 이동하는 경로를 선호 (너무 먼 반대쪽만 왕복하지 않도록 완만한 곡선)
                    score += Math.Min(dist, 45f) * 0.45f;
                }

                // Relief(이완) 단계: 플레이어로부터 멀리 떨어진 구역을 선호
                if (avoidWeight > 0f)
                {
                    float awayDist = avoidPos.DistanceTo(_points[i]);
                    score += Math.Min(awayDist, 80f) * avoidWeight;
                }

                // 예측 불가능한 자연스러운 배회를 위한 소폭 난수
                if (rng != null)
                {
                    score += (float)(rng.NextDouble() * 18.0);
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            _lastSelectedIndex = bestIndex;
            return bestIndex;
        }
    }
}
