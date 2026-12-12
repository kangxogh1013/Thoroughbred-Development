using UnityEditor;
using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>ScriptableObject 데이터 에셋 생성. 이미 있으면 값은 건드리지 않고 연결만 갱신 (overwrite=true면 기본값으로 덮어씀)</summary>
    public static class HorseRanchDataBuilder
    {
        public static GameDatabaseSO Build(bool overwrite)
        {
            bool created;
            var balance = GetOrCreate<BalanceConfigSO>(HorseRanchPaths.Data + "/BalanceConfig.asset", out created);
            if (overwrite && !created) { CopyDefaults(balance, ScriptableObject.CreateInstance<BalanceConfigSO>()); }

            var stats = GetOrCreate<StatTableSO>(HorseRanchPaths.Data + "/StatTable.asset", out created);
            if (overwrite && !created) CopyDefaults(stats, ScriptableObject.CreateInstance<StatTableSO>());

            var content = GetOrCreate<ContentTableSO>(HorseRanchPaths.Data + "/ContentTable.asset", out created);
            if (overwrite && !created) CopyDefaults(content, ScriptableObject.CreateInstance<ContentTableSO>());
            else if (!created)
            {
                // 새 버전에서 추가된 음식(분식 · 말 사료)은 기존 에셋 뒤에 덧붙인다
                int added = content.EditorMergeFoods(ScriptableObject.CreateInstance<ContentTableSO>());
                if (added > 0) { EditorUtility.SetDirty(content); Debug.Log("[HorseRanch] 새 음식 " + added + "개를 데이터에 추가했습니다."); }
            }

            // 대회 2종
            var races = new[]
            {
                MakeRace("Race_Short", overwrite, "단거리", 1000f, 500, new[] { 8000, 3000, 1500 }, "반응속도 · 스피드", new[] { StatType.Speed, StatType.Agility }),
                MakeRace("Race_Long", overwrite, "장거리", 2400f, 800, new[] { 12000, 4500, 2000 }, "체력 · 지능 · 근성", new[] { StatType.Stamina, StatType.Wisdom, StatType.Grit }),
            };

            // 소모품 3종
            var items = new[]
            {
                MakeItem("Item_Medicine", overwrite, ItemType.Medicine, "치료약", 800, "부상 즉시 완치. 부상 강행으로 인한 사망 위험 제거"),
                MakeItem("Item_Nutrient", overwrite, ItemType.Nutrient, "영양제", 1200, "다음 훈련 성장량 1.5배"),
                MakeItem("Item_EnergyDrink", overwrite, ItemType.EnergyDrink, "에너지 드링크", 2000, "진행 중인 훈련 게이지 50% 단축"),
            };

            // 업적 27종
            var achievements = new[]
            {
                MakeAch(AchievementId.SilverHorse, overwrite, "콩의 말", "한 마리 말이 1위 없이 단거리·장거리에서 모두 2위 기록", "칭호 「만년 2등」 + 5,000G", 5000, "만년 2등"),
                MakeAch(AchievementId.KingOfGamblers, overwrite, "도박의 왕", "삼쌍승식(1·2·3위 순서대로) 적중", "황금 마구 (장착 시 전 스탯 +1)", 0, ""),
                MakeAch(AchievementId.HorseHunter, overwrite, "말 사냥꾼", "누적 사망 말 10두", "칭호 「사령관」 + 마시장 20% 할인", 0, "사령관"),
                MakeAch(AchievementId.HorseCollector, overwrite, "말 도박꾼", "마시장 구매 직후 기준, 한 스탯만 10 이상인 특화마 6종 획득", "최고급 혈통 씨수말 (전 스탯 12)", 0, ""),
                MakeAch(AchievementId.FirstWin, overwrite, "첫 우승", "대회 1위 1회", "3,000G", 3000, ""),
                MakeAch(AchievementId.Longshot, overwrite, "고배당 적중", "배당 50배 이상 마권 적중", "칭호 「복권 당첨자」", 0, "복권 당첨자"),
                MakeAch(AchievementId.MasterTrainer, overwrite, "명마 육성", "스탯 합계 90 이상 말 보유", "5,000G", 5000, ""),
                MakeAch(AchievementId.HiddenMaster, overwrite, "숨은 고수", "마을 어딘가에 숨어 있는 도박 고수 아저씨 찾기", "5,000G", 5000, ""),
                MakeAch(AchievementId.TreasureHunter, overwrite, "보물 사냥꾼", "마을에 숨겨진 것 4가지를 모두 찾기 (책장·볏짚·연못…)", "10,000G", 10000, ""),
                MakeAch(AchievementId.CleanTown, overwrite, "청소왕", "주운 쓰레기 50개를 쓰레기통에 버리기", "칭호 「마을 청소부」 + 3,000G", 3000, "마을 청소부"),
                MakeAch(AchievementId.DebtFree, overwrite, "빚 청산", "아버지가 남긴 빚을 모두 갚기", "15,000G", 15000, ""),
                MakeAch(AchievementId.GrandSlam, overwrite, "그랑프리 제패", "단거리·장거리 대상경주(G1)를 모두 우승", "칭호 「명예 목장주」 + 20,000G", 20000, "명예 목장주"),
                MakeAch(AchievementId.Pickpocket, overwrite, "소매치기 장인", "소매치기 20번 성공", "행운 영구 +5 + 5,000G", 5000, ""),
                MakeAch(AchievementId.Lockpicker, overwrite, "열쇠 없는 사람", "문따기 15번 성공", "8,000G", 8000, ""),
                MakeAch(AchievementId.DoubleHeist, overwrite, "완전 범죄", "한 번도 실패하지 않고 은행과 마권 도박장을 모두 털기", "칭호 「밤의 그림자」 + 30,000G", 30000, "밤의 그림자"),
                MakeAch(AchievementId.JailBreak, overwrite, "쇼생크", "들키지 않고 감옥 탈출", "칭호 「탈옥수」 + 10,000G", 10000, "탈옥수"),
                MakeAch(AchievementId.Angler, overwrite, "강태공", "물고기 30마리 낚기", "6,000G", 6000, ""),
                MakeAch(AchievementId.WildTamer, overwrite, "야생마 조련사", "남쪽 초원의 야생마 길들이기", "8,000G", 8000, ""),
                MakeAch(AchievementId.Jackpot, overwrite, "잭팟", "슬롯머신에서 판돈 20배 이상 당첨 또는 잭팟", "칭호 「잭팟 사나이」 + 3,000G", 3000, "잭팟 사나이"),
                MakeAch(AchievementId.HiddenPeople, overwrite, "숨은 사람들", "도박 고수 · 전설의 괴도를 만나고 도둑까지 잡기", "행운 영구 +10 + 10,000G", 10000, ""),
                MakeAch(AchievementId.UnderKing, overwrite, "지하의 왕", "지하 도박장에서 누적 100,000G 따기", "칭호 「지하의 왕」", 0, "지하의 왕"),
                MakeAch(AchievementId.UnderLoser, overwrite, "탈탈 털림", "지하 도박장에서 누적 100,000G 잃기", "위로금 5,000G + 행운 영구 +5", 5000, "호구"),
                MakeAch(AchievementId.SkipFive, overwrite, "물수제비 입문", "연못에서 물수제비 5번 이상 튕기기", "떡밥 10개", 0, ""),
                MakeAch(AchievementId.SkipTen, overwrite, "물수제비 달인", "연못에서 물수제비 10번 이상 튕기기", "칭호 「물 위의 마법사」 + 새우 미끼 5개", 0, "물 위의 마법사"),
                MakeAch(AchievementId.RareFish, overwrite, "희귀어 사냥꾼", "희귀 등급 물고기 낚기", "5,000G", 5000, ""),
                MakeAch(AchievementId.FishCollector, overwrite, "물고기 도감", "강에 사는 물고기 16종을 모두 낚기", "칭호 「어류학자」 + 20,000G", 20000, "어류학자"),
                MakeAch(AchievementId.LegendFish, overwrite, "전설의 낚시꾼", "전설 등급 물고기 낚기 (고급 낚싯대 추천)", "칭호 「전설의 낚시꾼」 + 30,000G", 30000, "전설의 낚시꾼"),
            };

            var db = GetOrCreate<GameDatabaseSO>(HorseRanchPaths.Data + "/GameDatabase.asset", out created);
            UIFactory.Set(db, "balance", balance);
            UIFactory.Set(db, "statTable", stats);
            UIFactory.Set(db, "content", content);
            UIFactory.SetArr(db, "races", races);
            UIFactory.SetArr(db, "items", items);
            UIFactory.SetArr(db, "achievements", achievements);

            AssetDatabase.SaveAssets();
            Debug.Log("[HorseRanch] 데이터 에셋 준비 완료: " + HorseRanchPaths.Data);
            return db;
        }

        private static T GetOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            created = a == null;
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static void CopyDefaults(ScriptableObject target, ScriptableObject source)
        {
            string keepName = target.name; // 에셋 이름 유지
            EditorUtility.CopySerialized(source, target);
            target.name = keepName;
            Object.DestroyImmediate(source);
            EditorUtility.SetDirty(target);
        }

        private static RaceDefinitionSO MakeRace(string file, bool overwrite, string name, float dist, int fee, int[] prizes, string key, StatType[] growth)
        {
            bool created;
            var so = GetOrCreate<RaceDefinitionSO>(HorseRanchPaths.Data + "/Races/" + file + ".asset", out created);
            if (created || overwrite)
            {
                var r = so.Race;
                r.displayName = name; r.distance = dist; r.entryFee = fee; r.prizes = prizes; r.keyStats = key; r.growthStats = growth;
                EditorUtility.SetDirty(so);
            }
            return so;
        }

        private static ItemDefinitionSO MakeItem(string file, bool overwrite, ItemType type, string name, int price, string desc)
        {
            bool created;
            var so = GetOrCreate<ItemDefinitionSO>(HorseRanchPaths.Data + "/Items/" + file + ".asset", out created);
            if (created || overwrite)
            {
                var it = so.Item;
                it.type = type; it.displayName = name; it.price = price; it.description = desc;
                EditorUtility.SetDirty(so);
            }
            return so;
        }

        private static AchievementDefinitionSO MakeAch(AchievementId id, bool overwrite, string name, string desc, string reward, int gold, string title)
        {
            bool created;
            var so = GetOrCreate<AchievementDefinitionSO>(HorseRanchPaths.Data + "/Achievements/Ach_" + (int)id + "_" + id + ".asset", out created);
            if (created || overwrite)
            {
                var a = so.Achievement;
                a.id = id; a.displayName = name; a.description = desc; a.rewardText = reward; a.rewardGold = gold; a.rewardTitle = title;
                EditorUtility.SetDirty(so);
            }
            return so;
        }
    }
}
