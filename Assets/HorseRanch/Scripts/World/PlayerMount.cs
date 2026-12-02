using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 말 타기 연출 (픽셀아트 말 한 벌).
    /// 그리는 순서: 탄 사람(옆모습, 말 몸통 뒤) → 말 몸통(털색) → 안장 · 굴레 → 가까운 쪽 다리(바지 색).
    /// 사람의 하체는 말 몸통에 가려지고 안장이 엉덩이를 덮어 '앉아 있는' 모습이 된다.
    /// 원래 몸(body)은 숨기고, 말이 옆모습뿐이라 위 · 아래를 볼 때도 마지막 좌우 방향을 유지한다.
    /// </summary>
    public class PlayerMount : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private GridMover mover;
        [Tooltip("플레이어 원래 몸 (타는 동안 숨김)")]
        [SerializeField] private SpriteRenderer body;
        [Tooltip("말 위의 플레이어 (옆모습 서 있는 프레임)")]
        [SerializeField] private SpriteRenderer rider;
        [SerializeField] private SpriteRenderer horse;
        [Tooltip("안장 · 굴레")]
        [SerializeField] private SpriteRenderer tack;
        [Tooltip("가까운 쪽 다리 (바지 색)")]
        [SerializeField] private SpriteRenderer leg;
        [SerializeField] private Sprite[] gallopFrames;

        [Header("모양 (말 64x44 픽셀 = 2칸 x 1.4칸)")]
        [Tooltip("말 크기 배율")]
        [SerializeField] [Range(0.5f, 2f)] private float horseScale = 1f;
        [Tooltip("말 그림 중심 높이 (발굽이 바닥에 닿게)")]
        [SerializeField] [Range(0f, 2f)] private float horseCenterY = 0.63f;
        [Tooltip("탄 사람 발밑 높이 (엉덩이가 안장에 오게)")]
        [SerializeField] [Range(0f, 2f)] private float riderLift = 0.57f;
        [Tooltip("안장 위치: 말 중심에서 꼬리 쪽으로 (타일)")]
        [SerializeField] [Range(-0.5f, 0.5f)] private float saddleOffset = 0f;
        [Tooltip("달릴 때 말 다리 프레임이 바뀌는 간격 (초)")]
        [SerializeField] [Range(0.05f, 0.5f)] private float gallopFrameTime = 0.11f;
        [Tooltip("달릴 때 사람이 위아래로 흔들리는 폭 (타일)")]
        [SerializeField] [Range(0f, 0.1f)] private float bobAmount = 0.03f;

        private bool riding;
        private float animT;
        private int frame;
        private bool faceLeft;

        public bool IsRiding { get { return riding; } }

#if UNITY_EDITOR
        public void EditorSetup(GridMover m, SpriteRenderer b, SpriteRenderer r, SpriteRenderer h, SpriteRenderer t, SpriteRenderer l, Sprite[] frames)
        {
            mover = m; body = b; rider = r; horse = h; tack = t; leg = l; gallopFrames = frames;
        }
#endif

        private void Awake()
        {
            SetVisible(false);
            ApplyShape();
        }

        private void SetVisible(bool on)
        {
            rider.enabled = horse.enabled = on;
            if (tack != null) tack.enabled = on;
            if (leg != null) leg.enabled = on;
        }

        /// <summary>말에 오르기 (coat = 털색, speedScale = 이동 속도 배율)</summary>
        public void Mount(Color coat, float speedScale)
        {
            riding = true;
            horse.color = coat;
            SetVisible(true);
            body.enabled = false;
            mover.SpeedScale = speedScale;
            if (mover.Facing.x != 0) faceLeft = mover.Facing.x < 0;
            ApplyShape();
            LateUpdate();
        }

        public void Dismount()
        {
            if (!riding) return;
            riding = false;
            SetVisible(false);
            body.enabled = true;
            mover.SpeedScale = 1f;
        }

        /// <summary>인스펙터 값 → 말 크기 · 위치 (탄 사람 위치는 매 프레임 LateUpdate에서)</summary>
        private void ApplyShape()
        {
            horse.transform.localScale = new Vector3(horseScale, horseScale, 1f);
            horse.transform.localPosition = new Vector3(0f, horseCenterY, 0f);
        }

        private void LateUpdate()
        {
            if (!riding) return;
            if (mover.Facing.x != 0) faceLeft = mover.Facing.x < 0;
            horse.flipX = faceLeft;
            if (tack != null) tack.flipX = faceLeft;
            if (leg != null) leg.flipX = faceLeft;

            bool moving = mover.IsMoving;
            if (moving)
            {
                animT += Time.deltaTime;
                if (animT >= gallopFrameTime) { animT = 0f; frame = 1 - frame; }
            }
            else { frame = 0; animT = 0f; }
            if (gallopFrames != null && gallopFrames.Length > 1) horse.sprite = gallopFrames[frame];

            // 탄 사람: 항상 옆모습 (말 진행 방향), 달릴 땐 살짝 들썩
            var side = mover.Frame(faceLeft ? 1 : 2, 0);
            rider.sprite = side != null ? side : body.sprite;
            float bob = moving && frame == 1 ? bobAmount : 0f;
            rider.transform.localPosition = new Vector3((faceLeft ? saddleOffset : -saddleOffset) * horseScale, riderLift + bob, 0f);

            int order = YSort.Order(transform.position.y);
            rider.sortingOrder = order - 1;    // 말 몸통 뒤: 하체가 가려짐
            horse.sortingOrder = order;
            if (tack != null) tack.sortingOrder = order + 1;
            if (leg != null) leg.sortingOrder = order + 2;
        }
    }
}
