using System;

namespace HorseRanch
{
    /// <summary>
    /// 분식 효과와 음식 조합. 사람 음식은 하루 한 번씩, 정해진 두 가지를 같은 날 먹으면 조합 효과가 추가로 붙는다.
    /// 행운(LuckToday)은 도박 · 소매치기 · 문따기 확률에 더해진다.
    /// </summary>
    public sealed partial class RanchGame
    {
        /// <summary>음식 조합: 두 음식 이름 → 조합 이름과 효과 설명 (비트 순서 = 배열 순서)</summary>
        public static readonly string[,] FoodCombos =
        {
            { "떡볶이", "순대", "떡순 세트", "행운 +10 추가" },
            { "김밥", "라면", "김밥 라면", "쓰레기통 뒤지기 2배" },
            { "어묵꼬치", "아이스 커피", "어묵 커피", "오늘 잡은 물고기 판매가 +30%" },
            { "떡볶이", "튀김 모둠", "떡튀 세트", "주점 경주 힌트 하나 더 공짜" },
            { "순대", "라면", "든든 세트", "쓰러지는 시간 1시간 더 늦어짐" },
        };

        public int ComboCount { get { return FoodCombos.GetLength(0); } }
        public bool HasCombo(int i) { return (State.comboMask & (1 << i)) != 0; }

        int FoodIndex(string name)
        {
            for (int i = 0; i < Data.foods.Length; i++) if (Data.foods[i].displayName == name) return i;
            return -1;
        }

        /// <summary>오늘 이 음식을 먹었는지</summary>
        public bool AteToday(string name)
        {
            int i = FoodIndex(name);
            return i >= 0 && State.foodBought != null && i < State.foodBought.Length && State.foodBought[i] > 0;
        }

        /// <summary>오늘 먹은 사람 음식 중 이 효과의 크기 (안 먹었으면 0)</summary>
        float AteEffect(FoodEffect e)
        {
            if (State.foodBought == null) return 0f;
            for (int i = 0; i < Data.foods.Length && i < State.foodBought.Length; i++)
                if (!Data.foods[i].forHorse && Data.foods[i].effect == e && State.foodBought[i] > 0) return Data.foods[i].amount;
            return 0f;
        }

        /// <summary>사람 음식을 먹은 직후: 새로 맞춰진 조합이 있으면 효과를 켠다</summary>
        void CheckFoodCombos()
        {
            for (int i = 0; i < ComboCount; i++)
            {
                if (HasCombo(i)) continue;
                if (!AteToday(FoodCombos[i, 0]) || !AteToday(FoodCombos[i, 1])) continue;
                State.comboMask |= 1 << i;
                RaiseToast("조합 효과! 「" + FoodCombos[i, 2] + "」 - " + FoodCombos[i, 3]);
                AddLog("음식 조합 「" + FoodCombos[i, 2] + "」 (" + FoodCombos[i, 3] + ")");
            }
        }

        // ===== 효과 조회 =====
        /// <summary>오늘 행운 (0~100): 기본 행운 + 분식 + 조합 + 분수 동전</summary>
        public int LuckToday
        {
            get
            {
                float l = State.luck + AteEffect(FoodEffect.Luck);
                if (HasCombo(0)) l += 10f;
                if (IsLucky) l += B.fountainLuck;
                if (Dish(1)) l += 5f;            // 해장국
                if (Dish(3)) l += 15f;           // 골든벨
                return (int)Math.Max(0f, Math.Min(100f, l));
            }
        }

        /// <summary>오늘 쓰러지는 시각 (순대 · 든든 세트로 늦어짐)</summary>
        public int PassOutAt
        {
            get { return B.passOutMinute + (int)AteEffect(FoodEffect.LateNight) + (HasCombo(4) ? 60 : 0) + (Dish(0) ? 60 : 0); }
        }

        /// <summary>낚시 한 번에 흐르는 시간 (어묵꼬치면 절반)</summary>
        public int FishingMinutesToday
        {
            get { float k = AteEffect(FoodEffect.FishBoost); return Math.Max(1, (int)(B.fishingMinutes * (k > 0f ? k : 1f))); }
        }

        /// <summary>물고기 판매가 배율 (어묵 커피 조합)</summary>
        public float FishPriceMul { get { return HasCombo(2) ? 1.3f : 1f; } }

        /// <summary>소매치기 · 문따기 추가 성공률 (%): 라면 + 행운의 절반</summary>
        public int SkillBonus { get { return (int)AteEffect(FoodEffect.Pickpocket) + LuckToday / 2; } }

        /// <summary>오늘 주점에서 공짜로 받을 수 있는 힌트 수 (튀김 모둠 · 떡튀 세트)</summary>
        public int FreeHintsToday { get { return (int)AteEffect(FoodEffect.Gossip) + (HasCombo(3) ? 1 : 0) + (Dish(2) ? 1 : 0) + (Dish(3) ? 2 : 0); } }
    }
}
