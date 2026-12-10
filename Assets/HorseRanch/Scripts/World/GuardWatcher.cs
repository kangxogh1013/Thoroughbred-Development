using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 감옥 경비. 자리는 고정하고 정해진 순서대로 고개를 돌리거나(lookPattern), 정해진 길을 왕복 순찰(patrol)한다.
    /// 보는 방향으로 부채꼴 시야(cone)를 그려 보여 주고, Sees로 플레이어가 시야 안에 있는지 판정한다.
    /// 경보가 울리면(Alert) 순찰을 멈추고 GameUI가 ChaseStep으로 쫓게 한다. 순찰 경비는 개를 데리고 다님.
    /// </summary>
    public class GuardWatcher : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private GridMover mover;
        [SerializeField] private SpriteRenderer cone;
        [Tooltip("같이 다니는 개 (없어도 됨)")]
        [SerializeField] private SpriteRenderer dog;

        [Header("시야")]
        [Tooltip("볼 수 있는 거리 (칸)")] [SerializeField] [Range(2, 10)] private int range = 5;
        [Tooltip("시야 반각 (도)")] [SerializeField] [Range(10f, 80f)] private float halfAngle = 32f;

        [Header("고정 경비: 고개 돌리는 순서")]
        [SerializeField] private Vector2Int[] lookPattern = { Vector2Int.down, Vector2Int.left, Vector2Int.down, Vector2Int.right };
        [Tooltip("한 방향을 보는 시간 (초)")] [SerializeField] [Range(0.5f, 8f)] private float holdSeconds = 2.4f;

        [Header("순찰 경비: 꺾이는 지점 (비우면 고정)")]
        [SerializeField] private Vector2Int[] patrol;

        private int lookIndex, patrolIndex;
        private float timer;
        private Vector3 dogVel;

        public bool Alert { get; set; }
        public GridMover Mover { get { return mover; } }
        public int Range { get { return range; } }

        private void OnEnable()
        {
            timer = holdSeconds;
            if (mover != null && lookPattern != null && lookPattern.Length > 0 && (patrol == null || patrol.Length == 0)) mover.Face(lookPattern[0]);
        }

        private void Update()
        {
            if (mover == null) return;
            if (!Alert)
            {
                if (patrol != null && patrol.Length > 1) Patrol();
                else LookAround();
            }
            UpdateCone();
            if (dog != null)
            {
                // 개는 경비 뒤를 졸졸 따라감 (바라보는 반대쪽으로 한 칸)
                Vector3 want = mover.transform.position - new Vector3(mover.Facing.x, mover.Facing.y, 0f) * 0.9f + new Vector3(0.35f, -0.05f, 0f);
                dog.transform.position = Vector3.SmoothDamp(dog.transform.position, want, ref dogVel, 0.18f);
                dog.flipX = mover.Facing.x < 0;
                dog.sortingOrder = YSort.Order(dog.transform.position.y);
            }
        }

        private void LookAround()
        {
            if (lookPattern == null || lookPattern.Length == 0) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = holdSeconds;
            lookIndex = (lookIndex + 1) % lookPattern.Length;
            mover.Face(lookPattern[lookIndex]);
        }

        private void Patrol()
        {
            if (mover.IsMoving) return;
            var target = patrol[patrolIndex];
            if (mover.Cell == target) { patrolIndex = (patrolIndex + 1) % patrol.Length; return; }
            var d = target - mover.Cell;
            var dir = d.x != 0 ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? 1 : -1);
            if (!mover.TryMove(dir, false)) mover.Face(dir);   // 누가 막고 있으면 잠깐 기다림
        }

        private void UpdateCone()
        {
            if (cone == null) return;
            var f = mover.Facing;
            float ang = Mathf.Atan2(f.y, f.x) * Mathf.Rad2Deg;
            cone.transform.position = mover.transform.position + new Vector3(0f, 0.5f, 0f);
            cone.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            // 원본 스프라이트는 가로 1유닛 · 세로 1유닛 부채꼴 (꼭짓점이 왼쪽)
            float w = range + 0.5f, h = Mathf.Tan(halfAngle * Mathf.Deg2Rad) * w * 2f;
            cone.transform.localScale = new Vector3(w, h, 1f);
            cone.color = Alert ? new Color(1f, 0.2f, 0.15f, 0.34f) : new Color(1f, 0.92f, 0.45f, 0.26f);
            cone.sortingOrder = 30400;
        }

        /// <summary>그 칸이 시야(거리 · 각도 · 벽 가림) 안에 있는지</summary>
        public bool Sees(Vector2Int target)
        {
            if (mover == null || !isActiveAndEnabled) return false;
            var me = mover.Cell;
            var d = target - me;
            if (d == Vector2Int.zero) return true;
            if (d.sqrMagnitude > range * range) return false;
            var f = mover.Facing;
            float cos = (d.x * f.x + d.y * f.y) / d.magnitude;
            if (cos < Mathf.Cos(halfAngle * Mathf.Deg2Rad)) return false;
            return GridPath.LineOfSight(mover.Map, me, target);
        }

        /// <summary>경보 중: 목표 칸으로 한 걸음 (달리기)</summary>
        public void ChaseStep(Vector2Int target)
        {
            if (mover == null || mover.IsMoving) return;
            var dir = GridPath.NextStep(mover.Map, mover.Cell, target);
            if (dir != Vector2Int.zero) mover.TryMove(dir, true); else mover.Face(target - mover.Cell == Vector2Int.zero ? mover.Facing : Dir4(target - mover.Cell));
        }

        private static Vector2Int Dir4(Vector2Int d)
        {
            return Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? 1 : -1);
        }

        /// <summary>처음 자리로 (풀려나거나 다시 갇힐 때)</summary>
        public void ResetPost()
        {
            Alert = false;
            if (mover != null) mover.Teleport(mover.StartCell, mover.StartFacing);
            patrolIndex = 0; lookIndex = 0; timer = holdSeconds;
        }

#if UNITY_EDITOR
        public void EditorSetup(GridMover m, SpriteRenderer c, SpriteRenderer d, Vector2Int[] look, Vector2Int[] path, int r, float hold)
        {
            mover = m; cone = c; dog = d; lookPattern = look; patrol = path; range = r; holdSeconds = hold;
        }
#endif
    }
}
