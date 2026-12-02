using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// 픽셀아트 말 한 벌 (64x44, 32픽셀 = 1칸, 가운데 피벗, 오른쪽을 봄).
    /// 몸통(털색으로 틴트, 질주 2프레임) / 기수 옷 · 모자 · 안장천(마번 색 틴트) / 기수 얼굴 · 바지 · 부츠(틴트 없음)
    /// / 안장 · 굴레(틴트 없음, 말 탈 때) / 탄 사람의 다리(바지 색 틴트).
    /// 모든 레이어는 같은 캔버스라 겹치면 딱 맞는다. 등(안장 자리)은 두 프레임 모두 같은 높이.
    /// </summary>
    public static partial class HorseRanchWorldArt
    {
        public const int HorseW = 64, HorseH = 44;

        public class HorseSet
        {
            public Sprite gallopA, gallopB, silk, jockey, tack, riderLeg;
        }

        // 몸통은 밝은 회색 계열로 그려 털색을 곱하면 음영이 남는다
        static readonly Color32 HB = C(236, 236, 236), HHi = C(252, 252, 252), HSh = C(196, 196, 196), HFar = C(160, 160, 160);
        static readonly Color32 HMane = C(92, 92, 92), HHoof = C(52, 48, 46), HEye = C(16, 16, 16);

        public static HorseSet BuildHorseSet()
        {
            var set = new HorseSet
            {
                gallopA = SaveHorse("horse_px_0", DrawHorseBody(0)),
                gallopB = SaveHorse("horse_px_1", DrawHorseBody(1)),
                silk = SaveHorse("horse_px_silk", DrawSilkLayer()),
                jockey = SaveHorse("horse_px_jockey", DrawJockeyLayer()),
                tack = SaveHorse("horse_px_tack", DrawTackLayer()),
                riderLeg = SaveHorse("horse_px_leg", DrawRiderLeg()),
            };
            return set;
        }

        static Sprite SaveHorse(string name, Px px) { return Save(name, px, new Vector2(0.5f, 0.5f), Vector4.zero, T, FilterMode.Point); }

        // ---- 굵은 선 (다리 · 목 · 꼬리) ----
        static void Stroke(Px px, float x0, float y0, float x1, float y1, float r0, float r1, Color32 c)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f) + 1;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                px.Ellipse(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), Mathf.Lerp(r0, r1, t), Mathf.Lerp(r0, r1, t), c);
            }
        }

        static void Leg(Px px, Vector2 hip, Vector2 knee, Vector2 hoof, Color32 c, bool hind)
        {
            Stroke(px, hip.x, hip.y, knee.x, knee.y, hind ? 2.6f : 2.2f, 1.4f, c);
            Stroke(px, knee.x, knee.y, hoof.x, hoof.y + 1, 1.3f, 1.1f, c);
            px.Rect(Mathf.RoundToInt(hoof.x) - 1, Mathf.RoundToInt(hoof.y) - 1, 3, 2, HHoof);
        }

        /// <summary>frame 0 = 다리를 앞뒤로 쭉 뻗음, 1 = 다리를 몸 아래로 모음</summary>
        static Px DrawHorseBody(int frame)
        {
            var px = new Px(HorseW, HorseH);
            // 먼 쪽 다리 (어둡게, 먼저)
            if (frame == 0)
            {
                Leg(px, new Vector2(41, 17), new Vector2(46, 10), new Vector2(51, 4), HFar, false);
                Leg(px, new Vector2(21, 17), new Vector2(16, 10), new Vector2(11, 5), HFar, true);
            }
            else
            {
                Leg(px, new Vector2(41, 17), new Vector2(43, 9), new Vector2(39, 4), HFar, false);
                Leg(px, new Vector2(21, 17), new Vector2(26, 10), new Vector2(31, 4), HFar, true);
            }
            // 꼬리 (뒤로 흩날림)
            Stroke(px, 12, 28, 6, 22, 2.2f, 1.6f, HMane);
            Stroke(px, 6, 22, 4, 15, 1.6f, 1.0f, HMane);
            Stroke(px, 11, 27, 8, 19, 1.4f, 0.8f, C(120, 120, 120));
            // 몸통: 엉덩이 + 배 + 가슴
            px.Ellipse(19, 23, 8.5f, 8f, HB);
            px.Ellipse(30, 22, 14f, 7f, HB);
            px.Ellipse(42, 22, 6.5f, 7f, HB);
            // 목 + 머리
            Stroke(px, 42, 25, 50, 34, 5f, 3.4f, HB);
            px.Ellipse(53, 36, 4.2f, 3.6f, HB);
            Stroke(px, 54, 35, 59, 32, 3.2f, 2.4f, HB);
            // 귀
            px.Rect(50, 39, 2, 3, HB); px.Rect(52, 39, 2, 4, HB);
            // 음영: 배 아래쪽 어둡게, 등 위 밝게
            for (int x = 12; x < 50; x++)
                for (int y = 14; y < 19; y++)
                    if (px.p[y * HorseW + x].a > 0 && px.p[y * HorseW + x].r == HB.r) px.Set(x, y, HSh);
            px.Rect(17, 29, 22, 1, HHi); px.Rect(13, 27, 6, 1, HHi);
            // 갈기
            Stroke(px, 42, 29, 50, 38, 1.6f, 1.2f, HMane);
            px.Rect(51, 39, 2, 2, HMane);
            // 눈 · 콧구멍
            px.Set(55, 37, HEye); px.Set(54, 37, HEye);
            px.Set(60, 32, C(120, 120, 120));
            // 가까운 쪽 다리
            if (frame == 0)
            {
                Leg(px, new Vector2(44, 17), new Vector2(51, 12), new Vector2(57, 7), HB, false);
                Leg(px, new Vector2(18, 18), new Vector2(11, 11), new Vector2(5, 7), HB, true);
            }
            else
            {
                Leg(px, new Vector2(44, 17), new Vector2(47, 10), new Vector2(44, 3), HB, false);
                Leg(px, new Vector2(18, 18), new Vector2(23, 10), new Vector2(27, 3), HB, true);
            }
            px.Outline(Line);
            return px;
        }

        /// <summary>마번 색으로 틴트되는 부분: 안장천 + 기수 상의 + 모자 (흰색 바탕에 음영)</summary>
        static Px DrawSilkLayer()
        {
            var px = new Px(HorseW, HorseH);
            var w = C(250, 250, 250); var s = C(205, 205, 205);
            px.Rect(26, 20, 12, 8, w); px.Rect(26, 20, 12, 1, s); px.Rect(26, 20, 1, 8, s);   // 안장천 (마번 자리)
            Stroke(px, 33, 31, 39, 35, 2.6f, 2.4f, w);                                        // 몸통 (앞으로 숙임)
            Stroke(px, 33, 30, 38, 33, 1.2f, 1.2f, s);
            Stroke(px, 39, 35, 44, 31, 1.2f, 1f, w);                                          // 팔
            px.Ellipse(42.5f, 39.5f, 2.6f, 1.8f, w); px.Rect(44, 39, 3, 1, s);               // 모자 + 챙
            px.Outline(Line);
            return px;
        }

        /// <summary>틴트 없는 기수: 얼굴 · 흰 바지 · 검은 부츠 · 장갑 · 고삐</summary>
        static Px DrawJockeyLayer()
        {
            var px = new Px(HorseW, HorseH);
            var skin = C(240, 200, 166); var white = C(244, 244, 238); var boot = C(34, 30, 30);
            Stroke(px, 33, 30, 37, 26, 1.8f, 1.6f, white);       // 허벅지
            Stroke(px, 37, 26, 35, 22, 1.4f, 1.3f, boot);        // 짧은 등자 + 부츠
            px.Ellipse(43f, 37f, 1.9f, 1.9f, skin);              // 얼굴
            px.Set(44, 37, C(40, 30, 30));
            px.Rect(44, 30, 2, 2, white);                        // 장갑
            Stroke(px, 46, 31, 57, 33, 0.5f, 0.5f, C(90, 60, 40));   // 고삐
            px.Outline(Line);
            return px;
        }

        /// <summary>틴트 없는 마구: 안장 · 안장 깔개 · 뱃대끈 · 굴레 · 고삐 · 등자</summary>
        static Px DrawTackLayer()
        {
            var px = new Px(HorseW, HorseH);
            var leather = C(120, 72, 40); var leatherD = C(84, 48, 26); var pad = C(176, 46, 52); var metal = C(190, 190, 196);
            px.Rect(25, 24, 14, 6, pad); px.Rect(25, 24, 14, 1, C(130, 30, 36));                 // 깔개
            px.Rect(27, 29, 11, 3, leather); px.Rect(26, 31, 3, 2, leatherD); px.Rect(36, 31, 3, 3, leatherD);   // 안장 (뒤 · 앞 테)
            px.Rect(31, 15, 2, 10, leatherD);                                                     // 뱃대끈
            px.Rect(33, 17, 1, 7, leatherD); px.Rect(32, 16, 3, 1, metal);                        // 등자
            // 굴레 + 고삐
            Stroke(px, 51, 38, 52, 33, 0.5f, 0.5f, leatherD);
            Stroke(px, 52, 33, 58, 31, 0.5f, 0.5f, leatherD);
            Stroke(px, 51, 36, 56, 36, 0.5f, 0.5f, leatherD);
            Stroke(px, 58, 31, 38, 32, 0.5f, 0.5f, leather);
            px.Set(58, 31, metal);
            px.Outline(Line);
            return px;
        }

        /// <summary>탄 사람의 가까운 쪽 다리 (바지 색 틴트, 부츠는 어두운 회색이라 짙게 나옴)</summary>
        static Px DrawRiderLeg()
        {
            var px = new Px(HorseW, HorseH);
            var w = C(250, 250, 250); var boot = C(70, 64, 60);
            Stroke(px, 32, 31, 35, 25, 2.1f, 1.8f, w);           // 허벅지
            Stroke(px, 35, 25, 33, 19, 1.7f, 1.5f, w);           // 정강이
            px.Rect(32, 16, 5, 3, boot);                          // 부츠 (등자 위)
            px.Outline(Line);
            return px;
        }
    
        // ===================================================================
        // 길 끝 장소 소품: 떠돌이 상인 마차 · 소금 덩이 · 나무 선착장 기둥
        // ===================================================================
        /// <summary>포장마차 (3칸 x 2.5칸, 아래 왼쪽 원점): 둥근 천 지붕 + 나무 짐칸 + 바퀴 2개 + 걸린 등</summary>
        public static Sprite Wagon(string name)
        {
            var px = new Px(96, 80);
            var wood = C(140, 92, 54); var woodD = C(104, 66, 38); var cloth = C(236, 222, 190); var clothS = C(206, 190, 156); var stripe = C(176, 60, 50);
            px.Rect(6, 18, 84, 22, wood);
            for (int x = 6; x < 90; x += 12) px.Rect(x, 18, 1, 22, woodD);
            px.Rect(6, 38, 84, 3, woodD);
            for (int x = 8; x < 88; x++)
            {
                float t = (x - 48) / 41f;
                int top = 41 + (int)(34 * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)));
                px.Rect(x, 41, 1, top - 41, (x / 10) % 2 == 0 ? cloth : clothS);
            }
            px.Rect(8, 52, 80, 4, stripe);
            px.Ellipse(48, 46, 9, 7, C(60, 40, 30));                          // 열린 뒷문 (안쪽 그늘)
            foreach (int wx in new[] { 22, 74 })
            {
                px.Ellipse(wx, 16, 13, 13, C(84, 54, 32)); px.Ellipse(wx, 16, 10, 10, C(60, 40, 26));
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 4f; px.Rect(wx + (int)(Mathf.Cos(a) * 8) - 1, 16 + (int)(Mathf.Sin(a) * 8) - 1, 2, 2, wood); px.Rect(wx - (int)(Mathf.Cos(a) * 8) - 1, 16 - (int)(Mathf.Sin(a) * 8) - 1, 2, 2, wood); }
                px.Ellipse(wx, 16, 3, 3, woodD);
            }
            px.Rect(90, 28, 6, 3, woodD);                                     // 끌채
            px.Rect(14, 56, 3, 8, C(60, 60, 66)); px.Rect(13, 52, 5, 5, C(250, 214, 110));   // 걸린 등
            px.Outline(Line);
            return Save(name, px, Vector2.zero);
        }

        /// <summary>야생마가 핥고 가는 소금 덩이 (나무 받침 위 흰 돌)</summary>
        public static Sprite SaltLick(string name)
        {
            var px = new Px(T, 24);
            px.Rect(6, 0, 20, 8, C(130, 90, 56)); px.Rect(6, 6, 20, 2, C(100, 66, 40));
            px.Ellipse(16, 13, 9, 6, C(236, 232, 226)); px.Ellipse(14, 15, 4, 2, C(252, 252, 250));
            px.Outline(Line);
            return Save(name, px, new Vector2(0.5f, 0f));
        }
            /// <summary>바닥의 지하 계단 (2칸 x 1칸): 나무 뚜껑을 젖힌 구멍 + 아래로 내려가는 계단</summary>
        public static Sprite Stairs(string name)
        {
            var px = new Px(64, 32);
            px.Rect(2, 2, 60, 28, C(70, 50, 34));
            for (int i = 0; i < 5; i++) px.Rect(6 + i * 2, 4 + i * 5, 52 - i * 4, 4, Shade(C(150, 110, 70), 1f - i * 0.14f));
            px.Rect(8, 26, 48, 3, C(20, 14, 10));
            px.Rect(0, 28, 64, 4, C(120, 84, 52));   // 젖혀 둔 뚜껑 모서리
            px.Outline(Line);
            return Save(name, px, Vector2.zero);
        }
    }
}
