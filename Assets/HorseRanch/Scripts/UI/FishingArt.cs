using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 낚시 창 그림 (코드로 그린 픽셀 스프라이트, 처음 한 번만 만들어 재사용):
    /// 하늘 · 먼 언덕 · 물결 · 갈대 · 낚싯대 · 찌 · 물결 고리 · 물고기 6종.
    /// </summary>
    public static class FishingArt
    {
        private static Sprite sky, hills, reeds, bobber, ring, rod, pixel;
        private static Texture2D water;
        private static Sprite[] fish;

        private static Color32 C(int r, int g, int b, int a = 255) { return new Color32((byte)r, (byte)g, (byte)b, (byte)a); }

        private static Texture2D Tex(int w, int h, TextureWrapMode wrap)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = wrap };
            t.hideFlags = HideFlags.DontUnloadUnusedAsset;   // 씬 정리 때 static 캐시가 지워지지 않게
            var clear = new Color32[w * h];
            t.SetPixels32(clear);
            return t;
        }

        private static Sprite Spr(Texture2D t, string name)
        {
            t.Apply(false, false);
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 32f);
            s.name = name;
            return s;
        }

        private static void Rect(Texture2D t, int x, int y, int w, int h, Color32 c)
        {
            for (int yy = Mathf.Max(0, y); yy < Mathf.Min(t.height, y + h); yy++)
                for (int xx = Mathf.Max(0, x); xx < Mathf.Min(t.width, x + w); xx++) t.SetPixel(xx, yy, c);
        }

        private static void Ellipse(Texture2D t, float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) t.SetPixel(x, y, c);
                }
        }

        /// <summary>흰 1픽셀 (색만 바꿔 쓰는 선 · 덮개용)</summary>
        public static Sprite Pixel()
        {
            if (pixel != null && pixel.texture != null) return pixel;
            var t = Tex(2, 2, TextureWrapMode.Clamp);
            Rect(t, 0, 0, 2, 2, C(255, 255, 255));
            return pixel = Spr(t, "fish_pixel");
        }

        /// <summary>노을빛이 살짝 도는 하늘 (세로 그라데이션)</summary>
        public static Sprite Sky()
        {
            if (sky != null && sky.texture != null) return sky;
            var t = Tex(4, 32, TextureWrapMode.Clamp);
            t.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 32; y++)
            {
                float k = y / 31f;
                var c = Color.Lerp(new Color32(250, 226, 180, 255), new Color32(120, 176, 226, 255), k);
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
            }
            return sky = Spr(t, "fish_sky");
        }

        /// <summary>강 건너 언덕 + 나무 실루엣 (가로로 늘려 씀)</summary>
        public static Sprite Hills()
        {
            if (hills != null && hills.texture != null) return hills;
            var t = Tex(160, 28, TextureWrapMode.Clamp);
            for (int x = 0; x < 160; x++)
            {
                int h = 10 + (int)(Mathf.Sin(x * 0.06f) * 4f + Mathf.Sin(x * 0.17f + 1f) * 2f);
                Rect(t, x, 0, 1, h, C(96, 140, 96));
                Rect(t, x, 0, 1, Mathf.Max(0, h - 5), C(78, 120, 82));
            }
            for (int i = 0; i < 9; i++)
            {
                int tx = 8 + i * 17 + (i % 3) * 3;
                Ellipse(t, tx, 16 + (i % 2) * 2, 5, 7, C(60, 104, 70));
                Rect(t, tx - 1, 6, 2, 6, C(90, 64, 44));
            }
            return hills = Spr(t, "fish_hills");
        }

        /// <summary>물결 무늬 (가로로 반복, RawImage uv로 흘려 보냄)</summary>
        public static Texture2D Water()
        {
            if (water != null) return water;
            var t = Tex(64, 32, TextureWrapMode.Repeat);
            for (int y = 0; y < 32; y++)
            {
                var c = Color.Lerp(new Color32(46, 110, 160, 255), new Color32(84, 156, 200, 255), y / 31f);
                for (int x = 0; x < 64; x++) t.SetPixel(x, y, c);
            }
            for (int row = 0; row < 6; row++)
            {
                int y = 3 + row * 5, off = (row * 13) % 64;
                for (int k = 0; k < 3; k++)
                {
                    int x0 = (off + k * 22) % 64;
                    for (int x = 0; x < 9; x++) t.SetPixel((x0 + x) % 64, y + (x == 0 || x == 8 ? 0 : 1), new Color32(170, 214, 236, 255));
                }
            }
            t.Apply(false, false);
            water = t;
            return t;
        }

        /// <summary>물가 갈대 덤불</summary>
        public static Sprite Reeds()
        {
            if (reeds != null && reeds.texture != null) return reeds;
            var t = Tex(40, 40, TextureWrapMode.Clamp);
            for (int i = 0; i < 9; i++)
            {
                int x = 3 + i * 4, h = 22 + (i * 7) % 14;
                Rect(t, x, 0, 2, h, i % 2 == 0 ? C(96, 140, 70) : C(120, 160, 80));
                if (i % 3 == 0) Rect(t, x - 1, h - 6, 4, 7, C(130, 90, 54));   // 부들 이삭
            }
            return reeds = Spr(t, "fish_reeds");
        }

        /// <summary>낚싯대 (왼쪽 아래 → 오른쪽 위, 피벗은 손잡이 쪽)</summary>
        public static Sprite Rod()
        {
            if (rod != null && rod.texture != null) return rod;
            var t = Tex(64, 4, TextureWrapMode.Clamp);
            Rect(t, 0, 0, 16, 4, C(70, 44, 26));
            Rect(t, 16, 1, 48, 2, C(150, 110, 60));
            Rect(t, 14, 0, 3, 4, C(200, 200, 210));   // 릴
            t.Apply(false, false);
            var s = Sprite.Create(t, new Rect(0, 0, 64, 4), new Vector2(0f, 0.5f), 32f);
            s.name = "fish_rod";
            return rod = s;
        }

        public static Sprite Bobber()
        {
            if (bobber != null && bobber.texture != null) return bobber;
            var t = Tex(10, 14, TextureWrapMode.Clamp);
            Ellipse(t, 5, 6, 4.5f, 5.5f, C(250, 250, 246));
            Rect(t, 0, 6, 10, 6, C(0, 0, 0, 0));
            Ellipse(t, 5, 6, 4.5f, 5.5f, C(250, 250, 246));
            for (int y = 7; y < 12; y++) for (int x = 0; x < 10; x++) if (t.GetPixel(x, y).a > 0f) t.SetPixel(x, y, C(214, 50, 50));
            Rect(t, 4, 11, 2, 3, C(40, 40, 40));
            return bobber = Spr(t, "fish_bobber");
        }

        /// <summary>물결 고리 (찌 주변으로 퍼짐)</summary>
        public static Sprite Ring()
        {
            if (ring != null && ring.texture != null) return ring;
            var t = Tex(32, 12, TextureWrapMode.Clamp);
            Ellipse(t, 16, 6, 15.5f, 5.5f, C(220, 240, 250));
            Ellipse(t, 16, 6, 13.5f, 4f, C(0, 0, 0, 0));
            return ring = Spr(t, "fish_ring");
        }

        /// <summary>낚은 것 그림 (번호 = RanchGame.FishNames). 몸 색 · 길이 · 무늬를 표로 바꿔 그림</summary>
        public static Sprite Fish(int kind)
        {
            const int N = 17;
            if (fish == null || fish.Length < N || fish[0] == null || fish[0].texture == null)
            {
                fish = new Sprite[N];
                Color32[] body =
                {
                    C(0, 0, 0), C(150, 140, 96), C(150, 160, 170), C(196, 120, 60), C(90, 86, 80), C(240, 190, 40),
                    C(170, 180, 190), C(200, 214, 224), C(170, 140, 70), C(70, 64, 50),
                    C(120, 170, 200), C(196, 206, 218), C(96, 104, 116), C(220, 70, 50), C(70, 90, 140), C(230, 170, 30), C(150, 160, 210)
                };
                float[] lens = { 0, 12, 13, 12, 14, 12, 9, 10, 13, 15.5f, 13, 14, 15.5f, 14, 14, 14, 15.5f };
                float[] hts = { 0, 6, 5.5f, 6, 6, 6, 4, 4, 6, 3.2f, 5.5f, 5.5f, 5, 7, 7, 6, 3.2f };
                for (int k = 0; k < N; k++)
                {
                    var t = Tex(36, 20, TextureWrapMode.Clamp);
                    if (k == 0)
                    {
                        Rect(t, 10, 2, 12, 14, C(70, 60, 50)); Rect(t, 10, 2, 22, 6, C(70, 60, 50)); Rect(t, 10, 14, 12, 2, C(110, 96, 80));
                        Rect(t, 12, 8, 2, 2, C(40, 120, 180)); // 물방울
                    }
                    else
                    {
                        Ellipse(t, 16, 10, lens[k], hts[k], body[k]);
                        Ellipse(t, 16, 8, lens[k] - 3, Mathf.Max(1.5f, hts[k] * 0.5f), Shade(body[k], 1.18f));    // 배
                        for (int y = 3; y < 17; y++) { int w = 6 - Mathf.Abs(y - 10) / 2; Rect(t, 29, y, Mathf.Max(1, w), 1, Shade(body[k], 0.8f)); }   // 꼬리
                        Rect(t, 7, 11, 2, 2, C(20, 20, 20));            // 눈
                        if (k == 2 || k == 10) for (int x = 10; x < 26; x += 3) t.SetPixel(x, 11, k == 10 ? C(240, 120, 190) : C(220, 110, 120));   // 송어 · 무지개송어 띠
                        if (k == 10) for (int x = 11; x < 26; x += 3) t.SetPixel(x, 9, C(120, 220, 160));
                        if (k == 4 || k == 15) { Rect(t, 2, 8, 4, 1, Shade(body[k], 0.6f)); Rect(t, 2, 12, 4, 1, Shade(body[k], 0.6f)); }   // 메기 수염
                        if (k == 8) for (int x = 10; x < 24; x += 4) Rect(t, x, 9, 2, 3, C(90, 70, 40));      // 쏘가리 얼룩
                        if (k == 12) for (int x = 9; x < 26; x += 3) t.SetPixel(x, 13, C(220, 220, 230));      // 철갑상어 비늘판
                        if (k == 11 || k == 16) for (int x = 10; x < 26; x += 4) t.SetPixel(x, 12, C(255, 255, 255));   // 은빛 · 달빛 반짝
                        if (k == 13) { Rect(t, 12, 15, 8, 2, C(250, 200, 60)); t.SetPixel(13, 17, C(250, 200, 60)); t.SetPixel(16, 17, C(250, 200, 60)); t.SetPixel(19, 17, C(250, 200, 60)); }   // 용왕 잉어 왕관
                        if (k == 14) for (int x = 10; x < 26; x += 3) { t.SetPixel(x, 10, C(200, 210, 240)); t.SetPixel(x + 1, 8, C(200, 210, 240)); }   // 실러캔스 무늬
                        if (k == 5 || k == 13 || k == 15) { t.SetPixel(14, 14, C(255, 255, 220)); t.SetPixel(20, 13, C(255, 255, 220)); }
                    }
                    t.Apply();
                    fish[k] = Spr(t, "fish_" + k);
                }
            }
            return fish[Mathf.Clamp(kind, 0, fish.Length - 1)];
        }

        private static Color32 Shade(Color32 c, float k)
        {
            return new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        }
    }
}
