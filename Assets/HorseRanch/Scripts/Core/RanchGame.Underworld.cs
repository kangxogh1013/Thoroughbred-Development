using System;
using System.Collections.Generic;

namespace HorseRanch
{
    /// <summary>
    /// 마을의 어두운 면: 수상한 사람(도둑), 화가 집 지하 암시장(불법약 · 강제 능력 혈청 · 지하 도박 3종), 전설의 괴도의 비밀 기술.
    /// 불법약과 혈청은 일정 확률로 말이 죽는다.
    /// </summary>
    public sealed partial class RanchGame
    {
        // =====================================================================
        // 암시장 물건
        // =====================================================================
        public class BlackItem
        {
            public string name, desc;
            public int price;
            public bool raceOnly;    // true = 다음 경주만 (불법약), false = 영구 능력 상승 (혈청)
            public int stat;         // -1 = 모든 능력
            public float amount;     // 불법약: 배율 (1.25 = 25% 상승), 혈청: 더하는 값
            public int deathPct;     // 맞는 순간 말이 죽을 확률 (%)
        }

        public static readonly BlackItem[] BlackItems =
        {
            new BlackItem { name = "번개 주사", desc = "다음 경주 속도 25% 상승", price = 3000, raceOnly = true, stat = (int)StatType.Speed, amount = 1.25f, deathPct = 6 },
            new BlackItem { name = "광기의 각성제", desc = "다음 경주 모든 능력 18% 상승", price = 5000, raceOnly = true, stat = -1, amount = 1.18f, deathPct = 12 },
            new BlackItem { name = "무통 패치", desc = "다음 경주 근성 · 지구력 30% 상승", price = 4000, raceOnly = true, stat = -2, amount = 1.3f, deathPct = 10 },
            new BlackItem { name = "속도 혈청", desc = "속도 영구 +3", price = 8000, raceOnly = false, stat = (int)StatType.Speed, amount = 3f, deathPct = 8 },
            new BlackItem { name = "지구력 혈청", desc = "지구력 영구 +3", price = 8000, raceOnly = false, stat = (int)StatType.Stamina, amount = 3f, deathPct = 8 },
            new BlackItem { name = "근성 혈청", desc = "근성 영구 +3", price = 7000, raceOnly = false, stat = (int)StatType.Grit, amount = 3f, deathPct = 8 },
            new BlackItem { name = "만능 혈청", desc = "모든 능력 영구 +2", price = 20000, raceOnly = false, stat = -1, amount = 2f, deathPct = 18 },
            new BlackItem { name = "금단의 영약", desc = "모든 능력 영구 +5", price = 45000, raceOnly = false, stat = -1, amount = 5f, deathPct = 35 },
            new BlackItem { name = "냉정의 안약", desc = "다음 경주 지능 30% 상승", price = 3500, raceOnly = true, stat = (int)StatType.Wisdom, amount = 1.3f, deathPct = 5 },
            new BlackItem { name = "반사 신경 주사", desc = "다음 경주 반응속도 30% 상승", price = 3500, raceOnly = true, stat = (int)StatType.Agility, amount = 1.3f, deathPct = 7 },
            new BlackItem { name = "반응 혈청", desc = "반응속도 영구 +3", price = 8000, raceOnly = false, stat = (int)StatType.Agility, amount = 3f, deathPct = 8 },
            new BlackItem { name = "지능 혈청", desc = "지능 영구 +3", price = 8000, raceOnly = false, stat = (int)StatType.Wisdom, amount = 3f, deathPct = 8 },
        };

        /// <summary>암시장 가게: 가게 하나당 물건 2개 (이름, 물건 번호 둘)</summary>
        public static readonly string[] BlackStallNames = { "번개 약방", "각성제 노점", "통증 연구소", "혈청 상회", "두뇌 혈청방", "금단의 진열장" };
        public static readonly int[,] BlackStallItems = { { 0, 9 }, { 1, 8 }, { 2, 5 }, { 3, 4 }, { 10, 11 }, { 6, 7 } };
        public static int BlackStallCount { get { return BlackStallNames.Length; } }

        /// <summary>숨겨진 문 (괴도의 미로): 지하 도박에서 이만큼 따거나 잃으면 보임</summary>
        public bool HiddenDoorOpen { get { return State.blackWon >= B.hiddenDoorWin || State.blackLost >= B.hiddenDoorLoss; } }

        /// <summary>행운이 도박을 돕는다: 지면 행운 비율만큼 한 번 더 굴릴 기회</summary>
        bool LuckySave() { return rng.Next(1000) < LuckToday * B.luckGambleFactor * 10f; }

        /// <summary>암시장 물건을 사서 말에게 바로 쓴다. 죽으면 false + died. 결과 문장 반환</summary>
        public string UseBlackItem(int itemIndex, int horseId, out bool died)
        {
            died = false;
            if (itemIndex < 0 || itemIndex >= BlackItems.Length) return null;
            var it = BlackItems[itemIndex];
            var h = FindHorse(horseId);
            if (h == null) return null;
            if (State.gold < it.price) { RaiseToast("골드가 부족합니다"); return null; }
            if (h.IsTraining) { RaiseToast("훈련 중인 말에게는 쓸 수 없습니다"); return null; }
            State.gold -= it.price;
            int roll = rng.Next(100);
            if (roll < it.deathPct)
            {
                died = true;
                string n = h.name;
                Kill(h, "암시장 약물 '" + it.name + "'을(를) 맞고 쓰러져 다시 일어나지 못했다.");
                RaiseChanged();
                return "「" + n + "」이(가) " + it.name + "을(를) 맞자마자 비틀거리더니… 쓰러져 다시 일어나지 못했다.";
            }
            if (it.raceOnly) { h.dope = it.amount; h.dopeStat = it.stat; }
            else
                for (int s = 0; s < RanchConst.StatCount; s++)
                    if (it.stat < 0 || it.stat == s) h.stats[s] = Math.Min(B.statCap, h.stats[s] + it.amount);
            AddLog("「" + h.name + "」에게 암시장 '" + it.name + "' 사용 (" + it.desc + ")");
            CheckMaster();
            RaiseChanged();
            return "「" + h.name + "」의 눈빛이 번뜩인다. " + it.desc + (it.raceOnly ? " (다음 경주까지)" : "") + ".";
        }

        /// <summary>경주 시뮬레이션용: 약 기운 반영 (WithWeather 뒤에 호출, 원본은 그대로)</summary>
        List<HorseData> WithDope(List<HorseData> run)
        {
            for (int i = 0; i < run.Count; i++)
            {
                var o = run[i];
                if (o.dope <= 0f || o.id <= 0) continue;
                var h = new HorseData { id = o.id, name = o.name, coat = o.coat, male = o.male, condition = o.condition, fatigue = o.fatigue, injury = o.injury };
                for (int s = 0; s < RanchConst.StatCount; s++)
                {
                    bool hit = o.dopeStat == -1 || o.dopeStat == s || (o.dopeStat == -2 && (s == (int)StatType.Grit || s == (int)StatType.Stamina));
                    h.stats[s] = o.stats[s] * (hit ? o.dope : 1f);
                }
                run[i] = h;
            }
            return run;
        }

        // =====================================================================
        // 지하 도박 3종 (판돈 고르고 한 판씩)
        // =====================================================================
        /// <summary>주사위 홀짝: 주사위 2개 합이 홀/짝. 맞히면 1.9배</summary>
        public int PlayDice(int bet, bool odd, out int d1, out int d2)
        {
            d1 = d2 = 0;
            if (!TakeBet(bet)) return -1;
            d1 = 1 + rng.Next(6); d2 = 1 + rng.Next(6);
            bool win = ((d1 + d2) % 2 == 1) == odd;
            if (!win && LuckySave()) { d1 = 1 + rng.Next(6); d2 = 1 + rng.Next(6); win = ((d1 + d2) % 2 == 1) == odd; }
            return PayBet(bet, win ? (int)(bet * 1.9f) : 0, "주사위 홀짝");
        }

        /// <summary>하이로우: 보여 준 카드(1~13)보다 다음 카드가 높을지 낮을지. 맞힐 확률이 낮을수록 배당이 큼 (같으면 짐)</summary>
        public int HighLowCard() { return 1 + rng.Next(13); }

        public static float HighLowOdds(int shown, bool high)
        {
            int ways = high ? 13 - shown : shown - 1;
            if (ways <= 0) return 0f;
            return 0.92f * 13f / ways;   // 집이 8% 가져감
        }

        public int PlayHighLow(int bet, int shown, bool high, out int next)
        {
            next = 0;
            float odds = HighLowOdds(shown, high);
            if (odds <= 0f) return -1;
            if (!TakeBet(bet)) return -1;
            next = 1 + rng.Next(13);
            bool win = high ? next > shown : next < shown;
            if (!win && LuckySave()) { next = 1 + rng.Next(13); win = high ? next > shown : next < shown; }
            return PayBet(bet, win ? (int)(bet * odds) : 0, "하이로우");
        }

        /// <summary>룰렛 (0~12): 0은 초록, 홀수 빨강, 짝수 검정. 빨강 · 검정 2배, 초록 12배</summary>
        public int PlayRoulette(int bet, int pick, out int number)
        {
            number = -1;
            if (!TakeBet(bet)) return -1;
            number = rng.Next(13);
            int color = number == 0 ? 2 : number % 2 == 1 ? 0 : 1;   // 0 빨강, 1 검정, 2 초록
            if (color != pick && LuckySave()) { number = rng.Next(13); color = number == 0 ? 2 : number % 2 == 1 ? 0 : 1; }
            int pay = color != pick ? 0 : pick == 2 ? bet * 12 : bet * 2;
            return PayBet(bet, pay, "룰렛");
        }

        bool TakeBet(int bet)
        {
            if (bet <= 0 || State.gold < bet) { RaiseToast("판돈이 부족합니다"); return false; }
            State.gold -= bet;
            return true;
        }

        int PayBet(int bet, int pay, string game)
        {
            State.gold += pay;
            if (pay > bet) State.blackWins++; else if (pay < bet) State.blackLosses++;   // 비기면 (판돈 그대로 돌려받음) 승패 없음
            if (pay > bet) State.blackWon += pay - bet; else State.blackLost += bet - pay;   // 누적 딴 돈 · 잃은 돈 (숨겨진 문 · 업적)
            OnGambleSettled(game, bet, pay);
            if (pay >= bet * 5) AddLog("지하 도박장 " + game + " 대박! " + Gold(pay));
            RaiseChanged();
            CheckBankrupt();
            return pay;
        }

        // =====================================================================
        // 수상한 사람: 도둑
        // =====================================================================
        /// <summary>오늘 마을에 도둑이 돌아다니는지 (3일차부터, 일이 끝나면 사라짐)</summary>
        public bool ThiefAbroad
        {
            get
            {
                if (State.day < 3 || State.thiefDoneDay == State.day) return false;
                return State.thiefStolen > 0 || new Random(State.day * 4567 + 11).Next(100) < B.thiefChance;
            }
        }

        public bool ThiefFleeing { get { return State.thiefStolen > 0; } }

        /// <summary>도둑이 지갑을 턴다: 소지금 10~50%. 훔친 금액</summary>
        public int ThiefSteal()
        {
            if (State.gold < 100 || ThiefFleeing) return 0;
            int pct = B.thiefMinPct + rng.Next(Math.Max(1, B.thiefMaxPct - B.thiefMinPct + 1));
            int amount = State.gold * pct / 100;
            State.gold -= amount;
            State.thiefStolen = amount;
            AddLog("수상한 사람에게 지갑을 털렸다! " + Gold(amount) + " (" + pct + "%)");
            RaiseChanged();
            return amount;
        }

        /// <summary>달아나던 도둑을 붙잡음: 훔친 돈 + 현상금. 받은 현상금</summary>
        public int CatchThief()
        {
            int stolen = State.thiefStolen;
            int bounty = Math.Max(500, (int)(Math.Max(stolen, 1000) * B.thiefBountyRate));
            State.gold += stolen + bounty;
            State.thiefStolen = 0;
            State.thiefDoneDay = State.day;
            State.thievesCaught++;
            MetHidden(4);
            AddLog("도둑을 붙잡았다! 되찾은 돈 " + Gold(stolen) + " + 현상금 " + Gold(bounty));
            RaiseChanged();
            return bounty;
        }

        /// <summary>훔치기 전에 미리 붙잡음 (현상금만)</summary>
        public int CatchThiefEarly()
        {
            int bounty = 500 + State.day * 20;
            State.gold += bounty;
            State.thiefDoneDay = State.day;
            State.thievesCaught++;
            MetHidden(4);
            AddLog("수상한 사람의 정체를 밝혀 경비대에 넘겼다. 현상금 " + Gold(bounty));
            RaiseChanged();
            return bounty;
        }

        public void ThiefEscaped()
        {
            if (State.thiefStolen > 0) AddLog("도둑을 놓쳤다. " + Gold(State.thiefStolen) + "은 영영 돌아오지 않는다.");
            State.thiefStolen = 0;
            State.thiefDoneDay = State.day;
            RaiseChanged();
        }

        // =====================================================================
        // 전설의 괴도: 비밀 기술
        // =====================================================================
        public bool LearnSkill(bool pickpocket)
        {
            int fee = pickpocket ? B.pickpocketFee : B.lockpickFee;
            if ((pickpocket && State.skillPickpocket) || (!pickpocket && State.skillLockpick)) return false;
            if (State.gold < fee) { RaiseToast("수강료가 부족합니다"); return false; }
            State.gold -= fee;
            if (pickpocket) State.skillPickpocket = true; else State.skillLockpick = true;
            AddLog("전설의 괴도에게 '" + (pickpocket ? "소매치기" : "문따기") + "' 기술을 배웠다.");
            RaiseChanged();
            return true;
        }

        /// <summary>소매치기: 성공하면 슬쩍한 돈(+), 들키면 벌금(-)</summary>
        public int Pickpocket(string target)
        {
            if (!State.skillPickpocket) return 0;
            if (rng.Next(100) < Math.Min(98, B.pickpocketChance + SkillBonus))   // 라면 · 행운이 성공률을 올림
            {
                int got = 50 + rng.Next(351);
                State.gold += got;
                State.pickCount++;
                CheckActivityFeats();
                AddLog(target + "의 주머니에서 " + Gold(got) + "을 슬쩍했다.");
                RaiseChanged();
                return got;
            }
            int fine = Math.Min(State.gold, B.pickpocketFine);
            State.gold -= fine;
            AddLog(target + "에게 소매치기를 들켜 벌금 " + Gold(fine) + "을 냈다.");
            RaiseChanged();
            return -fine;
        }

        public bool TryLockpick() { return TryLockpick(false); }

        public void FindBlackMarket()
        {
            if (State.blackMarketFound) return;
            State.blackMarketFound = true;
            AddLog("화가의 집 책상 밑에서 지하로 내려가는 계단을 찾았다.");
            RaiseChanged();
        }
    }
}
