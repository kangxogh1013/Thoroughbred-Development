using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// 지하 도박장 소품: 게임마다 생김새가 다른 테이블(3 x 2칸)과 달팽이 경주 트랙.
    /// 0 주사위 (나무 테이블 + 주사위 통), 1 하이로우 (초록 펠트 + 카드), 2 룰렛 (휠 + 숫자판),
    /// 3 블랙잭 (반달 펠트 + 칩), 4 야바위 (자주색 천 + 빨간 컵 3개), 5 복권 판매대 (진열대 + 복권 꽂이)
    /// </summary>
    public static partial class HorseRanchWorldArt
    {
        public static Sprite CasinoTable(string name, int kind)
        {
            const int W = 96, H = 72;
            var px = new Px(W, H);
            var wood = C(110, 64, 36); var woodDark = C(78, 44, 26); var gold = C(222, 184, 80);
            var felt = kind == 0 ? C(120, 72, 42) : kind == 4 ? C(120, 34, 48) : C(30, 118, 76);
            var feltLight = Shade(felt, 1.18f);

            // 다리
            px.Rect(8, 0, 5, 22, woodDark); px.Rect(W - 13, 0, 5, 22, woodDark);
            if (kind != 4) { px.Rect(W / 2 - 3, 0, 6, 14, woodDark); }

            if (kind == 3)
            {
                // 블랙잭: 딜러 쪽이 곧고 손님 쪽이 둥근 반달 테이블 (나무 레일 + 펠트)
                px.Ellipse(W / 2f, 46, 47, 30, wood);
                px.Ellipse(W / 2f, 47, 42, 25, felt);
                px.Rect(0, 52, W, H - 52, C(0, 0, 0, 0));       // 위쪽 절반을 잘라 반달 모양
                px.Rect(1, 46, W - 2, 6, wood);                  // 딜러 쪽 곧은 레일
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Lerp(-1.1f, 1.1f, i / 4f);
                    int cx = (int)(W / 2f + Mathf.Sin(a) * 30f), cy = (int)(42 - Mathf.Cos(a) * 16f);
                    px.Rect(cx - 4, cy - 2, 8, 5, feltLight);                              // 자리 표시
                    px.Rect(cx - 3, cy - 1, 4, 6, C(250, 248, 240)); px.Rect(cx + 1, cy - 1, 4, 6, C(250, 248, 240));   // 카드 두 장
                }
                // 칩 더미 (빨강 · 파랑 · 검정)
                Color32[] chips = { C(200, 40, 50), C(50, 90, 200), C(40, 40, 44), C(230, 200, 60) };
                for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) px.Rect(31 + i * 9, 37 + k * 2, 7, 2, k == 2 ? Shade(chips[i], 1.25f) : chips[i]);
                px.Rect(72, 46, 10, 6, C(170, 30, 44)); px.Rect(73, 51, 8, 1, C(200, 60, 70));   // 카드 통
                px.Outline(Line);
                return Save(name, px, Vector2.zero);
            }

            if (kind == 5)
            {
                // 복권 판매대: 앞이 막힌 나무 진열대 + 위 복권 꽂이 + 간판
                px.Rect(4, 0, W - 8, 30, woodDark);
                px.Rect(6, 2, W - 12, 26, wood);
                for (int i = 0; i < 4; i++) px.Rect(10 + i * 20, 6, 14, 18, C(244, 228, 170));            // 앞면 붙은 복권
                for (int i = 0; i < 4; i++) px.Rect(13 + i * 20, 10, 8, 6, C(176, 178, 190));              // 긁는 면
                px.Rect(2, 30, W - 4, 5, C(70, 40, 24));                                                  // 상판
                px.Rect(8, 35, W - 16, 22, C(58, 50, 92));                                                // 뒤판
                for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++) px.Rect(12 + i * 13, 38 + r * 9, 10, 7, (i + r) % 2 == 0 ? C(244, 228, 170) : C(250, 200, 90));
                px.Rect(20, 59, W - 40, 10, gold); px.Rect(22, 61, W - 44, 6, C(150, 30, 44));          // 간판
                px.Outline(Line);
                return Save(name, px, Vector2.zero);
            }

            // 나머지: 네모 테이블 (나무 테두리 + 상판)
            px.Rect(2, 18, W - 4, 6, woodDark);                 // 앞면 두께
            px.Rect(2, 24, W - 4, 44, wood);                    // 나무 테두리
            px.Rect(6, 27, W - 12, 38, felt);                   // 상판
            px.Rect(6, 63, W - 12, 2, feltLight);
            if (kind != 4) { px.Rect(6, 27, W - 12, 1, gold); px.Rect(6, 64, W - 12, 1, gold); }

            switch (kind)
            {
                case 0:   // 주사위: 엎어 둔 통 + 주사위 두 개 + 홀 / 짝 칸
                    px.Rect(10, 31, 26, 30, Shade(felt, 0.85f)); px.Rect(W - 36, 31, 26, 30, Shade(felt, 0.85f));
                    px.Rect(12, 44, 22, 2, gold); px.Rect(W - 34, 44, 22, 2, gold);
                    px.Ellipse(W / 2f, 46, 10, 6, C(90, 50, 30)); px.Rect(W / 2 - 9, 46, 18, 10, C(140, 80, 44)); px.Ellipse(W / 2f, 56, 8, 5, C(140, 80, 44));
                    px.Rect(W / 2 - 3, 59, 6, 3, gold);
                    px.Rect(W / 2 - 15, 32, 7, 7, C(250, 248, 240)); px.Rect(W / 2 - 12, 35, 1, 1, C(200, 30, 40));
                    px.Rect(W / 2 + 9, 33, 7, 7, C(250, 248, 240)); px.Rect(W / 2 + 10, 34, 1, 1, Line); px.Rect(W / 2 + 14, 38, 1, 1, Line);
                    break;
                case 1:   // 하이로우: 펼친 카드 줄 + 엎은 카드
                    for (int i = 0; i < 5; i++)
                    {
                        int x = 14 + i * 14;
                        bool back = i == 4;
                        px.Rect(x, 38, 10, 14, back ? C(170, 30, 44) : C(250, 248, 240));
                        if (!back) px.Rect(x + 3, 43, 4, 4, i % 2 == 0 ? C(200, 30, 40) : Line);
                    }
                    px.Rect(18, 56, 60, 2, feltLight);
                    break;
                case 2:   // 룰렛: 왼쪽 휠 + 오른쪽 숫자판
                    px.Ellipse(26, 46, 17, 16, wood);
                    px.Ellipse(26, 46, 14, 13, gold);
                    for (int y = 33; y <= 59; y++)
                        for (int x = 12; x <= 40; x++)
                        {
                            float dx = x + 0.5f - 26, dy = y + 0.5f - 46;
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            if (r > 12.5f || r < 6f) continue;
                            int seg = (int)((Mathf.Atan2(dy, dx) + Mathf.PI) / (Mathf.PI * 2f) * 13f) % 13;
                            px.Set(x, y, seg == 0 ? C(30, 140, 70) : seg % 2 == 1 ? C(196, 40, 52) : C(34, 30, 36));
                        }
                    px.Ellipse(26, 46, 4, 4, gold); px.Rect(25, 45, 2, 2, C(250, 250, 240));
                    for (int r = 0; r < 3; r++)
                        for (int cI = 0; cI < 4; cI++)
                        {
                            int n = r * 4 + cI + 1;
                            px.Rect(50 + cI * 9, 34 + r * 9, 8, 8, n % 2 == 1 ? C(196, 40, 52) : C(34, 30, 36));
                        }
                    px.Rect(50, 61, 35, 2, C(30, 140, 70));
                    break;
                default:  // 야바위: 빨간 컵 3개 + 하얀 공
                    for (int i = 0; i < 3; i++)
                    {
                        int x = 18 + i * 24;
                        for (int y = 0; y < 14; y++) px.Rect(x + y / 4, 38 + y, 14 - (y / 4) * 2, 1, C(190, 40, 48));
                        px.Rect(x, 38, 14, 2, C(150, 26, 36));
                        px.Rect(x + 2, 43, 10, 1, C(240, 210, 110));
                    }
                    px.Ellipse(W / 2f + 2, 32, 2.5f, 2.5f, C(250, 248, 236));
                    break;
            }
            px.Outline(Line);
            return Save(name, px, Vector2.zero);
        }

        /// <summary>달팽이 경주 트랙 (w x h칸): 나무 울타리 안에 5줄 흙길 + 출발선 + 체크무늬 결승선 + 출발선 위 달팽이들</summary>
        public static Sprite SnailTrack(string name, int w, int h)
        {
            int W = w * T, H = h * T;
            var px = new Px(W, H);
            var rail = C(110, 64, 36);
            px.Rect(0, 0, W, H, rail);
            px.Rect(4, 4, W - 8, H - 8, C(96, 74, 50));
            int lanes = 5, inner = H - 16;
            for (int i = 0; i < lanes; i++)
            {
                int y0 = 8 + i * inner / lanes, y1 = 8 + (i + 1) * inner / lanes;
                px.Rect(8, y0, W - 16, y1 - y0, i % 2 == 0 ? C(150, 116, 76) : C(162, 126, 84));
                px.Rect(8, y1 - 1, W - 16, 1, C(236, 226, 200));
                for (int k = 0; k < 40; k++)   // 흙 알갱이
                {
                    int x = 10 + Hash(k, i, 7) % (W - 20), y = y0 + 1 + Hash(i, k, 13) % Mathf.Max(1, y1 - y0 - 2);
                    px.Set(x, y, C(128, 98, 64));
                }
                // 출발선 위 달팽이
                Color32[] shells = { C(230, 170, 40), C(170, 90, 200), C(120, 90, 60), C(70, 170, 80), C(60, 140, 220) };
                int sy = (y0 + y1) / 2 - 3;
                px.Rect(22, sy, 12, 2, C(200, 190, 150)); px.Rect(32, sy + 1, 3, 3, C(200, 190, 150));
                px.Ellipse(26, sy + 5, 4.5f, 4.5f, shells[i]); px.Ellipse(26, sy + 5, 2f, 2f, Shade(shells[i], 0.75f));
            }
            px.Rect(40, 8, 2, inner, C(250, 250, 250));   // 출발선
            for (int y = 8; y < 8 + inner; y++) for (int x = W - 28; x < W - 20; x++) px.Set(x, y, ((x / 4 + y / 4) % 2 == 0) ? C(250, 250, 250) : C(30, 30, 30));
            // 울타리 기둥
            for (int x = 0; x < W; x += 32) { px.Rect(x, H - 10, 4, 10, C(78, 44, 26)); px.Rect(x, 0, 4, 6, C(78, 44, 26)); }
            px.Outline(Line);
            return Save(name, px, Vector2.zero);
        }
    }
}
