using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>감옥 · 단속 소품: 경비 시야 부채꼴, 경비견, 쇠창살, 숨겨진 문, 감옥 정문</summary>
    public static partial class HorseRanchWorldArt
    {
        /// <summary>시야 부채꼴 (흰색, 꼭짓점이 왼쪽 가운데. 1 x 1 유닛 크기 → GuardWatcher가 늘려 씀)</summary>
        public static Sprite VisionCone(string name)
        {
            const int S = 64;
            var px = new Px(S, S);
            for (int x = 0; x < S; x++)
            {
                float half = (x + 0.5f) / S * (S / 2f);
                for (int y = 0; y < S; y++)
                {
                    float dy = Mathf.Abs(y + 0.5f - S / 2f);
                    if (dy > half) continue;
                    byte a = (byte)(dy > half - 1.5f || x > S - 3 ? 255 : 150);   // 가장자리는 진하게
                    px.Set(x, y, new Color32(255, 255, 255, a));
                }
            }
            return Save(name, px, new Vector2(0f, 0.5f), Vector4.zero, S, FilterMode.Bilinear);
        }

        /// <summary>경비견 (옆모습)</summary>
        public static Sprite GuardDog(string name)
        {
            var px = new Px(24, 18);
            var fur = C(110, 84, 60); var dark = C(70, 52, 38);
            px.Rect(4, 6, 14, 6, fur);                    // 몸
            px.Rect(4, 0, 2, 7, dark); px.Rect(8, 0, 2, 7, dark); px.Rect(13, 0, 2, 7, dark); px.Rect(16, 0, 2, 7, dark);   // 다리
            px.Rect(16, 9, 6, 6, fur); px.Rect(21, 10, 3, 3, fur);   // 머리 + 주둥이
            px.Rect(16, 14, 2, 3, dark);                  // 귀
            px.Rect(23, 11, 1, 1, C(20, 20, 20));         // 코
            px.Rect(19, 12, 1, 1, C(20, 20, 20));         // 눈
            px.Rect(1, 10, 4, 2, fur);                    // 꼬리
            px.Rect(14, 8, 2, 4, C(200, 40, 40));         // 빨간 목줄
            px.Outline(Line);
            return Save(name, px, new Vector2(0.5f, 0f));
        }

        /// <summary>쇠창살 (w칸 너비, 1칸 높이 + 위로 조금)</summary>
        public static Sprite Bars(string name, int w)
        {
            var px = new Px(w * T, T + 24);
            var iron = C(70, 72, 80); var hi = C(140, 142, 150);
            px.Rect(0, 0, w * T, 4, iron); px.Rect(0, px.h - 5, w * T, 5, iron);
            for (int x = 3; x < w * T; x += 8) { px.Rect(x, 0, 3, px.h, iron); px.Rect(x, 0, 1, px.h, hi); }
            px.Rect(0, px.h / 2, w * T, 3, iron);
            return Save(name, px, Vector2.zero);
        }

        /// <summary>벽에 숨겨진 낡은 문 (보일 때만 나타남)</summary>
        public static Sprite SecretDoor(string name)
        {
            var px = new Px(T, T + 22);
            px.Rect(2, 0, T - 4, px.h - 2, C(80, 50, 34));
            for (int x = 4; x < T - 4; x += 6) px.Rect(x, 0, 1, px.h - 4, C(60, 36, 24));
            px.Ellipse(T / 2f, px.h - 6, T / 2f - 2, 6, C(80, 50, 34));
            px.Rect(T - 10, px.h / 2 - 2, 3, 4, C(220, 180, 80));   // 손잡이
            px.Outline(Line);
            return Save(name, px, Vector2.zero);
        }

        /// <summary>감옥 정문 (철문 두 짝 + 철조망)</summary>
        public static Sprite JailGate(string name)
        {
            var px = new Px(3 * T, 2 * T + 16);
            var iron = C(60, 62, 70);
            px.Rect(0, 0, 6, px.h, C(110, 106, 100)); px.Rect(px.w - 6, 0, 6, px.h, C(110, 106, 100));   // 기둥
            for (int x = 10; x < px.w - 8; x += 7) px.Rect(x, 0, 3, px.h - 10, iron);
            px.Rect(6, 10, px.w - 12, 3, iron); px.Rect(6, px.h - 16, px.w - 12, 3, iron);
            for (int x = 0; x < px.w; x += 6) { px.Set(x, px.h - 3, C(160, 160, 170)); px.Set(x + 3, px.h - 1, C(160, 160, 170)); }   // 철조망
            px.Outline(Line);
            return Save(name, px, Vector2.zero);
        }
    }
}
