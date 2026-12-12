using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// 가구 그림 (가구점 판매 0~11 + 주민 집 장식 전용 12~16) 과 훈련장 허들.
    /// 번호는 RanchGame.FurnitureNames 와 같다. 모두 발밑 가운데 기준 (한 칸 폭).
    /// </summary>
    public static partial class HorseRanchWorldArt
    {
        public const int FurnitureCount = 17;

        public static Sprite Furniture(int id)
        {
            var px = new Px(T, FurnitureHeight(id));
            switch (id)
            {
                case 0: Sofa(px); break;
                case 1: BigPlant(px); break;
                case 2: FloorLamp(px); break;
                case 3: Bookcase(px); break;
                case 4: Rug(px); break;
                case 5: RockingChair(px); break;
                case 6: TrophyStand(px); break;
                case 7: HorseStatue(px); break;
                case 8: FishTank(px); break;
                case 9: GrandClock(px); break;
                case 10: Easel(px); break;
                case 11: Gramophone(px); break;
                case 12: Canvases(px); break;
                case 13: JunkPile(px); break;
                case 14: SaddleRack(px); break;
                case 15: RodRack(px); break;
                default: WallPainting(px); break;
            }
            if (id != 4) px.Outline(Line);
            return Save("furn_" + id, px, new Vector2(0.5f, id == 16 ? 0.5f : 0f));
        }

        static int FurnitureHeight(int id)
        {
            switch (id) { case 2: case 3: case 9: case 10: return 52; case 4: return 22; case 16: return 26; default: return 36; }
        }

        static void Sofa(Px px)
        {
            var red = C(170, 60, 60);
            px.Rect(2, 4, 28, 14, red); px.Rect(2, 16, 28, 12, Shade(red, 0.85f));   // 앉는 곳 + 등받이
            px.Rect(0, 4, 5, 18, Shade(red, 0.75f)); px.Rect(27, 4, 5, 18, Shade(red, 0.75f));   // 팔걸이
            px.Rect(4, 10, 11, 6, C(200, 90, 90)); px.Rect(17, 10, 11, 6, C(200, 90, 90));      // 쿠션
            px.Rect(3, 0, 3, 4, C(80, 50, 30)); px.Rect(26, 0, 3, 4, C(80, 50, 30));
        }
        static void BigPlant(Px px)
        {
            px.Rect(9, 0, 14, 12, C(180, 100, 60)); px.Rect(8, 10, 16, 3, C(150, 80, 50));
            px.Ellipse(16, 22, 11, 9, C(60, 140, 70)); px.Ellipse(10, 26, 6, 6, C(80, 160, 80)); px.Ellipse(22, 27, 6, 6, C(80, 160, 80)); px.Ellipse(16, 31, 5, 4, C(110, 190, 100));
        }
        static void FloorLamp(Px px)
        {
            px.Rect(10, 0, 12, 3, C(60, 60, 66)); px.Rect(15, 3, 2, 34, C(80, 80, 88));
            px.Rect(7, 36, 18, 12, C(250, 230, 170)); px.Rect(9, 47, 14, 3, C(230, 200, 130)); px.Rect(7, 36, 18, 2, C(220, 190, 120));
        }
        static void Bookcase(Px px)
        {
            var wood = C(130, 86, 52);
            px.Rect(2, 0, 28, 50, wood); px.Rect(4, 2, 24, 46, Shade(wood, 0.7f));
            Color32[] books = { C(190, 60, 60), C(60, 110, 180), C(220, 180, 60), C(80, 150, 90), C(150, 90, 160) };
            for (int shelf = 0; shelf < 3; shelf++)
            {
                int y = 4 + shelf * 15;
                px.Rect(4, y - 2, 24, 2, wood);
                for (int b = 0; b < 6; b++) px.Rect(5 + b * 4, y, 3, 10 + (b * 3 + shelf) % 3, books[(b + shelf) % 5]);
            }
        }
        static void Rug(Px px)
        {
            px.Ellipse(16, 11, 15, 10, C(150, 60, 70)); px.Ellipse(16, 11, 12, 7, C(200, 160, 90)); px.Ellipse(16, 11, 8, 4, C(150, 60, 70));
        }
        static void RockingChair(Px px)
        {
            var wood = C(140, 92, 56);
            for (int x = 3; x < 29; x++) { int y = (int)(3 - Mathf.Sin((x - 3) / 26f * Mathf.PI) * 3); px.Set(x, y + 1, Shade(wood, 0.7f)); px.Set(x, y + 2, Shade(wood, 0.7f)); }   // 흔들 받침
            px.Rect(6, 4, 3, 10, wood); px.Rect(23, 4, 3, 10, wood);
            px.Rect(5, 12, 22, 5, wood); px.Rect(20, 16, 5, 18, wood);   // 앉는 판 + 등받이
            px.Rect(21, 18, 3, 14, C(190, 150, 100));
            px.Rect(8, 16, 12, 3, C(120, 160, 120));   // 방석
        }
        static void TrophyStand(Px px)
        {
            px.Rect(2, 0, 28, 14, C(110, 70, 44)); px.Rect(2, 12, 28, 3, C(140, 96, 60));
            Trophy(px, 9, 15, C(230, 190, 60)); Trophy(px, 22, 15, C(200, 200, 210));
        }
        static void Trophy(Px px, int cx, int y, Color32 c)
        {
            px.Rect(cx - 4, y, 9, 3, C(90, 60, 40)); px.Rect(cx - 1, y + 3, 3, 5, c);
            px.Ellipse(cx, y + 13, 5, 6, c); px.Rect(cx - 7, y + 12, 3, 5, c); px.Rect(cx + 5, y + 12, 3, 5, c);
            px.Rect(cx - 2, y + 13, 2, 3, Color.white);
        }
        static void HorseStatue(Px px)
        {
            var stone = C(170, 170, 176);
            px.Rect(4, 0, 24, 6, C(120, 120, 128));
            px.Rect(8, 6, 3, 10, stone); px.Rect(21, 6, 3, 10, stone);
            px.Ellipse(16, 18, 10, 5, stone); px.Rect(22, 18, 5, 10, stone); px.Ellipse(27, 28, 5, 3, stone);
            px.Rect(5, 16, 3, 8, Shade(stone, 0.8f)); px.Rect(24, 26, 2, 6, Shade(stone, 0.8f));
        }
        static void FishTank(Px px)
        {
            px.Rect(4, 0, 24, 8, C(80, 60, 40));
            px.Rect(4, 8, 24, 22, C(110, 180, 220)); px.Rect(5, 9, 22, 4, C(200, 180, 120));
            px.Rect(9, 18, 6, 4, C(250, 140, 40)); px.Rect(19, 22, 5, 3, C(230, 70, 70)); px.Rect(12, 12, 2, 8, C(60, 150, 70));
            px.Rect(4, 28, 24, 2, C(170, 220, 240));
        }
        static void GrandClock(Px px)
        {
            var wood = C(110, 64, 40);
            px.Rect(8, 0, 16, 50, wood); px.Rect(6, 44, 20, 8, Shade(wood, 1.15f));
            px.Ellipse(16, 40, 6, 6, C(240, 230, 200)); px.Set(16, 40, Line); px.Rect(16, 40, 1, 4, Line); px.Rect(16, 40, 3, 1, Line);
            px.Rect(11, 8, 10, 22, C(60, 36, 22)); px.Rect(15, 14, 2, 12, C(220, 180, 60)); px.Ellipse(16, 13, 3, 3, C(230, 190, 70));
        }
        static void Easel(Px px)
        {
            var wood = C(160, 110, 60);
            for (int y = 0; y < 44; y++) { px.Set(6 + y / 8, y, wood); px.Set(7 + y / 8, y, wood); px.Set(25 - y / 8, y, wood); px.Set(24 - y / 8, y, wood); }
            px.Rect(4, 18, 24, 26, C(250, 248, 240));   // 캔버스
            px.Rect(6, 20, 20, 10, C(120, 180, 220)); px.Rect(6, 20, 20, 5, C(90, 150, 80)); px.Ellipse(20, 36, 4, 4, C(240, 200, 80));   // 풍경화
            px.Rect(4, 16, 24, 2, wood);
        }
        static void Gramophone(Px px)
        {
            px.Rect(4, 0, 24, 12, C(120, 70, 40)); px.Rect(4, 10, 24, 3, C(150, 96, 56));
            px.Rect(14, 13, 3, 8, C(200, 170, 80));
            for (int i = 0; i < 12; i++) px.Ellipse(18 + i * 0.6f, 22 + i * 0.8f, 2 + i * 0.7f, 1.5f + i * 0.5f, C(220, 180, 70));
            px.Ellipse(24, 30, 6, 4, C(150, 110, 40));
        }
        static void Canvases(Px px)
        {
            px.Rect(4, 0, 18, 24, C(240, 236, 226)); px.Rect(6, 2, 14, 20, C(230, 120, 90));
            px.Rect(12, 0, 16, 28, C(244, 242, 236)); px.Rect(14, 2, 12, 24, C(100, 150, 200)); px.Ellipse(20, 16, 4, 4, C(250, 220, 90));
        }
        static void JunkPile(Px px)
        {
            px.Ellipse(16, 6, 14, 6, C(110, 100, 90));
            px.Rect(4, 4, 10, 8, C(150, 110, 70)); px.Rect(16, 6, 9, 12, C(90, 120, 150)); px.Rect(10, 10, 6, 10, C(180, 170, 150));
            px.Ellipse(24, 18, 4, 4, C(160, 60, 50)); px.Rect(6, 12, 3, 12, C(120, 120, 120));
        }
        static void SaddleRack(Px px)
        {
            px.Rect(14, 0, 4, 20, C(110, 76, 46)); px.Rect(6, 0, 20, 3, C(90, 60, 36));
            px.Ellipse(16, 22, 12, 7, C(140, 70, 40)); px.Rect(5, 20, 22, 4, C(120, 60, 34)); px.Rect(14, 26, 4, 4, C(220, 180, 60));
        }
        static void RodRack(Px px)
        {
            px.Rect(4, 0, 24, 6, C(110, 76, 46));
            for (int i = 0; i < 3; i++) { px.Rect(8 + i * 7, 6, 2, 28, C(90, 70, 50)); px.Set(9 + i * 7, 33, C(220, 220, 230)); px.Rect(7 + i * 7, 12, 4, 3, C(60, 60, 64)); }
        }
        static void WallPainting(Px px)
        {
            px.Rect(2, 0, 28, 26, C(170, 120, 50)); px.Rect(5, 3, 22, 20, C(120, 180, 220));
            px.Rect(5, 3, 22, 8, C(90, 150, 80)); px.Rect(14, 8, 6, 6, C(140, 90, 50)); px.Ellipse(22, 18, 3, 3, C(250, 220, 90));
        }

        /// <summary>훈련장 허들 (같이 훈련하기 표시)</summary>
        public static Sprite Hurdle(string name)
        {
            var px = new Px(T, 24);
            px.Rect(4, 0, 3, 20, C(240, 240, 240)); px.Rect(25, 0, 3, 20, C(240, 240, 240));
            for (int x = 4; x < 28; x++) px.Rect(x, 14, 1, 4, (x / 4) % 2 == 0 ? C(220, 60, 60) : C(250, 250, 250));
            px.Rect(4, 6, 24, 2, C(200, 200, 200));
            px.Outline(Line);
            return Save(name, px, new Vector2(0.5f, 0f));
        }
    
        /// <summary>
        /// 마구간 외관 개량 덧그림 (마구간 7x5칸 그림과 같은 크기, 아래 왼쪽 원점). 단계마다 누적해서 위에 겹친다.
        /// 1단계: 창문 꽃상자 + 문 옆 등불 / 2단계: 새 지붕 테두리 + 지붕 위 환기탑 / 3단계: 금빛 말굽 문장 + 돌 기단 + 깃발
        /// </summary>
        public static Sprite BarnUpgrade(int level, int doorX)
        {
            int W = 7 * T, H = 5 * T + 10;
            var px = new Px(W, H);
            int dc = doorX * T + 16;
            var white = C(244, 240, 230);
            if (level == 1)
            {
                foreach (int wx in new[] { 12, W - 30 })
                {
                    px.Rect(wx - 2, 22, 22, 7, C(120, 80, 46));
                    for (int f = 0; f < 5; f++) { px.Rect(wx + f * 4, 29, 3, 3, f % 2 == 0 ? C(230, 80, 90) : C(250, 210, 70)); px.Set(wx + f * 4 + 1, 28, C(70, 140, 60)); }
                }
                foreach (int lx in new[] { dc - 34, dc + 30 })
                {
                    px.Rect(lx, 40, 4, 10, C(50, 44, 40)); px.Rect(lx - 1, 50, 6, 2, C(50, 44, 40));
                    px.Rect(lx, 42, 4, 6, C(255, 214, 120));
                }
            }
            else if (level == 2)
            {
                // 지붕 아래 새 흰 테두리 + 처마 장식
                px.Rect(-2, 94, W + 4, 6, white);
                for (int x = 4; x < W; x += 12) px.Rect(x, 90, 4, 4, white);
                // 환기탑 (지붕 꼭대기)
                int cx = W / 2;
                px.Rect(cx - 9, H - 30, 18, 16, white);
                px.Rect(cx - 6, H - 27, 12, 10, C(60, 40, 30));
                for (int y = 0; y < 12; y++) px.Rect(cx - 11 + y, H - 14 + y, 22 - y * 2, 1, C(70, 110, 90));
            }
            else
            {
                // 돌 기단
                for (int x = 0; x < W; x += 10) { px.Rect(x, 0, 9, 7, (x / 10) % 2 == 0 ? C(150, 146, 140) : C(128, 124, 118)); }
                px.Rect(dc - 24, 0, 48, 7, Clear0);
                // 금빛 말굽 문장 (다락문 위)
                int hy = 68 + 26;
                for (int a = 0; a < 18; a++)
                {
                    float t = Mathf.PI * (a / 17f);
                    int x = dc + Mathf.RoundToInt(Mathf.Cos(t) * 8f), y = hy + Mathf.RoundToInt(Mathf.Sin(t) * -8f) + 8;
                    px.Rect(x - 1, y - 1, 3, 3, C(230, 180, 50));
                }
                // 문 둘레 금테
                px.Rect(dc - 27, 0, 2, 59, C(230, 180, 50)); px.Rect(dc + 25, 0, 2, 59, C(230, 180, 50)); px.Rect(dc - 27, 58, 54, 2, C(230, 180, 50));
                // 양쪽 깃발
                foreach (int fx in new[] { 2, W - 6 })
                {
                    px.Rect(fx, 96, 2, 40, C(80, 70, 60));
                    px.Rect(fx + (fx < W / 2 ? 2 : -14), 122, 14, 10, C(60, 110, 190));
                    px.Rect(fx + (fx < W / 2 ? 6 : -10), 125, 6, 4, C(240, 200, 70));
                }
            }
            px.Outline(Line);
            return Save("bld_barn_up" + level, px, Vector2.zero);
        }
}
}
