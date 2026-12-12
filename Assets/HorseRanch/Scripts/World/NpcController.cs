using System;
using System.Collections.Generic;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>정해진 영역 안을 무작위로 걷는 NPC. 말을 걸면 멈추고 플레이어 쪽을 본다</summary>
    [RequireComponent(typeof(GridMover))]
    public class NpcController : MonoBehaviour
    {
        [SerializeField] private GridMover mover;
        [Tooltip("돌아다닐 수 있는 전역 타일 영역")]
        [SerializeField] private RectInt wanderArea;
        [SerializeField] private bool stationary;
        [SerializeField] [Range(0.3f, 6f)] private float minWait = 0.8f;
        [SerializeField] [Range(0.3f, 8f)] private float maxWait = 3f;

        private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        private float timer;
        private float pauseTimer;
        // 저녁에 집(가까운 문)으로 걸어가는 경로
        private List<Vector2Int> route;
        private int routeIndex;
        private float blockedTime;
        private Action routeDone;

        public bool OnRoute { get { return route != null; } }
        public GridMover Mover { get { return mover; } }

        /// <summary>경로를 따라 걷고 끝나면 done 호출 (막혀서 2.5초 못 움직여도 끝난 것으로)</summary>
        public void FollowRoute(List<Vector2Int> path, Action done)
        {
            route = path; routeIndex = 0; blockedTime = 0f; routeDone = done;
        }

        public void CancelRoute() { route = null; routeDone = null; }

#if UNITY_EDITOR
        public void EditorSetup(GridMover m, RectInt area, bool stay)
        {
            mover = m; wanderArea = area; stationary = stay;
        }
#endif

        private void Start() { timer = UnityEngine.Random.Range(minWait, maxWait); }

        private void Update()
        {
            if (pauseTimer > 0f) { pauseTimer -= Time.deltaTime; return; }
            if (route != null) { StepRoute(); return; }
            if (stationary || mover.IsMoving) return;
            var map = mover.Map;
            // 문 앞 · 출입구에 서 있으면 기다리지 않고 바로 비켜남 (영역 밖이라도)
            if (map != null && map.KeepClear(mover.Cell)) { StepAside(mover.Cell, true); return; }
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = UnityEngine.Random.Range(minWait, maxWait);
            var d = Dirs[UnityEngine.Random.Range(0, Dirs.Length)];
            var next = mover.Cell + d;
            // 문 칸 · 문 앞 · 울타리 출입구엔 들어가지 않음 (길 막기 방지)
            bool blockedSpot = map != null && (map.KeepClear(next) || map.IsDoor(next));
            if (wanderArea.Contains(next) && !blockedSpot) mover.TryMove(d, false);
            else mover.Face(d);
        }

        private void StepRoute()
        {
            if (mover.IsMoving) return;
            if (routeIndex >= route.Count) { FinishRoute(); return; }
            var d = route[routeIndex] - mover.Cell;
            if (d == Vector2Int.zero) { routeIndex++; return; }
            if (mover.TryMove(d, false)) { routeIndex++; blockedTime = 0f; return; }
            blockedTime += Time.deltaTime;
            if (blockedTime > 2.5f) FinishRoute();
        }

        private void FinishRoute()
        {
            var done = routeDone;
            route = null; routeDone = null;
            if (done != null) done();
        }

        /// <summary>
        /// 옆으로 비켜서기 (대화가 끝났을 때 · 문 앞에 서 있을 때). avoid 칸(플레이어 자리)과 문 칸은 피하고,
        /// 문 앞이 아닌 빈칸을 먼저 고른다. 가게 주인처럼 제자리 NPC는 움직이지 않음. 움직였으면 true
        /// </summary>
        public bool StepAside(Vector2Int avoid, bool anyArea = false)
        {
            if (stationary || route != null || mover.IsMoving || mover.Map == null) return false;
            pauseTimer = 0f;
            var map = mover.Map;
            int start = UnityEngine.Random.Range(0, Dirs.Length);
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < Dirs.Length; k++)
                {
                    var d = Dirs[(start + k) % Dirs.Length];
                    var next = mover.Cell + d;
                    if (next == avoid || map.IsDoor(next) || !map.IsFree(next)) continue;
                    if (pass == 0 && (map.KeepClear(next) || (!anyArea && !wanderArea.Contains(next)))) continue;   // 1차: 좋은 칸만
                    if (mover.TryMove(d, false)) { timer = UnityEngine.Random.Range(minWait, maxWait); return true; }
                }
            return false;
        }

        /// <summary>대화 시작: 잠시 멈추고 플레이어를 바라봄</summary>
        public void TalkTo(Vector2Int playerCell, float pauseSeconds)
        {
            pauseTimer = pauseSeconds;
            var d = playerCell - mover.Cell;
            if (d.x != 0 && d.y != 0) d.y = 0;
            if (d != Vector2Int.zero) mover.Face(new Vector2Int(Mathf.Clamp(d.x, -1, 1), Mathf.Clamp(d.y, -1, 1)));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.6f);
            Gizmos.DrawWireCube(new Vector3(wanderArea.x + wanderArea.width * 0.5f, wanderArea.y + wanderArea.height * 0.5f, 0f), new Vector3(wanderArea.width, wanderArea.height, 0f));
        }
    }
}
