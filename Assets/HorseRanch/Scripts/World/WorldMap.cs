using System.Collections.Generic;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 구역 목록 + 타일 점유(캐릭터) + 상호작용 대상 조회. 씬에 1개.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldMap : MonoBehaviour
    {
        [SerializeField] private WorldArea[] areas;
        [Tooltip("NPC가 서 있으면 안 되는 칸 (울타리 출입문 등). 문 · 도착 칸 주변은 자동으로 추가")]
        [SerializeField] private Vector2Int[] keepClearCells;
        private readonly HashSet<Vector2Int> keepClear = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> doorCells = new HashSet<Vector2Int>();
        private bool keepClearInit;

        private readonly Dictionary<Vector2Int, GridMover> occupants = new Dictionary<Vector2Int, GridMover>();
        private readonly Dictionary<Vector2Int, Interactable> interactables = new Dictionary<Vector2Int, Interactable>();
        // 실행 중에 막히는 칸 (야생마가 있는 날만 막힘 등)
        private readonly HashSet<Vector2Int> dynamicBlocks = new HashSet<Vector2Int>();

        public WorldArea[] Areas { get { return areas; } }

        public WorldArea AreaAt(Vector2Int cell)
        {
            for (int i = 0; i < areas.Length; i++) if (areas[i].Contains(cell)) return areas[i];
            return null;
        }

        public WorldArea Area(int index) { return areas[index]; }

        public bool IsWalkable(Vector2Int cell)
        {
            var a = AreaAt(cell);
            return a != null && !a.IsBlocked(cell) && !dynamicBlocks.Contains(cell);
        }

        /// <summary>실행 중에 칸을 막거나 풂 (구역 지형 데이터는 그대로)</summary>
        public void SetDynamicBlock(Vector2Int cell, bool blocked)
        {
            if (blocked) dynamicBlocks.Add(cell); else dynamicBlocks.Remove(cell);
        }

        public bool IsFree(Vector2Int cell) { return IsWalkable(cell) && !occupants.ContainsKey(cell); }

        // ===== 점유 =====
        public void Occupy(Vector2Int cell, GridMover m) { occupants[cell] = m; }
        public void Release(Vector2Int cell, GridMover m)
        {
            GridMover cur;
            if (occupants.TryGetValue(cell, out cur) && cur == m) occupants.Remove(cell);
        }
        public GridMover OccupantAt(Vector2Int cell)
        {
            GridMover m;
            return occupants.TryGetValue(cell, out m) ? m : null;
        }

        // ===== 상호작용 =====
        public void Register(Interactable it, Vector2Int cell)
        {
            interactables[cell] = it;
            // 문: 문 칸 · 앞뒤 칸 · 들어가서 도착하는 칸 주변엔 NPC가 머물지 않게
            if (it.Kind == InteractKind.Door) { doorCells.Add(cell); AddClearAround(cell); AddClearAround(it.WarpCell); }
        }

        private void AddClearAround(Vector2Int c)
        {
            keepClear.Add(c);
            keepClear.Add(c + Vector2Int.up); keepClear.Add(c + Vector2Int.down);
            keepClear.Add(c + Vector2Int.left); keepClear.Add(c + Vector2Int.right);
        }

#if UNITY_EDITOR
        public void EditorSetKeepClear(Vector2Int[] cells) { keepClearCells = cells; }
#endif

        /// <summary>문 칸 (NPC는 집에 들어갈 때 말고는 절대 서지 않음)</summary>
        public bool IsDoor(Vector2Int cell) { return doorCells.Contains(cell); }

        /// <summary>NPC가 걸어 들어가면 안 되는 칸 (문 앞 · 출입구)</summary>
        public bool KeepClear(Vector2Int cell)
        {
            if (!keepClearInit)
            {
                keepClearInit = true;
                if (keepClearCells != null) foreach (var c in keepClearCells) keepClear.Add(c);
            }
            return keepClear.Contains(cell);
        }
        public void Unregister(Interactable it, Vector2Int cell)
        {
            Interactable cur;
            if (interactables.TryGetValue(cell, out cur) && cur == it) interactables.Remove(cell);
        }

        /// <summary>해당 칸의 상호작용 대상 (NPC 우선, 다음 고정 오브젝트)</summary>
        public Interactable InteractableAt(Vector2Int cell)
        {
            var m = OccupantAt(cell);
            if (m != null)
            {
                var npc = m.GetComponent<Interactable>();
                if (npc != null) return npc;
            }
            Interactable it;
            return interactables.TryGetValue(cell, out it) ? it : null;
        }
    }
}
