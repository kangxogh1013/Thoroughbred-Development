using System;
using System.Collections.Generic;

namespace HorseRanch
{
    /// <summary>
    /// 은행 대출과 주점 경주 힌트.
    /// 대출: 말이 많을수록 한도가 커지고, 하루 이자가 붙으며, 기한을 넘기면 아침마다 소지금에서 강제 회수.
    /// 주점: 손님들은 공짜로 흐릿한 힌트, 테이블 메뉴를 사면 더 강한 힌트 (모두 오늘 실제 결과 기준으로 사실).
    /// </summary>
    public sealed partial class RanchGame
    {
        // =====================================================================
        // 대출
        // =====================================================================
        public int LoanCap { get { return Math.Min(B.loanMax, B.loanBase + B.loanPerHorse * State.horses.Count); } }
        public int LoanAvailable { get { return Math.Max(0, LoanCap - State.loan); } }
        public int LoanDaysLeft { get { return State.loan > 0 ? State.loanDueDay - State.day : 0; } }

        public bool TakeLoan(int amount)
        {
            amount = Math.Min(amount, LoanAvailable);
            if (amount <= 0) { RaiseToast("더 빌릴 수 있는 한도가 없습니다"); return false; }
            if (State.loan <= 0) State.loanDueDay = State.day + B.loanDays;
            State.loan += amount;
            State.gold += amount;
            AddLog("은행에서 " + Gold(amount) + " 대출 (잔액 " + Gold(State.loan) + ", " + LoanDaysLeft + "일 안에 상환)");
            RaiseChanged();
            return true;
        }

        public int RepayLoan(int amount)
        {
            amount = Math.Min(amount, Math.Min(State.gold, State.loan));
            if (amount <= 0) { RaiseToast(State.loan <= 0 ? "갚을 대출이 없습니다" : "골드가 부족합니다"); return 0; }
            State.gold -= amount;
            State.loan -= amount;
            if (State.loan <= 0) { State.loan = 0; State.loanDueDay = 0; AddLog("대출을 모두 갚았다."); RaiseToast("대출 상환 완료!"); }
            RaiseChanged();
            return amount;
        }

        /// <summary>아침 정산 (NextDay): 이자 붙이기, 기한이 지났으면 강제 회수</summary>
        void ChargeLoan()
        {
            if (State.loan <= 0) return;
            int interest = (int)Math.Ceiling(State.loan * B.loanDailyRate);
            State.loan += interest;
            if (State.day <= State.loanDueDay) return;
            int take = Math.Min(State.loan, (int)(State.gold * B.loanSeizeRatio));
            if (take <= 0) { Notice("대출 연체", "대출 상환 기한이 지났습니다. 남은 대출 " + Gold(State.loan) + "\n돈이 생기면 은행이 바로 가져갑니다."); return; }
            State.gold -= take;
            State.loan -= take;
            if (State.loan <= 0) { State.loan = 0; State.loanDueDay = 0; }
            AddLog("대출 연체: 은행이 " + Gold(take) + "을 강제로 회수했다. 남은 대출 " + Gold(State.loan));
            Notice("대출 연체", "기한이 지나 은행이 소지금에서 " + Gold(take) + "을 회수했습니다.\n남은 대출 " + Gold(State.loan));
        }

        // =====================================================================
        // 주점 힌트
        // =====================================================================
        /// <summary>오늘 이 경주의 실제 도착 순서 (마번, 1등부터)</summary>
        public List<int> PredictOrder(int raceIndex)
        {
            var rs = Race(raceIndex);
            var me = FindHorse(rs.entryId);
            var run = new List<HorseData>(Runners(raceIndex));
            var res = SimulateSeeded(run, Data.races[raceIndex].distance, me != null ? rs.playerSlot : -1, me, rs.raceSeed, false);
            return Finishers(res);
        }

        string RunnerLabel(int raceIndex, int number)
        {
            var run = Runners(raceIndex);
            return number + "번 " + (number >= 1 && number <= run.Count ? run[number - 1].name : "?");
        }

        /// <summary>아직 안 끝난 경주 (start부터 돌아가며 찾음, 없으면 -1)</summary>
        int OpenRace(int start)
        {
            int n = Data.races.Length;
            for (int k = 0; k < n; k++) { int r = (start + k) % n; if (!Race(r).done) return r; }
            return -1;
        }

        /// <summary>주점 손님 i의 공짜 힌트 (하루 동안 같은 말). 흐릿하지만 사실</summary>
        public string PatronHint(int patron)
        {
            int r = OpenRace(patron + State.day);
            if (r < 0) return "오늘 경주는 다 끝났잖아. 내일 다시 와, 그때 들은 얘기 해 줄게.";
            var fin = PredictOrder(r);
            if (fin.Count < 3) return "글쎄, 오늘은 들은 게 없네.";
            var rnd = new Random(State.day * 977 + patron * 131 + r * 7);
            string race = Data.races[r].displayName;
            switch ((patron + State.day) % 4)
            {
                case 0: return "마방 청소하다 봤는데, " + race + " " + RunnerLabel(r, fin[rnd.Next(3)]) + " 컨디션이 장난 아니더라. 3등 안엔 들 거야.";
                case 1: return race + " 1등은 " + (fin[0] % 2 == 1 ? "홀수" : "짝수") + " 번호라던데. 기수들이 그러더라고.";
                case 2: return race + " " + RunnerLabel(r, fin[Math.Min(fin.Count - 1, 5 + rnd.Next(3))]) + "은 오늘 영 아니야. 뒤에서 놀 거야.";
                default:
                    int other;
                    do other = 1 + rnd.Next(RanchConst.RunnerCount); while (other == fin[1]);
                    int a = rnd.Next(2) == 0 ? fin[1] : other, b = a == fin[1] ? other : fin[1];
                    return race + " 2등은 " + a + "번 아니면 " + b + "번이야. 둘 중 하나는 확실해.";
            }
        }

        // ===== 주점 주인: 음식 · 골든벨 (힌트는 테이블에서) =====
        /// <summary>주인 메뉴: 이름, 가격, 효과 설명. 마지막은 골든벨 (손님 전원에게 한턱)</summary>
        public static readonly string[] TavernDishes = { "국밥", "해장국", "식혜", "골든벨" };
        public static readonly int[] TavernDishPrices = { 3000, 2000, 1000, 15000 };
        public static readonly string[] TavernDishDesc =
        {
            "든든해서 오늘 1시간 더 버팀",
            "속이 풀려 오늘 행운 +5",
            "달달해서 테이블 힌트 1번 공짜",
            "손님 전원 한턱! 오늘 행운 +15, 테이블 힌트 2번 공짜, 손님 이야기 한꺼번에",
        };

        public bool Dish(int i) { return (State.tavernDishMask & (1 << i)) != 0; }

        /// <summary>주인에게 음식 · 골든벨 주문 (하루 종류마다 한 번). 성공 여부</summary>
        public bool BuyTavernDish(int i)
        {
            if (i < 0 || i >= TavernDishes.Length) return false;
            if (Dish(i)) { RaiseToast("오늘은 이미 먹었습니다"); return false; }
            int price = TavernDishPrices[i];
            if (State.gold < price) { RaiseToast("골드가 부족합니다"); return false; }
            State.gold -= price;
            State.tavernDishMask |= 1 << i;
            AddLog("주점에서 " + TavernDishes[i] + " (" + Gold(price) + ") - " + TavernDishDesc[i]);
            RaiseChanged();
            return true;
        }

        public static readonly string[] TavernMenu = { "막걸리", "파전", "통닭" };

        public int TavernPrice(int menu)
        {
            var p = B.tavernPrices;
            return p != null && menu >= 0 && menu < p.Length ? p[menu] : 0;
        }

        /// <summary>오늘 남은 공짜 메뉴 (튀김 모둠 · 떡튀 세트)</summary>
        public int TavernFreeLeft { get { return Math.Max(0, FreeHintsToday - State.tavernBought); } }

        /// <summary>주점 메뉴를 사서 테이블 손님에게 듣는 힌트. 비쌀수록 강함. null = 못 삼</summary>
        public string BuyTavernHint(int menu)
        {
            int r = OpenRace(State.tavernBought);
            if (r < 0) { RaiseToast("오늘 경주는 모두 끝났습니다"); return null; }
            bool free = TavernFreeLeft > 0;
            int price = free ? 0 : TavernPrice(menu);
            if (State.gold < price) { RaiseToast("골드가 부족합니다"); return null; }
            State.gold -= price;
            State.tavernBought++;
            var fin = PredictOrder(r);
            string race = Data.races[r].displayName;
            var rnd = new Random(State.day * 313 + State.tavernBought * 17 + menu);
            string hint;
            if (menu <= 0)
            {
                int other;
                do other = 1 + rnd.Next(RanchConst.RunnerCount); while (other == fin[0]);
                int a = rnd.Next(2) == 0 ? fin[0] : other, b = a == fin[0] ? other : fin[0];
                hint = "(막걸리를 들이켜며) " + race + " 1등은 " + a + "번 아니면 " + b + "번이야. 내가 장담해.";
            }
            else if (menu == 1)
                hint = "(파전을 뜯으며) " + race + " 1, 2등은 " + RunnerLabel(r, Math.Min(fin[0], fin[1])) + "이랑 " + RunnerLabel(r, Math.Max(fin[0], fin[1])) + "이야. 순서는 나도 몰라.";
            else
                hint = "(통닭 다리를 들고 목소리를 낮춰) " + race + " 도착 순서 말이야… 1등 " + RunnerLabel(r, fin[0]) + ", 2등 " + RunnerLabel(r, fin[1]) + ", 3등 " + RunnerLabel(r, fin[2]) + ". 이건 진짜야.";
            AddLog("주점에서 " + TavernMenu[Math.Max(0, Math.Min(2, menu))] + (free ? " (공짜)" : "") + "을 사고 " + race + " 힌트를 들었다.");
            RaiseChanged();
            return hint;
        }
    }
}
