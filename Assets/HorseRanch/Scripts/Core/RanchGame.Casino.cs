using System;
using System.Collections.Generic;

namespace HorseRanch
{
    /// <summary>
    /// 지하 도박장 추가 게임: 블랙잭 · 야바위(컵 돌리기) · 달팽이 경주.
    /// 결과는 여기서 먼저 정하고, CasinoView는 그 결과대로 움직이는 연출만 한다.
    /// </summary>
    public sealed partial class RanchGame
    {
        /// <summary>지하 도박장 게임 이름 (Interactable param 순서와 같음)</summary>
        public static readonly string[] CasinoGames = { "주사위 홀짝", "하이로우", "룰렛", "블랙잭", "야바위", "달팽이 경주", "복권 긁기" };

        /// <summary>카드 이름 (1 = A, 11 J, 12 Q, 13 K)</summary>
        public static string CardName(int c) { return c == 1 ? "A" : c == 11 ? "J" : c == 12 ? "Q" : c == 13 ? "K" : c.ToString(); }

        /// <summary>주사위 같은 눈: 두 주사위가 같으면 diceDoublePay배</summary>
        public int PlayDiceDouble(int bet, out int d1, out int d2)
        {
            d1 = d2 = 0;
            if (!TakeBet(bet)) return -1;
            d1 = 1 + rng.Next(6); d2 = 1 + rng.Next(6);
            if (d1 != d2 && LuckySave()) { d1 = 1 + rng.Next(6); d2 = 1 + rng.Next(6); }
            return PayBet(bet, d1 == d2 ? (int)(bet * B.diceDoublePay) : 0, "주사위 같은 눈");
        }

        // =====================================================================
        // 복권 긁기: 3 x 3칸에 그림 9개. 같은 그림 3개면 그 그림 배수만큼
        // =====================================================================
        /// <summary>복권 그림 (scratchPay · scratchChance 순서와 같음). 마지막 둘은 꽝 전용</summary>
        public static readonly string[] ScratchSymbols = { "당근", "편자", "말", "트로피", "왕관", "돌멩이", "양말" };

        /// <summary>복권 한 장: cells = 9칸 그림 번호, prize = 당첨 그림 (-1 꽝)</summary>
        public int BuyScratch(int bet, int[] cells, out int prize)
        {
            prize = -1;
            if (cells == null || cells.Length < 9) return -1;
            if (!TakeBet(bet)) return -1;
            var chance = B.scratchChance; var pays = B.scratchPay;
            int kinds = Math.Min(chance.Length, pays.Length);
            double roll = rng.NextDouble();
            for (int i = kinds - 1; i >= 0; i--) { roll -= chance[i]; if (roll < 0) { prize = i; break; } }   // 큰 상부터 판정
            if (prize < 0 && LuckySave()) { roll = rng.NextDouble(); for (int i = kinds - 1; i >= 0; i--) { roll -= chance[i]; if (roll < 0) { prize = i; break; } } }
            // 칸 채우기: 당첨 그림은 딱 3개, 나머지 그림은 최대 2개씩 (다른 줄이 맞는 일 없음)
            var count = new int[ScratchSymbols.Length];
            int filled = 0;
            if (prize >= 0) { for (int k = 0; k < 3; k++) cells[filled++] = prize; count[prize] = 3; }
            while (filled < 9)
            {
                int s = rng.Next(ScratchSymbols.Length);
                if (s == prize || count[s] >= 2) continue;
                count[s]++;
                cells[filled++] = s;
            }
            for (int i = 8; i > 0; i--) { int j = rng.Next(i + 1); int t = cells[i]; cells[i] = cells[j]; cells[j] = t; }   // 섞기
            int pay = prize >= 0 ? (int)(bet * pays[prize]) : 0;
            return PayBet(bet, pay, "복권 긁기");
        }

        // =====================================================================
        // 블랙잭
        // =====================================================================
        public class BlackjackHand
        {
            public readonly List<int> player = new List<int>(), dealer = new List<int>();
            public int bet;
            public bool active;      // 아직 플레이어 차례
            public bool doubled;
            public int payout = -1;  // 끝난 뒤 받은 돈 (-1 = 진행 중)
            public string result;    // 끝난 뒤 결과 문장
        }

        /// <summary>지금 판 (없으면 null). 세이브에는 남기지 않는다</summary>
        public BlackjackHand Blackjack { get; private set; }

        static int CardPoint(int c) { return c == 1 ? 11 : c >= 10 ? 10 : c; }

        /// <summary>손패 점수 (A는 11, 넘치면 1로)</summary>
        public static int HandTotal(List<int> cards)
        {
            int t = 0, aces = 0;
            for (int i = 0; i < cards.Count; i++) { t += CardPoint(cards[i]); if (cards[i] == 1) aces++; }
            while (t > 21 && aces > 0) { t -= 10; aces--; }
            return t;
        }

        static bool Natural(List<int> cards) { return cards.Count == 2 && HandTotal(cards) == 21; }

        int DrawCard() { return 1 + rng.Next(13); }

        /// <summary>판돈을 걸고 두 장씩 나눈다. 처음 두 장이 21이면 바로 정산</summary>
        public bool BlackjackDeal(int bet)
        {
            if (Blackjack != null && Blackjack.active) return false;
            if (!TakeBet(bet)) return false;
            var h = new BlackjackHand { bet = bet, active = true };
            h.player.Add(DrawCard()); h.dealer.Add(DrawCard());
            h.player.Add(DrawCard()); h.dealer.Add(DrawCard());
            Blackjack = h;
            if (Natural(h.player) || Natural(h.dealer)) BlackjackSettle();
            else RaiseChanged();
            return true;
        }

        /// <summary>한 장 더. 21을 넘으면 바로 짐</summary>
        public void BlackjackHit()
        {
            var h = Blackjack;
            if (h == null || !h.active) return;
            h.player.Add(DrawCard());
            if (HandTotal(h.player) >= 21) BlackjackSettle();
            else RaiseChanged();
        }

        public bool CanDouble { get { var h = Blackjack; return h != null && h.active && h.player.Count == 2 && State.gold >= h.bet; } }

        /// <summary>판돈을 두 배로 올리고 딱 한 장만 더 받은 뒤 멈춤</summary>
        public void BlackjackDouble()
        {
            if (!CanDouble) return;
            var h = Blackjack;
            State.gold -= h.bet;
            h.bet *= 2;
            h.doubled = true;
            h.player.Add(DrawCard());
            BlackjackSettle();
        }

        public void BlackjackStand()
        {
            if (Blackjack != null && Blackjack.active) BlackjackSettle();
        }

        /// <summary>딜러가 기준 점수까지 받고 정산</summary>
        void BlackjackSettle()
        {
            var h = Blackjack;
            h.active = false;
            int me = HandTotal(h.player);
            bool myNatural = Natural(h.player) && !h.doubled, dealerNatural = Natural(h.dealer);
            if (me <= 21 && !myNatural)
                while (HandTotal(h.dealer) < B.blackjackDealerStand) h.dealer.Add(DrawCard());
            int dealer = HandTotal(h.dealer);
            int pay;
            if (me > 21) { pay = 0; h.result = "버스트! " + me + "점으로 21을 넘었다."; }
            else if (myNatural && !dealerNatural) { pay = (int)(h.bet * B.blackjackNatural); h.result = "블랙잭! 처음 두 장으로 21."; }
            else if (dealerNatural && !myNatural) { pay = 0; h.result = "딜러 블랙잭…"; }
            else if (dealer > 21) { pay = (int)(h.bet * B.blackjackWin); h.result = "딜러 버스트! (" + dealer + "점)"; }
            else if (me > dealer) { pay = (int)(h.bet * B.blackjackWin); h.result = me + " 대 " + dealer + ", 승리!"; }
            else if (me == dealer) { pay = h.bet; h.result = me + " 대 " + dealer + ", 비김 (판돈 돌려받음)"; }
            else { pay = 0; h.result = me + " 대 " + dealer + ", 딜러 승."; }
            h.payout = pay;
            PayBet(h.bet, pay, "블랙잭");
        }

        // =====================================================================
        // 야바위 (컵 돌리기): 공이 든 컵 하나 + 빈 컵 둘. 딜러가 섞은 뒤 맞히기
        // =====================================================================
        public class ShellRound
        {
            public int bet, start, ball;
            public int[] swapA, swapB;   // i번째로 자리를 바꾸는 두 위치 (0 왼쪽, 1 가운데, 2 오른쪽)
            public bool active;          // 섞기가 끝나고 고르기를 기다림
        }

        public ShellRound Shell { get; private set; }

        /// <summary>판돈 단계별 섞는 횟수 (높을수록 많고 빠름)</summary>
        public int ShellSwapCount(int betIndex) { return B.shellSwaps + Math.Max(0, betIndex) * 3; }

        /// <summary>판돈을 걸고 섞는 순서를 정한다. 공의 마지막 자리는 섞는 순서를 그대로 따라간 결과</summary>
        public ShellRound ShellStart(int bet, int betIndex)
        {
            if (Shell != null && Shell.active) return null;
            if (!TakeBet(bet)) return null;
            int n = ShellSwapCount(betIndex);
            var r = new ShellRound { bet = bet, start = rng.Next(3), swapA = new int[n], swapB = new int[n], active = true };
            int ball = r.start;
            for (int i = 0; i < n; i++)
            {
                int a = rng.Next(3), b = (a + 1 + rng.Next(2)) % 3;
                r.swapA[i] = a; r.swapB[i] = b;
                if (ball == a) ball = b; else if (ball == b) ball = a;
            }
            r.ball = ball;
            Shell = r;
            RaiseChanged();
            return r;
        }

        /// <summary>컵 고르기 (0~2, 그 밖의 값 = 포기). 받은 돈</summary>
        public int ShellPick(int slot)
        {
            var r = Shell;
            if (r == null || !r.active) return -1;
            r.active = false;
            int pay = slot == r.ball ? (int)(r.bet * B.shellPay) : 0;
            return PayBet(r.bet, pay, "야바위");
        }

        // =====================================================================
        // 달팽이 경주: 5마리. 날마다 컨디션 순위가 바뀌고 배당은 우승 확률에 맞춤
        // =====================================================================
        public static readonly string[] SnailNames = { "번개 껍데기", "끈적이", "느림보 대장", "초록 화살", "점액 왕자" };

        /// <summary>오늘 i번 달팽이의 우승 확률</summary>
        public float SnailChance(int i)
        {
            var c = B.snailChance;
            if (c == null || c.Length == 0) return 0.2f;
            int rank = (i + State.day * 2) % SnailNames.Length;   // 날마다 순위가 돌아감
            return rank < c.Length ? c[rank] : c[c.Length - 1];
        }

        /// <summary>오늘 i번 달팽이 배당 (판돈의 몇 배, 소수 한 자리)</summary>
        public float SnailOdds(int i)
        {
            float p = Math.Max(0.01f, SnailChance(i));
            return (float)Math.Round(B.snailReturn / p, 1);
        }

        /// <summary>pick번 달팽이에 건다. winner = 1등. 받은 돈</summary>
        public int PlaySnail(int bet, int pick, out int winner)
        {
            winner = -1;
            if (pick < 0 || pick >= SnailNames.Length) return -1;
            if (!TakeBet(bet)) return -1;
            double total = 0;
            for (int i = 0; i < SnailNames.Length; i++) total += SnailChance(i);
            double roll = rng.NextDouble() * total;
            winner = SnailNames.Length - 1;
            for (int i = 0; i < SnailNames.Length; i++) { roll -= SnailChance(i); if (roll < 0) { winner = i; break; } }
            if (winner != pick && LuckySave())
            {
                roll = rng.NextDouble() * total; winner = SnailNames.Length - 1;
                for (int i = 0; i < SnailNames.Length; i++) { roll -= SnailChance(i); if (roll < 0) { winner = i; break; } }
            }
            int pay = winner == pick ? (int)(bet * SnailOdds(pick)) : 0;
            return PayBet(bet, pay, "달팽이 경주");
        }
    }
}
