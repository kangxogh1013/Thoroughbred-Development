using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 발밑 그림자 (반투명 타원). 몸통 바로 뒤에 그리고, 말을 타면 넓어지고, 앉거나 숨으면 꺼진다.
    /// 사람(플레이어 · NPC · 경비)과 말(방목장 · 마구간 · 야생마 · 천둥)에 붙는다. 말은 EditorSetup으로 크기 · 위치를 정한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterShadow : MonoBehaviour
    {
        [Header("모양")]
        [Tooltip("걸을 때 그림자 크기 (가로, 세로 배율)")]
        [SerializeField] private Vector2 walkScale = new Vector2(1f, 1f);
        [Tooltip("말을 탔을 때 그림자 크기")]
        [SerializeField] private Vector2 rideScale = new Vector2(2.2f, 1.5f);
        [Tooltip("발밑 기준 위치 보정")]
        [SerializeField] private Vector2 offset = new Vector2(0f, 0.04f);
        [Tooltip("말을 탔을 때 위치 보정 (말 몸통 아래)")]
        [SerializeField] private Vector2 rideOffset = new Vector2(0f, 0.06f);
        [Tooltip("그림자 진하기")]
        [SerializeField] [Range(0f, 1f)] private float alpha = 0.32f;

        private SpriteRenderer shadow, body;
        private GridMover mover;
        private PlayerMount mount;

        private static Sprite cached;

        /// <summary>말처럼 몸통 중심이 발보다 위에 있는 경우: 크기와 발 위치 보정</summary>
        public void EditorSetup(Vector2 scale, Vector2 feetOffset) { walkScale = scale; offset = feetOffset; }

        private void Awake()
        {
            mover = GetComponent<GridMover>();
            mount = GetComponent<PlayerMount>();
            body = GetComponent<SpriteRenderer>();
            var go = new GameObject("Shadow");
            go.transform.SetParent(transform, false);
            shadow = go.AddComponent<SpriteRenderer>();
            shadow.sprite = ShadowSprite();
            shadow.color = new Color(0f, 0f, 0f, alpha);
        }

        private void LateUpdate()
        {
            if (shadow == null) return;
            bool riding = mount != null && mount.IsRiding;
            bool seated = mover != null && mover.IsSeated;
            bool visible = !seated && (riding || (body != null && body.enabled && body.sprite != null));
            shadow.enabled = visible;
            if (!visible) return;
            var sc = riding ? rideScale : walkScale;
            var off = riding ? rideOffset : offset;
            shadow.transform.localScale = new Vector3(sc.x, sc.y, 1f);
            shadow.transform.localPosition = new Vector3(off.x, off.y, 0f);
            shadow.color = new Color(0f, 0f, 0f, alpha);
            // 몸통(또는 탄 말) 바로 뒤, 땅보다는 앞
            int bodyOrder = body != null && body.enabled ? body.sortingOrder : YSort.Order(transform.position.y);
            shadow.sortingOrder = bodyOrder - (riding ? 8 : 3);
            // 부모 크기(말 0.85배 등)에 상관없이 같은 진하기
        }

        /// <summary>가장자리가 부드러운 24x8 타원 (런타임 생성, 한 번만 만들어 공유)</summary>
        private static Sprite ShadowSprite()
        {
            if (cached != null && cached.texture != null) return cached;
            const int w = 24, h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "char_shadow" };
            tex.hideFlags = HideFlags.DontSave | HideFlags.DontUnloadUnusedAsset;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                    float d = dx * dx + dy * dy;
                    byte a = d < 0.55f ? (byte)255 : d < 1f ? (byte)150 : (byte)0;   // 안쪽 진하게, 테두리 옅게
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            cached = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            cached.name = "char_shadow";
            cached.hideFlags = HideFlags.DontSave | HideFlags.DontUnloadUnusedAsset;
            return cached;
        }
    }
}
