using System;

namespace HorseRanch
{
    /// <summary>
    /// 감옥 · 털기 · 숨은 업적.
    /// 감옥: 암시장 단속이나 은행 · 도박장 털기 실패로 들어온다. 보석금 / 작업 / 탈옥으로 나간다.
    /// 털기: 문따기로 남의 집에 들어가면 약간의 돈, 은행 · 도박장은 어렵고 실패하면 바로 감옥.
    /// </summary>
    public sealed partial class RanchGame
    {
        // =====================================================================
        // 감옥
        // =====================================================================
        public bool InJail { get { return State.jailed; } }

        /// <summary>감옥에 갇힘 (이유는 기록용)</summary>
        public void SendToJail(string why)
        {
            State.jailed = true;
            State.jailCount++;
            State.jailBail = Math.Max(B.jailBailMin, (int)(State.gold * B.jailBailRatio));
            State.jailWorkLeft = B.jailWork;
            State.heistMask = 0;
            State.blackNights = 0;
            if (State.ridingId != 0) State.ridingId = 0;
            AddLog("경비대에 붙잡혀 감옥에 갇혔다. (" + why + ") 보석금 " + Gold(State.jailBail));
            RaiseChanged();
        }

        public bool PayBail()
        {
            if (!State.jailed) return false;
            if (State.gold < State.jailBail) { RaiseToast("보석금이 모자랍니다"); return false; }
            State.gold -= State.jailBail;
            AddLog("보석금 " + Gold(State.jailBail) + "을 내고 풀려났다.");
            Release();
            return true;
        }

        /// <summary>감옥 작업 한 번 (시간이 흐름). 다 하면 풀려남. 남은 횟수</summary>
        public int DoJailWork()
        {
            if (!State.jailed) return 0;
            State.clock = Math.Min(State.clock + B.jailWorkMinutes, PassOutAt - 1);
            State.jailWorkLeft = Math.Max(0, State.jailWorkLeft - 1);
            if (State.jailWorkLeft == 0) { AddLog("감옥 작업을 모두 마치고 풀려났다."); Release(); }
            else RaiseChanged();
            return State.jailWorkLeft;
        }

        /// <summary>탈옥하다 잡힘: 보석금이 오르고 작업도 하나 늘어남</summary>
        public void EscapeCaught()
        {
            State.jailBail = (int)(State.jailBail * B.jailCaughtBailMul);
            State.jailWorkLeft++;
            AddLog("탈옥하다 붙잡혔다. 보석금 " + Gold(State.jailBail) + ", 작업 " + State.jailWorkLeft + "번 남음");
            RaiseChanged();
        }

        /// <summary>들키지 않고 마을까지 빠져나감</summary>
        public void EscapeSucceeded()
        {
            if (!State.jailed) return;
            State.jailEscapes++;
            AddLog("감옥을 탈출했다!");
            Release();
            if (!IsAchieved(AchievementId.JailBreak)) Unlock(AchievementId.JailBreak, null);
            RaiseChanged();
        }

        void Release()
        {
            State.jailed = false;
            State.jailBail = 0;
            State.jailWorkLeft = 0;
            RaiseChanged();
        }

        // =====================================================================
        // 문따기 · 털기
        // =====================================================================
        /// <summary>문따기 성공률 (%): 은행 · 도박장은 훨씬 어렵다. 라면 · 행운이 더해짐</summary>
        public int LockpickChanceFor(bool heist)
        {
            int baseChance = heist ? B.heistChance : B.lockpickChance;
            return Math.Max(1, Math.Min(98, baseChance + (heist ? SkillBonus / 2 : SkillBonus)));
        }

        public bool TryLockpick(bool heist)
        {
            if (!State.skillLockpick) return false;
            bool ok = rng.Next(100) < LockpickChanceFor(heist);
            if (ok)
            {
                State.lockCount++;
                if (State.lockCount >= 15 && !IsAchieved(AchievementId.Lockpicker)) Unlock(AchievementId.Lockpicker, null);
            }
            else if (heist) State.heistMask = 0;
            return ok;
        }

        /// <summary>문을 따고 들어간 곳에서 돈 챙기기 (하루에 곳마다 한 번). 은행 · 도박장은 크게. 얻은 돈</summary>
        public int Burgle(string place)
        {
            if (State.burgled == null) State.burgled = new System.Collections.Generic.List<string>();
            if (State.burgled.Contains(place)) return 0;
            State.burgled.Add(place);
            bool bank = place == "은행", hall = place == "마권 도박장";
            int got = bank ? B.bankLootMin + rng.Next(B.bankLootMax - B.bankLootMin + 1)
                : hall ? B.hallLootMin + rng.Next(B.hallLootMax - B.hallLootMin + 1)
                : B.burgleMin + rng.Next(B.burgleMax - B.burgleMin + 1);
            State.gold += got;
            AddLog(place + "에 몰래 들어가 " + Gold(got) + "을 챙겼다.");
            if (bank) State.heistMask |= 1;
            if (hall) State.heistMask |= 2;
            if (State.heistMask == 3 && !IsAchieved(AchievementId.DoubleHeist)) Unlock(AchievementId.DoubleHeist, null);
            RaiseChanged();
            return got;
        }

        // =====================================================================
        // 숨은 사람 · 업적 확인
        // =====================================================================
        /// <summary>숨은 사람 만남 (1 도박 고수, 2 전설의 괴도, 4 도둑 잡기)</summary>
        public void MetHidden(int bit)
        {
            State.metHidden |= bit;
            if ((State.metHidden & 7) == 7 && !IsAchieved(AchievementId.HiddenPeople)) Unlock(AchievementId.HiddenPeople, null);
        }

        /// <summary>지하 도박 한 판 끝날 때마다 (PayBet에서 호출): 누적 딴 돈 · 잃은 돈 업적</summary>
        void OnGambleSettled(string game, int bet, int pay)
        {
            if (State.blackWon >= 100000 && !IsAchieved(AchievementId.UnderKing)) Unlock(AchievementId.UnderKing, null);
            if (State.blackLost >= 100000 && !IsAchieved(AchievementId.UnderLoser)) Unlock(AchievementId.UnderLoser, null);
        }

        /// <summary>낚시 · 야생마 · 소매치기 · 슬롯 업적 (해당 행동 뒤에 호출)</summary>
        void CheckActivityFeats()
        {
            if (State.fishCaught >= 30 && !IsAchieved(AchievementId.Angler)) Unlock(AchievementId.Angler, null);
            if (State.pickCount >= 20 && !IsAchieved(AchievementId.Pickpocket)) Unlock(AchievementId.Pickpocket, null);
        }
    }
}
