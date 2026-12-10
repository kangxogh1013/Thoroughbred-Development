using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 날씨 화면 효과: 비(사선 빗줄기가 흘러내림) · 눈(눈송이가 천천히 흩날림) + 흐린 날 회색 막.
    /// 텍스처는 실행할 때 코드로 한 번 만들고, RawImage의 uvRect만 움직여 가볍다. 실내에서는 끔.
    /// </summary>
    public class WeatherView : MonoBehaviour
    {
        [SerializeField] private RawImage rain;
        [SerializeField] private RawImage snow;
        [Tooltip("흐림 · 비 · 눈일 때 화면을 살짝 어둡게")]
        [SerializeField] private Image gloom;

        [Header("움직임")]
        [Tooltip("빗줄기 흐름 (x 옆바람, y 떨어지는 속도: 양수 = 위에서 아래로)")]
        [SerializeField] private Vector2 rainScroll = new Vector2(0.35f, 2.4f);
        [SerializeField] private Vector2 snowScroll = new Vector2(0.05f, 0.18f);
        [Tooltip("빗줄기 · 눈송이 타일 반복 횟수 (화면 가로 기준)")]
        [SerializeField] [Range(1f, 8f)] private float tiles = 3f;

        private int kind = -1;
        private bool outdoor;
        private int cinemaKind = -1;
        private Vector2 rainUv, snowUv;

        private void Awake()
        {
            rain.texture = MakeRain(128);
            snow.texture = MakeSnow(128);
            rain.enabled = snow.enabled = false;
            gloom.enabled = false;
        }

        /// <summary>오늘 날씨 + 지금 있는 곳이 실외인지</summary>
        public void SetWeather(int weatherKind, bool isOutdoor)
        {
            kind = weatherKind; outdoor = isOutdoor;
            Apply();
        }

        /// <summary>연출 중 날씨 강제 (-1 = 해제)</summary>
        public void SetCinemaOverride(int weatherKind)
        {
            cinemaKind = weatherKind;
            Apply();
        }

        private void Apply()
        {
            int k = cinemaKind >= 0 ? cinemaKind : outdoor ? kind : -1;
            rain.enabled = k == (int)WeatherKind.Rain;
            snow.enabled = k == (int)WeatherKind.Snow;
            gloom.enabled = k >= (int)WeatherKind.Cloudy;
            gloom.color = k == (int)WeatherKind.Rain ? new Color(0.15f, 0.18f, 0.24f, 0.22f)
                : k == (int)WeatherKind.Snow ? new Color(0.85f, 0.9f, 1f, 0.12f) : new Color(0.3f, 0.32f, 0.36f, 0.12f);
        }

        private void Update()
        {
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 1.78f;
            if (rain.enabled)
            {
                // uv를 위로 밀면(+y) 그림은 화면에서 아래로 내려간다 → 비가 위에서 아래로
                rainUv += new Vector2(rainScroll.x, Mathf.Abs(rainScroll.y)) * Time.deltaTime;
                rain.uvRect = new Rect(Mathf.Repeat(rainUv.x, 1f), Mathf.Repeat(rainUv.y, 1f), tiles, tiles / aspect);
            }
            if (snow.enabled)
            {
                snowUv += new Vector2(snowScroll.x, Mathf.Abs(snowScroll.y)) * Time.deltaTime;
                float sway = Mathf.Sin(Time.time * 0.7f) * 0.02f;
                snow.uvRect = new Rect(Mathf.Repeat(snowUv.x + sway, 1f), Mathf.Repeat(snowUv.y, 1f), tiles * 0.8f, tiles * 0.8f / aspect);
            }
        }

        // ===== 텍스처 (반복 타일) =====
        private static Texture2D NewTex(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        /// <summary>살짝 기운 빗줄기 (길이 · 밝기 제각각)</summary>
        private static Texture2D MakeRain(int n)
        {
            var px = new Color32[n * n];
            var r = new System.Random(5);
            for (int i = 0; i < 70; i++)
            {
                int x0 = r.Next(n), y0 = r.Next(n), len = 6 + r.Next(10);
                byte a = (byte)(70 + r.Next(110));
                for (int k = 0; k < len; k++)
                {
                    int x = (x0 + k / 4) % n, y = (y0 + k) % n;
                    px[y * n + x] = new Color32(200, 215, 235, (byte)(a * (0.4f + 0.6f * k / len)));
                }
            }
            var t = NewTex(n); t.SetPixels32(px); t.Apply(); return t;
        }

        /// <summary>크기가 다른 둥근 눈송이</summary>
        private static Texture2D MakeSnow(int n)
        {
            var px = new Color32[n * n];
            var r = new System.Random(9);
            for (int i = 0; i < 45; i++)
            {
                int cx = r.Next(n), cy = r.Next(n), rad = 1 + r.Next(2);
                for (int dy = -rad; dy <= rad; dy++)
                    for (int dx = -rad; dx <= rad; dx++)
                    {
                        if (dx * dx + dy * dy > rad * rad) continue;
                        int x = (cx + dx + n) % n, y = (cy + dy + n) % n;
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(dx * dx + dy * dy == rad * rad ? 140 : 235));
                    }
            }
            var t = NewTex(n); t.SetPixels32(px); t.Apply(); return t;
        }
    }
}
