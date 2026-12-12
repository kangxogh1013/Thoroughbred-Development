using System.Collections.Generic;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 우리 집 가구: 저장된 배치(State.placedFurniture)대로 그림을 세우고 칸을 막는다.
    /// 놓을 수 있는지 검사: 빈 바닥 + 출구 앞이 아님 + 놓아도 집 안 모든 빈 칸이 이어져 있음 (침대 · 책상 · 문에 갈 수 있게)
    /// </summary>
    public class HomeDecor : MonoBehaviour
    {
        [SerializeField] private RanchGameRunner runner;
        [SerializeField] private WorldMap map;
        [Tooltip("집 구역 왼쪽 아래 (월드 칸)")] [SerializeField] private Vector2Int origin;
        [SerializeField] private Vector2Int size = new Vector2Int(16, 11);
        [Tooltip("출구 앞처럼 비워 둘 칸 (구역 기준)")] [SerializeField] private Vector2Int[] keepClear;
        [Tooltip("가구 그림 (번호 = RanchGame.FurnitureNames)")] [SerializeField] private Sprite[] sprites;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<Vector2Int> blocked = new List<Vector2Int>();

        public Vector2Int Origin { get { return origin; } }

        private void OnEnable()
        {
            if (runner == null || runner.Game == null) return;
            runner.Game.Changed += Rebuild;
            Rebuild();
        }

        private void OnDisable()
        {
            if (runner != null && runner.Game != null) runner.Game.Changed -= Rebuild;
        }

        public bool Contains(Vector2Int cell)
        {
            var l = cell - origin;
            return l.x > 0 && l.y > 0 && l.x < size.x - 1 && l.y < size.y - 2;
        }

        public Vector2Int ToLocal(Vector2Int cell) { return cell - origin; }

        /// <summary>저장된 배치대로 다시 세우기</summary>
        public void Rebuild()
        {
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            foreach (var c in blocked) map.SetDynamicBlock(c, false);
            blocked.Clear();
            var g = runner.Game;
            if (g == null) return;
            foreach (var f in g.State.placedFurniture)
            {
                var cell = origin + new Vector2Int(f.x, f.y);
                var go = new GameObject("Furniture_" + RanchGame.FurnitureNames[Mathf.Clamp(f.id, 0, RanchGame.FurnitureNames.Length - 1)]);
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.02f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = f.id >= 0 && f.id < sprites.Length ? sprites[f.id] : null;
                bool walk = RanchGame.FurnitureWalkable(f.id);
                sr.sortingOrder = walk ? YSort.GroundOrder + 20 : YSort.Order(cell.y);
                spawned.Add(go);
                if (!walk) { map.SetDynamicBlock(cell, true); blocked.Add(cell); }
            }
        }

        /// <summary>그 칸에 놓을 수 있나 (안 되면 이유)</summary>
        public bool CanPlace(Vector2Int cell, int id, out string reason)
        {
            reason = null;
            if (!Contains(cell)) { reason = "집 안 바닥에만 놓을 수 있어요."; return false; }
            var l = ToLocal(cell);
            if (runner.Game.PlacedAt(l.x, l.y) >= 0) { reason = "이미 가구가 있어요."; return false; }
            if (keepClear != null) foreach (var k in keepClear) if (k == l) { reason = "문 앞은 비워 둬야 해요."; return false; }
            if (map.InteractableAt(cell) != null) { reason = "그 자리는 비워 둬야 해요."; return false; }
            if (!map.IsFree(cell)) { reason = "빈 바닥이 아니에요."; return false; }
            if (RanchGame.FurnitureWalkable(id)) return true;
            if (!StaysConnected(cell)) { reason = "거기에 두면 방이 막혀요. 다른 곳에 두세요."; return false; }
            return true;
        }

        /// <summary>cell을 막아도 집 안 빈 칸이 모두 이어져 있는지 (BFS)</summary>
        private bool StaysConnected(Vector2Int cell)
        {
            var walk = new List<Vector2Int>();
            for (int x = 1; x < size.x - 1; x++)
                for (int y = 1; y < size.y - 2; y++)
                {
                    var c = origin + new Vector2Int(x, y);
                    if (c != cell && map.IsWalkable(c)) walk.Add(c);
                }
            if (walk.Count == 0) return true;
            var seen = new HashSet<Vector2Int> { walk[0] };
            var q = new Queue<Vector2Int>(); q.Enqueue(walk[0]);
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (n == cell || seen.Contains(n) || !Contains(n) || !map.IsWalkable(n)) continue;
                    seen.Add(n); q.Enqueue(n);
                }
            }
            return seen.Count == walk.Count;
        }

#if UNITY_EDITOR
        public void EditorSetup(RanchGameRunner r, WorldMap m, Vector2Int o, Vector2Int s, Vector2Int[] clear, Sprite[] spr)
        { runner = r; map = m; origin = o; size = s; keepClear = clear; sprites = spr; }
#endif
    }
}
