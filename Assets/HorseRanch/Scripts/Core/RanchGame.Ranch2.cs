using System;
using System.Collections.Generic;

namespace HorseRanch
{
    /// <summary>
    /// 목장 2차 확장: 교배소(직접 말을 데려와 교배, 망아지 육아) · 같이 훈련 · 방목장 건초 · 새 의뢰(대화 · 낚시 · 사람 찾기) · 가구 · 메모.
    /// </summary>
    public partial class RanchGame
    {
        // =====================================================================
        // 교배소: 말을 타고 와서 교배실에 수말 · 암말을 넣으면 breedDays 뒤 망아지, foalGrowDays 동안 육아방에서 자람
        // =====================================================================
        public bool InBreedRoom(HorseData h) { return h != null && State.breedRoom.Contains(h.id); }
        public bool IsFoal(HorseData h) { return h != null && h.foalDays > 0; }
        /// <summary>교배소에 있어서 다른 일을 못 하는 말 (교배실 또는 망아지)</summary>
        public bool AtBreedBarn(HorseData h) { return InBreedRoom(h) || IsFoal(h); }
        public bool Pregnant { get { return State.breedDueDay > 0; } }
        public int BreedDaysLeft { get { return Pregnant ? Math.Max(0, State.breedDueDay - State.day) : 0; } }

        public List<HorseData> BreedRoomHorses
        {
            get { var l = new List<HorseData>(); foreach (int id in State.breedRoom) { var h = FindHorse(id); if (h != null) l.Add(h); } return l; }
        }
        public List<HorseData> Foals
        {
            get { var l = new List<HorseData>(); foreach (var h in State.horses) if (h.foalDays > 0) l.Add(h); return l; }
        }

        /// <summary>교배실에 넣을 수 있는지 (안 되면 이유)</summary>
        public bool CanEnterBreedRoom(HorseData h, out string reason)
        {
            reason = null;
            if (h == null) { reason = "말이 없습니다."; return false; }
            if (Pregnant) { reason = "교배실에서 이미 아기가 들어섰어요. 태어날 때까지 기다리세요."; return false; }
            if (InBreedRoom(h)) { reason = "이미 교배실에 있습니다."; return false; }
            if (IsFoal(h)) { reason = "아직 어린 망아지입니다."; return false; }
            if (State.breedRoom.Count >= 2) { reason = "교배실이 가득 찼습니다 (2마리)."; return false; }
            if (h.IsTraining) { reason = "훈련 중인 말은 넣을 수 없습니다."; return false; }
            if (h.injury > 0) { reason = "다친 말은 교배할 수 없습니다."; return false; }
            if (IsEnteredAnywhere(h.id)) { reason = "경주에 등록된 말입니다."; return false; }
            if (BreedCooldownLeft(h) > 0) { reason = "교배 후 쉬는 중입니다 (" + BreedCooldownLeft(h) + "일 남음)."; return false; }
            foreach (var o in BreedRoomHorses)
                if (o.male == h.male) { reason = "교배실에는 수말 한 마리, 암말 한 마리를 넣어야 해요."; return false; }
            return true;
        }

        /// <summary>타고 온 말을 교배실에 넣기. 수말 · 암말이 다 모이면 교배 시작 (교배료). 결과 문장</summary>
        public string PutInBreedRoom(int horseId)
        {
            var h = FindHorse(horseId);
            string reason;
            if (!CanEnterBreedRoom(h, out reason)) { RaiseToast(reason); return null; }
            if (State.ridingId == h.id) State.ridingId = 0;
            State.breedRoom.Add(h.id);
            AddLog("「" + h.name + "」을(를) 교배소 교배실에 넣었다.");
            string msg = "「" + h.name + "」(" + (h.male ? "수" : "암") + ")을(를) 교배실에 넣었다.";
            if (State.breedRoom.Count == 2) msg += "\n" + TryStartBreeding();
            else msg += "\n" + (h.male ? "암말" : "수말") + "을 한 마리 더 데려오세요.";
            RaiseChanged();
            return msg;
        }

        /// <summary>교배실에 둘이 모였을 때: 교배료를 내고 교배 시작</summary>
        public string TryStartBreeding()
        {
            if (Pregnant) return "이미 아기가 들어섰어요.";
            var room = BreedRoomHorses;
            if (room.Count < 2) return "수말과 암말이 모두 있어야 해요.";
            if (State.horses.Count >= B.maxStable) return "마구간이 가득 차서 망아지를 받을 수 없어요. 말을 줄이고 다시 시도하세요.";
            if (State.gold < B.breedFee) return "교배료 " + Gold(B.breedFee) + "가 부족해요. 돈을 마련해서 교배실 앞에서 다시 시작하세요.";
            State.gold -= B.breedFee;
            State.breedDueDay = State.day + B.breedDays;
            AddLog("「" + room[0].name + "」x「" + room[1].name + "」 교배 시작 (-" + Gold(B.breedFee) + "), " + B.breedDays + "일 뒤 출산 예정");
            RaiseChanged();
            return "교배 시작! " + B.breedDays + "일 뒤에 망아지가 태어나요. (교배료 " + Gold(B.breedFee) + ")";
        }

        /// <summary>교배 전이면 교배실에서 말 꺼내기 (마구간으로)</summary>
        public bool TakeOutOfBreedRoom(int horseId)
        {
            if (Pregnant) { RaiseToast("아기가 태어날 때까지 꺼낼 수 없어요."); return false; }
            if (!State.breedRoom.Remove(horseId)) return false;
            var h = FindHorse(horseId);
            AddLog("「" + (h != null ? h.name : "말") + "」을(를) 교배실에서 데리고 나왔다.");
            RaiseChanged();
            return true;
        }

        /// <summary>
        /// 망아지 스탯: 부모 평균 x 유전 비율 + 랜덤(foalRandomMin ~ foalRandomMax). 부모보다 좋아질 수도, 나빠질 수도 있다.
        /// 천둥 혈통은 보너스와 높은 상한.
        /// </summary>
        public float[] FoalStats(HorseData a, HorseData b, bool blood)
        {
            var s = new float[RanchConst.StatCount];
            for (int i = 0; i < s.Length; i++)
            {
                float roll = B.foalRandomMin + RngUtil.Next(rng) * (B.foalRandomMax - B.foalRandomMin);
                float v = (a.stats[i] + b.stats[i]) * 0.5f * B.foalInherit + roll + (blood ? B.thunderFoalBonus : 0f);
                s[i] = (float)Math.Round(RngUtil.Clamp(v, 1f, blood ? B.thunderFoalCap : B.foalStatCap) * 10f) / 10f;
            }
            return s;
        }

        /// <summary>아침마다 (NextDay): 망아지 성장, 출산</summary>
        void TickBreedBarn()
        {
            // 1. 육아방 망아지 성장
            foreach (var h in State.horses)
            {
                if (h.foalDays <= 0) continue;
                h.foalDays--;
                if (h.foalDays == 0) { AddLog("망아지 「" + h.name + "」이(가) 다 자라 마구간으로 옮겼다!"); RaiseToast("「" + h.name + "」이(가) 다 자랐습니다! 마구간으로 이동"); }
            }
            // 2. 출산
            if (!Pregnant || State.day < State.breedDueDay) return;
            var room = BreedRoomHorses;
            State.breedDueDay = 0;
            State.breedRoom.Clear();
            if (room.Count < 2) return;
            var a = room[0].male ? room[0] : room[1];
            var b = room[0].male ? room[1] : room[0];
            bool blood = a.thunderBlood || b.thunderBlood;
            var f = MakeHorse(null);
            f.stats = FoalStats(a, b, blood);
            f.thunderBlood = blood;
            f.foalDays = B.foalGrowDays;
            State.horses.Add(f);
            a.lastBreedDay = b.lastBreedDay = State.day;
            float parentAvg = (a.Total + b.Total) * 0.5f;
            AddLog("「" + a.name + "」x「" + b.name + "」 사이에서 망아지 「" + f.name + "」 탄생! 합계 " + f.Total.ToString("0.0") + " (부모 평균 " + parentAvg.ToString("0.0") + ")" + (blood ? ", 천둥 혈통" : ""));
            RaiseToast("교배소에서 망아지 「" + f.name + "」이(가) 태어났습니다! " + B.foalGrowDays + "일 뒤 다 자라요");
            CheckMaster();
            if (FoalBorn != null) FoalBorn(f);
        }

        // =====================================================================
        // 같이 훈련: 훈련 중인 말과 훈련장에서 하루 한 번 같이 달리면 성장량 +trainAssistBonus
        // =====================================================================
        public bool AssistedToday(HorseData h) { return h != null && h.trainAssistDay == State.day; }

        public List<HorseData> TrainingHorses
        {
            get { var l = new List<HorseData>(); foreach (var h in State.horses) if (h.IsTraining) l.Add(h); return l; }
        }

        /// <summary>같이 훈련하기 (시간이 흐름). 성공 여부</summary>
        public bool AssistTraining(int horseId)
        {
            var h = FindHorse(horseId);
            if (h == null || !h.IsTraining) { RaiseToast("훈련 중인 말이 아닙니다"); return false; }
            if (AssistedToday(h)) { RaiseToast("오늘은 이미 같이 훈련했다"); return false; }
            h.trainAssistDay = State.day;
            h.trainAssist++;
            State.clock = Math.Min(State.clock + B.trainAssistMinutes, ClockLimit);
            AddLog("「" + h.name + "」과(와) 같이 " + Data.stats[h.trainStat].trainingName + " 훈련 (같이 훈련 " + h.trainAssist + "번째)");
            RaiseChanged();
            return true;
        }

        /// <summary>같이 훈련 보너스 배율 (FinishTraining에서)</summary>
        float AssistMultiplier(HorseData h) { return 1f + B.trainAssistBonus * Math.Min(h.trainAssist, Math.Max(1, h.trainTotal)); }

        // =====================================================================
        // 방목장 건초: 하루 한 번 모든 말 컨디션 + 피로 -
        // =====================================================================
        public bool PastureFedToday { get { return State.pastureFedDay == State.day; } }

        public bool FeedPasture()
        {
            if (PastureFedToday) { RaiseToast("오늘은 이미 건초를 줬다"); return false; }
            int n = 0;
            foreach (var h in State.horses)
            {
                if (AtBreedBarn(h)) continue;
                h.condition = RngUtil.Clamp(h.condition + B.pastureFeedCondition, 0f, 100f);
                h.fatigue = Math.Max(0f, h.fatigue - B.pastureFeedFatigue);
                n++;
            }
            State.pastureFedDay = State.day;
            AddLog("방목장에서 말 " + n + "마리에게 건초를 줬다 (컨디션 +" + B.pastureFeedCondition + ", 피로 -" + B.pastureFeedFatigue + ")");
            RaiseChanged();
            return true;
        }

        // =====================================================================
        // 새 의뢰: 마을 사람과 대화 / 물고기 잡기 / 사람 찾아가기
        // =====================================================================
        static readonly string[] TalkGivers = { "이장님", "광장 할머니" };
        static readonly string[] FishGivers = { "낚시꾼", "주점 주인" };
        static readonly string[] FindGivers = { "우체부", "엄마" };
        /// <summary>사람 찾기 의뢰의 대상 (마을에 늘 있는 사람들)</summary>
        public static readonly string[] FindTargets = { "은퇴한 기수", "화가", "낚시꾼", "넝마주이 할아버지", "교배소 연구원", "주점 주인", "트레이너 김코치", "가구점 주인" };

        /// <summary>MakeRequest에서: 새 종류 의뢰 채우기 (true = 채움)</summary>
        bool MakeNewRequest(RequestData r, RequestType type, int baseReward)
        {
            switch (type)
            {
                case RequestType.TalkNpcs:
                    r.amount = 3 + rng.Next(3);
                    r.reward = baseReward / 2 + r.amount * 60;
                    r.giver = TalkGivers[rng.Next(TalkGivers.Length)];
                    r.story = "이사 온 지 얼마 안 됐지? 마을 사람들이랑 인사라도 나누고 다니렴.";
                    return true;
                case RequestType.CatchFish:
                    r.amount = 2 + rng.Next(3);
                    r.reward = baseReward + r.amount * 90;
                    r.giver = FishGivers[rng.Next(FishGivers.Length)];
                    r.story = "오늘 저녁 반찬이 없어. 연못에서 물고기 좀 잡아다 줄래?";
                    return true;
                case RequestType.FindNpc:
                    r.target = FindTargets[rng.Next(FindTargets.Length)];
                    r.amount = 1;
                    r.reward = baseReward + 120;
                    r.giver = FindGivers[rng.Next(FindGivers.Length)];
                    r.story = r.target + "에게 전할 편지가 있는데, 어디 사는지 모르겠어. 찾아가서 전해 줄 수 있니?";
                    return true;
            }
            return false;
        }

        /// <summary>NPC에게 말을 걸 때마다 (GameUI): 대화 · 사람 찾기 의뢰 진행</summary>
        public void NoteTalk(string npcName)
        {
            if (string.IsNullOrEmpty(npcName)) return;
            foreach (var r in State.requests)
            {
                if (!r.accepted) continue;
                if (r.type == (int)RequestType.TalkNpcs && npcName != r.giver && !r.talked.Contains(npcName) && r.talked.Count < r.amount)
                {
                    r.talked.Add(npcName);
                    if (r.talked.Count >= r.amount) RaiseToast("의뢰 달성: " + RequestTitle(r) + " (게시판에서 보고)");
                }
                if (r.type == (int)RequestType.FindNpc && r.progress == 0 && npcName == r.target)
                {
                    r.progress = 1;
                    RaiseToast("편지를 전했다! 의뢰 달성 (게시판에서 보고)");
                }
            }
        }

        // =====================================================================
        // 가구: 가구점에서 사서 집에 직접 놓기 (0~11 판매, 12~16 주민 집 장식 전용)
        // =====================================================================
        public static readonly string[] FurnitureNames = { "푹신한 소파", "큰 화분", "스탠드 조명", "책장", "둥근 러그", "흔들의자", "트로피 진열대", "말 조각상", "어항", "괘종시계", "이젤", "축음기",
            "캔버스 더미", "고물 더미", "안장 걸이", "낚싯대 걸이", "벽 그림" };
        public static readonly int[] FurniturePrices = { 3000, 800, 1200, 2500, 1500, 2200, 4000, 5000, 2800, 3500, 2000, 3200, 0, 0, 0, 0, 0 };
        public const int FurnitureShopCount = 12;
        /// <summary>밟고 지나갈 수 있는 가구 (러그)</summary>
        public static bool FurnitureWalkable(int id) { return id == 4; }

        void EnsureFurniture()
        {
            if (State.furniture == null) State.furniture = new List<int>();
            while (State.furniture.Count < FurnitureShopCount) State.furniture.Add(0);
            if (State.placedFurniture == null) State.placedFurniture = new List<PlacedFurniture>();
            if (State.breedRoom == null) State.breedRoom = new List<int>();
            if (State.memo == null) State.memo = "";
        }

        public int FurnitureOwned(int id) { EnsureFurniture(); return id >= 0 && id < State.furniture.Count ? State.furniture[id] : 0; }

        public bool BuyFurniture(int id)
        {
            EnsureFurniture();
            if (id < 0 || id >= FurnitureShopCount) return false;
            int price = FurniturePrices[id];
            if (State.gold < price) { RaiseToast("골드가 부족합니다"); return false; }
            State.gold -= price;
            State.furniture[id]++;
            AddLog("가구점에서 " + FurnitureNames[id] + " 구매 (-" + Gold(price) + ")");
            RaiseToast(FurnitureNames[id] + " 구매! 집 책상에서 '집 꾸미기'로 놓을 수 있어요");
            RaiseChanged();
            return true;
        }

        public int PlacedAt(int x, int y)
        {
            EnsureFurniture();
            for (int i = 0; i < State.placedFurniture.Count; i++) if (State.placedFurniture[i].x == x && State.placedFurniture[i].y == y) return i;
            return -1;
        }

        /// <summary>가구 놓기 (칸이 비었는지는 화면 쪽에서 확인)</summary>
        public bool PlaceFurniture(int id, int x, int y)
        {
            EnsureFurniture();
            if (FurnitureOwned(id) <= 0 || PlacedAt(x, y) >= 0) return false;
            State.furniture[id]--;
            State.placedFurniture.Add(new PlacedFurniture { id = id, x = x, y = y });
            RaiseChanged();
            return true;
        }

        /// <summary>놓은 가구 치우기 (가방으로)</summary>
        public bool RemoveFurniture(int x, int y)
        {
            int i = PlacedAt(x, y);
            if (i < 0) return false;
            var f = State.placedFurniture[i];
            State.placedFurniture.RemoveAt(i);
            if (f.id < FurnitureShopCount) State.furniture[f.id]++;
            RaiseChanged();
            return true;
        }

        // ===== 메모 =====
        public const int MemoMax = 400;
        public void SaveMemo(string text)
        {
            State.memo = text == null ? "" : text.Length > MemoMax ? text.Substring(0, MemoMax) : text;
            RaiseChanged();
        }
    }
}

namespace HorseRanch
{
    /// <summary>목장 3차: 방목장 말 · 훈련 중인 말 타고 트랙 돌기 · 연못 활동 · 가구 쓰기</summary>
    public partial class RanchGame
    {
        // ===== 방목장: 낮(저녁 전)에는 쉬는 말이 방목장에 나와 있음 =====
        public bool PastureTime { get { return State.clock >= B.dayStartMinute && State.clock < B.eveningMinute; } }

        /// <summary>지금 방목장에 나와 있는 말인지 (훈련 · 교배소 · 부상 · 타고 있는 말 제외)</summary>
        public bool InPasture(HorseData h)
        {
            return h != null && PastureTime && !h.IsTraining && !AtBreedBarn(h) && h.injury == 0 && h.id != State.ridingId;
        }

        public List<HorseData> PastureHorses
        {
            get { var l = new List<HorseData>(); foreach (var h in State.horses) if (InPasture(h)) l.Add(h); return l; }
        }

        // ===== 훈련장: 훈련 중인 말을 타고 트랙을 돌면 같이 훈련 =====
        [NonSerialized] private bool trainRiding;
        [NonSerialized] private int lapCount;
        public bool TrainRiding { get { return trainRiding && State.ridingId != 0; } }
        public int LapCount { get { return lapCount; } }

        /// <summary>훈련장에 있는 훈련 중인 말 타기 (훈련장 안에서만)</summary>
        public bool StartTrainingRide(int horseId)
        {
            var h = FindHorse(horseId);
            if (h == null || !h.IsTraining) { RaiseToast("훈련 중인 말이 아닙니다"); return false; }
            if (h.injury > 0) { RaiseToast("다친 말은 탈 수 없습니다"); return false; }
            State.ridingId = h.id;
            trainRiding = true;
            lapCount = 0;
            RaiseChanged();
            return true;
        }

        /// <summary>트랙 한 바퀴 (UI가 판정). 목표 바퀴를 채우면 같이 훈련 1회. 반환: 이번에 같이 훈련이 인정됐는지</summary>
        public bool CompleteLap()
        {
            var h = RidingHorse;
            if (h == null || !trainRiding) return false;
            if (AssistedToday(h)) { RaiseToast("오늘은 이미 같이 훈련했다. 천천히 달려도 좋다"); return false; }
            lapCount++;
            if (lapCount < B.trainAssistLaps) { RaiseToast("트랙 " + lapCount + "/" + B.trainAssistLaps + "바퀴"); return false; }
            lapCount = 0;
            return AssistTraining(h.id);
        }

        void ClearTrainRide() { trainRiding = false; lapCount = 0; }

        // ===== 연못: 말 씻기기 · 물수제비 =====
        public bool WashedToday(HorseData h) { return h != null && h.washDay == State.day; }

        public bool WashHorse()
        {
            var h = RidingHorse;
            if (h == null) { RaiseToast("말을 타고 와야 씻길 수 있다"); return false; }
            if (WashedToday(h)) { RaiseToast("오늘은 이미 씻겼다"); return false; }
            h.washDay = State.day;
            h.condition = RngUtil.Clamp(h.condition + B.lakeWashCondition, 0f, 100f);
            h.fatigue = Math.Max(0f, h.fatigue - B.lakeWashFatigue);
            h.bond = Math.Min(B.bondMax, h.bond + 1);
            AddLog("연못에서 「" + h.name + "」을(를) 씻겼다 (컨디션 +" + B.lakeWashCondition + ", 피로 -" + B.lakeWashFatigue + ", 친밀도 +1)");
            RaiseChanged();
            return true;
        }

        /// <summary>물수제비 던지기 (횟수 제한 없음, 보상은 업적뿐): 튄 횟수. record = 최고 기록 경신</summary>
        public int SkipStone(out bool record)
        {
            record = false;
            State.skipThrows++;
            // 대부분 1~4번, 가끔 크게 (최대 15)
            double r = RngUtil.Next(rng);
            int n = 1 + (int)(Math.Pow(r, 5) * 14.99);
            if (n > State.skipRecord) { record = State.skipRecord > 0; State.skipRecord = n; }
            if (n >= 5 && !IsAchieved(AchievementId.SkipFive)) Unlock(AchievementId.SkipFive, null);
            if (n >= 10 && !IsAchieved(AchievementId.SkipTen)) Unlock(AchievementId.SkipTen, null);
            RaiseChanged();
            return n;
        }

        // ===== 업적 종류 =====
        public static readonly string[] CategoryNames = { "경주", "목장", "도박", "탐험", "범죄", "낚시", "생활" };

        public static AchievementCategory CategoryOf(AchievementId id)
        {
            switch (id)
            {
                case AchievementId.FirstWin: case AchievementId.SilverHorse: case AchievementId.MasterTrainer: case AchievementId.GrandSlam: return AchievementCategory.Race;
                case AchievementId.HorseHunter: case AchievementId.HorseCollector: case AchievementId.DebtFree: case AchievementId.WildTamer: return AchievementCategory.Ranch;
                case AchievementId.KingOfGamblers: case AchievementId.Longshot: case AchievementId.Jackpot: case AchievementId.UnderKing: case AchievementId.UnderLoser: return AchievementCategory.Gamble;
                case AchievementId.HiddenMaster: case AchievementId.TreasureHunter: case AchievementId.HiddenPeople: return AchievementCategory.Explore;
                case AchievementId.Pickpocket: case AchievementId.Lockpicker: case AchievementId.DoubleHeist: case AchievementId.JailBreak: return AchievementCategory.Crime;
                case AchievementId.Angler: case AchievementId.RareFish: case AchievementId.FishCollector: case AchievementId.LegendFish: return AchievementCategory.Fishing;
                default: return AchievementCategory.Life;
            }
        }

        // ===== 가구 쓰기 =====
        /// <summary>가구를 바라볼 때 안내 문구</summary>
        public static string FurnitureUseLabel(int id)
        {
            switch (id)
            {
                case 0: return "소파에 앉기";
                case 5: return "흔들의자에 앉기";
                case 1: return "화분에 물 주기";
                case 2: return "조명 켜기 · 끄기";
                case 3: return "책 읽기";
                case 6: return "트로피 보기";
                case 7: return "말 조각상 닦기";
                case 8: return "어항 구경하기";
                case 9: return "시계 보기";
                case 10: return "그림 그리기";
                case 11: return "음악 틀기";
                default: return null;
            }
        }

        public static bool FurnitureSeat(int id) { return id == 0 || id == 5; }
    }
}
