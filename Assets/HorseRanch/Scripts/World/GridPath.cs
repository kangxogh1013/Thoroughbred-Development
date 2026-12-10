using System.Collections.Generic;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>칸 단위 길찾기 (BFS). 경비대 추격 · 단속에 쓴다. 버퍼를 재사용해 매번 새로 만들지 않음</summary>
    public static class GridPath
    {
        private static readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();
        private static readonly Dictionary<Vector2Int, Vector2Int> parent = new Dictionary<Vector2Int, Vector2Int>();
        private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>from에서 to로 가는 첫 걸음 방향 (못 가면 zero). 다른 캐릭터가 서 있는 칸은 to 말고는 피함</summary>
        public static Vector2Int NextStep(WorldMap map, Vector2Int from, Vector2Int to, int maxNodes = 900)
        {
            if (from == to) return Vector2Int.zero;
            queue.Clear(); parent.Clear();
            queue.Enqueue(from); parent[from] = from;
            int n = 0;
            while (queue.Count > 0 && n++ < maxNodes)
            {
                var c = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var next = c + Dirs[i];
                    if (parent.ContainsKey(next)) continue;
                    bool goal = next == to;
                    if (!goal && !map.IsFree(next)) continue;
                    if (goal && !map.IsWalkable(next)) continue;
                    parent[next] = c;
                    if (goal)
                    {
                        var step = next;
                        while (parent[step] != from) step = parent[step];
                        return step - from;
                    }
                    queue.Enqueue(next);
                }
            }
            return Vector2Int.zero;
        }

        /// <summary>두 칸 사이에 벽이 없는지 (시야 확인, 끝 칸 둘은 제외)</summary>
        public static bool LineOfSight(WorldMap map, Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(b.x - a.x), dy = Mathf.Abs(b.y - a.y), sx = a.x < b.x ? 1 : -1, sy = a.y < b.y ? 1 : -1, err = dx - dy;
            var c = a;
            int guard = 0;
            while (c != b && guard++ < 64)
            {
                int e2 = err * 2;
                if (e2 > -dy) { err -= dy; c.x += sx; }
                if (e2 < dx) { err += dx; c.y += sy; }
                if (c != b && !map.IsWalkable(c)) return false;
            }
            return true;
        }
    }
}
