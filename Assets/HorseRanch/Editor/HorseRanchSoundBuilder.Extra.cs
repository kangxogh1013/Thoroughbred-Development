using System;
using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// 추가 효과음 (SfxId 18~29): 낚시(던지기 · 첨벙 · 릴), 도박(카드 · 컵 섞기 · 주사위 · 룰렛 · 긁기),
    /// 감옥(사이렌 · 호루라기 · 개 짖음 · 철문)과 감옥 배경음. 모두 코드로 합성.
    /// </summary>
    public static partial class HorseRanchSoundBuilder
    {
        static readonly string[] ExtraNames =
        {
            "sfx_cast", "sfx_splash", "sfx_reel", "sfx_card", "sfx_cup", "sfx_dice", "sfx_roulette",
            "sfx_siren", "sfx_whistle", "sfx_bark", "sfx_celldoor", "sfx_scratch",
        };

        static void BuildExtra()
        {
            Write("sfx_cast", Cast());
            Write("sfx_splash", Splash());
            Write("sfx_reel", Reel());
            Write("sfx_card", CardFlip());
            Write("sfx_cup", CupShuffle());
            Write("sfx_dice", DiceRattle());
            Write("sfx_roulette", RouletteRoll());
            Write("sfx_siren", Siren());
            Write("sfx_whistle", Whistle());
            Write("sfx_bark", Bark());
            Write("sfx_celldoor", CellDoor());
            Write("sfx_scratch", ScratchCard());
            Write("bgm_jail", JailTheme());
        }

        static AudioClip[] LoadExtra(Func<string, AudioClip> load)
        {
            var a = new AudioClip[ExtraNames.Length];
            for (int i = 0; i < a.Length; i++) a[i] = load(ExtraNames[i]);
            return a;
        }

        static float[] Buf(float sec) { return new float[(int)(sec * Rate)]; }

        /// <summary>낚싯대 휘두르기: 쉬익 바람 소리 + 줄 풀리는 소리</summary>
        static float[] Cast()
        {
            var b = Buf(0.5f);
            var r = new System.Random(3);
            float last = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                float color = 0.05f + t * 0.5f;                       // 점점 높아지는 바람
                last += ((float)(r.NextDouble() * 2 - 1) - last) * color;
                b[i] += last * (float)Math.Sin(t * Math.PI) * 0.7f;
            }
            for (int k = 0; k < 10; k++) Tone(b, (int)(Rate * (0.18f + k * 0.025f)), Rate / 120, 2400f - k * 60f, 0.12f, Wave.Square, 0.5f);   // 릴 풀림
            Fit(b, 0.55f);
            return b;
        }

        /// <summary>물에 퐁당 + 물방울</summary>
        static float[] Splash()
        {
            var b = Buf(0.6f);
            Noise(b, 0, (int)(Rate * 0.35f), 0.8f, 0.18f);
            Sweep(b, 0, (int)(Rate * 0.12f), 420f, 140f, 0.35f);
            var r = new System.Random(9);
            for (int k = 0; k < 6; k++)
            {
                int st = (int)(Rate * (0.12f + r.NextDouble() * 0.4f));
                float f = 700f + (float)r.NextDouble() * 900f;
                for (int i = 0; i < Rate / 30 && st + i < b.Length; i++)
                {
                    float t = i / (float)(Rate / 30);
                    b[st + i] += (float)Math.Sin(2 * Math.PI * f * (1f + t) * i / Rate) * 0.18f * (1f - t);   // 퐁 (음이 올라가는 물방울)
                }
            }
            Fit(b, 0.6f);
            return b;
        }

        /// <summary>릴 감는 소리: 빠른 딸깍딸깍</summary>
        static float[] Reel()
        {
            var b = Buf(0.7f);
            for (int k = 0; k < 28; k++)
            {
                int st = (int)(Rate * k * 0.024f);
                Noise(b, st, Rate / 200, 0.6f, 0.9f);
                Tone(b, st, Rate / 260, 1800f, 0.2f, Wave.Square, 0.5f);
            }
            Fit(b, 0.5f);
            return b;
        }

        /// <summary>카드 넘기기: 짧은 종이 스침</summary>
        static float[] CardFlip()
        {
            var b = Buf(0.12f);
            Noise(b, 0, b.Length, 0.7f, 0.75f);
            Noise(b, (int)(Rate * 0.03f), Rate / 60, 0.5f, 0.95f);
            Fit(b, 0.5f);
            return b;
        }

        /// <summary>컵 미끄러뜨리기: 천 위로 슥 + 톡</summary>
        static float[] CupShuffle()
        {
            var b = Buf(0.22f);
            var r = new System.Random(5);
            float last = 0f;
            for (int i = 0; i < (int)(Rate * 0.17f); i++)
            {
                last += ((float)(r.NextDouble() * 2 - 1) - last) * 0.12f;
                float t = i / (Rate * 0.17f);
                b[i] += last * (float)Math.Sin(t * Math.PI) * 0.8f;
            }
            Tone(b, (int)(Rate * 0.16f), Rate / 25, 380f, 0.4f, Wave.Triangle, 0f);   // 내려놓는 톡
            Fit(b, 0.5f);
            return b;
        }

        /// <summary>주사위 통 흔들기: 딸그락 여러 번</summary>
        static float[] DiceRattle()
        {
            var b = Buf(0.45f);
            var r = new System.Random(11);
            for (int k = 0; k < 14; k++)
            {
                int st = (int)(Rate * (k * 0.028f + r.NextDouble() * 0.012f));
                Tone(b, st, Rate / 70, 900f + (float)r.NextDouble() * 900f, 0.35f, Wave.Square, 0.3f);
                Noise(b, st, Rate / 120, 0.4f, 0.8f);
            }
            Fit(b, 0.5f);
            return b;
        }

        /// <summary>룰렛 구슬 구르기: 처음엔 빠르고 점점 느려지는 딸깍</summary>
        static float[] RouletteRoll()
        {
            var b = Buf(2.4f);
            float t = 0f, gap = 0.035f;
            while (t < 2.3f)
            {
                int st = (int)(t * Rate);
                Tone(b, st, Rate / 150, 2600f, 0.25f, Wave.Square, 0.5f);
                Noise(b, st, Rate / 300, 0.2f, 0.9f);
                t += gap;
                gap *= 1.06f;
            }
            Noise(b, 0, b.Length, 0.08f, 0.04f);   // 구르는 웅웅
            Fit(b, 0.45f);
            return b;
        }

        /// <summary>경비 사이렌: 올라갔다 내려가는 웨에엥 두 번</summary>
        static float[] Siren()
        {
            var b = Buf(2.6f);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float cyc = (t % 1.3f) / 1.3f;
                float hz = 620f + 420f * (float)Math.Sin(cyc * Math.PI);
                phase += hz / Rate; phase -= (float)Math.Floor(phase);
                float tri = 4f * Math.Abs(phase - 0.5f) - 1f;
                float env = Math.Min(1f, t / 0.05f) * Math.Min(1f, (2.6f - t) / 0.1f);
                b[i] += tri * 0.6f * env;
            }
            Fit(b, 0.7f);
            return b;
        }

        /// <summary>경비 호루라기: 삐익 (떨림)</summary>
        static float[] Whistle()
        {
            var b = Buf(0.7f);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float hz = 2700f + (float)Math.Sin(t * 2 * Math.PI * 28f) * 120f;
                phase += hz / Rate; phase -= (float)Math.Floor(phase);
                float env = Math.Min(1f, t / 0.02f) * (t < 0.55f ? 1f : Math.Max(0f, 1f - (t - 0.55f) / 0.15f));
                b[i] += (float)Math.Sin(phase * 2 * Math.PI) * 0.6f * env;
            }
            Noise(b, 0, b.Length, 0.08f, 0.9f);
            Fit(b, 0.55f);
            return b;
        }

        /// <summary>개 짖는 소리: 멍! 멍!</summary>
        static float[] Bark()
        {
            var b = Buf(0.6f);
            foreach (float st in new[] { 0f, 0.28f })
            {
                int s0 = (int)(st * Rate), len = (int)(0.16f * Rate);
                float phase = 0f;
                for (int i = 0; i < len && s0 + i < b.Length; i++)
                {
                    float t = i / (float)len;
                    float hz = 520f - 260f * t;                               // 높게 시작해 뚝 떨어지는 '멍'
                    phase += hz / Rate; phase -= (float)Math.Floor(phase);
                    float v = phase < 0.35f ? 1f : -1f;
                    float env = Math.Min(1f, t * 30f) * (float)Math.Exp(-4 * t);
                    b[s0 + i] += v * 0.5f * env;
                }
                Noise(b, s0, len, 0.35f, 0.3f);
            }
            Fit(b, 0.6f);
            return b;
        }

        /// <summary>감옥 철문: 쾅 + 쇠 울림</summary>
        static float[] CellDoor()
        {
            var b = Buf(1.4f);
            float[] ratio = { 1f, 2.3f, 3.9f, 5.7f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int k = 0; k < ratio.Length; k++) v += (float)Math.Sin(2 * Math.PI * 180f * ratio[k] * t) * (float)Math.Exp(-(3f + k * 2f) * t) / (k + 1);
                b[i] += v * 0.6f;
            }
            Noise(b, 0, (int)(Rate * 0.15f), 0.9f, 0.25f);
            Fit(b, 0.7f);
            return b;
        }

        /// <summary>복권 긁기: 사각사각</summary>
        static float[] ScratchCard()
        {
            var b = Buf(0.3f);
            for (int k = 0; k < 5; k++) Noise(b, (int)(Rate * k * 0.055f), (int)(Rate * 0.045f), 0.6f, 0.85f);
            Fit(b, 0.4f);
            return b;
        }

        /// <summary>감옥: 느리고 어두운 단조 (D단조, 76 BPM), 낮은 베이스 + 하이햇</summary>
        static float[] JailTheme()
        {
            int[] lead =
            {
                62, 0, 0, 65, 64, 0, 62, 0,    61, 0, 0, 0, 57, 0, 0, 0,
                62, 0, 0, 65, 69, 0, 67, 65,   64, 0, 0, 0, 0, 0, 0, 0,
                58, 0, 0, 62, 65, 0, 64, 62,   61, 0, 64, 0, 57, 0, 0, 0,
                62, 0, 65, 0, 64, 0, 61, 0,    62, 0, 0, 0, 0, 0, 0, 0,
            };
            int[] bass = Walk(new[] { 38, 38, 34, 33, 38, 34, 33, 38 }, new[] { 0, 0, 7, 0 });
            return Compose(76f, lead, bass, Wave.Triangle, 0f, 0.3f, 0.38f, Drums.Hat, 2);
        }
    }
}
