using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 지하 도박장 테이블 위 소품(주사위 · 컵 · 카드 · 룰렛 휠 · 달팽이)을 코드로 그린 픽셀 스프라이트.
    /// 처음 한 번만 만들고 정적 캐시로 계속 재사용한다 (런타임 GC 없음).
    /// </summary>
    public static class CasinoArt
    {
        /// <summary>룰렛 휠 칸 순서 (0 초록, 홀수 빨강, 짝수 검정이 번갈아 나오도록)</summary>
        public static readonly int[] WheelOrder = { 0, 7, 2, 9, 4, 11, 6, 1, 8, 3, 10, 5, 12 };

        public static readonly Color Red = new Color32(196, 40, 52, 255);
        public static readonly Color Black = new Color32(34, 30, 36, 255);
        public static readonly Color Green = new Color32(30, 130, 70, 255);

        private static Sprite[] dice;
        private static Sprite diceCup, card, cardBack, shellCup, ball, wheel, finishLine;
        private static Sprite[] snails;

        // ===== 캔버스 =====
        private class Px
        {
            public readonly int w, h;
            public readonly Color32[] p;
            public Px(int w, int h) { this.w = w; this.h = h; p = new Color32[w * h]; }
            public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) p[y * w + x] = c; }
            public void Rect(int x, int y, int rw, int rh, Color32 c) { for (int yy = y; yy < y + rh; yy++) for (int xx = x; xx < x + rw; xx++) Set(xx, yy, c); }
            public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
            {
                for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
                    for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                    }
            }
            public void Outline(Color32 c)
            {
                var src = (Color32[])p.Clone();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (src[y * w + x].a != 0) continue;
                        bool e = (x > 0 && src[y * w + x - 1].a != 0) || (x < w - 1 && src[y * w + x + 1].a != 0)
                              || (y > 0 && src[(y - 1) * w + x].a != 0) || (y < h - 1 && src[(y + 1) * w + x].a != 0);
                        if (e) p[y * w + x] = c;
                    }
            }
            public Sprite ToSprite(string name)
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
                tex.SetPixels32(p);
                tex.Apply(false, true);
                var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
                s.name = name;
                return s;
            }
        }

        private static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        private static readonly Color32 Ink = C(40, 32, 30);

        // ===== 주사위 (1~6) =====
        public static Sprite Die(int face)
        {
            if (dice == null)
            {
                dice = new Sprite[7];
                int[][] pips =
                {
                    null,
                    new[] { 1, 1 },
                    new[] { 0, 2, 2, 0 },
                    new[] { 0, 2, 1, 1, 2, 0 },
                    new[] { 0, 0, 0, 2, 2, 0, 2, 2 },
                    new[] { 0, 0, 0, 2, 1, 1, 2, 0, 2, 2 },
                    new[] { 0, 0, 0, 1, 0, 2, 2, 0, 2, 1, 2, 2 },
                };
                for (int f = 1; f <= 6; f++)
                {
                    var px = new Px(18, 18);
                    px.Rect(1, 2, 16, 15, C(250, 248, 240)); px.Rect(2, 1, 14, 17, C(250, 248, 240));
                    px.Rect(1, 1, 16, 2, C(210, 205, 196));   // 아랫면 그림자
                    Color32 pip = (f == 1 || f == 4) ? C(200, 30, 40) : C(30, 30, 34);
                    for (int k = 0; k < pips[f].Length; k += 2)
                    {
                        int gx = pips[f][k], gy = pips[f][k + 1];
                        int big = f == 1 ? 2 : 0;
                        px.Rect(4 + gx * 4 - big / 2, 5 + gy * 4 - big / 2, 2 + big, 2 + big, pip);
                    }
                    px.Outline(Ink);
                    dice[f] = px.ToSprite("casino_die_" + f);
                }
            }
            return dice[Mathf.Clamp(face, 1, 6)];
        }

        /// <summary>주사위 통 (엎어 놓은 나무 그릇)</summary>
        public static Sprite DiceCup()
        {
            if (diceCup != null) return diceCup;
            var px = new Px(40, 34);
            px.Ellipse(20, 6, 19, 5, C(90, 50, 30));
            px.Rect(3, 6, 34, 16, C(140, 80, 44));
            px.Ellipse(20, 22, 17, 11, C(140, 80, 44));
            px.Rect(6, 8, 4, 18, C(176, 110, 64));   // 반사광
            px.Rect(1, 3, 38, 4, C(110, 62, 36));      // 테두리
            px.Ellipse(20, 31, 5, 2.5f, C(222, 184, 80));   // 손잡이
            px.Outline(Ink);
            return diceCup = px.ToSprite("casino_dicecup");
        }

        // ===== 카드 =====
        public static Sprite Card()
        {
            if (card != null) return card;
            var px = new Px(22, 30);
            px.Rect(1, 0, 20, 30, C(252, 250, 244)); px.Rect(0, 1, 22, 28, C(252, 250, 244));
            px.Rect(2, 2, 18, 1, C(230, 226, 214));
            px.Outline(Ink);
            return card = px.ToSprite("casino_card");
        }

        public static Sprite CardBack()
        {
            if (cardBack != null) return cardBack;
            var px = new Px(22, 30);
            px.Rect(1, 0, 20, 30, C(252, 250, 244)); px.Rect(0, 1, 22, 28, C(252, 250, 244));
            px.Rect(2, 2, 18, 26, C(150, 30, 44));
            for (int y = 3; y < 27; y++)
                for (int x = 3; x < 19; x++)
                    if ((x + y) % 4 == 0 || (x - y + 40) % 4 == 0) px.Set(x, y, C(196, 70, 80));
            px.Outline(Ink);
            return cardBack = px.ToSprite("casino_cardback");
        }

        // ===== 야바위 컵 · 공 =====
        public static Sprite ShellCup()
        {
            if (shellCup != null) return shellCup;
            var px = new Px(30, 30);
            for (int y = 0; y < 26; y++)
            {
                int inset = y / 4;   // 위로 갈수록 좁아짐
                px.Rect(2 + inset, y, 26 - inset * 2, 1, C(190, 40, 48));
                px.Set(4 + inset, y, C(230, 110, 110)); px.Set(5 + inset, y, C(230, 110, 110));   // 반사광
            }
            px.Rect(0, 0, 30, 3, C(150, 26, 36));     // 아래 테두리
            px.Rect(9, 25, 12, 3, C(150, 26, 36));    // 위 마개
            px.Rect(4, 9, 22, 2, C(240, 210, 110));   // 금줄
            px.Outline(Ink);
            return shellCup = px.ToSprite("casino_shellcup");
        }

        public static Sprite Ball()
        {
            if (ball != null) return ball;
            var px = new Px(10, 10);
            px.Ellipse(5, 5, 4.5f, 4.5f, C(250, 248, 236));
            px.Rect(3, 6, 2, 2, Color.white);
            px.Rect(5, 1, 3, 2, C(210, 205, 190));
            px.Outline(Ink);
            return ball = px.ToSprite("casino_ball");
        }

        // ===== 룰렛 휠 (13칸) =====
        public static Sprite Wheel()
        {
            if (wheel != null) return wheel;
            const int S = 128;
            var px = new Px(S, S);
            float c = S / 2f;
            int n = WheelOrder.Length;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 63f) continue;
                    if (r > 56f) { px.Set(x, y, C(110, 64, 34)); continue; }          // 나무 테두리
                    if (r > 53f) { px.Set(x, y, C(222, 184, 80)); continue; }          // 금테
                    if (r > 34f)
                    {
                        // 각도 0 = 위쪽, 시계 방향으로 칸 번호 증가 (Unity 회전 기준과 맞춤)
                        float ang = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                        if (ang < 0f) ang += 360f;
                        float slot = 360f / n;
                        int k = Mathf.FloorToInt((ang + slot * 0.5f) / slot) % n;
                        float edge = Mathf.Abs(Mathf.DeltaAngle(ang, k * slot + slot * 0.5f));
                        int num = WheelOrder[k];
                        Color32 col = num == 0 ? (Color32)Green : num % 2 == 1 ? (Color32)Red : (Color32)Black;
                        if (edge < 1.6f) col = C(222, 184, 80);   // 칸 구분선
                        px.Set(x, y, col);
                        continue;
                    }
                    if (r > 31f) { px.Set(x, y, C(222, 184, 80)); continue; }
                    px.Set(x, y, r < 8f ? C(240, 210, 120) : C(120, 72, 40));               // 가운데 원뿔
                }
            // 가운데 십자 손잡이
            px.Rect(S / 2 - 1, S / 2 - 18, 2, 36, C(230, 200, 110));
            px.Rect(S / 2 - 18, S / 2 - 1, 36, 2, C(230, 200, 110));
            return wheel = px.ToSprite("casino_wheel");
        }

        /// <summary>휠에서 k번째 칸의 각도 (위쪽 0도, 시계 방향)</summary>
        public static float PocketAngle(int number)
        {
            for (int k = 0; k < WheelOrder.Length; k++) if (WheelOrder[k] == number) return k * 360f / WheelOrder.Length;
            return 0f;
        }

        public static Color NumberColor(int n) { return n == 0 ? Green : n % 2 == 1 ? Red : Black; }

        // ===== 달팽이 =====
        public static Sprite Snail(int i)
        {
            if (snails == null)
            {
                snails = new Sprite[5];
                Color32[] shells = { C(230, 170, 40), C(170, 90, 200), C(120, 90, 60), C(70, 170, 80), C(60, 140, 220) };
                for (int s = 0; s < 5; s++)
                {
                    var px = new Px(30, 20);
                    px.Rect(2, 1, 26, 4, C(200, 190, 150));         // 몸통
                    px.Rect(22, 3, 6, 6, C(200, 190, 150));          // 머리
                    px.Rect(23, 9, 1, 6, C(200, 190, 150)); px.Rect(26, 9, 1, 5, C(200, 190, 150));   // 더듬이
                    px.Rect(22, 14, 3, 2, C(40, 30, 30)); px.Rect(25, 13, 3, 2, C(40, 30, 30));
                    px.Ellipse(12, 10, 9, 8.5f, shells[s]);          // 껍데기
                    px.Ellipse(12, 10, 5.5f, 5f, Shade(shells[s], 0.75f));
                    px.Ellipse(12, 10, 2.5f, 2.5f, Shade(shells[s], 1.15f));
                    px.Rect(25, 5, 1, 1, C(30, 24, 24));             // 눈
                    px.Outline(Ink);
                    snails[s] = px.ToSprite("casino_snail_" + s);
                }
            }
            return snails[Mathf.Clamp(i, 0, 4)];
        }

        /// <summary>결승선 (체크무늬 세로줄)</summary>
        public static Sprite FinishLine()
        {
            if (finishLine != null) return finishLine;
            var px = new Px(4, 24);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 4; x++) px.Set(x, y, ((x / 2 + y / 2) % 2 == 0) ? C(250, 250, 250) : C(30, 30, 30));
            return finishLine = px.ToSprite("casino_finish");
        }

        private static Color32 Shade(Color32 c, float k)
        {
            return new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        }
    }
}
