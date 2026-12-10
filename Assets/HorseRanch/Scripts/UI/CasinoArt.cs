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
        private static Sprite[] slotSymbols;
        private static Sprite reelDrum, slotMarquee, slotBottom, chrome, payline;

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
            public Sprite ToSprite(string name) { return ToSprite(name, Vector4.zero); }

            /// <summary>border: 9-슬라이스 테두리 (왼, 아래, 오른, 위 픽셀)</summary>
            public Sprite ToSprite(string name, Vector4 border)
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
                tex.SetPixels32(p);
                tex.Apply(false, true);
                var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, border);
                s.name = name;
                // 씬 정리(Resources.UnloadUnusedAssets) 때 static 캐시의 텍스처가 지워져 흰 네모가 되지 않게
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                s.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return s;
            }
        }

        private static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
        private static readonly Color32 Ink = C(40, 32, 30);

        // ===== 주사위 (1~6) =====
        public static Sprite Die(int face)
        {
            if (dice == null || dice[1] == null || dice[1].texture == null)   // 지워진 캐시면 다시 그림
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
            if (diceCup != null && diceCup.texture != null) return diceCup;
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
            if (card != null && card.texture != null) return card;
            var px = new Px(22, 30);
            px.Rect(1, 0, 20, 30, C(252, 250, 244)); px.Rect(0, 1, 22, 28, C(252, 250, 244));
            px.Rect(2, 2, 18, 1, C(230, 226, 214));
            px.Outline(Ink);
            return card = px.ToSprite("casino_card");
        }

        public static Sprite CardBack()
        {
            if (cardBack != null && cardBack.texture != null) return cardBack;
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
            if (shellCup != null && shellCup.texture != null) return shellCup;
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
            if (ball != null && ball.texture != null) return ball;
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
            if (wheel != null && wheel.texture != null) return wheel;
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
            if (snails == null || snails[0] == null || snails[0].texture == null)   // 지워진 캐시면 다시 그림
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
            if (finishLine != null && finishLine.texture != null) return finishLine;
            var px = new Px(4, 24);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 4; x++) px.Set(x, y, ((x / 2 + y / 2) % 2 == 0) ? C(250, 250, 250) : C(30, 30, 30));
            return finishLine = px.ToSprite("casino_finish");
        }

        private static Color32 Shade(Color32 c, float k)
        {
            return new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        }

        // =====================================================================
        // 슬롯머신 (빈티지 기계: 크롬 몸체 + 위 장식판 + 흰 드럼 릴 + 레버)
        // =====================================================================
        private static Color32 Lerp(Color32 a, Color32 b, float t) { return Color32.Lerp(a, b, t); }

        /// <summary>릴 그림 6종 (체리 · 말굽 · 종 · BAR · 말 · 7), 32x32</summary>
        public static Sprite SlotSymbol(int s)
        {
            if (slotSymbols == null || slotSymbols[0] == null || slotSymbols[0].texture == null)
            {
                slotSymbols = new Sprite[6];
                for (int i = 0; i < 6; i++) slotSymbols[i] = DrawSymbol(i);
            }
            return slotSymbols[Mathf.Clamp(s, 0, 5)];
        }

        private static Sprite DrawSymbol(int s)
        {
            var px = new Px(32, 32);
            switch (s)
            {
                case 0:   // 체리 두 알
                    px.Rect(15, 18, 2, 9, C(60, 130, 50)); px.Rect(12, 16, 2, 6, C(60, 130, 50)); px.Rect(17, 16, 2, 6, C(60, 130, 50));
                    px.Rect(16, 25, 7, 3, C(80, 160, 60));
                    px.Ellipse(10, 10, 7, 7, C(200, 30, 45)); px.Ellipse(21, 11, 7, 7, C(200, 30, 45));
                    px.Rect(7, 12, 3, 3, C(255, 150, 160)); px.Rect(18, 13, 3, 3, C(255, 150, 160));
                    break;
                case 1:   // 말굽
                    px.Ellipse(16, 17, 12, 12, C(150, 156, 166)); px.Ellipse(16, 17, 7, 8, new Color32(0, 0, 0, 0));
                    px.Rect(9, 4, 14, 10, new Color32(0, 0, 0, 0)); px.Rect(4, 4, 6, 14, C(150, 156, 166)); px.Rect(22, 4, 6, 14, C(150, 156, 166));
                    px.Rect(5, 5, 4, 2, C(120, 126, 136)); px.Rect(23, 5, 4, 2, C(120, 126, 136));
                    for (int i = 0; i < 3; i++) { px.Set(6, 9 + i * 4, C(60, 60, 70)); px.Set(25, 9 + i * 4, C(60, 60, 70)); }
                    px.Rect(8, 22, 16, 2, C(210, 214, 222));
                    break;
                case 2:   // 종
                    px.Ellipse(16, 18, 10, 10, C(230, 180, 40)); px.Rect(6, 6, 20, 12, C(230, 180, 40));
                    px.Rect(4, 5, 24, 3, C(200, 150, 30)); px.Ellipse(16, 4, 3, 3, C(200, 150, 30));
                    px.Rect(14, 27, 4, 3, C(200, 150, 30)); px.Rect(10, 12, 3, 10, C(255, 230, 130));
                    break;
                case 3:   // BAR
                    px.Rect(2, 9, 28, 14, C(30, 30, 36)); px.Rect(3, 10, 26, 12, C(52, 52, 60));
                    DrawText(px, "BAR", 5, 12, C(250, 250, 250));
                    px.Rect(2, 7, 28, 2, C(200, 40, 50)); px.Rect(2, 23, 28, 2, C(200, 40, 50));
                    break;
                case 4:   // 말 머리
                    px.Rect(11, 3, 9, 12, C(140, 90, 50));                      // 목
                    px.Ellipse(16, 17, 8, 9, C(140, 90, 50));                   // 머리
                    px.Rect(18, 10, 10, 7, C(140, 90, 50)); px.Ellipse(27, 12, 3, 4, C(120, 76, 40));   // 주둥이
                    px.Rect(12, 24, 3, 6, C(140, 90, 50)); px.Rect(17, 25, 3, 5, C(140, 90, 50));        // 귀
                    px.Rect(8, 8, 3, 18, C(60, 40, 30));                        // 갈기
                    px.Rect(19, 19, 3, 3, C(20, 20, 20)); px.Rect(19, 21, 1, 1, Color.white);
                    px.Rect(14, 14, 10, 2, C(220, 60, 60));                     // 굴레
                    break;
                default:  // 빨간 7
                    px.Rect(5, 24, 22, 6, C(220, 30, 30));
                    for (int y = 3; y < 24; y++) { int x = 9 + (y - 3) * 13 / 21; px.Rect(x, y, 7, 1, C(220, 30, 30)); }
                    px.Rect(6, 26, 4, 2, C(255, 140, 140)); px.Rect(20, 26, 5, 2, C(255, 140, 140));
                    break;
            }
            px.Outline(Ink);
            return px.ToSprite("slot_symbol_" + s);
        }

        /// <summary>릴 드럼 (흰 원통: 위아래로 갈수록 어둡게)</summary>
        public static Sprite ReelDrum()
        {
            if (reelDrum != null && reelDrum.texture != null) return reelDrum;
            var px = new Px(8, 64);
            for (int y = 0; y < 64; y++)
            {
                float t = Mathf.Abs(y - 31.5f) / 32f;
                var c = Lerp(C(252, 250, 244), C(120, 118, 116), t * t * 1.3f);
                px.Rect(0, y, 8, 1, c);
            }
            return reelDrum = px.ToSprite("slot_reel");
        }

        /// <summary>크롬 테두리 (9-슬라이스)</summary>
        public static Sprite Chrome()
        {
            if (chrome != null && chrome.texture != null) return chrome;
            var px = new Px(24, 24);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 24; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, 23 - x), Mathf.Min(y, 23 - y));
                    Color32 c = d < 1 ? C(40, 40, 46) : d < 3 ? C(230, 232, 238) : d < 5 ? C(150, 154, 164) : d < 7 ? C(90, 92, 100) : C(28, 28, 32);
                    if (d >= 1 && d < 3 && (x + y) % 9 == 0) c = C(255, 255, 255);   // 반짝이
                    px.Set(x, y, c);
                }
            return chrome = px.ToSprite("slot_chrome", new Vector4(8, 8, 8, 8));
        }

        /// <summary>위 장식판 (빨강 · 금 바탕, 가장자리 무늬)</summary>
        public static Sprite Marquee()
        {
            if (slotMarquee != null && slotMarquee.texture != null) return slotMarquee;
            var px = new Px(48, 24);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 48; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, 47 - x), Mathf.Min(y, 23 - y));
                    Color32 c = d < 2 ? C(120, 70, 20) : d < 4 ? C(240, 200, 90) : d < 5 ? C(120, 50, 20)
                        : Lerp(C(150, 30, 25), C(90, 15, 20), y / 23f);
                    if (d >= 2 && d < 4 && (x + y) % 4 == 0) c = C(255, 240, 160);
                    px.Set(x, y, c);
                }
            return slotMarquee = px.ToSprite("slot_marquee", new Vector4(6, 6, 6, 6));
        }

        /// <summary>아래 장식판 (갈색 · 금)</summary>
        public static Sprite BottomPanel()
        {
            if (slotBottom != null && slotBottom.texture != null) return slotBottom;
            var px = new Px(48, 24);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 48; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, 47 - x), Mathf.Min(y, 23 - y));
                    Color32 c = d < 2 ? C(70, 40, 20) : d < 4 ? C(220, 170, 70) : Lerp(C(120, 70, 30), C(80, 45, 20), y / 23f);
                    px.Set(x, y, c);
                }
            return slotBottom = px.ToSprite("slot_bottom", new Vector4(6, 6, 6, 6));
        }

        /// <summary>가운데 당첨선 (빨간 화살표 포함)</summary>
        public static Sprite Payline()
        {
            if (payline != null && payline.texture != null) return payline;
            var px = new Px(16, 8);
            px.Rect(0, 3, 16, 2, C(220, 30, 40));
            return payline = px.ToSprite("slot_payline", new Vector4(2, 0, 2, 0));
        }

        // 3x5 픽셀 글자 (B A R 만)
        private static void DrawText(Px px, string text, int x, int y, Color32 c)
        {
            foreach (char ch in text)
            {
                string[] g = ch == 'B' ? new[] { "110", "101", "110", "101", "110" }
                           : ch == 'A' ? new[] { "010", "101", "111", "101", "101" }
                           : new[] { "110", "101", "110", "101", "101" };
                for (int r = 0; r < 5; r++)
                    for (int k = 0; k < 3; k++)
                        if (g[r][k] == '1') px.Rect(x + k * 2, y + (4 - r) * 2, 2, 2, c);
                x += 8;
            }
        }
    }
}
