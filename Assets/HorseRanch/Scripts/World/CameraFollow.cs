using UnityEngine;

namespace HorseRanch
{
    /// <summary>플레이어를 따라가되 현재 구역 밖은 보이지 않게 제한</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private WorldMap map;
        [Tooltip("클수록 바로 따라감 (낮으면 미끄러지는 느낌)")] [SerializeField] [Range(1f, 60f)] private float smooth = 22f;
        [SerializeField] private Camera cam;

        [Header("HUD 여백 (유닛)")]
        [Tooltip("화면 위쪽 HUD(날짜 · 소지금 · 시계 패널)에 가려지는 높이. 구역 맨 위가 이만큼 더 아래에 보이도록 카메라가 더 올라감")]
        [SerializeField] [Range(0f, 5f)] private float topMargin = 2.6f;
        [Tooltip("화면 아래 조작 안내 줄에 가려지는 높이")]
        [SerializeField] [Range(0f, 3f)] private float bottomMargin = 1.1f;

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 goal = Clamped(target.position);
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
        }

        public void SetTarget(Transform t, bool snap)
        {
            target = t;
            if (snap) Snap();
        }

        /// <summary>구역 이동 직후 즉시 이동</summary>
        public void Snap()
        {
            if (target != null) transform.position = Clamped(target.position);
        }

        private Vector3 Clamped(Vector3 p)
        {
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            var area = map.AreaAt(new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)));
            float x = p.x, y = p.y;
            if (area != null)
            {
                Rect r = area.WorldRect;
                x = r.width <= halfW * 2f ? r.center.x : Mathf.Clamp(x, r.xMin + halfW, r.xMax - halfW);
                // HUD에 가리는 위 · 아래 여백만큼 카메라가 구역 밖까지 더 갈 수 있게 해서 맨 위 줄 사람 · 물건이 보이도록
                float lo = r.yMin + halfH - bottomMargin, hi = r.yMax - halfH + topMargin;
                y = lo >= hi ? (lo + hi) * 0.5f : Mathf.Clamp(y, lo, hi);
            }
            return new Vector3(x, y, -10f);
        }
    }
}
