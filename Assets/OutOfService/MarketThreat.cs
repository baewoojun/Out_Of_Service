using UnityEngine;

namespace OutOfService
{
    // 마트의 임시 마네킹 괴물. 같은 층 7m 안이면 따라오고, 닿으면 공격한다.
    // 플레이어가 숨는 장소(HideSpot)에 들어가면 놓친다: 마지막으로 본 자리 근처를 잠깐 뒤지다가 순찰로 돌아간다.
    // 바로 앞(3m 안)에서 숨으면 들킨 것으로 보고 그대로 공격한다.
    public class MarketThreat : MonoBehaviour
    {
        [Tooltip("플레이어를 놓친 뒤 근처를 뒤지는 시간(초)")] public float searchSeconds = 8f;
        [Tooltip("뒤지는 범위(m)")] public float searchRadius = 3f;
        [Tooltip("이 거리 안에서 숨으면 들킴")] public float catchHideDistance = 3f;

        Vector3 start;
        float nextHit;
        float patrolDirection = 1f;
        PlayerHiding hiding;
        bool chasing, wasHidden, sawHide;
        Vector3 lastPlayerPos, lastKnown, searchPoint;
        float searchUntil, nextSearchPoint;

        public bool IsSearching => Time.time < searchUntil;

        void Awake() { start = transform.position; }

        void Update()
        {
            MarketPlayer player = MarketPlayer.Instance;
            if (MarketSettings.IsOpen || player == null || MarketGame.Instance == null || MarketGame.Instance.finished || MarketGame.Instance.failed) return;
            if (hiding == null) hiding = player.GetComponent<PlayerHiding>();
            bool hidden = hiding != null && hiding.IsHidden;

            Vector3 flatTarget = new Vector3(player.transform.position.x, transform.position.y, player.transform.position.z);
            float distance = Vector3.Distance(transform.position, flatTarget);
            bool sameFloor = Mathf.Abs(player.transform.position.y - transform.position.y) < 1.8f;

            if (hidden && !wasHidden)
            {
                // 숨기 직전 위치 기준으로 판단 (숨으면 플레이어가 숨는 지점으로 옮겨지므로)
                sawHide = chasing && Vector3.Distance(transform.position, lastPlayerPos) < catchHideDistance;
                if (chasing && !sawHide)
                {
                    lastKnown = lastPlayerPos;
                    searchPoint = lastKnown;
                    searchUntil = Time.time + searchSeconds;
                    nextSearchPoint = Time.time + 3f;
                }
            }
            if (!hidden) { sawHide = false; lastPlayerPos = flatTarget; }
            wasHidden = hidden;
            bool concealed = hidden && !sawHide;

            if (sameFloor && distance < 7f && !concealed)
            {
                chasing = true;
                searchUntil = 0f;
                transform.position = Vector3.MoveTowards(transform.position, flatTarget, 2.1f * Time.deltaTime);
                transform.LookAt(flatTarget);
                if (distance < 1.7f && Time.time >= nextHit)
                {
                    nextHit = Time.time + 2f;
                    if (hidden) hiding.Exit();   // 숨은 곳에서 끌려 나옴
                    player.TakeDamage(18f, transform);
                    MarketGame.Instance.Show("무언가가 바로 뒤에 있다!", 2f);
                }
            }
            else if (Time.time < searchUntil)
            {
                // 마지막으로 본 자리 근처를 몇 군데 돌아본다
                chasing = false;
                Vector3 p = new Vector3(searchPoint.x, transform.position.y, searchPoint.z);
                if (Vector3.Distance(transform.position, p) < 0.3f || Time.time >= nextSearchPoint)
                {
                    Vector2 r = Random.insideUnitCircle * searchRadius;
                    searchPoint = lastKnown + new Vector3(r.x, 0f, r.y);
                    nextSearchPoint = Time.time + 2.5f;
                }
                else
                {
                    transform.position = Vector3.MoveTowards(transform.position, p, 1.4f * Time.deltaTime);
                    transform.LookAt(p);
                }
            }
            else
            {
                // 순찰: 시작 자리 앞뒤 8m 를 오간다 (쫓다가 멀리 왔으면 시작 줄로 돌아옴)
                chasing = false;
                float dz = transform.position.z - start.z;
                if (dz > 8f) patrolDirection = -1f; else if (dz < -8f) patrolDirection = 1f;
                Vector3 pos = transform.position + Vector3.forward * patrolDirection * 1.2f * Time.deltaTime;
                pos.x = Mathf.MoveTowards(pos.x, start.x, 1.2f * Time.deltaTime);
                transform.position = pos;
            }
        }
    }
}
