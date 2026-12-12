using System.Collections.Generic;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 울타리 안의 내 말들 (칸 단위로 움직이고 칸을 막음). 앞에 서면 이름이 뜨고 E로 탈 수 있다 (GameUI.EmptyPrompt).
    /// Pasture = 방목장: 낮에 쉬는 말이 돌아다님 / Training = 훈련장: 훈련 중인 말이 정해진 자리에서 대기
    /// </summary>
    public class PaddockHorses : MonoBehaviour
    {
        public enum Mode { Pasture, Training }

        [SerializeField] private RanchGameRunner runner;
        [SerializeField] private WorldMap map;
        [SerializeField] private Mode mode = Mode.Pasture;
        [Tooltip("Pasture: 돌아다니는 칸 범위 (월드 칸, 끝 포함)")]
        [SerializeField] private RectInt area;
        [Tooltip("Training: 대기 자리 (월드 칸)")]
        [SerializeField] private Vector2Int[] spots;
        [SerializeField] private SpriteRenderer[] horses;
        [SerializeField] private Sprite[] gallopFrames;
        [SerializeField] [Range(0.5f, 6f)] private float walkSpeed = 2.2f;
        [SerializeField] [Range(0.5f, 10f)] private float minWait = 1.5f, maxWait = 5f;

        private int[] ids;               // 칸마다 말 id (0 = 비어 있음)
        private Vector2Int[] cells;
        private float[] waits;
        private bool[] onCell;           // 지금 칸을 막고 있는지
        private float syncTimer;

        public Mode HorseMode { get { return mode; } }

#if UNITY_EDITOR
        public void EditorSetup(RanchGameRunner r, WorldMap m, Mode md, RectInt a, Vector2Int[] s, SpriteRenderer[] h, Sprite[] frames)
        { runner = r; map = m; mode = md; area = a; spots = s; horses = h; gallopFrames = frames; }
#endif

        private void Awake()
        {
            ids = new int[horses.Length];
            cells = new Vector2Int[horses.Length];
            waits = new float[horses.Length];
            onCell = new bool[horses.Length];
            foreach (var h in horses) h.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (runner == null || runner.Game == null) return;
            runner.Game.Changed += Sync;
            Sync();
        }

        private void OnDisable()
        {
            if (runner != null && runner.Game != null) runner.Game.Changed -= Sync;
        }

        /// <summary>그 칸에 서 있는 내 말 (없으면 null)</summary>
        public HorseData HorseAt(Vector2Int cell)
        {
            if (ids == null) return null;
            for (int i = 0; i < ids.Length; i++)
                if (ids[i] != 0 && onCell[i] && cells[i] == cell) return runner.Game.FindHorse(ids[i]);
            return null;
        }

        private void Sync()
        {
            if (ids == null || runner.Game == null) return;
            var g = runner.Game;
            List<HorseData> want;
            if (mode == Mode.Pasture) want = g.PastureHorses;
            else { want = new List<HorseData>(); foreach (var h in g.TrainingHorses) if (h.id != g.State.ridingId) want.Add(h); }

            // 1. 빠진 말 치우기
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == 0) continue;
                bool keep = false;
                foreach (var h in want) if (h.id == ids[i]) { keep = true; break; }
                if (!keep) Clear(i);
            }
            // 2. 새로 온 말 자리 잡기
            foreach (var h in want)
            {
                if (IndexOf(h.id) >= 0) continue;
                int slot = IndexOf(0);
                if (slot < 0) break;
                Vector2Int c;
                if (!PickStart(slot, out c)) continue;
                ids[slot] = h.id;
                cells[slot] = c;
                Block(slot, true);
                var sr = horses[slot];
                sr.transform.position = GridMover.CellToWorld(c);
                sr.sortingOrder = YSort.Order(c.y);
                sr.gameObject.SetActive(true);
                waits[slot] = Random.Range(minWait, maxWait);
            }
            // 3. 털색
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == 0) continue;
                var h = g.FindHorse(ids[i]);
                if (h != null) horses[i].color = runner.Database.CoatColor(h.coat);
            }
        }

        private int IndexOf(int id) { for (int i = 0; i < ids.Length; i++) if (ids[i] == id) return i; return -1; }

        private bool PickStart(int slot, out Vector2Int c)
        {
            if (mode == Mode.Training)
            {
                c = slot < spots.Length ? spots[slot] : Vector2Int.zero;
                return slot < spots.Length && map.IsFree(c);
            }
            for (int t = 0; t < 30; t++)
            {
                c = new Vector2Int(Random.Range(area.xMin, area.xMax + 1), Random.Range(area.yMin, area.yMax + 1));
                if (CanStand(c)) return true;
            }
            c = Vector2Int.zero;
            return false;
        }

        private bool CanStand(Vector2Int c)
        {
            return c.x >= area.xMin && c.x <= area.xMax && c.y >= area.yMin && c.y <= area.yMax
                && map.IsFree(c) && !map.KeepClear(c) && map.InteractableAt(c) == null;
        }

        private void Clear(int i)
        {
            Block(i, false);
            ids[i] = 0;
            horses[i].gameObject.SetActive(false);
        }

        private void Block(int i, bool on)
        {
            if (onCell[i] == on) return;
            onCell[i] = on;
            map.SetDynamicBlock(cells[i], on);
        }

        private void Update()
        {
            if (ids == null || runner.Game == null) return;
            // 방목 시간이 바뀌는 것(저녁)은 Changed가 안 오므로 1초마다 다시 맞춤
            syncTimer -= Time.deltaTime;
            if (syncTimer <= 0f) { syncTimer = 1f; Sync(); }

            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == 0) continue;
                var sr = horses[i];
                Vector3 target = GridMover.CellToWorld(cells[i]);
                Vector3 p = sr.transform.position;
                if ((target - p).sqrMagnitude > 0.0004f)
                {
                    // 칸 사이 걷기
                    sr.transform.position = Vector3.MoveTowards(p, target, walkSpeed * Time.deltaTime);
                    sr.sprite = gallopFrames[((int)(Time.time * 6f + i) & 1)];
                    sr.sortingOrder = YSort.Order(sr.transform.position.y);
                    continue;
                }
                sr.sprite = gallopFrames[0];
                if (mode == Mode.Training) continue;   // 훈련장 말은 제자리 대기
                waits[i] -= Time.deltaTime;
                if (waits[i] > 0f) continue;
                waits[i] = Random.Range(minWait, maxWait);
                var d = Dirs[Random.Range(0, Dirs.Length)];
                var next = cells[i] + d;
                if (!CanStand(next)) continue;
                Block(i, false);
                cells[i] = next;
                Block(i, true);
                if (d.x != 0) sr.flipX = d.x < 0;
            }
        }

        private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(area.x + area.width * 0.5f + 0.5f, area.y + area.height * 0.5f + 0.5f, 0f), new Vector3(area.width + 1, area.height + 1, 0f));
            if (spots != null) foreach (var s in spots) Gizmos.DrawWireCube(new Vector3(s.x + 0.5f, s.y + 0.5f, 0f), new Vector3(0.9f, 0.9f, 0f));
        }
    }
}
