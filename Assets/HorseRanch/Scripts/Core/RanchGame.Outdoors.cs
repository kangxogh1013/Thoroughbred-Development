using System;
using System.Collections.Generic;

namespace HorseRanch
{
    /// <summary>
    /// 마을 길 끝 세 곳 + 날씨: 서쪽 떠돌이 말 상인, 동쪽 강가 낚시, 남쪽 야생마 초원, 매일 바뀌는 날씨(경주 주로에 영향).
    /// </summary>
    public sealed partial class RanchGame
    {
        void EnsureOutdoorState()
        {
            if (State.fish == null || State.fish.Length < FishNames.Length) { var f = State.fish ?? new int[0]; Array.Resize(ref f, FishNames.Length); State.fish = f; }
        }

        // =====================================================================
        // 날씨
        // =====================================================================
        public static readonly string[] WeatherNames = { "맑음", "흐림", "비", "눈" };
        public WeatherKind Weather { get { return (WeatherKind)State.weather; } }
        public WeatherKind WeatherTomorrow { get { return (WeatherKind)State.weatherNext; } }

        int RollWeather(Random r)
        {
            int total = 0;
            for (int i = 0; i < B.weatherChance.Length; i++) total += B.weatherChance[i];
            int roll = r.Next(Math.Max(1, total));
            for (int i = 0; i < B.weatherChance.Length; i++) { if (roll < B.weatherChance[i]) return i; roll -= B.weatherChance[i]; }
            return 0;
        }

        /// <summary>아침: 어제 예보가 오늘 날씨가 되고 내일 예보를 새로 뽑는다</summary>
        void AdvanceWeather()
        {
            State.weather = State.weatherNext;
            State.weatherNext = RollWeather(new Random(State.day * 7349 + 17));
        }

        public static string TrackNote(WeatherKind w)
        {
            switch (w)
            {
                case WeatherKind.Rain: return "진흙 주로 - 지구력 · 근성 좋은 말이 유리";
                case WeatherKind.Snow: return "미끄러운 주로 - 민첩 · 지혜 좋은 말이 유리";
                default: return "좋은 주로";
            }
        }

        /// <summary>경주 시뮬레이션용: 날씨에 맞춰 능력을 바꾼 복사본 (원본 그대로)</summary>
        List<HorseData> WithWeather(IList<HorseData> run)
        {
            var w = Weather;
            var copy = new List<HorseData>(run.Count);
            for (int i = 0; i < run.Count; i++)
            {
                var o = run[i];
                if (w != WeatherKind.Rain && w != WeatherKind.Snow) { copy.Add(o); continue; }
                var h = new HorseData { id = o.id, name = o.name, coat = o.coat, male = o.male, condition = o.condition, fatigue = o.fatigue, injury = o.injury };
                Array.Copy(o.stats, h.stats, RanchConst.StatCount);
                if (w == WeatherKind.Rain)
                {
                    h.stats[(int)StatType.Speed] *= B.rainSpeed;
                    h.stats[(int)StatType.Stamina] *= B.rainStamina;
                    h.stats[(int)StatType.Grit] *= B.rainStamina;
                }
                else
                {
                    h.stats[(int)StatType.Speed] *= B.snowSpeed;
                    h.stats[(int)StatType.Agility] *= B.snowAgility;
                    h.stats[(int)StatType.Wisdom] *= B.snowAgility;
                }
                copy.Add(h);
            }
            return copy;
        }

        // =====================================================================
        // 떠돌이 말 상인 (서쪽 길 끝, 며칠마다)
        // =====================================================================
        public bool MerchantHere { get { return State.day > 0 && State.day % Math.Max(1, B.merchantInterval) == 0; } }
        public int DaysToMerchant { get { int k = Math.Max(1, B.merchantInterval); return MerchantHere ? 0 : k - State.day % k; } }

        /// <summary>오늘 상인이 데려온 말 (같은 날이면 늘 같은 말). i = 0, 1</summary>
        public HorseData MerchantHorse(int i)
        {
            var r = new Random(State.day * 977 + i * 131 + 7);
            var h = new HorseData { id = -1 - i, male = r.Next(2) == 0, coat = r.Next(Math.Max(1, Data.coats.Length)) };
            h.name = Data.namePrefixes[r.Next(Data.namePrefixes.Length)] + Data.nameSuffixes[r.Next(Data.nameSuffixes.Length)];
            float total = B.blindStatMax + B.merchantHorseBonus + State.day * 0.15f;
            // 한두 능력이 특히 뛰어난 혈통마
            var wts = new float[RanchConst.StatCount];
            float sum = 0f;
            for (int s = 0; s < wts.Length; s++) { wts[s] = 0.6f + (float)r.NextDouble(); sum += wts[s]; }
            int star = r.Next(RanchConst.StatCount);
            wts[star] += 1.2f; sum += 1.2f;
            for (int s = 0; s < wts.Length; s++) h.stats[s] = Math.Min(B.statCap - 2f, (float)Math.Round(total * wts[s] / sum, 1));
            h.condition = 80f;
            return h;
        }

        public int MerchantHorsePrice(HorseData h) { return (int)Math.Round(h.Total * B.merchantPricePerStat / 100f) * 100; }
        public int MerchantBundlePrice { get { var it = Data.GetItem(ItemType.Nutrient); return (int)((it != null ? it.price : 500) * 3 * 0.75f); } }
        public bool MerchantSold(int slot) { return (State.merchantBought & (1 << slot)) != 0; }

        /// <summary>slot 0·1 = 말, 2 = 영양제 3개 묶음 (25% 할인)</summary>
        public bool BuyFromMerchant(int slot)
        {
            if (!MerchantHere || MerchantSold(slot)) return false;
            if (slot == 2)
            {
                int p = MerchantBundlePrice;
                if (State.gold < p) { RaiseToast("골드가 부족합니다"); return false; }
                State.gold -= p;
                State.items[(int)ItemType.Nutrient] += 3;
                State.merchantBought |= 1 << slot;
                AddLog("떠돌이 상인에게 영양제 3개 묶음 구입 (" + Gold(p) + ")");
                RaiseChanged();
                return true;
            }
            var src = MerchantHorse(slot);
            int price = MerchantHorsePrice(src);
            if (State.horses.Count >= B.maxStable) { RaiseToast("마구간이 가득 찼습니다 (최대 " + B.maxStable + "두)"); return false; }
            if (State.gold < price) { RaiseToast("골드가 부족합니다"); return false; }
            State.gold -= price;
            var h = MakeHorse(src.male);
            h.name = src.name; h.coat = src.coat; h.condition = src.condition;
            Array.Copy(src.stats, h.stats, RanchConst.StatCount);
            State.horses.Add(h);
            State.merchantBought |= 1 << slot;
            AddLog("떠돌이 상인에게 혈통마 「" + h.name + "」 구입 (" + Gold(price) + ")");
            RaiseChanged();
            return true;
        }

        // =====================================================================
        // 강가 낚시 (동쪽 길 끝)
        // =====================================================================
        // 물고기 (등급 0 쓰레기, 1 흔함, 2 보통, 3 희귀, 4 전설)
        public static readonly string[] FishNames = { "장화", "붕어", "송어", "잉어", "메기", "황금 잉어", "피라미", "빙어", "쏘가리", "뱀장어",
            "무지개송어", "은빛 연어", "철갑상어", "용왕 잉어", "실러캔스", "황금 메기", "달빛 뱀장어" };
        static readonly int[] FishPrice = { 0, 40, 110, 90, 160, 900, 25, 50, 220, 300, 450, 800, 1500, 6000, 9000, 1200, 1000 };
        static readonly int[] FishWeight = { 8, 40, 18, 22, 11, 3, 30, 20, 9, 7, 4, 3, 2, 1, 1, 2, 2 };
        public static readonly int[] FishTier = { 0, 1, 2, 1, 2, 3, 1, 1, 2, 2, 3, 3, 3, 4, 4, 3, 3 };
        public static readonly string[] FishTierNames = { "잡동사니", "흔함", "보통", "희귀", "전설" };
        // 낚싯대 · 미끼: 등급별 확률 배율 { 쓰레기, 흔함, 보통, 희귀, 전설 }
        public static readonly string[] RodNames = { "맨손", "일반 낚싯대", "중급 낚싯대", "고급 낚싯대" };
        public static readonly int[] RodPrices = { 0, 1500, 6000, 20000 };
        static readonly float[][] RodTierMul =
        {
            new[] { 1f, 1f, 1f, 1f, 0f },
            new[] { 1.6f, 1.25f, 0.6f, 0.25f, 0f },      // 일반: 흔한 물고기 위주, 전설은 못 낚음
            new[] { 0.9f, 1f, 1.15f, 0.8f, 0.25f },      // 중급
            new[] { 0.4f, 0.75f, 1.3f, 1.6f, 1f },       // 고급: 희귀 · 전설이 잘 걸림
        };
        public static readonly string[] BaitNames = { "떡밥", "지렁이", "새우 미끼" };
        public static readonly int[] BaitPackPrices = { 100, 250, 600 };   // 5개 묶음
        public const int BaitPack = 5;
        static readonly float[][] BaitTierMul =
        {
            new[] { 0.7f, 1.4f, 1f, 1f, 1f },            // 떡밥: 흔한 물고기
            new[] { 0.7f, 1f, 1.5f, 1.1f, 1f },          // 지렁이: 보통 물고기
            new[] { 0.6f, 0.9f, 1.1f, 1.7f, 1.6f },      // 새우: 희귀 · 전설
        };
        public static string RodEffect(int rod)
        {
            switch (rod) { case 1: return "흔한 물고기가 잘 낚임"; case 2: return "보통 · 희귀 물고기도 낚임, 전설은 드묾"; case 3: return "희귀 · 전설 물고기가 잘 낚임"; default: return ""; }
        }
        public static string BaitEffect(int b)
        {
            switch (b) { case 0: return "흔한 물고기"; case 1: return "보통 물고기"; case 2: return "희귀 · 전설 물고기"; default: return ""; }
        }

        public int FishValue(int kind) { return FishPrice[kind]; }
        public bool HasRod { get { return State.fishRod > 0; } }
        public bool FishSeen(int kind) { return (State.fishSeen & (1 << kind)) != 0; }
        public int FishSpeciesSeen { get { int n = 0; for (int i = 1; i < FishNames.Length; i++) if (FishSeen(i)) n++; return n; } }

        void EnsureFishingState()
        {
            EnsureOutdoorState();
            if (State.bait == null || State.bait.Length < BaitNames.Length) { var b = State.bait ?? new int[0]; Array.Resize(ref b, BaitNames.Length); State.bait = b; }
            if (State.baitSel >= BaitNames.Length) State.baitSel = -1;
        }

        public bool BuyRod(int rod)
        {
            if (rod <= State.fishRod || rod >= RodNames.Length) { RaiseToast("이미 더 좋은 낚싯대가 있습니다"); return false; }
            if (State.gold < RodPrices[rod]) { RaiseToast("골드가 부족합니다"); return false; }
            State.gold -= RodPrices[rod];
            State.fishRod = rod;
            AddLog("낚시점에서 " + RodNames[rod] + " 구매 (-" + Gold(RodPrices[rod]) + ")");
            RaiseChanged();
            return true;
        }

        public bool BuyBait(int type)
        {
            EnsureFishingState();
            if (State.gold < BaitPackPrices[type]) { RaiseToast("골드가 부족합니다"); return false; }
            State.gold -= BaitPackPrices[type];
            State.bait[type] += BaitPack;
            if (State.baitSel < 0) State.baitSel = type;
            AddLog(BaitNames[type] + " " + BaitPack + "개 구매 (-" + Gold(BaitPackPrices[type]) + ")");
            RaiseChanged();
            return true;
        }

        public void SelectBait(int type) { EnsureFishingState(); State.baitSel = type; RaiseChanged(); }

        /// <summary>지금 쓰는 미끼 (없거나 다 썼으면 -1)</summary>
        public int ActiveBait { get { EnsureFishingState(); return State.baitSel >= 0 && State.bait[State.baitSel] > 0 ? State.baitSel : -1; } }

        private int castBait = -1;

        /// <summary>던지기: 낚싯대가 있어야 함. 시간이 흐르고 미끼 1개 사용</summary>
        public bool BeginCast()
        {
            EnsureFishingState();
            if (!HasRod) { RaiseToast("낚싯대가 없다. 강가 낚시점에서 사자"); return false; }
            castBait = ActiveBait;
            if (castBait >= 0) State.bait[castBait]--;
            SpendFishingTime();
            return true;
        }

        /// <summary>한 번 던지기: 시간이 흐른다 (가게처럼 창이 열려 있으면 시계가 멈추므로 여기서 직접)</summary>
        public void SpendFishingTime() { State.clock = Math.Min(State.clock + FishingMinutesToday, ClockLimit); }

        /// <summary>입질에 맞춰 당겼을 때: 잡은 물고기 종류 (낚싯대 · 미끼 · 비에 따라 확률이 다름)</summary>
        public int CatchFish(int seedSalt)
        {
            EnsureFishingState();
            var r = new Random(State.day * 4241 + State.fishCaught * 53 + seedSalt);
            var rodMul = RodTierMul[Math.Max(0, Math.Min(State.fishRod, RodTierMul.Length - 1))];
            var w = new float[FishNames.Length];
            float total = 0f;
            for (int i = 0; i < w.Length; i++)
            {
                float v = FishWeight[i] * rodMul[FishTier[i]];
                if (castBait >= 0) v *= BaitTierMul[castBait][FishTier[i]];
                if (Weather == WeatherKind.Rain && (i == 2 || i == 4 || i == 9 || i == 16)) v += 6f;   // 비 오는 날: 송어 · 메기 · 뱀장어
                w[i] = v; total += v;
            }
            double roll = r.NextDouble() * total;
            int kind = 0;
            while (kind < w.Length - 1 && roll >= w[kind]) { roll -= w[kind]; kind++; }
            castBait = -1;
            State.fish[kind]++;
            State.fishCaught++;
            bool first = kind > 0 && !FishSeen(kind);
            State.fishSeen |= 1 << kind;
            if (FishTier[kind] >= 3) AddLog("낚시: " + FishTierNames[FishTier[kind]] + " 물고기 「" + FishNames[kind] + "」을(를) 낚았다!");
            else if (first) AddLog("낚시: 처음 보는 물고기 「" + FishNames[kind] + "」");
            CheckActivityFeats();
            CheckFishFeats(kind);
            RaiseChanged();
            return kind;
        }

        void CheckFishFeats(int kind)
        {
            if (FishTier[kind] >= 3 && !IsAchieved(AchievementId.RareFish)) Unlock(AchievementId.RareFish, null);
            if (FishTier[kind] == 4 && !IsAchieved(AchievementId.LegendFish)) Unlock(AchievementId.LegendFish, null);
            if (FishSpeciesSeen >= FishNames.Length - 1 && !IsAchieved(AchievementId.FishCollector)) Unlock(AchievementId.FishCollector, null);
        }

        public int FishStockValue()
        {
            EnsureOutdoorState();
            int v = 0;
            for (int i = 0; i < State.fish.Length; i++) v += State.fish[i] * FishPrice[i];
            return (int)(v * FishPriceMul);   // 어묵 커피 조합이면 +30%
        }

        /// <summary>잡은 물고기 모두 팔기 (장화는 버림). 받은 금액</summary>
        public int SellFish()
        {
            int v = FishStockValue();
            if (v <= 0 && State.fish[0] == 0) return 0;
            for (int i = 0; i < State.fish.Length; i++) State.fish[i] = 0;
            State.gold += v;
            if (v > 0) AddLog("물고기를 팔아 " + Gold(v) + "을 벌었다.");
            RaiseChanged();
            return v;
        }

        // =====================================================================
        // 야생마 초원 (남쪽 길 끝)
        // =====================================================================
        /// <summary>오늘 초원에 야생마가 있는지 (날마다 정해짐, 달아나거나 길들이면 그날은 끝)</summary>
        public bool WildHorseHere
        {
            get
            {
                if (State.wildGoneDay == State.day) return false;
                return new Random(State.day * 6113 + 29).Next(100) < B.wildChance;
            }
        }

        /// <summary>오늘의 야생마 (능력은 마시장 말 정도, 하나가 유난히 좋음)</summary>
        public HorseData WildHorse()
        {
            var r = new Random(State.day * 3571 + 3);
            var h = new HorseData { id = -9, male = r.Next(2) == 0, coat = r.Next(Math.Max(1, Data.coats.Length)), name = "야생마" };
            float total = B.blindStatMin + r.Next(Math.Max(1, B.blindStatMax - B.blindStatMin + 6));
            var wts = new float[RanchConst.StatCount];
            float sum = 0f;
            for (int s = 0; s < wts.Length; s++) { wts[s] = 0.4f + (float)r.NextDouble(); sum += wts[s]; }
            int star = r.Next(RanchConst.StatCount);
            wts[star] += 1.5f; sum += 1.5f;
            for (int s = 0; s < wts.Length; s++) h.stats[s] = (float)Math.Round(total * wts[s] / sum, 1);
            return h;
        }

        /// <summary>길들이기: method 0 천천히 다가가기, 1 영양제로 꾀기(영양제 1개), 2 바로 올라타기. 성공하면 내 말이 된다</summary>
        public bool TryTameWild(int method, out string message)
        {
            message = null;
            if (!WildHorseHere) { message = "야생마는 이미 떠나고 없다."; return false; }
            if (State.horses.Count >= B.maxStable) { message = "마구간이 가득 차서 데려갈 수 없다. (최대 " + B.maxStable + "두)"; return false; }
            if (method == 1)
            {
                if (State.items[(int)ItemType.Nutrient] <= 0) { message = "영양제가 없다. 상점에서 사 오자."; return false; }
                State.items[(int)ItemType.Nutrient]--;
            }
            int chance = B.tameChance[Math.Max(0, Math.Min(method, B.tameChance.Length - 1))];
            bool ok = new Random(State.day * 911 + method * 37 + State.wildTamed * 7).Next(100) < chance;
            State.wildGoneDay = State.day;
            if (!ok)
            {
                message = method == 2 ? "등에 올라타자마자 크게 날뛰더니 내동댕이치고 달아났다! 내일 다시 와 보자." : "야생마가 콧김을 내뿜더니 초원 저편으로 달아났다. 내일 다시 와 보자.";
                RaiseChanged();
                return false;
            }
            var src = WildHorse();
            var h = MakeHorse(src.male);
            h.coat = src.coat;
            Array.Copy(src.stats, h.stats, RanchConst.StatCount);
            h.condition = 60f; h.bond = 1;
            State.horses.Add(h);
            State.wildTamed++;
            if (!IsAchieved(AchievementId.WildTamer)) Unlock(AchievementId.WildTamer, null);
            AddLog("야생마를 길들여 「" + h.name + "」(이)라 이름 붙였다.");
            message = "야생마가 고개를 숙이고 손에 코를 비볐다. 길들이기 성공!\n「" + h.name + "」(이)라고 이름 붙이고 목장으로 데려왔다. (능력 총합 " + (int)h.Total + ")";
            RaiseChanged();
            return true;
        }
    }
}
