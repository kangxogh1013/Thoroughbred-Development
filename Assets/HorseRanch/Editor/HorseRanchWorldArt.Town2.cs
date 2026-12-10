using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>새 건물 외관: 주점 (나무 술집 + 맥주잔 간판 + 술통), 숨은 오두막 (통나무집)</summary>
    public static partial class HorseRanchWorldArt
    {
        static void DrawTavern(Px px, Px nt, int doorX)
        {
            int W = px.w, wallH = 82;
            var wood = C(150, 98, 58); var woodD = C(104, 64, 36); var roof = C(120, 52, 36);
            Planks(px, 0, 0, W, wallH, wood, 7);
            px.Rect(0, 0, W, 12, C(110, 80, 60));                        // 돌 밑단
            for (int x = 0; x < W; x += 12) px.Rect(x, 0, 1, 12, C(86, 62, 46));
            px.Rect(0, wallH - 6, W, 6, woodD);                          // 처마 보
            Gable(px, -4, W + 4, wallH, px.h - wallH, roof);
            // 기와 줄무늬: 지붕이 그려진 곳에만 (빈 하늘에 줄이 새지 않게)
            for (int y = wallH + 6; y < px.h - 8; y += 8)
                for (int x = 6; x < W - 6; x++)
                    if (px.Get(x, y).a > 0 && px.Get(x - 3, y).a > 0 && px.Get(x + 3, y).a > 0) px.Set(x, y, Shade(roof, 0.8f));
            // 창문 (따뜻한 불빛)
            for (int tx = 0; tx < W / T; tx++)
            {
                if (tx == doorX || (tx + doorX) % 2 == 0) continue;
                Win(px, nt, tx * T + 5, 30, 22, 24, woodD, false, true);
            }
            // 문 + 계단
            int dx = doorX * T + 4;
            WoodDoor(px, nt, dx, 24, 46, C(96, 56, 30), C(220, 180, 90), true, false);
            px.Rect(dx - 6, 0, 36, 3, C(160, 150, 140));
            // 매달린 간판: 거품 맥주잔
            int sx = dx + 38;
            px.Rect(sx, 64, 30, 2, woodD); px.Rect(sx + 4, 46, 1, 18, woodD); px.Rect(sx + 25, 46, 1, 18, woodD);
            px.Rect(sx, 34, 30, 14, C(232, 214, 170));
            px.Rect(sx + 9, 36, 10, 10, C(230, 170, 40)); px.Rect(sx + 9, 44, 10, 3, C(250, 250, 240)); px.Rect(sx + 19, 38, 3, 6, C(230, 170, 40));
            // 술통 두 개
            foreach (int bx in new[] { 6, W - 26 })
            {
                px.Ellipse(bx + 10, 14, 10, 12, C(130, 80, 44));
                px.Rect(bx + 1, 7, 18, 2, C(70, 70, 76)); px.Rect(bx + 1, 20, 18, 2, C(70, 70, 76));
            }
            // 처마 등불
            foreach (int lx in new[] { dx - 10, dx + 30 })
            {
                px.Rect(lx, 58, 6, 8, C(60, 56, 56)); px.Rect(lx + 1, 59, 4, 6, C(255, 210, 110));
                nt.Rect(lx - 4, 54, 14, 16, LitHalo); nt.Rect(lx + 1, 59, 4, 6, Lit);
            }
        }

        static void DrawCabin(Px px, Px nt)
        {
            int W = px.w, wallH = 70;
            var log = C(140, 92, 54); var logD = C(100, 64, 36);
            for (int y = 0; y < wallH; y += 10)
            {
                px.Rect(0, y, W, 9, log); px.Rect(0, y + 9, W, 1, logD);
                px.Ellipse(3, y + 4.5f, 4, 4.5f, C(170, 120, 74)); px.Ellipse(W - 4, y + 4.5f, 4, 4.5f, C(170, 120, 74));
            }
            Gable(px, -6, W + 6, wallH, px.h - wallH, C(70, 90, 60));   // 이끼 낀 지붕
            Bricks(px, W - 40, wallH + 24, 14, px.h - wallH - 24, C(120, 110, 104));
            Win(px, nt, 18, 28, 22, 22, logD, false, true);
            Win(px, nt, W - 40, 28, 22, 22, logD, false, true);
            WoodDoor(px, nt, W / 2 - 12, 24, 46, C(96, 60, 32), C(200, 170, 90), true, false);
            px.Rect(6, 0, 20, 10, C(110, 80, 50));   // 장작더미
            for (int i = 0; i < 4; i++) px.Ellipse(10 + i * 4, 5, 2, 2, C(170, 130, 80));
        }
    }
}
