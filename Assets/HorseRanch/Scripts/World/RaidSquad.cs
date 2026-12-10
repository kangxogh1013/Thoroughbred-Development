using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 암시장 경비대 단속: 계단으로 경비들이 줄지어 들어와 둘은 출구를 막고, 나머지는 플레이어를 쫓는다.
    /// 손님 · 상인들은 끌려가 사라졌다가 다음 날 돌아온다. 경고등(빨간 번쩍임)은 GameUI가 화면에 그린다.
    /// </summary>
    public class RaidSquad : MonoBehaviour
    {
        [Tooltip("출구를 막고 서는 경비 (계단 앞)")]
        [SerializeField] private GridMover[] blockers;
        [Tooltip("플레이어를 쫓는 경비")]
        [SerializeField] private GridMover[] chasers;
        [Tooltip("단속 때 끌려가 사라지는 손님 · 상인")]
        [SerializeField] private GameObject[] crowd;
        [Tooltip("경비가 한 명씩 들어오는 간격 (초)")]
        [SerializeField] [Range(0.1f, 2f)] private float enterGap = 0.45f;

        private float t;
        public bool Active { get; private set; }

        private void Awake() { SetGuards(false); }

        private void SetGuards(bool on)
        {
            foreach (var g in blockers) if (g != null) g.gameObject.SetActive(on);
            foreach (var g in chasers) if (g != null) g.gameObject.SetActive(on && false);
        }

        /// <summary>단속 시작</summary>
        public void Begin()
        {
            Active = true;
            t = 0f;
            foreach (var g in blockers) if (g != null) { g.gameObject.SetActive(true); g.Teleport(g.StartCell, g.StartFacing); }
            foreach (var c in crowd) if (c != null) c.SetActive(false);
        }

        /// <summary>매 프레임: 경비가 차례로 들어와 쫓아감. 누가 바로 옆에 붙으면 true (잡힘)</summary>
        public bool Tick(Vector2Int player)
        {
            if (!Active) return false;
            t += Time.deltaTime;
            for (int i = 0; i < chasers.Length; i++)
            {
                var g = chasers[i];
                if (g == null) continue;
                if (!g.gameObject.activeSelf)
                {
                    if (t < (i + 1) * enterGap) continue;
                    g.gameObject.SetActive(true);
                    g.Teleport(g.StartCell, g.StartFacing);
                    continue;
                }
                var d = player - g.Cell;
                if (Mathf.Abs(d.x) + Mathf.Abs(d.y) <= 1) { g.Face(d); return true; }
                if (!g.IsMoving)
                {
                    var dir = GridPath.NextStep(g.Map, g.Cell, player);
                    if (dir != Vector2Int.zero) g.TryMove(dir, true);
                }
            }
            return t > 25f;   // 끝까지 도망쳐도 결국 붙잡힘 (출구가 막혀 있음)
        }

        /// <summary>단속 끝 (플레이어를 끌고 감): 경비는 사라지고 손님들은 다음 날 돌아올 때까지 없음</summary>
        public void End()
        {
            Active = false;
            foreach (var g in blockers) if (g != null) g.gameObject.SetActive(false);
            foreach (var g in chasers) if (g != null) g.gameObject.SetActive(false);
        }

        /// <summary>다음 날: 손님 · 상인 복귀</summary>
        public void RestoreCrowd()
        {
            foreach (var c in crowd) if (c != null) c.SetActive(true);
        }

#if UNITY_EDITOR
        public void EditorSetup(GridMover[] block, GridMover[] chase, GameObject[] people) { blockers = block; chasers = chase; crowd = people; }
#endif
    }
}
