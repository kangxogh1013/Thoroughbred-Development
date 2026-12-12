using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static HorseRanch.EditorTools.HorseRanchWorldArt;

namespace HorseRanch.EditorTools
{
    public class WorldBuildResult
    {
        public WorldMap map;
        public PlayerController player;
        public GridMover playerMover;
        public Vector2Int spawn;
        public WorldRaceView race;
        public NavigationGuide guide;
        public MemorialSite memorial;
        public SpeechBubble bubble;
        public ThunderSpot thunder;
        public MerchantCamp merchant;
        public WildHorseSpot wild;
        public BlackMarketHatch hatch;
        public Vector2Int blackEntry;
        // 영상 연출용
        public Sprite glow;
        public CharacterLook fatherLook, momLook, playerLook;
        public float trackStart, trackFinish, laneTop;
        public PlayerMount mount;
        public NightLighting lighting;
        public SpeechBubble[] extraBubbles;
        // 단속 · 감옥
        public RaidSquad raid;
        public HiddenDoorSpot hiddenDoor;
        public GuardWatcher[] jailGuards;
        public Vector2Int jailCell, jailCellDoor, jailExit;
    }

    /// <summary>
    /// 쯔꾸르식 맵 11구역: 마을(96×66), 마권 도박장, 경기장(100×32, 8레인 트랙), 상점, 집, 마구간, 주민 집 4채, 시장.
    /// 모든 구역은 전역 타일 좌표 하나를 공유하고 x로 100칸 이상 떨어져 있다 (문을 밟으면 순간이동).
    /// </summary>
    public static partial class HorseRanchWorldBuilder
    {
        // 구역 원점 (전역 타일)
        static readonly Vector2Int TownO = new Vector2Int(0, 0), HallO = new Vector2Int(200, 0), StadiumO = new Vector2Int(300, 0),
            ShopO = new Vector2Int(500, 0), HomeO = new Vector2Int(600, 0), BarnO = new Vector2Int(700, 0),
            HouseAO = new Vector2Int(800, 0), HouseBO = new Vector2Int(900, 0), HouseCO = new Vector2Int(1000, 0), HouseDO = new Vector2Int(1100, 0),
            MarketO = new Vector2Int(1200, 0), BankO = new Vector2Int(1300, 0), ForestO = new Vector2Int(1400, 0),
            MeadowO = new Vector2Int(1500, 0), BlackO = new Vector2Int(1600, 0), TavernO = new Vector2Int(1720, 0), CabinO = new Vector2Int(1820, 0),
            MazeO = new Vector2Int(1900, 0), JailO = new Vector2Int(2000, 0), BreedO = new Vector2Int(2100, 0), FurnO = new Vector2Int(2200, 0), FishO = new Vector2Int(2300, 0);
        // 작은 실내도 카메라 화면(가로 약 28칸)보다 훨씬 멀리 떨어뜨려 옆 구역이 비쳐 보이지 않게 한다

        static WorldMap map;
        static Sprite[] furnitureSprites;   // 가구 그림 (번호 = RanchGame.FurnitureNames)
        static readonly List<Vector2Int> keepClearCells = new List<Vector2Int>();        // NPC가 서면 안 되는 칸 (울타리 출입구)
        static readonly List<FacilityVisuals.Stage> facilityStages = new List<FacilityVisuals.Stage>();   // 시설 공사 단계별 장식
        static Transform worldRoot;
        static TMP_FontAsset font;
        static HorseRanchArt horseArt;
        static RanchGameRunner runner;
        static readonly List<WorldArea> areas = new List<WorldArea>();
        static readonly Dictionary<string, Sprite> props = new Dictionary<string, Sprite>();
        static int npcCount;
        // 막힌 칸(연못·건물)에 놓인 NPC를 Finish에서 옮기기 위한 목록
        static readonly List<KeyValuePair<Area, GridMover>> placedNpcs = new List<KeyValuePair<Area, GridMover>>();

        class Area
        {
            public string name;
            public Vector2Int o;
            public int w, h;
            public char[,] tiles;
            public bool[,] block;
            public Transform root;
            public readonly List<KeyValuePairRect> buildings = new List<KeyValuePairRect>();
            public readonly List<string> labels = new List<string>();
            public readonly List<Vector2> labelCells = new List<Vector2>();
            public readonly List<Vector3> lights = new List<Vector3>();          // 밤 불빛 (로컬 x, y, 반경)
            public readonly HashSet<Vector2Int> reserved = new HashSet<Vector2Int>(); // 상호작용 칸 주변 (가로등 자동 배치 금지)
        }

        static readonly List<Area> builtAreas = new List<Area>();
        static float trackStartX, trackFinishX, laneTopY;   // 영상 연출용 (BuildStadium에서 기록)
        static MerchantCamp merchantCamp;
        static BlackMarketHatch blackHatch;
        static readonly List<SpriteRenderer> nightGlows = new List<SpriteRenderer>();

        public static WorldBuildResult Build(RanchGameRunner gameRunner, HorseRanchArt art, TMP_FontAsset tmpFont)
        {
            runner = gameRunner; horseArt = art; font = tmpFont;
            areas.Clear(); props.Clear(); placedNpcs.Clear(); npcCount = 0; builtAreas.Clear(); nightGlows.Clear(); keepClearCells.Clear(); facilityStages.Clear();
            worldRoot = new GameObject("World").transform;
            map = worldRoot.gameObject.AddComponent<WorldMap>();

            // 공용 소품 스프라이트
            props["tree"] = Tree("prop_tree");
            for (int v = 0; v < 3; v++) props["grass" + v] = GrassTuft("prop_grass" + v, v);
            props["shadow_strip"] = ShadowStrip("fx_shadow_strip");
            props["hurdle"] = Hurdle("prop_hurdle");
            furnitureSprites = new Sprite[FurnitureCount];
            for (int f = 0; f < FurnitureCount; f++) furnitureSprites[f] = Furniture(f);
            props["lamp"] = Lamp("prop_lamp");
            props["glow"] = Glow("fx_glow", 64);
            props["slot"] = SlotMachine("prop_slot");
            props["wagon"] = Wagon("prop_wagon");
            props["salt"] = SaltLick("prop_saltlick");
            props["board"] = Board("prop_board");
            props["fountain"] = Fountain("prop_fountain");
            props["bench"] = Bench("prop_bench");
            props["hay"] = Hay("prop_hay");
            props["plant"] = Plant("prop_plant");
            props["table"] = Table("prop_table");
            props["shelf"] = Shelf("prop_shelf");
            props["plate"] = SignPlate("prop_signplate");
            props["bed"] = Bed("prop_bed");
            props["post"] = StallPost("prop_stallpost");
            props["trash"] = TrashBin("prop_trashbin");
            props["grave"] = Grave("prop_grave");
            props["trophy"] = Trophy("prop_trophy");

            var result = new WorldBuildResult();
            BuildTown(result);
            BuildHall();
            result.race = BuildStadium();
            BuildShop();
            BuildHome();
            BuildBarn();
            BuildResidences();
            BuildMarket();
            BuildBank();
            BuildTavern();
            BuildBreedBarn();
            BuildFurnitureShop();
            BuildFishShop();
            BuildCabin();
            BuildMaze();
            BuildJail(result);
            result.thunder = BuildForest();
            result.wild = BuildMeadow();
            result.blackEntry = BuildBlackMarket(result);
            result.hatch = blackHatch;
            result.bubble = MakeBubble();
            result.extraBubbles = new SpeechBubble[8];
            for (int i = 0; i < result.extraBubbles.Length; i++) result.extraBubbles[i] = MakeBubble();
            result.lighting = BuildNightLighting();
            result.glow = props["glow"];
            result.fatherLook = Looks.Father; result.momLook = Looks.Mom; result.playerLook = Looks.Player;
            result.trackStart = trackStartX; result.trackFinish = trackFinishX; result.laneTop = laneTopY;
            result.merchant = merchantCamp;

            UIFactory.SetArr(map, "areas", areas.ToArray());
            map.EditorSetKeepClear(keepClearCells.ToArray());
            worldRoot.gameObject.AddComponent<FacilityVisuals>().EditorSetup(runner, facilityStages.ToArray());

            // 플레이어
            var pm = Character("Player", Looks.Player, result.spawn, Vector2Int.down, 5.5f);
            pm.transform.SetParent(worldRoot, true);
            var pc = pm.gameObject.AddComponent<PlayerController>();
            pc.EditorSetup(pm, map);

            // 말 타기: 말 스프라이트(아래) + 말 위의 플레이어 사본(위). 평소엔 꺼 둠
            var mountHorse = new GameObject("MountHorse").AddComponent<SpriteRenderer>();
            mountHorse.transform.SetParent(pm.transform, false);
            mountHorse.transform.localPosition = new Vector3(0f, 0.63f, 0f);
            mountHorse.sprite = horseArt.gallopA;
            var tack = new GameObject("Tack").AddComponent<SpriteRenderer>();
            tack.transform.SetParent(mountHorse.transform, false);
            tack.sprite = horseArt.tack;
            var leg = new GameObject("RiderLeg").AddComponent<SpriteRenderer>();
            leg.transform.SetParent(mountHorse.transform, false);
            leg.sprite = horseArt.riderLeg;
            leg.color = Looks.Player.pants;
            var rider = new GameObject("Rider").AddComponent<SpriteRenderer>();
            rider.transform.SetParent(pm.transform, false);
            mountHorse.enabled = rider.enabled = tack.enabled = leg.enabled = false;
            result.mount = pm.gameObject.AddComponent<PlayerMount>();
            result.mount.EditorSetup(pm, pm.GetComponent<SpriteRenderer>(), rider, mountHorse, tack, leg, new[] { horseArt.gallopA, horseArt.gallopB });

            // 튜토리얼 길 안내: 머리 위 화살표 + 목표 표식 (가장 위에 그림)
            var guideGo = new GameObject("NavigationGuide");
            guideGo.transform.SetParent(worldRoot, false);
            var arrow = new GameObject("Arrow").AddComponent<SpriteRenderer>();
            arrow.transform.SetParent(guideGo.transform, false);
            arrow.sprite = NavArrow("nav_arrow");
            arrow.sortingOrder = 32000;
            var marker = new GameObject("Marker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(guideGo.transform, false);
            marker.sprite = NavMarker("nav_marker");
            marker.sortingOrder = 32000;
            arrow.enabled = marker.enabled = false;
            result.guide = guideGo.AddComponent<NavigationGuide>();
            result.guide.EditorSetup(pm.transform, arrow, marker);

            result.map = map;
            result.player = pc;
            result.playerMover = pm;
            return result;
        }

        // =====================================================================
        // 마을 (96 × 66)
        // =====================================================================
        static void BuildTown(WorldBuildResult result)
        {
            var a = NewArea("목장 마을", TownO, 96, 66, 'g');

            // 길: 동서 대로 + 남북 대로 + 건물 입구 골목
            Fill(a, 2, 30, 93, 31, 'r');
            Fill(a, 46, 2, 47, 63, 'r');
            foreach (int x in new[] { 8, 21, 62, 80 }) Fill(a, x, 32, x, 39, 'r');
            Fill(a, 89, 32, 89, 51, 'r'); Fill(a, 89, 51, 90, 51, 'r');
            Fill(a, 14, 20, 14, 29, 'r'); Fill(a, 5, 20, 14, 20, 'r');   // 마구간 앞
            Fill(a, 33, 19, 33, 29, 'r');                                  // 훈련장 입구
            Fill(a, 58, 17, 58, 29, 'r');                                  // 교배소
            // 광장: 분수를 가운데 둔 둥근 돌바닥 + 가장자리 꽃 띠
            for (int x = 38; x <= 55; x++)
                for (int y = 22; y <= 39; y++)
                {
                    float dx = x + 0.5f - 47f, dy = y + 0.5f - 31f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 6.6f) a.tiles[x, y] = 'p';
                    else if (d <= 7.6f && a.tiles[x, y] != 'r') a.tiles[x, y] = 'k';
                }
            Fill(a, 6, 33, 7, 37, 'k'); Fill(a, 9, 33, 10, 37, 'k');      // 집 앞 꽃밭

            // 테두리 숲
            for (int x = 0; x < a.w; x++)
                for (int y = 0; y < a.h; y++)
                {
                    bool border = x < 2 || y < 2 || x >= a.w - 2 || y >= a.h - 2;
                    if (!border) continue;
                    a.block[x, y] = true;
                    if ((x == 46 || x == 47) && y >= a.h - 2) continue;   // 북쪽 큰길 끝: 숲으로 이어지는 덤불 길
                    if ((x == 46 || x == 47) && y < 2) { a.block[x, y] = false; continue; }   // 남쪽 큰길 끝: 야생마 초원 가는 길
                    if (x < 2 && (y == 30 || y == 31)) { a.block[x, y] = false; continue; }  // 서쪽 큰길 끝: 감옥 정문
                    if (x >= a.w - 2 && y >= 25 && y <= 36) continue;     // 동쪽 큰길 끝: 강 (물로 막힘)
                    bool inner = x == 1 || y == 1 || x == a.w - 2 || y == a.h - 2;
                    if (inner || (x + y) % 2 == 0) Prop(a, "Tree", props["tree"], x + 0.5f, y, false);
                }
            int[,] trees =
            {
                { 14, 50 }, { 16, 56 }, { 24, 54 }, { 50, 52 }, { 52, 58 }, { 70, 54 }, { 78, 61 }, { 84, 56 }, { 60, 58 }, { 10, 58 },
                { 4, 48 }, { 26, 60 }, { 36, 48 }, { 24, 8 }, { 24, 14 }, { 44, 10 }, { 44, 20 }, { 50, 6 }, { 61, 24 }, { 64, 6 },
                { 4, 26 }, { 18, 24 }, { 37, 21 }, { 56, 21 }, { 92, 36 }, { 70, 36 }, { 15, 48 },
            };
            for (int i = 0; i < trees.GetLength(0); i++) Prop(a, "Tree", props["tree"], trees[i, 0] + 0.5f, trees[i, 1], true);

            // ===== 북쪽 건물 =====
            var homeDoor = BuildingAt(a, "bld_home", "집", 6, 40, 6, 5, 2, C(196, 74, 60), C(236, 220, 190), C(120, 80, 50));
            var shopDoor = BuildingAt(a, "bld_shop", "상점 · 마시장", 18, 40, 7, 5, 3, C(70, 140, 90), C(230, 214, 180), C(110, 76, 48));
            var houseA = BuildingAt(a, "bld_houseA", "주민 집", 26, 52, 6, 5, 2, C(200, 150, 60), C(236, 226, 206), C(120, 90, 60));
            var hallDoor = BuildingAt(a, "bld_hall", "마권 도박장", 56, 40, 13, 8, 6, C(120, 70, 140), C(206, 196, 214), C(190, 150, 60));
            // 경기장은 마을에서 가장 큰 건물 (도박장보다 큼)
            var stadiumDoor = BuildingAt(a, "bld_stadium", "경기장", 70, 40, 19, 11, 10, C(60, 100, 170), C(222, 222, 214), C(90, 90, 100));
            var houseB = BuildingAt(a, "bld_houseB", "주민 집", 88, 52, 6, 5, 2, C(90, 120, 170), C(236, 232, 220), C(90, 90, 110));
            Door(a, "Door_Home", homeDoor, HomeO + new Vector2Int(8, 1), Vector2Int.up);
            Door(a, "Door_Shop", shopDoor, ShopO + new Vector2Int(9, 1), Vector2Int.up);
            Door(a, "Door_Hall", hallDoor, HallO + new Vector2Int(18, 1), Vector2Int.up);
            Door(a, "Door_Stadium", stadiumDoor, StadiumO + new Vector2Int(50, 1), Vector2Int.up);
            // 주민 집 (모두 들어갈 수 있음)
            var houseC = BuildingAt(a, "bld_houseC", "주민 집", 6, 52, 6, 5, 2, C(110, 150, 90), C(238, 230, 210), C(100, 90, 70));
            var houseD = BuildingAt(a, "bld_houseD", "주민 집", 64, 50, 6, 5, 2, C(190, 110, 130), C(240, 232, 226), C(110, 80, 90));
            Door(a, "Door_HouseA", houseA, HouseAO + new Vector2Int(7, 1), Vector2Int.up);
            Door(a, "Door_HouseB", houseB, HouseBO + new Vector2Int(7, 1), Vector2Int.up);
            Door(a, "Door_HouseC", houseC, HouseCO + new Vector2Int(7, 1), Vector2Int.up);
            Door(a, "Door_HouseD", houseD, HouseDO + new Vector2Int(7, 1), Vector2Int.up);
            Fill(a, 8, 49, 45, 49, 'r'); Fill(a, 8, 50, 8, 51, 'r'); Fill(a, 28, 50, 28, 51, 'r');      // 북쪽 골목
            Fill(a, 48, 49, 66, 49, 'r');
            // 시장 (광장 북쪽)
            // 시장 (경기장 북쪽으로 옮김: 북쪽 건물 줄이 너무 붙어 있어서)
            var marketDoor = BuildingAt(a, "bld_market", "시장", 74, 52, 9, 6, 6, C(220, 140, 50), C(244, 232, 206), C(140, 90, 50));
            Door(a, "Door_Market", marketDoor, MarketO + new Vector2Int(11, 1), Vector2Int.up);
            Fill(a, 80, 51, 89, 51, 'r');
            // 시장이 있던 자리: 작은 꽃밭 + 벤치
            Fill(a, 26, 41, 32, 43, 'k'); BenchAt(a, 29, 42);

            // 연못 (북쪽)
            Fill(a, 33, 51, 45, 59, 'k');
            Fill(a, 34, 52, 44, 58, 'v');
            BlockRect(a, 34, 52, 44, 58);
            Pond(a, 34, 52, 44, 58, new Vector2Int(44, 52));                // 오른쪽 아래 구석 물속에 금화 주머니 (마을의 유일한 호수: 낚시 · 물수제비 · 말 씻기기)
            BenchAt(a, 39, 50); BenchAt(a, 46, 55);

            // ===== 남쪽: 목장 + 마구간 =====
            FenceRect(a, 4, 4, 22, 18);
            OpenFence(a, 4, 4, 22, 18, 13, 14);   // 방목장 안은 걸어 다닐 수 있음 (위쪽 문)
            Prop(a, "Hay", props["hay"], 8.5f, 7, false); Prop(a, "Hay", props["hay"], 18.5f, 14, false);
            Prop(a, "Hay", props["hay"], 12.5f, 11, true);
            Interact(a, "PastureHay", InteractKind.PastureHay, "건초 더미 (말들에게 먹이 주기)", null, new[] { G(a, 12, 11) }, false, Vector2Int.zero, Vector2Int.zero);
            Fill(a, 13, 19, 14, 19, 'r');
            AddRanchHorses("PaddockHorses", PaddockHorses.Mode.Pasture, new RectInt(5, 5, 16, 12), null, 8);
            foreach (var gc in new[] { new Vector2Int(13, 17), new Vector2Int(14, 17), new Vector2Int(13, 18), new Vector2Int(14, 18), new Vector2Int(13, 19), new Vector2Int(14, 19) }) keepClearCells.Add(gc);
            // 목초지 확장 단계 장식: 1 소금 핥이 / 2 건초 더 / 3 마차
            Stage(FacilityId.Pasture, 1, Prop(a, "Up_Salt", props["salt"], 7.5f, 15, false).gameObject);
            Stage(FacilityId.Pasture, 2, Prop(a, "Up_Hay", props["hay"], 19.5f, 6, false).gameObject);
            Stage(FacilityId.Pasture, 3, Prop(a, "Up_Wagon", props["wagon"], 18.5f, 16, false).gameObject);
            var barnDoor = BuildingAt(a, "bld_barn", "마구간", 6, 21, 7, 5, 3, C(150, 60, 50), C(186, 140, 96), C(96, 64, 40));
            // 마구간 개량 단계마다 외관 덧그림 (1 꽃상자 · 등불 / 2 새 처마 · 환기탑 / 3 금빛 문장 · 돌 기단 · 깃발)
            for (int lv = 1; lv <= 3; lv++)
            {
                var up = PlaceSprite(a.root, "bld_barn_up" + lv, BarnUpgrade(lv, 3), new Vector3(6f, 21f, 0f), 21f);
                up.sortingOrder += 2 + lv;
                Stage(FacilityId.StableRoom, lv, up.gameObject);
            }
            Door(a, "Door_Barn", barnDoor, BarnO + new Vector2Int(12, 1), Vector2Int.up);
            Sign(a.root, "목장", new Vector3(13.5f, 19.4f, 0f), 1.6f, 200, 4.2f);

            // 훈련장
            FenceRect(a, 26, 4, 40, 18);
            Fill(a, 27, 5, 39, 17, 'd'); Fill(a, 29, 7, 37, 15, 'g');
            OpenFence(a, 26, 4, 40, 18, 35, 35);
            Fill(a, 35, 19, 35, 19, 'r');   // 훈련장 안에 들어가 같이 훈련
            Prop(a, "Hurdle", props["hurdle"], 33.5f, 11, true);
            // 훈련 장비 단계 장식: 1 · 2 허들 추가 / 3 출발 깃대
            Stage(FacilityId.TrainingGear, 1, Prop(a, "Up_Hurdle1", props["hurdle"], 31.5f, 9, false).gameObject);
            Stage(FacilityId.TrainingGear, 2, Prop(a, "Up_Hurdle2", props["hurdle"], 35.5f, 13, false).gameObject);
            Stage(FacilityId.TrainingGear, 3, Prop(a, "Up_Lamp", props["lamp"], 27.5f, 17, false).gameObject);
            // 훈련 중인 말이 안쪽 잔디에서 대기 (앞에서 E로 타고 트랙을 돌면 같이 훈련)
            AddRanchHorses("TrainingHorses", PaddockHorses.Mode.Training, new RectInt(29, 7, 9, 9),
                new[] { new Vector2Int(30, 14), new Vector2Int(32, 14), new Vector2Int(34, 14), new Vector2Int(36, 14), new Vector2Int(30, 8), new Vector2Int(36, 8) }, 6);
            foreach (var gc in new[] { new Vector2Int(35, 17), new Vector2Int(35, 18), new Vector2Int(35, 19), new Vector2Int(34, 19), new Vector2Int(36, 19) }) keepClearCells.Add(gc);
            Sign(a.root, "훈련 중인 말을 타고 트랙 3바퀴 = 같이 훈련", new Vector3(33.5f, 3.2f, 0f), 7f, 200, 2.6f);
            AddTrackRunner(a.root, new Rect(27.6f, 5.6f, 11.8f, 11.8f), 4f, 0f);
            AddTrackRunner(a.root, new Rect(27.6f, 5.6f, 11.8f, 11.8f), 3.4f, 20f);
            Npc(a, "Trainer", Looks.Trainer, 33, 19, Vector2Int.down, null, InteractKind.Training, "트레이너 김코치",
                "오늘은 어떤 훈련을 시킬까? 훈련비는 스탯이 높을수록 비싸.", "근성 훈련 해봤어? 막판 스퍼트에서 차이가 난다고.", "단거리는 스피드와 반응속도, 장거리는 체력과 지능이 핵심이야.");
            Sign(a.root, "훈련장", new Vector3(33.5f, 19.4f + 0.9f, 0f), 2f, 200, 4.2f);

            // 교배소
            var breedDoor = BuildingAt(a, "bld_breed", "교배소", 54, 10, 9, 6, 4, C(60, 150, 150), C(240, 236, 224), C(90, 120, 120));
            Door(a, "Door_Breed", breedDoor, BreedO + new Vector2Int(11, 1), Vector2Int.up);
            Fill(a, 58, 17, 63, 17, 'r'); Fill(a, 63, 9, 63, 17, 'r'); Fill(a, 58, 9, 63, 9, 'r');   // 북쪽 길에서 동쪽으로 돌아 남쪽 문까지

            // 동쪽 공원 + 가구점 (호수는 북쪽 연못 하나만)
            var furnDoor = BuildingAt(a, "bld_furniture", "가구점", 70, 9, 6, 5, 2, C(150, 100, 60), C(236, 222, 196), C(110, 76, 48));
            Door(a, "Door_Furniture", furnDoor, FurnO + new Vector2Int(8, 1), Vector2Int.up);
            Fill(a, 63, 8, 72, 8, 'r');
            Fill(a, 66, 18, 68, 20, 'k'); Fill(a, 79, 5, 81, 7, 'k'); Fill(a, 69, 15, 76, 16, 'k');
            BenchAt(a, 68, 5); BenchAt(a, 78, 16); BenchAt(a, 72, 18);
            LampAt(a, 80.5f, 12); LampAt(a, 66.5f, 14);

            // 숨은 오두막 숲: 밖에선 빽빽한 숲으로만 보이고, 나무 하나가 통과되는 비밀 길 (들어가야 오두막이 보임)
            for (int x = 84; x <= 93; x++)
                for (int y = 2; y <= 12; y++)
                {
                    if (x != 84 && y != 12 && (x + y) % 2 != 0) { a.block[x, y] = true; continue; }
                    a.block[x, y] = true;
                    Prop(a, "Tree", props["tree"], x + 0.5f, y, false);
                }
            Door(a, "Door_Cabin", G(a, 84, 7), CabinO + new Vector2Int(9, 1), Vector2Int.up);   // 비밀 통로 (나무처럼 보이지만 지나갈 수 있음)

            // ===== 광장 (둥근 광장: 가운데 분수, 사방으로 길) =====
            Prop(a, "Fountain", props["fountain"], 46f, 30f, false, 2, 2);
            BlockRect(a, 46, 30, 47, 31);
            Interact(a, "Fountain", InteractKind.Fountain, "광장 분수", null, Cells(a, 46, 30, 47, 31), false, Vector2Int.zero, Vector2Int.zero);
            var board = Prop(a, "Bulletin", props["board"], 43.5f, 34, true);
            Interact(a, "Bulletin", InteractKind.Bulletin, "마을 게시판", null, new[] { G(a, 43, 34) }, false, Vector2Int.zero, Vector2Int.zero);
            Sign(a.root, "게시판", new Vector3(43.5f, 35.75f, 0f), 1.6f, board.sortingOrder + 2, 4.2f);
            // 주민 의뢰 게시판 (마을 생활 2)
            var reqBoard = Prop(a, "RequestBoard", props["board"], 50.5f, 34, true);
            Interact(a, "RequestBoard", InteractKind.RequestBoard, "의뢰 게시판", null, new[] { G(a, 50, 34) }, false, Vector2Int.zero, Vector2Int.zero);
            Sign(a.root, "의뢰", new Vector3(50.5f, 35.75f, 0f), 1.4f, reqBoard.sortingOrder + 2, 4.2f);
            Label(a, "의뢰", 50, 36);
            foreach (var p in new[] { new Vector2Int(42, 26), new Vector2Int(51, 26), new Vector2Int(41, 31), new Vector2Int(52, 31) })
                LampAt(a, p.x + 0.5f, p.y);
            BenchAt(a, 44, 26); BenchAt(a, 49, 26);

            // ===== 추모 언덕 (북서쪽): 아버지의 묘. 엔딩 때 트로피가 놓인다 =====
            Fill(a, 21, 50, 21, 57, 'r');
            Fill(a, 18, 58, 24, 62, 'k');
            var graveSr = Prop(a, "FatherGrave", props["grave"], 21.5f, 61, true);
            Interact(a, "Grave", InteractKind.Grave, "아버지의 묘", null, new[] { G(a, 21, 61) }, false, Vector2Int.zero, Vector2Int.zero);
            var trophy = Prop(a, "Trophy", props["trophy"], 22.6f, 60.9f, false);
            a.block[22, 61] = true;
            trophy.enabled = false;
            var momAtGrave = Character("MemorialMom", Looks.Mom, G(a, 19, 60), Vector2Int.right, 3f);
            momAtGrave.transform.SetParent(a.root, true);
            momAtGrave.gameObject.SetActive(false);
            var memorial = graveSr.gameObject.AddComponent<MemorialSite>();
            memorial.EditorSetup(trophy, G(a, 21, 60), momAtGrave.gameObject);
            result.memorial = memorial;
            Sign(a.root, "추모 언덕", new Vector3(21.5f, 63.2f, 0f), 2.4f, YSort.Order(62f) + 5, 4.2f);
            BenchAt(a, 18, 59);

            // ===== 은행 (광장 북서쪽, 시장과 북쪽 큰길 사이): 아버지의 빚. 큰길(x46~47)을 막지 않게 서쪽에 둠 =====
            // 은행: 시장 · 주민 집보다 크고 도박장보다는 작게
            var bankDoor = BuildingAt(a, "bld_bank", "은행", 35, 40, 10, 7, 5, C(70, 80, 110), C(226, 222, 210), C(200, 170, 80));
            Door(a, "Door_Bank", bankDoor, BankO + new Vector2Int(8, 1), Vector2Int.up);
            Fill(a, 40, 32, 40, 39, 'r');

            // ===== 주점 (대로 남쪽, 동쪽 공원 위): 손님들이 경주 소문을 흘림 =====
            var tavernDoor = BuildingAt(a, "bld_tavern", "주점", 66, 23, 10, 6, 4, C(150, 80, 40), C(196, 150, 100), C(90, 56, 30));
            Door(a, "Door_Tavern", tavernDoor, TavernO + new Vector2Int(11, 1), Vector2Int.up);
            Fill(a, 64, 22, 64, 29, 'r'); Fill(a, 64, 22, 70, 22, 'r');
            LampAt(a, 65.5f, 24);

            // ===== 북쪽 큰길 끝 가시덤불: 길이 숲으로 이어지다 덤불에 막힘. 그랑프리 우승 후 깊은 숲(천둥)으로 =====
            Fill(a, 46, 64, 47, 65, 'r');
            var thicket = Thicket("prop_thicket");
            Prop(a, "Thicket", thicket, 46.5f, 64, true); Prop(a, "Thicket", thicket, 47.5f, 64, true);
            Prop(a, "Thicket", thicket, 46.5f, 65, false); Prop(a, "Thicket", thicket, 47.5f, 65, false);
            Interact(a, "Thicket", InteractKind.Thicket, "가시덤불", null, Cells(a, 46, 64, 47, 64), false, ForestO + new Vector2Int(11, 1), Vector2Int.up);
            Sign(a.root, "깊은 숲", new Vector3(49.6f, 63.4f, 0f), 1.9f, YSort.Order(63f) + 5, 4.2f);
            Label(a, "덤불", 47, 62);

            // ===== 쓰레기통 8개 (번호 = BalanceConfig.trashBinValues 인덱스) =====
            int[,] bins = { { 44, 38 }, { 26, 33 }, { 55, 33 }, { 72, 33 }, { 80, 18 }, { 16, 22 }, { 49, 50 }, { 35, 21 } };
            for (int i = 0; i < bins.GetLength(0); i++) TrashBinAt(a, i, bins[i, 0], bins[i, 1]);

            // ===== 주민 =====
            string[] chatter =
            {
                "오늘 경주 마권 샀어? 도박장은 북쪽에 전구 간판이 번쩍이는 건물이야.",
                "적중한 마권은 도박장 교환소에서 돈으로 바꿔줘. 잊지 마!",
                "삼쌍승식 맞추면 대박이래. 근데 336가지 중 하나라니…",
                "말이 피곤하면 경주에서 느려진다더라. 마구간에서 쉬게 해.",
                "경기장 진행요원한테 말 걸면 트랙에서 경주를 볼 수 있어.",
                "7일마다 대상경주가 열려. 상금이 세 배라니까!",
                "광장 게시판에 어제 우승마랑 내일 나올 말 정보가 붙어.",
                "분수에 동전 던지면 그날 마권 운이 좋아진대.",
                "집 침대에서 자면 다음 날이 돼. 안 본 경주는 알아서 진행돼.",
                "동쪽 공원 끝 숲속에 도박 고수가 산다더라. 나무 사이로 길이 있대.",
                "Shift 누르면 뛸 수 있어. 마을이 넓으니까 M 키로 지도를 봐.",
                "업적은 J 키, 인벤토리는 Tab 키로 볼 수 있대.",
                "시장 고급 사료는 먹이면 스탯이 영구히 오른대. 하루에 살 수 있는 개수는 정해져 있지만.",
                "쓰레기통 뒤지는 사람 봤어? E를 엄청 빨리 누르더라. 가끔 돈도 나온다나?",
                "벤치에 앉아 있으면 별별 소문이 다 들려.",
                "주운 쓰레기는 아무 데나 버리면 안 돼! 쓰레기통에만 버려.",
            };
            for (int i = 0; i < 8; i++) Npc(a, "Walker", Looks.Town(i), 6 + i * 11, 30 + (i % 2), Vector2Int.left, new RectInt(3, 29, 90, 4), InteractKind.Talk, Looks.TownName(i), chatter);
            for (int i = 0; i < 3; i++) Npc(a, "PlazaWalker", Looks.Town(8 + i), 42 + i * 4, 28 + i, Vector2Int.down, new RectInt(40, 25, 14, 12), InteractKind.Talk, Looks.TownName(8 + i), chatter);
            for (int i = 0; i < 3; i++) Npc(a, "ParkWalker", Looks.Town(11 + i), 67 + i * 5, 6 + i * 5, Vector2Int.right, new RectInt(66, 4, 17, 20), InteractKind.Talk, Looks.TownName(11 + i), chatter);
            for (int i = 0; i < 3; i++) Npc(a, "NorthWalker", Looks.Town(14 + i), 12 + i * 25, 50 + i * 3, Vector2Int.down, new RectInt(4, 49, 86, 12), InteractKind.Talk, Looks.TownName(14 + i), chatter);
            for (int i = 0; i < 2; i++) Npc(a, "SouthWalker", Looks.Town(17 + i), 20 + i * 24, 22, Vector2Int.right, new RectInt(4, 19, 60, 10), InteractKind.Talk, Looks.TownName(17 + i), chatter);

            Label(a, "집", 9, 46); Label(a, "상점", 21.5f, 46); Label(a, "도박장", 62.5f, 49); Label(a, "경기장", 79.5f, 48);
            Label(a, "목장", 13, 11); Label(a, "마구간", 9.5f, 27); Label(a, "훈련장", 33.5f, 11); Label(a, "교배소", 58.5f, 13);
            Label(a, "광장", 46.5f, 30); Label(a, "공원", 73, 20); Label(a, "연못", 39, 55); Label(a, "시장", 29.5f, 47);
            Label(a, "추모 언덕", 21, 60); Label(a, "은행", 40f, 48);

            BuildRoadEnds(a);
            // 수상한 사람: 도둑 (날마다 나올 수도 있고 안 나올 수도), 후드 쓴 소문꾼 (암시장 · 괴도 떡밥)
            Npc(a, "Thief", Looks.Thief, 44, 33, Vector2Int.down, new RectInt(36, 26, 22, 12), InteractKind.Thief, "수상한 사람", "…");
            Npc(a, "Whisperer", Looks.Hood, 84, 22, Vector2Int.left, null, InteractKind.Talk, "후드 쓴 사람",
                "화가 양반 집 책상… 밀어 본 적 있나? 흐흐.",
                "밤이 깊어도 잠들지 않는 곳이 있지. 지상엔 없는 곳.",
                "요즘 '수상한 사람'이 지갑을 노린다더군. 바짝 붙지 마. 털리면 바로 쫓아가.",
                "전설의 괴도는 은퇴하고 땅속에서 산다는 얘기가 있어. 돈만 주면 기술도 가르친대.",
                "도둑은 훔치고 나면 꼭 달아나. 뛰면 따라잡을 수 있지. 붙잡으면 경비대가 현상금을 준다네.",
                "암시장 약은 말을 빠르게 하지. 대신 심장이 버틸지는 몰라.");
            RoadLamps(a, 8f);
            result.spawn = HomeO + new Vector2Int(3, 5);   // 새 게임은 집 안(침대 옆)에서 시작
            Finish(a);
        }

        // =====================================================================
        // 도박장 내부 (36 × 20)
        // =====================================================================
        static void BuildHall()
        {
            var a = NewArea("마권 도박장", HallO, 36, 20, 'c');
            Walls(a);
            Opening(a, 18, 0); Opening(a, 35, 9);

            Counter(a, "BetCounter", 3, 14, 8, C(214, 176, 120), C(150, 40, 48));
            BlockRect(a, 3, 14, 10, 16);
            Interact(a, "BetCounter", InteractKind.BetCounter, "마권 판매소", null, Cells(a, 3, 14, 10, 14), false, Vector2Int.zero, Vector2Int.zero);
            Npc(a, "BetClerk", Looks.Clerk, 6, 15, Vector2Int.down, null, InteractKind.BetCounter, "마권 판매소", "어서 오세요, 마권 판매소입니다.");
            Sign(a.root, "마권 판매소", new Vector3(a.o.x + 7f, 18.55f, 0f), 3.2f, 100, 4.2f);

            Counter(a, "ExchangeCounter", 25, 14, 8, C(214, 176, 120), C(40, 90, 60));
            BlockRect(a, 25, 14, 32, 16);
            Interact(a, "ExchangeCounter", InteractKind.Exchange, "교환소", null, Cells(a, 25, 14, 32, 14), false, Vector2Int.zero, Vector2Int.zero);
            Npc(a, "ExchangeClerk", Looks.Clerk2, 28, 15, Vector2Int.down, null, InteractKind.Exchange, "교환소", "적중 마권을 주시면 바로 바꿔 드려요.");
            Sign(a.root, "교환소", new Vector3(a.o.x + 29f, 18.55f, 0f), 2.4f, 100, 4.2f);

            // 배당 전광판 (벽) → 마권 판매소 창을 '보기'로 연다
            var oddsSprite = OddsBoard("prop_oddsboard", 8);
            var ob = PlaceSprite(a.root, "OddsBoard", oddsSprite, new Vector3(a.o.x + 14f, a.o.y + 17.6f, 0f), 18.5f);
            ob.sortingOrder = YSort.Order(a.o.y + 19f);
            Interact(a, "OddsBoard", InteractKind.BetCounter, "배당 전광판", null, Cells(a, 14, 18, 21, 18), false, Vector2Int.zero, Vector2Int.zero);

            foreach (int x in new[] { 6, 14, 22, 29 }) { Prop(a, "Table", props["table"], x, 6f, false, 2, 1); BlockRect(a, x, 6, x + 1, 6); }
            Prop(a, "Plant", props["plant"], 1.5f, 1, true); Prop(a, "Plant", props["plant"], 34.5f, 1, true);
            Prop(a, "Plant", props["plant"], 1.5f, 16, true); Prop(a, "Plant", props["plant"], 34.5f, 16, true);

            Npc(a, "HallStaff", Looks.Staff, 33, 10, Vector2Int.left, null, InteractKind.HallStaff, "진행요원",
                new[] { "경기장으로 안내해 드릴까요? 오른쪽 통로로도 바로 갈 수 있어요." }, StadiumO + new Vector2Int(50, 5), Vector2Int.up);
            Npc(a, "Tipster", Looks.Tipster, 2, 8, Vector2Int.right, null, InteractKind.Tipster, "정보통");
            string[] gamblers =
            {
                "어제 삼쌍승 하나 차이로 놓쳤어… 다 잡았는데!",
                "배당이 낮은 말은 다들 거기 걸었다는 뜻이야. 그만큼 덜 받지.",
                "연승식은 3위 안에만 들면 돼. 초보는 이걸로 시작해.",
                "전광판 배당은 사람들이 돈 걸 때마다 바뀐다고.",
                "적중 마권은 교환소에서 바꿔야 돈이 돼. 주머니에 넣어 두면 그냥 종이야.",
                "숲속 고수 영감 말은 셋 중 하나만 맞는다더라. 어느 게 맞는지는 모르고.",
            };
            for (int i = 0; i < 10; i++) Npc(a, "Gambler", Looks.Town(20 + i), 4 + i * 3, 2 + (i % 3) * 3, Vector2Int.up, new RectInt(HallO.x + 2, 2, 32, 8), InteractKind.Talk, "손님", gamblers);

            // 슬롯머신: 왼쪽 5대 · 오른쪽 5대 (아래에서 위를 보고 E)
            foreach (int x in new[] { 3, 4, 5, 6, 7, 28, 29, 30, 31, 32 })
            {
                Prop(a, "Slot", props["slot"], x + 0.5f, 11, true);
                Interact(a, "Slot_" + x, InteractKind.SlotMachine, "슬롯머신", null, new[] { G(a, x, 11) }, false, Vector2Int.zero, Vector2Int.zero);
            }
            Npc(a, "SlotPlayer", Looks.Town(30), 4, 10, Vector2Int.up, null, InteractKind.Talk, "슬롯 손님", "잠깐, 지금 느낌이 왔어. 말 시키지 마!", "옆 기계가 비었어. 너도 한 판 해 봐.");
            Npc(a, "SlotPlayer", Looks.Town(31), 31, 10, Vector2Int.up, null, InteractKind.Talk, "슬롯 손님", "체리 두 개면 본전 조금 넘게 나와.", "7 세 개는 150배래. 평생 한 번 볼까 말까지.");
            Label(a, "슬롯머신", 5, 12.5f); Label(a, "슬롯머신", 30, 12.5f);

            Door(a, "Exit", G(a, 18, 0), TownO + new Vector2Int(62, 39), Vector2Int.down);
            Door(a, "ToStadium", G(a, 35, 9), StadiumO + new Vector2Int(1, 6), Vector2Int.right);
            Sign(a.root, "경기장 >", new Vector3(a.o.x + 33.5f, 11.4f, 0f), 2f, 200, 4.2f);
            Label(a, "마권 판매소", 7, 13); Label(a, "교환소", 29, 13); Label(a, "전광판", 18, 17); Label(a, "경기장 통로", 33, 9); Label(a, "출구", 18, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 경기장 (100 × 32): 아래쪽 관람석, 위쪽 8레인 트랙
        // =====================================================================
        static WorldRaceView BuildStadium()
        {
            var a = NewArea("경기장", StadiumO, 100, 32, 'p');
            Fill(a, 0, 10, 99, 10, 'l');
            Fill(a, 0, 11, 99, 18, 'd');     // 8레인
            Fill(a, 0, 19, 99, 19, 'l');
            Fill(a, 0, 20, 99, 21, 't');
            Fill(a, 0, 22, 99, 31, 's');
            BlockRect(a, 0, 10, 99, 31);
            for (int y = 0; y <= 9; y++) { Set(a, 0, y, 'T'); Set(a, 99, y, 'T'); }
            for (int x = 0; x < 100; x++) Set(a, x, 0, 'T');
            BlockEdge(a, 9);
            Opening(a, 50, 0); Opening(a, 0, 6);

            // 트랙 설비: 출발 게이트, 결승선, 간판
            var gate = PlaceSprite(a.root, "StartGate", StartGate("prop_startgate", 8), new Vector3(a.o.x + 4f, 11f, 0f), 11f);
            gate.sortingOrder = YSort.Order(19.2f);
            var fin = PlaceSprite(a.root, "FinishLine", FinishPole("prop_finish", 8), new Vector3(a.o.x + 94.5f, 11f, 0f), 11f);
            fin.sortingOrder = YSort.Order(10.6f);
            Sign(a.root, "출발", new Vector3(a.o.x + 4.8f, 20.6f, 0f), 1.6f, YSort.Order(10f), 4.2f);
            Sign(a.root, "결승", new Vector3(a.o.x + 94.8f, 21.2f, 0f), 1.6f, YSort.Order(10f), 4.2f);
            var race = AddWorldRace(a.root, a.o.x + 5.2f, a.o.x + 94.8f, 18.5f);
            trackStartX = a.o.x + 5.2f; trackFinishX = a.o.x + 94.8f; laneTopY = 18.5f;

            // 출전 접수
            Counter(a, "EntryDesk", 8, 6, 6, C(214, 176, 120), C(60, 100, 170));
            BlockRect(a, 8, 6, 13, 7);
            Interact(a, "EntryDesk", InteractKind.Entry, "출전 접수", null, Cells(a, 8, 6, 13, 6), false, Vector2Int.zero, Vector2Int.zero);
            Npc(a, "EntryClerk", Looks.Clerk, 10, 7, Vector2Int.down, null, InteractKind.Entry, "출전 접수", "출전 접수처입니다. 내 말을 오늘 경주에 등록할 수 있어요.");
            Sign(a.root, "출전 접수", new Vector3(a.o.x + 11f, 9.2f, 0f), 2.6f, YSort.Order(9f), 4.2f);

            // 진행요원: 관람석 가운데, 레일과 떨어진 곳에 서서 안내
            Npc(a, "RaceStaff", Looks.Staff, 50, 6, Vector2Int.down, null, InteractKind.RaceStaff, "진행요원", "경주 관람 안내입니다.");
            Sign(a.root, "경주 관람", new Vector3(a.o.x + 50.5f, 8.6f, 0f), 2.6f, YSort.Order(9f), 4.2f);

            // 라이벌: 흑철 목장주 도철 (스토리)
            Npc(a, "Rival", Looks.Rival, 30, 6, Vector2Int.down, null, InteractKind.Talk, "흑철 목장주 도철", "흥.");

            var bb = Prop(a, "Bulletin", props["board"], 62.5f, 7, true);
            Interact(a, "Bulletin", InteractKind.Bulletin, "경기 게시판", null, new[] { G(a, 62, 7) }, false, Vector2Int.zero, Vector2Int.zero);
            Sign(a.root, "게시판", new Vector3(a.o.x + 62.5f, 8.75f, 0f), 1.6f, bb.sortingOrder + 2, 4.2f);
            // 기록실: 트로피 진열장 (K 키로도 열림)
            Prop(a, "RecordShelf", props["shelf"], 24f, 7, true);
            var cup = PlaceSprite(a.root, "RecordTrophy", props["trophy"], new Vector3(a.o.x + 24.5f, 8.7f, 0f), 6.9f);
            cup.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            Interact(a, "Records", InteractKind.Records, "기록실 (트로피 진열장)", null, new[] { G(a, 24, 7) }, false, Vector2Int.zero, Vector2Int.zero);
            Sign(a.root, "기록실", new Vector3(a.o.x + 24.5f, 10.1f, 0f), 1.8f, YSort.Order(9f), 4.2f);
            Label(a, "기록실", 24, 8.5f);
            for (int x = 68; x <= 92; x += 3) { BenchAt(a, x, 3); BenchAt(a, x, 6); }
            for (int x = 18; x <= 40; x += 4) BenchAt(a, x, 3);

            string[] fans =
            {
                "와! 저 말 봐, 막판에 치고 나오잖아!",
                "진행요원한테 말하면 바로 발주해. 마권은 미리 사 둬.",
                "내 말이 없어도 경주는 매일 열려. 구경하는 재미가 쏠쏠하지.",
                "장거리는 체력 없으면 막판에 다 퍼져.",
                "출발 게이트에서 한 줄로 서 있다가 일제히 튀어나가는 게 장관이야.",
            };
            for (int i = 0; i < 14; i++) Npc(a, "Fan", Looks.Town(26 + i), 12 + i * 6, 2 + (i % 2) * 2, Vector2Int.up, new RectInt(StadiumO.x + 2, 1, 94, 5), InteractKind.Talk, "관중", fans);
            Npc(a, "Vendor", Looks.Vendor, 40, 6, Vector2Int.down, null, InteractKind.Talk, "간식 장수",
                "핫도그 팔아요… 는 농담이고, 오늘 바람이 좋네요.", "경주 보기 전엔 꼭 마권부터! 발주하면 마감이에요.");

            Door(a, "Exit", G(a, 50, 0), TownO + new Vector2Int(80, 39), Vector2Int.down);
            Door(a, "ToHall", G(a, 0, 6), HallO + new Vector2Int(34, 9), Vector2Int.left);
            Sign(a.root, "< 도박장", new Vector3(a.o.x + 1.6f, 7.4f, 0f), 2f, 200, 4.2f);
            Label(a, "트랙", 50, 15); Label(a, "진행요원", 50, 5); Label(a, "출전 접수", 11, 5); Label(a, "출발", 5, 20); Label(a, "결승", 94, 20); Label(a, "도박장 통로", 2, 6);
            // 밤: 관중석 조명탑이 트랙과 통로를 비춤
            for (int x = 8; x < 100; x += 18) { a.lights.Add(new Vector3(x, 5f, 5f)); a.lights.Add(new Vector3(x + 9, 18f, 7f)); }
            Finish(a);
            return race;
        }

        // =====================================================================
        // 상점 (18 × 12)
        // =====================================================================
        static void BuildShop()
        {
            var a = NewArea("상점 · 마시장", ShopO, 18, 12, 'w');
            Walls(a);
            Opening(a, 9, 0);
            Counter(a, "ShopCounter", 5, 7, 8, C(214, 176, 120), C(70, 140, 90));
            BlockRect(a, 5, 7, 12, 9);
            Interact(a, "ShopCounter", InteractKind.Shop, "상점 카운터", null, Cells(a, 5, 7, 12, 7), false, Vector2Int.zero, Vector2Int.zero);
            Npc(a, "Shopkeeper", Looks.Shopkeeper, 8, 8, Vector2Int.down, null, InteractKind.Shop, "상점 주인",
                "어서 오세요! 치료약, 영양제, 에너지 드링크 있어요. 마시장 말도 소개해 드리죠.");
            for (int i = 0; i < 3; i++) { ShelfAt(a, 1 + i, 9, -1, ShopShelfLines); ShelfAt(a, 14 + i, 9, -1, ShopShelfLines); }
            Prop(a, "Plant", props["plant"], 1.5f, 1, true); Prop(a, "Plant", props["plant"], 16.5f, 1, true);
            Npc(a, "HorseDealer", Looks.Dealer, 15, 4, Vector2Int.left, null, InteractKind.Shop, "마시장 상인",
                "블라인드 마시장이오. 능력치는 사 봐야 알지. 그게 묘미 아니겠소?", "한 능력치만 10 넘는 특화마를 모으는 사람도 있다더군.");
            Npc(a, "Customer", Looks.Town(34), 4, 3, Vector2Int.right, new RectInt(ShopO.x + 2, 1, 10, 4), InteractKind.Talk, "손님",
                "영양제 먹이고 훈련하면 성장이 1.5배래.", "에너지 드링크는 훈련 시간을 반으로 줄여 줘.");
            Door(a, "Exit", G(a, 9, 0), TownO + new Vector2Int(21, 39), Vector2Int.down);
            Label(a, "카운터", 8.5f, 6); Label(a, "출구", 9, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 집 (16 × 11): 침대에서 자면 다음 날
        // =====================================================================
        static void BuildHome()
        {
            var a = NewArea("우리 집", HomeO, 16, 11, 'w');
            Walls(a);
            Opening(a, 8, 0);
            Fill(a, 5, 3, 10, 6, 'u');
            PlaceSprite(a.root, "Bed", props["bed"], new Vector3(a.o.x + 2f, 6f, 0f), 6f);
            BlockRect(a, 2, 6, 2, 7);
            Interact(a, "Bed", InteractKind.Sleep, "침대 (잠자기)", null, Cells(a, 2, 6, 2, 7), false, G(a, 3, 6), Vector2Int.down);
            Prop(a, "Table", props["table"], 7f, 5f, false, 2, 1); BlockRect(a, 7, 5, 8, 5);
            Interact(a, "Desk", InteractKind.HomeDesk, "책상 (메모 · 집 꾸미기)", null, Cells(a, 7, 5, 8, 5), false, Vector2Int.zero, Vector2Int.zero);
            ShelfAt(a, 12, 8, (int)SecretId.HomeShelf, BookLines); ShelfAt(a, 13, 8, -1, BookLines);
            var decor = a.root.gameObject.AddComponent<HomeDecor>();
            decor.EditorSetup(runner, map, HomeO, new Vector2Int(a.w, a.h), new[] { new Vector2Int(8, 1), new Vector2Int(7, 1), new Vector2Int(9, 1) }, furnitureSprites);
            Prop(a, "Plant", props["plant"], 14.5f, 1, true);
            Npc(a, "Mom", Looks.Mom, 12, 4, Vector2Int.left, new RectInt(HomeO.x + 10, 2, 4, 4), InteractKind.Talk, "엄마",
                "일찍 자야 내일 경주를 보지!", "돈은 아껴 쓰렴. 마권은 적당히!", "침대에서 자면 하루가 지나간단다.");
            Door(a, "Exit", G(a, 8, 0), TownO + new Vector2Int(8, 39), Vector2Int.down);
            Label(a, "침대", 2.5f, 8.5f); Label(a, "출구", 8, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 마구간 (24 × 12): 칸마다 내 말 + 마구간지기
        // =====================================================================
        static void BuildBarn()
        {
            var a = NewArea("마구간", BarnO, 24, 12, 'h');
            Walls(a);
            Opening(a, 12, 0);
            // 마구간 칸 8개 (위쪽), 기둥과 말
            BlockRect(a, 2, 6, 19, 9);
            var horses = new SpriteRenderer[8];
            var plates = new TMP_Text[8];
            for (int i = 0; i <= 8; i++) PlaceSprite(a.root, "StallPost", props["post"], new Vector3(a.o.x + 2f + i * 2f, 6f, 0f), 5.9f);
            for (int i = 0; i < 8; i++)
            {
                var h = new GameObject("StallHorse_" + i);
                h.transform.SetParent(a.root, false);
                h.transform.position = new Vector3(a.o.x + 3f + i * 2f, 7.3f, 0f);
                h.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                horses[i] = h.AddComponent<SpriteRenderer>();
                horses[i].sprite = horseArt.gallopA;
                horses[i].sortingOrder = YSort.Order(6.5f);
                HorseShadow(h);
                plates[i] = Sign(a.root, "빈 칸", new Vector3(a.o.x + 3f + i * 2f, 5.5f, 0f), 1.9f, YSort.Order(5f), 2.4f);
            }
            // 칸마다 상호작용: 내 말 쓰다듬기 · 이름 바꾸기 · 타고 나가기 (아래 줄에서 위를 보고 E)
            for (int i = 0; i < 8; i++)
            {
                var st = Interact(a, "Stall_" + i, InteractKind.StallHorse, "말 돌보기 (" + (i + 1) + "번 칸)", null, Cells(a, 2 + i * 2, 6, 3 + i * 2, 6), false, Vector2Int.zero, Vector2Int.zero);
                st.EditorSetParam(i);
            }
            var stalls = a.root.gameObject.AddComponent<StallHorses>();
            stalls.EditorSetup(runner, horses, plates, new[] { horseArt.gallopA, horseArt.gallopB });
            HayAt(a, 21, 8, -1); HayAt(a, 22, 6, (int)SecretId.BarnHay); HayAt(a, 1, 2, -1); HayAt(a, 1, 4, -1); HayAt(a, 22, 2, -1);
            // 마구간 개량 단계별 실내: 1 통로 러그 · 벽등 / 2 화분 · 물통 대신 화분 / 3 트로피 진열대 · 말 조각상 · 샹들리에 불빛
            var in1 = new GameObject("Upgrade_Stable_In1"); in1.transform.SetParent(a.root, false);
            foreach (int rx in new[] { 5, 9, 15, 19 }) { var r = PlaceSprite(in1.transform, "Rug", furnitureSprites[4], new Vector3(a.o.x + rx + 0.5f, 3f, 0f), 3f); r.sortingOrder = YSort.GroundOrder + 20; }
            foreach (int lx in new[] { 4, 12, 20 }) PlaceSprite(in1.transform, "WallLamp", furnitureSprites[2], new Vector3(a.o.x + lx + 0.5f, 10f, 0f), 10f);
            Stage(FacilityId.StableRoom, 1, in1);
            var in2 = new GameObject("Upgrade_Stable_In2"); in2.transform.SetParent(a.root, false);
            Prop(a, "Plant", furnitureSprites[1], 3.5f, 1, false).transform.SetParent(in2.transform, true);
            Prop(a, "Plant", furnitureSprites[1], 21.5f, 1, false).transform.SetParent(in2.transform, true);
            Stage(FacilityId.StableRoom, 2, in2);
            var in3 = new GameObject("Upgrade_Stable_In3"); in3.transform.SetParent(a.root, false);
            Prop(a, "Trophy", furnitureSprites[6], 8.5f, 1, false).transform.SetParent(in3.transform, true);
            Prop(a, "Statue", furnitureSprites[7], 16.5f, 1, false).transform.SetParent(in3.transform, true);
            var glow = PlaceSprite(in3.transform, "Chandelier", props["glow"], new Vector3(a.o.x + 12.5f, 5f, 0f), 0f);
            glow.color = new Color(1f, 0.85f, 0.5f, 0.35f); glow.transform.localScale = new Vector3(6f, 3f, 1f);
            Stage(FacilityId.StableRoom, 3, in3);
            Npc(a, "StableKeeper", Looks.StableKeeper, 20, 4, Vector2Int.left, null, InteractKind.Stable, "마구간지기 박씨",
                "말들은 내가 잘 돌보고 있지. 들여다볼 텐가?", "훈련 마친 말은 푹 쉬게 해. 피로가 쌓이면 경주에서 느려진다네.", "부상당한 말은 치료약부터 먹이게. 무리하면 큰일 나.",
                "볏짚은 매일 갈아 주지. 근데 구석 더미 하나는 몇 년째 안 건드렸구먼… 허허.");
            Door(a, "Exit", G(a, 12, 0), TownO + new Vector2Int(9, 20), Vector2Int.down);
            Label(a, "말 칸", 10, 7.5f); Label(a, "마구간지기", 20, 3); Label(a, "출구", 12, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 주민 집 4채 (14 × 10): 책장·침대·주민. A 집 책장엔 넝마주이 수첩
        // =====================================================================
        static void BuildResidences()
        {
            // 넝마주이 할아버지: 흔들의자 · 고물 더미 · 괘종시계 · 축음기
            residenceDecor = new[] { 5, 13, 9, 11, 13 };
            BuildResidence(HouseAO, "넝마주이 할아버지 집", TownO + new Vector2Int(28, 51), Looks.Ragpicker, "넝마주이 할아버지", (int)SecretId.Notebook,
                "젊은이, 남의 집 책장은 함부로 뒤지는 게 아니야… 흠흠.", "버려진 것들 속에 보물이 있는 법이지.", "요즘 쓰레기통도 경쟁이 치열해. 손이 빨라야 해.");
            residenceDecor = new[] { 14, 6, 7, 6, 1 };   // 은퇴한 기수: 안장 걸이 · 트로피 · 말 조각상
            BuildResidence(HouseBO, "은퇴한 기수의 집", TownO + new Vector2Int(90, 51), Looks.Jockey, "은퇴한 기수",
                -1, "현역 땐 장거리 전문이었지. 체력 없으면 마지막 코너에서 다 퍼져.", "근성 높은 말은 몸싸움에서 안 밀려.", "출발 게이트에서 반응속도 좋은 말이 한 발 먼저 나가지.");
            residenceDecor = new[] { 15, 8, 8, 15, 1 };  // 낚시꾼: 낚싯대 걸이 · 어항
            BuildResidence(HouseCO, "낚시꾼의 집", TownO + new Vector2Int(8, 51), Looks.Fisher, "낚시꾼",
                -1, "북쪽 연못엔 물고기 말고 다른 것도 있어. 오른쪽 아래 구석에서 뭔가 반짝이는 걸 봤거든.", "연못에서 물수제비 떠 봤어? 내 기록은 아홉 번이야.", "오늘은 입질이 없네…");
            residenceDecor = new[] { -1, 10, 10, 12, 12 }; residenceGallery = true;   // 화가: 이젤 · 캔버스 더미 · 벽 그림 (책상 앞은 비움)
            residenceExtra = BlackDeskAt;   // 화가의 집에만: 밀 수 있는 책상 밑 암시장 계단
            BuildResidence(HouseDO, "화가의 집", TownO + new Vector2Int(66, 49), Looks.Painter, "화가",
                -1, "마구간 구석 볏짚 더미… 그림 그리다 보니 거기만 몇 년째 그대로더라.", "광장 분수에 비친 노을이 참 예뻐.", "말 그림을 그려 줄까? 다음에.",
                "저 책상? 무거워서 안 옮겨. 절대 건드리지 마.", "밤에 아래층에서 무슨 소리가 난다고? 쥐겠지, 쥐.");
            residenceExtra = null; residenceDecor = null; residenceGallery = false;
        }

        static System.Action<Area> residenceExtra;

        /// <summary>화가의 집 왼쪽 아래 책상: 밀면 그 자리에 지하 계단 (암시장 입구)</summary>
        static void BlackDeskAt(Area a)
        {
            var stairs = PlaceSprite(a.root, "BlackStairs", Stairs("prop_stairs"), new Vector3(a.o.x + 2f, 2f, 0f), 2.9f);
            stairs.sortingOrder = YSort.Order(3f) - 50;
            var desk = Prop(a, "Desk", props["table"], 2f, 2, false, 2, 1);
            BlockRect(a, 2, 2, 3, 2);
            Interact(a, "BlackDesk", InteractKind.BlackDesk, "책상", null, Cells(a, 2, 2, 3, 2), false, Vector2Int.zero, Vector2Int.zero);
            blackHatch = a.root.gameObject.AddComponent<BlackMarketHatch>();
            blackHatch.EditorSetup(desk.transform, stairs);
        }

        /// <summary>
        /// 암시장 (44 x 28, 지하): 서쪽 골목 시장(약장수 · 혈청 상인 · 장물 손님), 동쪽 지하 도박장(주사위 홀짝 · 하이로우 · 룰렛 · 블랙잭 · 야바위 · 달팽이 경주 · 복권),
        /// 왼쪽 위 천막 뒤 숨은 방엔 전설의 괴도. 아래 계단으로 화가의 집에 돌아감. 밤에도 문을 닫지 않는다.
        /// </summary>
        // =====================================================================
        // 암시장 (64 × 34)
        // 서쪽: 가운데 큰길 양옆으로 가게 6곳 (가게마다 물건 2개)
        // 동쪽: 지하 도박장 4구역 (주사위 · 카드 / 룰렛 · 블랙잭 / 야바위 · 복권 / 달팽이 경주), 구역마다 손님들이 몰려 있음
        // 야바위 구역 뒷벽에 숨겨진 문 (지하 도박에서 크게 따거나 잃으면 보임) → 비밀 통로 미로 → 전설의 괴도
        // =====================================================================
        static Vector2Int BuildBlackMarket(WorldBuildResult result)
        {
            var a = NewArea("암시장", BlackO, 64, 34, 'm');
            Walls(a);
            Opening(a, 13, 0);
            var crowd = new List<GameObject>();
            System.Func<NpcController, NpcController> keep = n => { crowd.Add(n.gameObject); return n; };

            // --- 시장 거리: 가운데 길 + 양옆 가게 ---
            Fill(a, 11, 1, 16, a.h - 3, 'r');
            Color32[] stripes = { C(70, 40, 90), C(90, 40, 40), C(40, 90, 70), C(40, 70, 90), C(90, 80, 30), C(30, 30, 40) };
            int[] sx = { 3, 19 }; int[] sy = { 26, 20, 9 };   // 가운데(y15~17) 도박장 통로를 가게가 막지 않게 위아래로 비움
            for (int k = 0; k < RanchGame.BlackStallCount; k++)
            {
                int x = sx[k % 2], y = sy[k / 2];
                var art = Stall("prop_black_stall_" + k, 6, stripes[k], new[] { C(120, 220, 120), C(220, 80, 200), C(240, 240, 120), C(240, 60, 60), C(80, 160, 240) });
                PlaceSprite(a.root, "Stall_" + k, art, new Vector3(a.o.x + x, y, 0f), y);
                BlockRect(a, x, y, x + 5, y + 2);
                var vendor = keep(Npc(a, "BlackVendor" + k, k % 2 == 0 ? Looks.Tipster : Looks.Rival, x + 2, y + 1, Vector2Int.down, null, InteractKind.BlackShop, RanchGame.BlackStallNames[k], "물건 볼 텐가?"));
                vendor.GetComponent<Interactable>().EditorSetParam(k);
                Interact(a, "StallCounter" + k, InteractKind.BlackShop, RanchGame.BlackStallNames[k], null, Cells(a, x, y, x + 5, y), false, Vector2Int.zero, Vector2Int.zero).EditorSetParam(k);
                Label(a, RanchGame.BlackStallNames[k], x + 3, y + 3.6f);
                a.lights.Add(new Vector3(x + 3f, y + 1f, 4f));
            }
            string[] patrons = { "쉿, 목소리 낮춰.", "여기 온 건 비밀이야.", "지상에선 못 구하는 물건이 다 있지.", "혈청 맞은 말이 쓰러지는 걸 봤어…", "경비대가 냄새 맡으면 끝장이야. 이틀 넘게 있지 마." };
            for (int i = 0; i < 6; i++) keep(Npc(a, "Patron", Looks.Town(40 + i), 11 + (i % 3) * 2, 4 + i * 4, Vector2Int.up, new RectInt(BlackO.x + 11, 2, 6, a.h - 5), InteractKind.Talk, "암시장 손님", patrons));

            // --- 시장 | 도박장 벽 (가운데 통로로 이어짐) ---
            Fill(a, 27, 1, 28, a.h - 3, 'T'); BlockRect(a, 27, 1, 28, a.h - 3);
            for (int y = 15; y <= 17; y++) for (int x = 27; x <= 28; x++) { a.block[x, y] = false; a.tiles[x, y] = 'p'; }
            Fill(a, 17, 15, 26, 17, 'r');

            // --- 지하 도박장 4구역: 구역 바닥 색을 다르게, 가운데 십자 통로 ---
            Fill(a, 29, 1, 44, 14, 'c'); Fill(a, 47, 1, 62, 14, 'u');
            Fill(a, 29, 18, 44, 31, 'u'); Fill(a, 47, 18, 62, 31, 'c');
            Fill(a, 29, 15, 62, 17, 'p'); Fill(a, 45, 1, 46, 31, 'p');
            // 구역 경계 밧줄 기둥 (통로 쪽에 입구 2칸씩)
            int[] ropeY = { 14, 18 };
            foreach (int ry in ropeY)
                for (int x = 29; x <= 62; x++)
                {
                    if (x == 45 || x == 46 || x == 36 || x == 37 || x == 54 || x == 55) continue;
                    if (x % 2 == 0) { Prop(a, "Rope", props["post"], x + 0.5f, ry, false); }
                }
            string[] croupierLines =
            {
                "통 안을 들여다볼 생각은 마.", "A부터 K까지, 감으로 맞혀 봐.", "구슬은 거짓말을 안 해.",
                "21을 넘기면 끝이야. 욕심은 금물.", "손은 눈보다 빠르지. 따라올 수 있겠어?", "", "긁기 전엔 아무도 몰라. 왕관 3개면 팔자 핀다.",
            };
            string[] cheer = { "가자!", "한 번만 더!", "오늘 운 좋네, 당신.", "판돈 올려!", "와아아!", "또 졌어…" };
            int[] tableGame = { 0, 1, 2, 3, 4, 6 };
            int[] tableX = { 32, 39, 50, 57, 32, 39 };
            int[] tableY = { 7, 7, 7, 7, 23, 23 };
            for (int n = 0; n < tableGame.Length; n++)
            {
                int i = tableGame[n], tx = tableX[n], ty = tableY[n];
                var art = HorseRanchWorldArt.CasinoTable("prop_casino_table_" + i, i == 6 ? 5 : i);
                Prop(a, "GambleTable_" + i, art, tx, ty, false);
                BlockRect(a, tx, ty, tx + 2, ty + 1);
                Interact(a, "Gamble_" + i, InteractKind.Gamble, i == 6 ? "복권 판매대" : RanchGame.CasinoGames[i] + " 테이블", null, Cells(a, tx, ty, tx + 2, ty), false, Vector2Int.zero, Vector2Int.zero).EditorSetParam(i);
                keep(Npc(a, "Croupier" + i, Looks.Dealer, tx + 1, ty + 2, Vector2Int.down, null, InteractKind.Talk, i == 6 ? "복권 판매원" : RanchGame.CasinoGames[i] + " 딜러", croupierLines[i], "앞에서 테이블을 보고 E."));
                // 테이블을 둘러싼 손님들 (제자리에 서서 구경)
                keep(Npc(a, "Crowd", Looks.Town(70 + n * 3), tx - 1, ty, Vector2Int.right, null, InteractKind.Talk, "구경꾼", cheer));
                keep(Npc(a, "Crowd", Looks.Town(71 + n * 3), tx + 3, ty, Vector2Int.left, null, InteractKind.Talk, "구경꾼", cheer));
                keep(Npc(a, "Crowd", Looks.Town(72 + n * 3), tx + 3, ty + 1, Vector2Int.left, null, InteractKind.Talk, "도박꾼", cheer));
                Label(a, RanchGame.CasinoGames[i], tx + 1.5f, ty + 3.6f);
                a.lights.Add(new Vector3(tx + 1.5f, ty + 1f, 4.5f));
            }

            // --- 달팽이 경주 구역 (14 x 6) ---
            const int trackX = 48, trackY = 23, trackW = 14, trackH = 6;
            PlaceSprite(a.root, "SnailTrack", HorseRanchWorldArt.SnailTrack("prop_snail_track", trackW, trackH), new Vector3(a.o.x + trackX, a.o.y + trackY + 0.05f, 0f), a.o.y + trackY);
            BlockRect(a, trackX, trackY, trackX + trackW - 1, trackY + trackH - 1);
            Interact(a, "Gamble_5", InteractKind.Gamble, "달팽이 경주 매표소", null, Cells(a, trackX, trackY, trackX + trackW - 1, trackY), false, Vector2Int.zero, Vector2Int.zero).EditorSetParam(5);
            keep(Npc(a, "SnailBookie", Looks.Tipster, trackX - 1, trackY + 1, Vector2Int.right, null, InteractKind.Talk, "달팽이 조련사",
                "오늘 컨디션 좋은 놈은 따로 있지. 배당표를 잘 봐.", "느려 보여도 끝까지 가 봐야 알아.", "트랙 앞에서 E 누르면 표 끊어 줄게."));
            Label(a, "달팽이 경주", trackX + trackW * 0.5f, trackY + trackH + 0.4f);
            string[] fans = { "가라! 3번! 기어라!", "저놈 껍데기 광 나는 것 좀 봐.", "달팽이한테 전 재산 건 사람 여기 있어요…" };
            int[,] fanAt = { { 49, 20 }, { 52, 21 }, { 55, 20 }, { 58, 21 }, { 61, 20 } };
            for (int i = 0; i < fanAt.GetLength(0); i++) keep(Npc(a, "SnailFan", Looks.Town(50 + i), fanAt[i, 0], fanAt[i, 1], Vector2Int.up, null, InteractKind.Talk, "구경꾼", fans));
            a.lights.Add(new Vector3(55f, 26f, 7f));

            // --- 숨겨진 문 (야바위 구역 뒷벽) ---
            var doorGo = PlaceSprite(a.root, "HiddenDoorSprite", HorseRanchWorldArt.SecretDoor("prop_secret_door"), new Vector3(a.o.x + 41f, a.h - 2, 0f), a.h - 2.5f).gameObject;
            var doorIt = Interact(a, "HiddenDoor", InteractKind.Door, "낡은 문", null, new[] { G(a, 41, a.h - 2) }, false, MazeO + new Vector2Int(9, 1), Vector2Int.up);
            a.block[41, a.h - 2] = true;   // 문은 벽 칸에 있음 (바라보고 E)
            var hidden = a.root.gameObject.AddComponent<HiddenDoorSpot>();
            hidden.EditorSetup(doorGo, doorIt.gameObject);
            result.hiddenDoor = hidden;

            // --- 경비대 단속 (평소엔 숨어 있음) ---
            var blockers = new List<GridMover>();
            foreach (var c in new[] { new Vector2Int(13, 0), new Vector2Int(12, 1), new Vector2Int(14, 1) })
            {
                var g = Character("RaidBlocker", Looks.Guard, G(a, c.x, c.y), Vector2Int.up, 3f);
                g.transform.SetParent(a.root, true); g.gameObject.SetActive(false); blockers.Add(g);
            }
            var chasers = new List<GridMover>();
            foreach (var c in new[] { new Vector2Int(13, 2), new Vector2Int(12, 2), new Vector2Int(14, 2), new Vector2Int(13, 3), new Vector2Int(12, 3) })
            {
                var g = Character("RaidChaser", Looks.Guard, G(a, c.x, c.y), Vector2Int.up, 3.4f);
                g.transform.SetParent(a.root, true); g.gameObject.SetActive(false); chasers.Add(g);
            }
            var raid = a.root.gameObject.AddComponent<RaidSquad>();
            raid.EditorSetup(blockers.ToArray(), chasers.ToArray(), crowd.ToArray());
            result.raid = raid;

            a.lights.Add(new Vector3(13.5f, 3f, 5f)); a.lights.Add(new Vector3(45.5f, 16f, 6f));
            Door(a, "Exit", G(a, 13, 0), HouseDO + new Vector2Int(4, 2), Vector2Int.right);
            Label(a, "계단 (화가의 집)", 13, 1.5f); Label(a, "지하 도박장", 45.5f, 33);
            Finish(a);
            return G(a, 13, 2);
        }

        // =====================================================================
        // 비밀 통로 (19 × 12): 짧은 미로 끝에 전설의 괴도가 숨어 있음
        // =====================================================================
        static void BuildMaze()
        {
            var a = NewArea("비밀 통로", MazeO, 19, 12, 'm');
            Walls(a);
            Opening(a, 9, 0);
            string[] rows =   // y 1 ~ 8 (x 1 ~ 17), '#' = 벽
            {
                "......#..........",
                ".####.#.#######.#",
                "....#...#.......#",
                "###.#.###.#####.#",
                "....#.....#...#..",
                "..#.###.###.#.##.",
                "..#.....#...#....",
                "#########.#######",
            };
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < 17; i++)
                    if (rows[r][i] == '#') { a.tiles[i + 1, r + 1] = 'T'; a.block[i + 1, r + 1] = true; }
            // 괴도의 방 (y 9: 벽 아래 한 줄)
            Fill(a, 1, 9, 17, 9, 'u');
            Npc(a, "MasterThief", Looks.Master, 13, 9, Vector2Int.down, null, InteractKind.MasterThief, "전설의 괴도", "…");
            ShelfAt(a, 4, 9, -1, BookLines);
            a.lights.Add(new Vector3(13f, 9f, 3f)); a.lights.Add(new Vector3(9f, 2f, 2.5f));
            Door(a, "Exit", G(a, 9, 0), BlackO + new Vector2Int(41, 30), Vector2Int.down);
            Label(a, "숨은 방", 9, 9.6f);
            Finish(a);
        }

        // =====================================================================
        // 감옥 (40 × 30): 서쪽 큰길 끝. 어두운 돌바닥, 감방 5칸, 고정 경비 (고개를 돌림) + 개를 데린 순찰 경비
        // 보석금 · 작업으로 나가거나, 탈옥해서 들키지 않고 정문(아래)까지 가면 마을로 탈출
        // =====================================================================
        static void BuildJail(WorldBuildResult result)
        {
            var a = NewArea("감옥", JailO, 40, 30, 'm');
            Walls(a);
            Opening(a, 20, 0);
            Fill(a, 1, 1, a.w - 2, 7, 'd');                                   // 마당 (흙)
            Fill(a, 1, 8, a.w - 2, 8, 'T'); BlockRect(a, 1, 8, a.w - 2, 8);  // 건물 벽
            a.block[20, 8] = false; a.tiles[20, 8] = 'm';                     // 마당으로 나가는 문
            // 감방 5칸 (y 22~26), 앞쪽 쇠창살 (y 21)
            var bars = HorseRanchWorldArt.Bars("prop_jail_bars", 6);
            int[] cellX = { 3, 10, 17, 24, 31 };
            for (int x = 2; x <= 37; x += 7) { Fill(a, x, 21, x, 27, 'T'); BlockRect(a, x, 21, x, 27); }
            string[] inmates = { "암시장에서 끌려왔어. 이틀만 더 있었어도…", "탈옥? 경비 눈을 잘 봐. 고개 돌리는 순서가 있어.", "개 데린 경비는 마당을 빙빙 돌아.", "보석금 낼 돈만 있었어도." };
            for (int c = 0; c < cellX.Length; c++)
            {
                int x0 = cellX[c];
                Fill(a, x0, 22, x0 + 5, 27, 'w');
                PlaceSprite(a.root, "Bars" + c, bars, new Vector3(a.o.x + x0, 21f, 0f), 21f);
                BlockRect(a, x0, 21, x0 + 5, 21);
                Prop(a, "Bed", props["bed"], x0 + 0.5f, 25, false); BlockRect(a, x0, 25, x0, 26);
                if (c != 2) Npc(a, "Inmate" + c, Looks.Town(90 + c), x0 + 3, 23, Vector2Int.down, null, InteractKind.Talk, "죄수", inmates[c % inmates.Length]);
            }
            // 내 감방 (가운데): 창살 문 칸 · 침대 · 메뉴
            var cellDoor = G(a, 19, 21);
            a.block[19, 21] = false;   // 창살 문은 실행 중에 잠금 (탈옥할 때만 열림)
            Interact(a, "CellBars", InteractKind.JailBars, "감방 창살", null, new[] { cellDoor }, false, Vector2Int.zero, Vector2Int.zero);
            Interact(a, "CellBed", InteractKind.JailBed, "딱딱한 침대", null, Cells(a, 17, 25, 17, 26), false, Vector2Int.zero, Vector2Int.zero);
            result.jailCell = G(a, 19, 24); result.jailCellDoor = cellDoor; result.jailExit = TownO + new Vector2Int(2, 30);
            // 복도 (y 15~20) · 간수 책상 · 기둥
            Counter(a, "WardenDesk", 27, 17, 4, C(110, 90, 70), C(70, 60, 50));
            BlockRect(a, 27, 17, 30, 18);
            Npc(a, "Warden", Looks.Guard, 29, 18, Vector2Int.down, null, InteractKind.JailBars, "간수", "얌전히 있으면 금방 나가.");
            foreach (var p in new[] { new Vector2Int(6, 11), new Vector2Int(13, 12), new Vector2Int(26, 12), new Vector2Int(33, 11) }) { Fill(a, p.x, p.y, p.x + 1, p.y + 1, 'T'); BlockRect(a, p.x, p.y, p.x + 1, p.y + 1); }
            // 경비들
            var cone = HorseRanchWorldArt.VisionCone("fx_vision_cone");
            var dogArt = HorseRanchWorldArt.GuardDog("prop_guard_dog");
            var guards = new List<GuardWatcher>();
            System.Action<string, int, int, Vector2Int[], Vector2Int[], int, float, bool> guard = (name, x, y, look, path, range, hold, withDog) =>
            {
                var m = Character(name, Looks.Guard, G(a, x, y), look != null && look.Length > 0 ? look[0] : Vector2Int.down, withDog ? 2.2f : 2.6f);
                m.transform.SetParent(a.root, true);
                var cg = new GameObject("Cone"); cg.transform.SetParent(m.transform, false);
                var csr = cg.AddComponent<SpriteRenderer>(); csr.sprite = cone;
                SpriteRenderer dsr = null;
                if (withDog)
                {
                    var dg = new GameObject("Dog"); dg.transform.SetParent(a.root, false);
                    dg.transform.position = m.transform.position;
                    dsr = dg.AddComponent<SpriteRenderer>(); dsr.sprite = dogArt;
                }
                var w = m.gameObject.AddComponent<GuardWatcher>();
                Vector2Int[] wp = null;
                if (path != null) { wp = new Vector2Int[path.Length]; for (int i = 0; i < path.Length; i++) wp[i] = G(a, path[i].x, path[i].y); }
                w.EditorSetup(m, csr, dsr, look, wp, range, hold);
                guards.Add(w);
            };
            Vector2Int U = Vector2Int.up, D = Vector2Int.down, L = Vector2Int.left, R = Vector2Int.right;
            guard("GuardHallW", 8, 17, new[] { R, D, L, D }, null, 5, 2.6f, false);
            guard("GuardHallE", 33, 16, new[] { L, D, R, D }, null, 5, 2.2f, false);
            guard("GuardHallMid", 20, 12, new[] { U, L, D, R }, null, 4, 1.8f, false);
            guard("GuardGateW", 16, 2, new[] { R, U, L, U }, null, 4, 2.4f, false);
            guard("GuardGateE", 24, 2, new[] { L, U, R, U }, null, 4, 2.0f, false);
            guard("GuardPatrol", 4, 4, new[] { R }, new[] { new Vector2Int(4, 4), new Vector2Int(35, 4), new Vector2Int(35, 6), new Vector2Int(4, 6) }, 4, 1f, true);
            result.jailGuards = guards.ToArray();
            // 불빛 (어두운 감옥에 드문드문)
            foreach (var p in new[] { new Vector3(10f, 17f, 4f), new Vector3(29f, 18f, 4f), new Vector3(20f, 23f, 4f), new Vector3(20f, 4f, 4f), new Vector3(6f, 4f, 3f), new Vector3(34f, 4f, 3f) })
                a.lights.Add(p);
            Door(a, "Exit", G(a, 20, 0), result.jailExit, Vector2Int.right);
            Label(a, "감방", 20, 27.6f); Label(a, "간수", 29, 19.6f); Label(a, "마당", 20, 6); Label(a, "정문 (마을)", 20, 1.5f);
            Finish(a);
        }

        static void BuildResidence(Vector2Int o, string name, Vector2Int townExit, CharacterLook look, string npcName, int shelfSecret, params string[] talk)
        {
            var a = NewArea(name, o, 14, 10, 'w');
            Walls(a);
            Opening(a, 7, 0);
            Fill(a, 4, 3, 9, 5, 'u');
            PlaceSprite(a.root, "Bed", props["bed"], new Vector3(a.o.x + 1f, 6f, 0f), 6f);
            BlockRect(a, 1, 6, 1, 7);
            Interact(a, "Bed", InteractKind.Talk, "남의 침대", new[] { "남의 집이다. 여기서 잘 수는 없다." }, Cells(a, 1, 6, 1, 7), false, Vector2Int.zero, Vector2Int.zero);
            Prop(a, "Table", props["table"], 6f, 5f, false, 2, 1); BlockRect(a, 6, 5, 7, 5);
            ShelfAt(a, 10, 7, shelfSecret, BookLines); ShelfAt(a, 11, 7, -1, BookLines);
            Prop(a, "Plant", props["plant"], 12.5f, 1, true);
            Npc(a, "Resident", look, 9, 3, Vector2Int.down, new RectInt(o.x + 8, 2, 4, 3), InteractKind.Talk, npcName, talk);
            Door(a, "Exit", G(a, 7, 0), townExit, Vector2Int.down);
            Label(a, "책장", 11, 8.5f); Label(a, "출구", 7, 1.5f);
            if (residenceExtra != null) residenceExtra(a);
            DecorateResidence(a);
            Finish(a);
        }

        // =====================================================================
        // 시장 (22 × 13): 분식 노점(사람 음식) + 사료 가게(말 음식)
        // =====================================================================
        static void BuildMarket()
        {
            var a = NewArea("시장", MarketO, 22, 13, 'p');
            Walls(a);
            Opening(a, 11, 0);
            var food = Stall("prop_stall_food", 6, C(200, 60, 60), new[] { C(240, 200, 80), C(250, 250, 240), C(200, 120, 60) });
            var feed = Stall("prop_stall_feed", 6, C(60, 130, 80), new[] { C(240, 130, 40), C(230, 220, 160), C(200, 170, 60) });
            PlaceSprite(a.root, "Stall_Food", food, new Vector3(a.o.x + 3f, 7f, 0f), 7f);
            PlaceSprite(a.root, "Stall_Feed", feed, new Vector3(a.o.x + 13f, 7f, 0f), 7f);
            BlockRect(a, 3, 7, 8, 9); BlockRect(a, 13, 7, 18, 9);
            Npc(a, "Snack", Looks.Auntie, 5, 8, Vector2Int.down, null, InteractKind.Market, "분식집 아주머니",
                "김밥 한 줄 먹고 가! 든든해야 쓰레기통도 잘 뒤지지. 호호.", "커피 마시면 하루 종일 발이 가벼워.");
            Npc(a, "Feed", Looks.FeedSeller, 15, 8, Vector2Int.down, null, InteractKind.Market, "사료 가게 아저씨",
                "고급 사료는 하루 두 포대, 황금 귀리는 하루 하나만 팔아. 귀한 거라.", "당근은 컨디션, 각설탕은 피로에 그만이지.");
            Interact(a, "FoodStall", InteractKind.Market, "분식 노점", new[] { "어서 와요! 뭐 먹을래요?" }, Cells(a, 3, 7, 8, 7), false, Vector2Int.zero, Vector2Int.zero);
            Interact(a, "FeedStall", InteractKind.Market, "사료 가게", new[] { "말 먹이 사러 왔소?" }, Cells(a, 13, 7, 18, 7), false, Vector2Int.zero, Vector2Int.zero);
            Sign(a.root, "분식", new Vector3(a.o.x + 6f, 10.6f, 0f), 1.6f, YSort.Order(6f), 4.2f);
            Sign(a.root, "말 사료", new Vector3(a.o.x + 16f, 10.6f, 0f), 2.2f, YSort.Order(6f), 4.2f);
            foreach (int x in new[] { 3, 16 }) { Prop(a, "Table", props["table"], x, 3f, false, 2, 1); BlockRect(a, x, 3, x + 1, 3); }
            Prop(a, "Plant", props["plant"], 1.5f, 1, true); Prop(a, "Plant", props["plant"], 20.5f, 1, true);
            Npc(a, "Shopper", Looks.Town(36), 8, 4, Vector2Int.right, new RectInt(MarketO.x + 2, 1, 18, 5), InteractKind.Talk, "장보는 주민",
                "황금 귀리 먹인 말이 G1 우승했대!", "여기 김밥 진짜 맛있어.");
            Door(a, "Exit", G(a, 11, 0), TownO + new Vector2Int(80, 51), Vector2Int.down);
            Label(a, "분식 노점", 6, 6); Label(a, "사료 가게", 16, 6); Label(a, "출구", 11, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 은행 (16 × 10): 대출 창구 + 은행원
        // =====================================================================
        static void BuildBank()
        {
            var a = NewArea("은행", BankO, 16, 10, 'c');
            Walls(a);
            Opening(a, 8, 0);
            Counter(a, "BankCounter", 4, 6, 8, C(214, 190, 140), C(70, 80, 110));
            BlockRect(a, 4, 6, 11, 8);
            Interact(a, "BankCounter", InteractKind.Bank, "대출 창구", null, Cells(a, 4, 6, 11, 6), false, Vector2Int.zero, Vector2Int.zero);
            Npc(a, "Banker", Looks.Banker, 7, 7, Vector2Int.down, null, InteractKind.Bank, "은행원",
                "목장 대출 담당입니다. 상환일 아침에 자동으로 출금됩니다.");
            Npc(a, "Teller", Looks.Clerk2, 10, 7, Vector2Int.down, null, InteractKind.Talk, "창구 직원",
                "미리 갚으시면 다음 상환일에 그만큼 덜 나가요.", "연체가 세 번이면… 저희도 어쩔 수 없답니다.");
            Sign(a.root, "대출 창구", new Vector3(a.o.x + 8f, 9.2f, 0f), 2.6f, YSort.Order(9f), 4.2f);
            BenchAt(a, 2, 3); BenchAt(a, 13, 3);
            Prop(a, "Plant", props["plant"], 1.5f, 1, true); Prop(a, "Plant", props["plant"], 14.5f, 1, true);
            Npc(a, "BankGuest", Looks.Town(30), 6, 3, Vector2Int.up, new RectInt(BankO.x + 4, 2, 8, 3), InteractKind.Talk, "손님",
                "대출 이자가 또 올랐대…", "흑철 목장 도철이 여기 단골이야. 남의 땅 사는 데 돈을 쓴다지.");
            Door(a, "Exit", G(a, 8, 0), TownO + new Vector2Int(40, 39), Vector2Int.down);
            Label(a, "대출 창구", 8, 5); Label(a, "출구", 8, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 주점 (22 × 14): 손님들과 이야기하면 오늘 경주 소문, 메뉴를 시키면 더 확실한 힌트
        // =====================================================================
        static void BuildTavern()
        {
            var a = NewArea("주점", TavernO, 22, 14, 'w');
            Walls(a);
            Opening(a, 11, 0);
            // 바 카운터 + 주인
            Counter(a, "Bar", 4, 9, 14, C(150, 96, 56), C(96, 58, 34));
            BlockRect(a, 4, 9, 17, 11);
            Interact(a, "Bar", InteractKind.TavernBar, "주점 카운터", null, Cells(a, 4, 9, 17, 9), false, Vector2Int.zero, Vector2Int.zero);
            Npc(a, "Barkeep", Looks.Shopkeeper, 11, 10, Vector2Int.down, null, InteractKind.TavernBar, "주점 주인", "뭐 드릴까?");
            Prop(a, "Shelf", props["shelf"], 6.5f, 11, true); Prop(a, "Shelf", props["shelf"], 15.5f, 11, true);
            Sign(a.root, "주점 메뉴", new Vector3(a.o.x + 11f, 12.4f, 0f), 2.6f, YSort.Order(12f), 4.2f);
            // 테이블 4개 (테이블에서도 주문 가능) + 단골 손님 5명
            int[] tx = { 3, 8, 13, 18 };
            for (int i = 0; i < tx.Length; i++)
            {
                Prop(a, "Table", props["table"], tx[i], 5, true);
                BlockRect(a, tx[i], 5, tx[i] + 1, 5);
                Interact(a, "TableOrder_" + i, InteractKind.TavernTable, "테이블 주문", null, Cells(a, tx[i], 5, tx[i] + 1, 5), false, Vector2Int.zero, Vector2Int.zero);
            }
            string[] names = { "말 주인 최씨", "기수 지망생", "마방 청소부", "은퇴한 조교사", "취한 손님" };
            int[,] seat = { { 5, 5 }, { 10, 5 }, { 12, 5 }, { 17, 5 }, { 7, 2 } };
            Vector2Int[] face = { Vector2Int.left, Vector2Int.left, Vector2Int.right, Vector2Int.right, Vector2Int.up };
            for (int i = 0; i < names.Length; i++)
            {
                var npc = Npc(a, "Patron" + i, Looks.Town(60 + i), seat[i, 0], seat[i, 1], face[i], null, InteractKind.TavernPatron, names[i], "...");
                npc.GetComponent<Interactable>().EditorSetParam(i);
            }
            Prop(a, "Plant", props["plant"], 1.5f, 1, true); Prop(a, "Plant", props["plant"], 20.5f, 1, true);
            Door(a, "Exit", G(a, 11, 0), TownO + new Vector2Int(70, 22), Vector2Int.down);
            Label(a, "바", 11, 8); Label(a, "출구", 11, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 숨은 오두막 (18 × 12): 마을 동남쪽 숲의 비밀 통로 안. 도박 고수 아저씨가 사는 곳
        // =====================================================================
        static void BuildCabin()
        {
            var a = NewArea("숨은 오두막", CabinO, 18, 12, 'g');
            for (int x = 0; x < a.w; x++)
                for (int y = 0; y < a.h; y++)
                {
                    bool border = x < 1 || y < 1 || x >= a.w - 1 || y >= a.h - 2;
                    if (!border || (y == 0 && x == 9)) continue;
                    a.block[x, y] = true;
                    if ((x + y) % 2 == 0 || y >= a.h - 2) Prop(a, "Tree", props["tree"], x + 0.5f, y, false);
                }
            Fill(a, 9, 0, 9, 4, 'r');
            Fill(a, 3, 2, 6, 3, 'k'); Fill(a, 12, 2, 15, 3, 'k');   // 텃밭 · 꽃밭
            BuildingAt(a, "bld_cabin", "오두막", 6, 5, 6, 4, -1, C(110, 70, 40), C(150, 104, 64), C(80, 50, 30));
            Npc(a, "GambleMaster", Looks.Master, 10, 4, Vector2Int.down, null, InteractKind.GambleMaster, "도박 고수 아저씨");
            BenchAt(a, 13, 4);
            Prop(a, "Hay", props["hay"], 3.5f, 5, true);
            LampAt(a, 5.5f, 4);
            Door(a, "Exit", G(a, 9, 0), TownO + new Vector2Int(83, 7), Vector2Int.left);
            Label(a, "오두막", 9, 9.6f); Label(a, "숲 밖으로", 9, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 깊은 숲 (22 × 16): 그랑프리 우승 후 들어갈 수 있다. 아버지의 말 천둥이 숨어 지낸다
        // =====================================================================
        static ThunderSpot BuildForest()
        {
            var a = NewArea("깊은 숲", ForestO, 22, 16, 'g');
            for (int x = 0; x < a.w; x++)
                for (int y = 0; y < a.h; y++)
                {
                    bool border = x < 2 || y < 1 || x >= a.w - 2 || y >= a.h - 2;
                    if (!border || (y == 0 && x >= 10 && x <= 12)) continue;
                    a.block[x, y] = true;
                    if ((x + y) % 2 == 0 || y >= a.h - 2) Prop(a, "Tree", props["tree"], x + 0.5f, y, false);
                }
            a.block[11, 0] = false;
            Fill(a, 7, 6, 15, 12, 'k');                       // 들꽃 공터
            Fill(a, 3, 10, 5, 13, 'v'); BlockRect(a, 3, 10, 5, 13);
            int[,] trees = { { 4, 4 }, { 17, 5 }, { 16, 12 }, { 6, 8 } };
            for (int i = 0; i < trees.GetLength(0); i++) Prop(a, "Tree", props["tree"], trees[i, 0] + 0.5f, trees[i, 1], true);

            var go = new GameObject("Thunder");
            go.transform.SetParent(a.root, false);
            go.transform.position = new Vector3(a.o.x + 11.5f, 9.1f, 0f);
            go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = horseArt.gallopA;
            sr.color = new Color(0.78f, 0.78f, 0.8f);         // 늙은 회색 말
            HorseShadow(go);
            sr.sortingOrder = YSort.Order(9f);
            BlockRect(a, 11, 9, 12, 9);
            Interact(a, "Thunder", InteractKind.Thunder, "회색 말", null, Cells(a, 11, 9, 12, 9), false, Vector2Int.zero, Vector2Int.zero);
            var spot = go.AddComponent<ThunderSpot>();
            spot.EditorSetup(sr, new[] { horseArt.gallopA });

            Door(a, "Exit", G(a, 11, 0), TownO + new Vector2Int(46, 63), Vector2Int.down);
            Label(a, "공터", 11, 11); Label(a, "출구", 11, 1.5f);
            Finish(a);
            return spot;
        }

        /// <summary>마을 큰길 세 끝: 서쪽 떠돌이 상인 공터, 동쪽 강가 낚시터, 남쪽 야생마 초원 가는 길</summary>
        static void BuildRoadEnds(Area a)
        {
            // --- 서쪽 큰길 끝: 감옥 정문 (마을에선 들어갈 수 없고, 갇히면 안에서 나옴) ---
            Fill(a, 0, 30, 1, 31, 'r');
            PlaceSprite(a.root, "JailGate", HorseRanchWorldArt.JailGate("prop_jail_gate"), new Vector3(a.o.x - 0.5f, a.o.y + 29.6f, 0f), 29.6f);
            Interact(a, "JailGate", InteractKind.JailGate, "감옥 정문", null, new[] { G(a, 0, 30), G(a, 0, 31) }, false, Vector2Int.zero, Vector2Int.zero);
            BlockRect(a, 0, 30, 0, 31);
            Sign(a.root, "감옥", new Vector3(a.o.x + 3.5f, a.o.y + 33.4f, 0f), 1.6f, YSort.Order(33f) + 5, 4.2f);
            Label(a, "감옥", 3, 34);

            // --- 떠돌이 말 상인 (광장 서쪽 공터, 오는 날만 마차 · 상인 · 말이 보임) ---
            const int mx = 29;
            var wagon = PlaceSprite(a.root, "MerchantWagon", props["wagon"], new Vector3(a.o.x + 2f + mx, a.o.y + 33f, 0f), 33f);
            var tied = new GameObject("MerchantHorse");
            tied.transform.SetParent(a.root, false);
            tied.transform.position = new Vector3(a.o.x + 7f + mx, a.o.y + 34.6f, 0f);
            tied.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            var tsr = tied.AddComponent<SpriteRenderer>();
            tsr.sprite = horseArt.gallopA; tsr.color = new Color(0.42f, 0.27f, 0.16f); tsr.flipX = true; tsr.sortingOrder = YSort.Order(34f);
            var tack = new GameObject("Tack"); tack.transform.SetParent(tied.transform, false);
            var tk = tack.AddComponent<SpriteRenderer>(); tk.sprite = horseArt.tack; tk.flipX = true; tk.sortingOrder = YSort.Order(34f) + 1;
            var merchant = Npc(a, "Merchant", Looks.Merchant, 5 + mx, 32, Vector2Int.down, null, InteractKind.Merchant, "떠돌이 말 상인",
                "먼 고장에서 좋은 말을 데려왔지.");
            var merchantSign = Sign(a.root, "떠돌이 말 상인", new Vector3(a.o.x + 4.5f + mx, a.o.y + 37.4f, 0f), 3.6f, YSort.Order(37f) + 5, 4.2f);
            Interact(a, "MerchantSign", InteractKind.Merchant, "떠돌이 상인 공터", null, new[] { G(a, 2 + mx, 32), G(a, 3 + mx, 32) }, false, Vector2Int.zero, Vector2Int.zero);
            var camp = a.root.gameObject.AddComponent<MerchantCamp>();
            camp.EditorSetup(new[] { wagon.gameObject, tied, merchant.gameObject, merchantSign.transform.parent.gameObject });   // 간판도 상인이 온 날만
            merchantCamp = camp;
            Label(a, "떠돌이 상인", 4 + mx, 36);

            // --- 동쪽: 강 + 나무 선착장 + 낚시터 ---
            Fill(a, a.w - 2, 25, a.w - 1, 36, 'v');
            Fill(a, 91, 29, 93, 32, 'w');
            Interact(a, "Fishing", InteractKind.Fishing, "강가 낚시터", null, new[] { G(a, a.w - 2, 30), G(a, a.w - 2, 31) }, false, Vector2Int.zero, Vector2Int.zero);
            Sign(a.root, "낚시터", new Vector3(a.o.x + 92f, a.o.y + 33.4f, 0f), 1.8f, YSort.Order(33f) + 5, 4.2f);
            Label(a, "강가 낚시터", 92, 34);
            // 낚시점: 작은 오두막 + 주인 (낚싯대 일반 · 중급 · 고급, 미끼). 낚시는 여기 강가에서만
            var fishDoor = BuildingAt(a, "bld_fishhut", "낚시점", 87, 25, 4, 4, 1, C(70, 110, 160), C(200, 170, 120), C(90, 70, 50));
            Door(a, "Door_FishShop", fishDoor, FishO + new Vector2Int(7, 1), Vector2Int.up);
            Fill(a, 86, 24, 88, 24, 'r'); Fill(a, 86, 25, 86, 29, 'r');   // 큰길에서 오두막 앞(남쪽 문)까지

            // --- 남쪽: 야생마 초원 가는 길 ---
            Fill(a, 46, 0, 47, 1, 'r');
            Door(a, "ToMeadow", G(a, 46, 0), MeadowO + new Vector2Int(14, 17), Vector2Int.down);
            Door(a, "ToMeadow2", G(a, 47, 0), MeadowO + new Vector2Int(15, 17), Vector2Int.down);
            Sign(a.root, "야생마 초원", new Vector3(a.o.x + 49.8f, a.o.y + 2.4f, 0f), 2.9f, YSort.Order(2f) + 5, 4.2f);
            Label(a, "야생마 초원", 47, 3.5f);
        }

        /// <summary>야생마 초원: 들꽃 · 연못 · 소금 덩이. 야생마는 날마다 있을 수도 없을 수도</summary>
        static WildHorseSpot BuildMeadow()
        {
            var a = NewArea("야생마 초원", MeadowO, 30, 20, 'g');
            for (int x = 0; x < a.w; x++)
                for (int y = 0; y < a.h; y++)
                {
                    bool border = x < 1 || y < 1 || x >= a.w - 1 || y >= a.h - 2;
                    if (!border || (y >= a.h - 2 && (x == 14 || x == 15))) continue;
                    a.block[x, y] = true;
                    if ((x + y) % 2 == 0 || y >= a.h - 2) Prop(a, "Tree", props["tree"], x + 0.5f, y, false);
                }
            Fill(a, 14, 12, 15, 19, 'r');                    // 마을에서 내려오는 길
            Fill(a, 3, 9, 11, 15, 'k'); Fill(a, 19, 3, 27, 8, 'k'); Fill(a, 20, 12, 26, 16, 'k');
            Fill(a, 4, 3, 8, 6, 'v'); BlockRect(a, 4, 3, 8, 6);
            int[,] trees = { { 11, 4 }, { 24, 10 }, { 3, 13 }, { 27, 16 } };
            for (int i = 0; i < trees.GetLength(0); i++) Prop(a, "Tree", props["tree"], trees[i, 0] + 0.5f, trees[i, 1], true);

            // 소금 덩이 + 야생마 자리 (말은 오는 날만 보임)
            Prop(a, "SaltLick", props["salt"], 13.5f, 8, true);
            var go = new GameObject("WildHorse");
            go.transform.SetParent(a.root, false);
            go.transform.position = new Vector3(a.o.x + 16f, 8.65f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = horseArt.gallopA;
            sr.sortingOrder = YSort.Order(8f);
            HorseShadow(go);
            // 말 자리는 지형으로 막지 않고, 말이 있는 날만 실행 중에 막는다 (놓친 뒤엔 지나갈 수 있음)
            Interact(a, "WildHorse", InteractKind.WildHorse, "야생마", null, Cells(a, 13, 8, 16, 8), false, Vector2Int.zero, Vector2Int.zero);
            var spot = go.AddComponent<WildHorseSpot>();
            spot.EditorSetup(sr, new[] { horseArt.gallopA, horseArt.gallopB }, map, new[] { G(a, 15, 8), G(a, 16, 8) });

            Door(a, "Exit", G(a, 14, a.h - 1), TownO + new Vector2Int(46, 2), Vector2Int.up);
            Door(a, "Exit2", G(a, 15, a.h - 1), TownO + new Vector2Int(47, 2), Vector2Int.up);
            Label(a, "소금 덩이", 14, 10); Label(a, "마을로", 14.5f, 18); Label(a, "연못", 6, 7.5f);
            Finish(a);
            return spot;
        }

        /// <summary>도박장 손님들이 돌려 쓰는 말풍선 하나</summary>
        static SpeechBubble MakeBubble()
        {
            var t = Sign(worldRoot, "말풍선", new Vector3(HallO.x + 10f, 10f, 0f), 3f, 31000, 3.4f);
            t.color = new Color(0.15f, 0.12f, 0.1f);
            var plate = t.transform.parent.GetComponent<SpriteRenderer>();
            var bubble = plate.gameObject.AddComponent<SpeechBubble>();
            bubble.EditorSetup(plate, t);
            return bubble;
        }

        // =====================================================================
        // 헬퍼
        // =====================================================================
        static Area NewArea(string name, Vector2Int o, int w, int h, char fill)
        {
            var a = new Area { name = name, o = o, w = w, h = h, tiles = new char[w, h], block = new bool[w, h] };
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) a.tiles[x, y] = fill;
            a.root = new GameObject("Area_" + name).transform;
            a.root.SetParent(worldRoot, false);
            return a;
        }

        // ===== 상호작용 소품 =====
        static readonly string[] BookLines =
        {
            "책이 빽빽하게 꽂힌 책장이다. 살펴볼까?",
            "『경마 입문 — 파리뮤추얼의 모든 것』. 어렵다…", "『말과 함께한 30년』. 먼지가 수북하다.", "요리책 사이에 마권 한 장… 7년 전 꽝 마권이다.",
            "『초보 목장주를 위한 사료학』. 밑줄이 잔뜩 그어져 있다.", "아무것도 없다. 책 냄새만 난다.",
        };
        static readonly string[] ShopShelfLines =
        {
            "말 용품이 진열된 선반이다. 살펴볼까?",
            "편자, 굴레, 안장… 반짝반짝하다.", "가격표가 붙은 빗자루. 말 털 빗는 용도라고 적혀 있다.", "아무것도 없다. 깔끔하게 정리되어 있다.",
        };
        static readonly string[] HayLines =
        {
            "말 냄새가 나는 볏짚 더미다. 뒤져 볼까?",
            "볏짚만 한가득이다. 에취!", "생쥐가 후다닥 도망갔다.", "지푸라기가 옷에 잔뜩 붙었다.",
        };
        static readonly string[] PondLines =
        {
            "맑은 연못이다. 물속을 들여다볼까?",
            "작은 물고기들이 헤엄친다.", "개구리가 퐁당 뛰어들었다.", "물에 비친 내 얼굴이 보인다.", "수초만 흔들린다.",
        };

        /// <summary>책장 (살펴보기). secret >= 0이면 그 책장에만 숨겨진 것</summary>
        static void ShelfAt(Area a, int x, int y, int secret, string[] lines)
        {
            Prop(a, "Shelf", props["shelf"], x, y, true);
            var it = Interact(a, "Shelf", InteractKind.Search, "책장", lines, new[] { G(a, x, y) }, false, Vector2Int.zero, Vector2Int.zero);
            it.EditorSetParam(secret);
        }

        static void HayAt(Area a, int x, int y, int secret)
        {
            Prop(a, "Hay", props["hay"], x + 0.5f, y, true);
            var it = Interact(a, "Hay", InteractKind.Search, "볏짚 더미", HayLines, new[] { G(a, x, y) }, false, Vector2Int.zero, Vector2Int.zero);
            it.EditorSetParam(secret);
        }

        /// <summary>연못 물 칸 전체를 살펴볼 수 있게. secret 칸에만 금화 주머니 (x &lt; 0이면 없음)</summary>
        static void Pond(Area a, int x0, int y0, int x1, int y1, Vector2Int secret)
        {
            var water = new List<Vector2Int>();
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) if (new Vector2Int(x, y) != secret) water.Add(G(a, x, y));
            Interact(a, "Pond", InteractKind.Lake, "연못 (물수제비 · 말 씻기기)", PondLines, water.ToArray(), false, Vector2Int.zero, Vector2Int.zero);
            if (secret.x < 0) return;
            var it = Interact(a, "PondSecret", InteractKind.Search, "연못", PondLines, new[] { G(a, secret.x, secret.y) }, false, Vector2Int.zero, Vector2Int.zero);
            it.EditorSetParam((int)SecretId.Pond);
        }

        /// <summary>앉을 수 있는 벤치</summary>
        static void BenchAt(Area a, int x, int y)
        {
            Prop(a, "Bench", props["bench"], x + 0.5f, y, true);
            Interact(a, "Bench", InteractKind.Bench, "벤치 (앉기)", null, new[] { G(a, x, y) }, false, Vector2Int.zero, Vector2Int.zero);
        }

        /// <summary>쓰레기통: 연타로 뒤지기 + 쓰레기 버리기</summary>
        static void TrashBinAt(Area a, int index, int x, int y)
        {
            Prop(a, "TrashBin", props["trash"], x + 0.5f, y, true);
            var it = Interact(a, "TrashBin_" + index, InteractKind.TrashBin, "쓰레기통", null, new[] { G(a, x, y) }, false, Vector2Int.zero, Vector2Int.zero);
            it.EditorSetParam(index);
        }

        static Vector2Int G(Area a, int x, int y) { return a.o + new Vector2Int(x, y); }
        static void Set(Area a, int x, int y, char c) { a.tiles[x, y] = c; }
        static void Label(Area a, string text, float x, float y) { a.labels.Add(text); a.labelCells.Add(new Vector2(x, y)); }

        static void Fill(Area a, int x0, int y0, int x1, int y1, char c)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) a.tiles[x, y] = c;
        }

        static void BlockRect(Area a, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) a.block[x, y] = true;
        }

        static Vector2Int[] Cells(Area a, int x0, int y0, int x1, int y1)
        {
            var list = new List<Vector2Int>();
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) list.Add(G(a, x, y));
            return list.ToArray();
        }

        /// <summary>실내 벽: 윗줄 2칸(벽면+윗면), 좌우·아래 1칸. 모두 막힘</summary>
        static void Walls(Area a)
        {
            for (int x = 0; x < a.w; x++) { a.tiles[x, a.h - 1] = 'T'; a.tiles[x, a.h - 2] = 'W'; a.tiles[x, 0] = 'T'; }
            for (int y = 0; y < a.h; y++) { a.tiles[0, y] = 'T'; a.tiles[a.w - 1, y] = 'T'; }
            BlockEdge(a, a.h - 1);
            BlockRect(a, 0, a.h - 2, a.w - 1, a.h - 1);
        }

        static void BlockEdge(Area a, int maxY)
        {
            for (int x = 0; x < a.w; x++) for (int y = 0; y <= maxY; y++) if (a.tiles[x, y] == 'T' || a.tiles[x, y] == 'W') a.block[x, y] = true;
        }

        /// <summary>벽에 출입구 (매트, 통과 가능)</summary>
        static void Opening(Area a, int x, int y)
        {
            a.tiles[x, y] = 'm';
            a.block[x, y] = false;
        }

        static void FenceRect(Area a, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++) { a.tiles[x, y0] = 'f'; a.tiles[x, y1] = 'f'; }
            for (int y = y0; y <= y1; y++) { a.tiles[x0, y] = 'f'; a.tiles[x1, y] = 'f'; }
            BlockRect(a, x0, y0, x1, y1); // 울타리 안은 말 전용
        }

        /// <summary>울타리 안을 걸어 다닐 수 있게 풀고, 위쪽 변 gx0~gx1에 출입문(길)을 낸다</summary>
        static void OpenFence(Area a, int x0, int y0, int x1, int y1, int gx0, int gx1)
        {
            for (int x = x0 + 1; x < x1; x++) for (int y = y0 + 1; y < y1; y++) a.block[x, y] = false;
            for (int x = gx0; x <= gx1; x++) { a.tiles[x, y1] = 'r'; a.block[x, y1] = false; }
        }

        /// <summary>
        /// NPC가 물·건물 같은 막힌 칸이나 다른 NPC와 같은 칸에서 시작하지 않도록, 가장 가까운 빈 칸으로 옮긴다.
        /// (예전: 북쪽 주민이 연못 한가운데 서 있던 문제)
        /// </summary>
        static void FixNpcStarts(Area a)
        {
            var used = new HashSet<Vector2Int>();
            foreach (var kv in placedNpcs)
            {
                if (kv.Key != a) continue;
                var m = kv.Value;
                var start = m.EditorStartCell;
                if (Free(a, start, used)) { used.Add(start); continue; }
                var q = new Queue<Vector2Int>();
                var seen = new HashSet<Vector2Int> { start };
                q.Enqueue(start);
                Vector2Int found = start;
                bool ok = false;
                while (q.Count > 0 && !ok)
                {
                    var c = q.Dequeue();
                    foreach (var d in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right })
                    {
                        var n = c + d;
                        if (seen.Contains(n) || n.x < a.o.x || n.y < a.o.y || n.x >= a.o.x + a.w || n.y >= a.o.y + a.h) continue;
                        seen.Add(n);
                        if (Free(a, n, used)) { found = n; ok = true; break; }
                        q.Enqueue(n);
                    }
                }
                if (!ok) { Debug.LogWarning("[HorseRanch] NPC 빈 칸을 못 찾음: " + m.name); continue; }
                Debug.Log("[HorseRanch] " + m.name + " 시작 칸 " + start + " 이(가) 막혀 있어 " + found + " (으)로 옮김");
                m.EditorMoveStart(found);
                used.Add(found);
            }
        }

        static bool Free(Area a, Vector2Int g, HashSet<Vector2Int> used)
        {
            int x = g.x - a.o.x, y = g.y - a.o.y;
            return x >= 0 && y >= 0 && x < a.w && y < a.h && !a.block[x, y] && !used.Contains(g);
        }

        static void Finish(Area a)
        {
            FixNpcStarts(a);
            if (GrassAreas.Contains(a.name)) ScatterGrass(a);
            builtAreas.Add(a);
            var sprite = BakeGround("ground_" + areas.Count, a.tiles);
            var sr = PlaceSprite(a.root, "Ground", sprite, new Vector3(a.o.x, a.o.y, 0f), 0f);
            sr.sortingOrder = YSort.GroundOrder;
            var mini = MiniMap("minimap_" + areas.Count, a.tiles, a.block, a.buildings);
            var flat = new bool[a.w * a.h];
            for (int y = 0; y < a.h; y++) for (int x = 0; x < a.w; x++) flat[x + y * a.w] = a.block[x, y];
            var area = a.root.gameObject.AddComponent<WorldArea>();
            area.EditorSetup(a.name, a.o, a.w, a.h, flat, sprite);
            area.EditorSetMap(mini, a.labels.ToArray(), a.labelCells.ToArray());
            areas.Add(area);
        }

        static SpriteRenderer PlaceSprite(Transform parent, string name, Sprite s, Vector3 pos, float sortY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = YSort.Order(sortY);
            return sr;
        }

        /// <summary>소품 배치 (로컬 좌표). block=true면 해당 칸 막음. 피벗 아래 중앙 소품은 x에 .5를 준다</summary>
        static SpriteRenderer Prop(Area a, string name, Sprite s, float lx, float ly, bool block, int bw = 1, int bh = 1)
        {
            var sr = PlaceSprite(a.root, name, s, new Vector3(a.o.x + lx, a.o.y + ly + 0.05f, 0f), a.o.y + ly);
            if (block) BlockRect(a, Mathf.FloorToInt(lx), (int)ly, Mathf.FloorToInt(lx) + bw - 1, (int)ly + bh - 1);
            // 밟고 지나갈 수 있는 소품은 같은 칸에 선 사람보다 뒤에 그림 (건초 위에 서면 사람이 가려지던 문제)
            else sr.sortingOrder = YSort.Order(a.o.y + ly + 0.45f);
            return sr;
        }

        static void Counter(Area a, string name, int x, int y, int w, Color32 top, Color32 front)
        {
            var s = HorseRanchWorldArt.Counter("prop_counter_" + a.o.x + "_" + name, w, top, front);
            PlaceSprite(a.root, name, s, new Vector3(a.o.x + x, a.o.y + y, 0f), a.o.y + y);
        }

        /// <summary>건물: 스프라이트 + 발자국 막기 + 간판 + 지도 표시. 문 칸은 통과 가능하게 남기고 그 전역 좌표를 반환</summary>
        static Vector2Int BuildingAt(Area a, string id, string label, int x0, int y0, int w, int h, int doorX, Color32 roof, Color32 wall, Color32 trim)
        {
            Sprite nightSprite;
            var s = Facade(id, w, h, doorX, roof, wall, trim, out nightSprite);
            var bsr = PlaceSprite(a.root, id, s, new Vector3(a.o.x + x0, a.o.y + y0, 0f), a.o.y + y0);
            // 건물 발밑 그림자 띠 (땅 위, 건물 아래쪽으로 반 칸)
            var shade = PlaceSprite(a.root, id + "_Shadow", props["shadow_strip"], new Vector3(a.o.x + x0 + 0.15f, a.o.y + y0 + 0.05f, 0f), a.o.y + y0);
            shade.transform.localScale = new Vector3(w, 0.9f, 1f);
            shade.sortingOrder = YSort.GroundOrder + 5;
            // 밤에 켜지는 창문 · 전구 (건물 바로 위, 앞을 지나는 사람보다는 아래)
            var nsr = PlaceSprite(a.root, id + "_Night", nightSprite, new Vector3(a.o.x + x0, a.o.y + y0, 0f), a.o.y + y0);
            nsr.sortingOrder = bsr.sortingOrder + 1;
            nightGlows.Add(nsr);
            // 문 앞 불빛 (도박장 · 경기장은 크게)
            float fx = x0 + (doorX >= 0 ? doorX + 0.5f : w * 0.5f);
            float lr = id == "bld_hall" ? 6f : id == "bld_stadium" ? 4.5f : 2.8f;
            a.lights.Add(new Vector3(fx, y0 + 0.6f, lr));
            if (id == "bld_hall") { a.lights.Add(new Vector3(x0 + 2f, y0 + 1f, 3.5f)); a.lights.Add(new Vector3(x0 + w - 2f, y0 + 1f, 3.5f)); }
            if (id == "bld_stadium") { a.lights.Add(new Vector3(x0 + 0.5f, y0 + 9.6f, 4f)); a.lights.Add(new Vector3(x0 + w - 0.5f, y0 + 9.6f, 4f)); }   // 짧아진 조명탑 머리
            // 그림이 실제로 차 있는 칸만 막음 (지붕 위 빈 하늘 · 조명탑 기둥 때문에 길이 막히지 않게)
            var mask = HorseRanchWorldArt.LastFacadeMask;
            for (int cx = 0; cx < w; cx++)
                for (int cy = 0; cy < h; cy++)
                    if (mask == null || mask[cx, cy]) a.block[x0 + cx, y0 + cy] = true;
            a.buildings.Add(new KeyValuePairRect(new RectInt(x0, y0, w, h), roof));
            float signY = id == "bld_stadium" ? 3.75f : 2.45f;   // 경기장은 큰 아치 문 위로 (문과 겹치지 않게)
            Sign(a.root, label, new Vector3(a.o.x + x0 + w * 0.5f, a.o.y + y0 + signY, 0f), Mathf.Min(w - 0.4f, label.Length * 0.5f + 0.8f), YSort.Order(a.o.y + y0) + 5, 4.2f);
            if (doorX < 0) return new Vector2Int(-999, -999);
            a.block[x0 + doorX, y0] = false;
            return G(a, x0 + doorX, y0);
        }

        /// <summary>가로등: 등 소품 + 밤 어둠 구멍 + 땅에 퍼지는 불빛 + 등 머리 불빛</summary>
        static void LampAt(Area a, float lx, int ly)
        {
            Prop(a, "Lamp", props["lamp"], lx, ly, true);
            a.lights.Add(new Vector3(lx, ly + 0.4f, 4f));
            var pool = PlaceSprite(a.root, "LampLight", props["glow"], new Vector3(a.o.x + lx, a.o.y + ly + 0.4f, 0f), 0f);
            pool.transform.localScale = new Vector3(6.5f, 5f, 1f);
            pool.color = new Color(1f, 0.82f, 0.5f, 0.22f);
            pool.sortingOrder = 30600;
            var head = PlaceSprite(a.root, "LampBulb", props["glow"], new Vector3(a.o.x + lx, a.o.y + ly + 1.55f, 0f), 0f);
            head.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
            head.color = new Color(1f, 0.92f, 0.65f, 0.95f);
            head.sortingOrder = 30610;
            nightGlows.Add(pool); nightGlows.Add(head);
        }

        // 빈 풀밭에 풀 덤불을 뿌리는 바깥 구역
        static readonly HashSet<string> GrassAreas = new HashSet<string> { "목장 마을", "깊은 숲", "야생마 초원", "숨은 오두막" };

        /// <summary>
        /// 빈 풀밭('g' 칸)에 풀 덤불을 듬성듬성 배치 (지나갈 수 있음).
        /// 길 · 막힌 칸 · 상호작용 주변 · 건물 앞은 피하고, 군데군데 뭉쳐서 자연스럽게
        /// </summary>
        static void ScatterGrass(Area a)
        {
            var near = new HashSet<Vector2Int>();
            foreach (var b in a.buildings)
                for (int x = b.rect.xMin - 1; x <= b.rect.xMax; x++) for (int y = b.rect.yMin - 2; y <= b.rect.yMax; y++) near.Add(new Vector2Int(x, y));
            for (int y = 1; y < a.h - 1; y++)
                for (int x = 1; x < a.w - 1; x++)
                {
                    if (a.tiles[x, y] != 'g' || a.block[x, y]) continue;
                    var c = new Vector2Int(x, y);
                    if (a.reserved.Contains(c) || near.Contains(c)) continue;
                    bool roadSide = false;   // 길 바로 옆은 비워 둠
                    for (int d = 0; d < 4 && !roadSide; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        roadSide = a.tiles[nx, ny] == 'r' || a.tiles[nx, ny] == 'p';
                    }
                    if (roadSide) continue;
                    float patch = Hash01(x / 5, y / 5, 71) > 0.55f ? 0.22f : 0.05f;   // 뭉친 곳은 빽빽하게
                    if (Hash01(x, y, 13) >= patch) continue;
                    int v = (int)(Hash01(x, y, 29) * 3f) % 3;
                    float jx = (Hash01(x, y, 41) - 0.5f) * 0.5f, jy = Hash01(x, y, 53) * 0.4f;
                    Prop(a, "Grass", props["grass" + v], x + 0.5f + jx, y + jy, false);
                }
        }

        static float Hash01(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + salt * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>길 옆 풀밭에 일정 간격으로 가로등 자동 배치 (문 앞 · 상호작용 주변 · 건물 바로 앞은 피함)</summary>
        static void RoadLamps(Area a, float spacing)
        {
            var placed = new List<Vector2>();
            foreach (var l in a.lights) placed.Add(new Vector2(l.x, l.y));
            var near = new HashSet<Vector2Int>();
            foreach (var b in a.buildings)
                for (int x = b.rect.xMin - 1; x <= b.rect.xMax; x++) for (int y = b.rect.yMin - 2; y <= b.rect.yMax; y++) near.Add(new Vector2Int(x, y));
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int y = 3; y < a.h - 3; y++)
                for (int x = 3; x < a.w - 3; x++)
                {
                    if (a.tiles[x, y] != 'r') continue;
                    foreach (var d in dirs)
                    {
                        var c = new Vector2Int(x, y) + d;
                        if (a.block[c.x, c.y] || (a.tiles[c.x, c.y] != 'g' && a.tiles[c.x, c.y] != 'k')) continue;
                        if (a.reserved.Contains(c) || near.Contains(c)) continue;
                        // 막다른 통로가 되지 않게: 길 반대편이 막혀 있으면 패스
                        var back = c + d;
                        if (back.x < 0 || back.y < 0 || back.x >= a.w || back.y >= a.h || a.block[back.x, back.y]) continue;
                        var p = new Vector2(c.x + 0.5f, c.y);
                        bool far = true;
                        foreach (var q in placed) if ((q - p).sqrMagnitude < spacing * spacing) { far = false; break; }
                        if (!far) continue;
                        LampAt(a, c.x + 0.5f, c.y);
                        placed.Add(p);
                    }
                }
        }

        /// <summary>구역마다 어둠 덮개(가로등 자리 구멍) + NightLighting 연결</summary>
        static NightLighting BuildNightLighting()
        {
            const int margin = 14;
            var shades = new List<SpriteRenderer>();
            var scales = new List<float>();
            foreach (var a in builtAreas)
            {
                var sprite = NightShade("night_" + a.o.x, a.w, a.h, margin, a.lights);
                var sr = PlaceSprite(a.root, "NightShade", sprite, new Vector3(a.o.x - margin, a.o.y - margin, 0f), 0f);
                sr.sortingOrder = 30500;
                sr.enabled = false;
                shades.Add(sr);
                // 실외는 진하게, 숲은 달빛, 도박장은 불야성, 다른 실내는 불이 켜져 있어 약하게
                scales.Add(a.name == "목장 마을" || a.name == "경기장" || a.name == "야생마 초원" ? 1f : a.name == "깊은 숲" ? 0.8f : a.name == "마권 도박장" ? 0.12f : 0.3f);
            }
            var nl = worldRoot.gameObject.AddComponent<NightLighting>();
            nl.EditorSetup(shades.ToArray(), scales.ToArray(), nightGlows.ToArray());
            return nl;
        }

        static void Door(Area a, string name, Vector2Int cell, Vector2Int target, Vector2Int face)
        {
            Interact(a, name, InteractKind.Door, "들어가기", null, new[] { cell }, true, target, face);
            a.block[cell.x - a.o.x, cell.y - a.o.y] = false;
        }

        static Interactable Interact(Area a, string name, InteractKind kind, string display, string[] lines, Vector2Int[] cells, bool onStep, Vector2Int warp, Vector2Int face)
        {
            var go = new GameObject("Interact_" + name);
            go.transform.SetParent(a.root, false);
            foreach (var c in cells)
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) a.reserved.Add(new Vector2Int(c.x - a.o.x + dx, c.y - a.o.y + dy));
            var it = go.AddComponent<Interactable>();
            it.EditorSetup(map, kind, display, lines ?? new string[0], cells, onStep, warp, face);
            return it;
        }

        /// <summary>간판: 나무 받침(9-slice) + TextMeshPro 월드 텍스트. 텍스트를 반환 (이름표처럼 바꿔 쓸 수 있게)</summary>
        static TMP_Text Sign(Transform parent, string text, Vector3 pos, float width, int order, float fontSize)
        {
            var plate = PlaceSprite(parent, "Sign_" + text, props["plate"], pos, 0f);
            plate.drawMode = SpriteDrawMode.Sliced;
            float h = fontSize >= 4f ? 0.62f : 0.72f;
            plate.size = new Vector2(width, h);
            plate.sortingOrder = order;

            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(plate.transform, false);
            var t = go.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.24f, 0.15f, 0.08f);
            t.rectTransform.sizeDelta = new Vector2(width, h);
            t.rectTransform.localPosition = new Vector3(0f, 0.02f, 0f);
            t.sortingOrder = order + 1;
            return t;
        }

        static GridMover Character(string name, CharacterLook look, Vector2Int cell, Vector2Int face, float walk)
        {
            var go = new GameObject(name);
            go.transform.position = GridMover.CellToWorld(cell);
            var sr = go.AddComponent<SpriteRenderer>();
            var mover = go.AddComponent<GridMover>();
            mover.EditorSetup(map, sr, look, cell, face, walk);
            go.AddComponent<CharacterShadow>();   // 발밑 그림자 (플레이어 · 주민 · 경비 모두)
            return mover;
        }

        /// <summary>NPC: 이동 + 대화. wander가 null이면 제자리 (wander는 전역 좌표)</summary>
        static NpcController Npc(Area a, string name, CharacterLook look, int x, int y, Vector2Int face, RectInt? wander,
            InteractKind kind, string display, params string[] lines)
        {
            return Npc(a, name, look, x, y, face, wander, kind, display, lines, Vector2Int.zero, Vector2Int.zero);
        }

        static NpcController Npc(Area a, string name, CharacterLook look, int x, int y, Vector2Int face, RectInt? wander,
            InteractKind kind, string display, string[] lines, Vector2Int warp, Vector2Int warpFace)
        {
            var cell = G(a, x, y);
            var mover = Character("NPC_" + name + "_" + (npcCount++), look, cell, face, 2.6f);
            mover.transform.SetParent(a.root, true);
            var npc = mover.gameObject.AddComponent<NpcController>();
            var rect = wander.HasValue ? wander.Value : new RectInt(cell.x, cell.y, 1, 1);
            npc.EditorSetup(mover, rect, !wander.HasValue);
            var it = mover.gameObject.AddComponent<Interactable>();
            it.EditorSetup(map, kind, display, lines ?? new string[0], new Vector2Int[0], false, warp, warpFace);
            // 카운터 뒤 직원처럼 일부러 막힌 칸에 세운 고정 NPC는 제외하고, 돌아다니는 NPC만 검사
            if (wander.HasValue) placedNpcs.Add(new KeyValuePair<Area, GridMover>(a, mover));
            return npc;
        }

        /// <summary>말 그림자: 말 스프라이트는 가운데 기준이라 발 위치를 아래로 보정</summary>
        static void HorseShadow(GameObject horse)
        {
            horse.AddComponent<CharacterShadow>().EditorSetup(new Vector2(2.4f, 1.6f), new Vector2(0f, -0.58f));
        }

        /// <summary>시설 단계 장식 등록 (처음엔 꺼 둠, FacilityVisuals가 켬)</summary>
        static void Stage(FacilityId f, int level, GameObject go)
        {
            go.SetActive(false);
            facilityStages.Add(new FacilityVisuals.Stage { facility = f, minLevel = level, target = go });
        }

        /// <summary>방목장 · 훈련장의 내 말 (칸 단위, 앞에서 E로 타기)</summary>
        static void AddRanchHorses(string name, PaddockHorses.Mode mode, RectInt area, Vector2Int[] spots, int count)
        {
            var go = new GameObject(name);
            go.transform.SetParent(worldRoot, false);
            var list = new SpriteRenderer[count];
            for (int i = 0; i < list.Length; i++)
            {
                var h = new GameObject("Horse_" + i);
                h.transform.SetParent(go.transform, false);
                h.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                list[i] = h.AddComponent<SpriteRenderer>();
                list[i].sprite = horseArt.gallopA;
                HorseShadow(h);
            }
            go.AddComponent<PaddockHorses>().EditorSetup(runner, map, mode, area, spots ?? new Vector2Int[0], list, new[] { horseArt.gallopA, horseArt.gallopB });
        }

        static void AddTrackRunner(Transform parent, Rect loop, float speed, float startDist)
        {
            var go = new GameObject("TrackRunner");
            go.transform.SetParent(parent, false);
            var h = new GameObject("Horse");
            h.transform.SetParent(go.transform, false);
            h.transform.position = new Vector3(loop.x, loop.y, 0f);
            h.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            var sr = h.AddComponent<SpriteRenderer>();
            sr.sprite = horseArt.gallopA;
            sr.color = new Color(0.48f + startDist * 0.01f, 0.3f, 0.18f);
            var tr = go.AddComponent<TrackRunner>();
            tr.EditorSetup(sr, new[] { horseArt.gallopA, horseArt.gallopB }, loop, speed, startDist);
        }

        /// <summary>경기장 트랙의 8마리 (게이트에 일렬 대기 → 경주 때 오른쪽으로만 질주)</summary>
        static WorldRaceView AddWorldRace(Transform parent, float startX, float finishX, float laneTopY)
        {
            var go = new GameObject("TrackRace");
            go.transform.SetParent(parent, false);
            var roots = new Transform[8];
            var bodies = new SpriteRenderer[8];
            var silks = new SpriteRenderer[8];
            var jockeys = new SpriteRenderer[8];
            var numbers = new TMP_Text[8];
            var markers = new GameObject[8];
            for (int i = 0; i < 8; i++)
            {
                var r = new GameObject("Runner_" + (i + 1)).transform;
                r.SetParent(go.transform, false);
                r.position = new Vector3(startX, laneTopY - i, 0f);
                r.localScale = new Vector3(0.8f, 0.8f, 1f);
                bodies[i] = r.gameObject.AddComponent<SpriteRenderer>();
                bodies[i].sprite = horseArt.gallopA;
                bodies[i].color = new Color(0.55f, 0.36f, 0.2f);
                var s = new GameObject("Silk");
                s.transform.SetParent(r, false);
                silks[i] = s.AddComponent<SpriteRenderer>();
                silks[i].sprite = horseArt.silk;
                silks[i].color = UITheme.Silk[i];
                var jk = new GameObject("Jockey");
                jk.transform.SetParent(r, false);
                jockeys[i] = jk.AddComponent<SpriteRenderer>();
                jockeys[i].sprite = horseArt.jockey;

                var n = new GameObject("Number", typeof(RectTransform));
                n.transform.SetParent(r, false);
                var nt = n.AddComponent<TextMeshPro>();
                if (font != null) nt.font = font;
                nt.text = (i + 1).ToString(); nt.fontSize = 1.5f; nt.fontStyle = FontStyles.Bold; nt.alignment = TextAlignmentOptions.Center;
                nt.color = UITheme.SilkInk[i];
                nt.rectTransform.sizeDelta = new Vector2(0.3f, 0.3f);
                nt.rectTransform.localPosition = new Vector3(-0.03f, 0.05f, 0f);   // 안장천 가운데
                nt.sortingOrder = 30000;
                numbers[i] = nt;

                var m = new GameObject("Mine", typeof(RectTransform));
                m.transform.SetParent(r, false);
                var mt = m.AddComponent<TextMeshPro>();
                if (font != null) mt.font = font;
                mt.text = "내 말"; mt.fontSize = 3f; mt.fontStyle = FontStyles.Bold; mt.alignment = TextAlignmentOptions.Center;
                mt.color = UITheme.BoardFg;
                mt.rectTransform.sizeDelta = new Vector2(2f, 0.5f);
                mt.rectTransform.localPosition = new Vector3(0f, 0.85f, 0f);
                mt.sortingOrder = 30001;
                markers[i] = m;
                m.SetActive(false);
                roots[i] = r;
            }
            var focus = new GameObject("CameraFocus").transform;
            focus.SetParent(go.transform, false);
            focus.position = new Vector3(startX + 8f, laneTopY - 3.5f, 0f);
            var view = go.AddComponent<WorldRaceView>();
            view.EditorSetup(startX, finishX, laneTopY, roots, bodies, silks, jockeys, numbers, markers, new[] { horseArt.gallopA, horseArt.gallopB }, focus);
            return view;
        }

        // =====================================================================
        // 캐릭터 외형
        // =====================================================================
        static class Looks
        {
            static Color Hex(int rgb) { return UITheme.Hex(rgb); }
            static readonly Color NoHat = new Color(0f, 0f, 0f, 0f);
            static readonly Color Skin1 = Hex(0xF6D2B0), Skin2 = Hex(0xE2B48C), Skin3 = Hex(0xB98762);

            public static CharacterLook Player { get { return new CharacterLook(Skin1, Hex(0x4A3020), Hex(0x2E6FB8), Hex(0x2A2F45), Hex(0xC8372D), 0); } }
            public static CharacterLook Clerk { get { return new CharacterLook(Skin1, Hex(0x1E1A1A), Hex(0xF2F0E8), Hex(0x2B2B33), NoHat, 1); } }
            public static CharacterLook Clerk2 { get { return new CharacterLook(Skin2, Hex(0x3A2418), Hex(0xF2F0E8), Hex(0x2B2B33), NoHat, 0); } }
            public static CharacterLook Staff { get { return new CharacterLook(Skin2, Hex(0x2A1C14), Hex(0x2C3A6A), Hex(0x1F2440), Hex(0x2C3A6A), 0); } }
            public static CharacterLook Shopkeeper { get { return new CharacterLook(Skin1, Hex(0x7A4B2A), Hex(0x4E8C5A), Hex(0x5A4636), NoHat, 1); } }
            public static CharacterLook Trainer { get { return new CharacterLook(Skin3, Hex(0x1E1A1A), Hex(0xC23B33), Hex(0x2B2B33), Hex(0xF2F2F2), 0); } }
            public static CharacterLook StableKeeper { get { return new CharacterLook(Skin2, Hex(0x6A6A6A), Hex(0x8A6A44), Hex(0x4A5A7A), Hex(0xDCC07A), 0); } }
            public static CharacterLook Breeder { get { return new CharacterLook(Skin1, Hex(0xA8A8A8), Hex(0xF4F4F4), Hex(0x4A4A58), NoHat, 1); } }
            public static CharacterLook Tipster { get { return new CharacterLook(Skin2, Hex(0x2A1C14), Hex(0x96784E), Hex(0x3A3028), Hex(0x3C3228), 0); } }
            public static CharacterLook Dealer { get { return new CharacterLook(Skin3, Hex(0x2A1C14), Hex(0x7A3B2E), Hex(0x2E2A26), Hex(0x5A4030), 0); } }
            public static CharacterLook Vendor { get { return new CharacterLook(Skin1, Hex(0xC07030), Hex(0xE8C040), Hex(0x3A4A6A), Hex(0xF2F2F2), 0); } }
            public static CharacterLook Mom { get { return new CharacterLook(Skin1, Hex(0x5A3A26), Hex(0xE0A0B0), Hex(0x6A5A8A), NoHat, 1); } }
            public static CharacterLook Ragpicker { get { return new CharacterLook(Skin3, Hex(0xBDBDBD), Hex(0x6A6A4A), Hex(0x4A4036), Hex(0x8A7A5A), 0); } }
            public static CharacterLook Jockey { get { return new CharacterLook(Skin1, Hex(0x3A2418), Hex(0xE8E8E8), Hex(0xF0F0F0), Hex(0xC23B33), 0); } }
            public static CharacterLook Fisher { get { return new CharacterLook(Skin2, Hex(0x2A2A3A), Hex(0x4A7A5A), Hex(0x3A4A6A), Hex(0xD8C070), 0); } }
            public static CharacterLook Painter { get { return new CharacterLook(Skin1, Hex(0xC07030), Hex(0xF0E6D2), Hex(0x5A4A8A), Hex(0x8A3A5A), 1); } }
            public static CharacterLook Auntie { get { return new CharacterLook(Skin1, Hex(0x2A1C14), Hex(0xE07070), Hex(0xF4F0E4), Hex(0xF4F0E4), 1); } }
            public static CharacterLook FeedSeller { get { return new CharacterLook(Skin3, Hex(0x1E1A1A), Hex(0x5A8A4A), Hex(0x4A3A2E), Hex(0x3A6A3A), 0); } }
            public static CharacterLook Banker { get { return new CharacterLook(Skin2, Hex(0x2A2420), Hex(0x2E3A5A), Hex(0x22222A), NoHat, 0); } }
            public static CharacterLook Rival { get { return new CharacterLook(Skin3, Hex(0x141414), Hex(0x1E1E22), Hex(0x2A2A30), Hex(0x101012), 0); } }
            public static CharacterLook Thief { get { return new CharacterLook(Skin2, Hex(0x1E1A1A), Hex(0x3A3A40), Hex(0x2A2A30), Hex(0x1A1A1E), 0); } }
            public static CharacterLook Hood { get { return new CharacterLook(Skin3, Hex(0x1E1A1A), Hex(0x4A3A5A), Hex(0x2A2430), Hex(0x3A2A4A), 0); } }
            public static CharacterLook Merchant { get { return new CharacterLook(Skin3, Hex(0x3A2A1A), Hex(0x8A3A5A), Hex(0x3A3A2A), Hex(0x6A4A2A), 0); } }
            public static CharacterLook Father { get { return new CharacterLook(Skin1, Hex(0x3A2418), Hex(0xE8C040), Hex(0xF0F0F0), Hex(0xE8C040), 0); } }
            public static CharacterLook Master { get { return new CharacterLook(Skin2, Hex(0xD8D8D8), Hex(0x3A2A50), Hex(0x2A2030), Hex(0xB8860B), 0); } }

            static readonly int[] Shirts = { 0x7A9E3A, 0xD08A2E, 0x8A4FB0, 0x3A8EA8, 0xC0506A, 0x5A6E8A, 0xB8A040, 0x6A4A3A, 0x3A9A6A };
            static readonly int[] Hairs = { 0x3A2418, 0x1E1A1A, 0x8A5A2A, 0xC8A060, 0x6A3A2A, 0x2A2A3A };
            static readonly string[] Names = { "동네 아저씨", "산책하는 주민", "경마 팬", "학생", "할머니", "마부", "관광객", "목장 일꾼", "우체부", "화가", "낚시꾼" };

            public static CharacterLook Guard { get { return new CharacterLook(Skin2, Hex(0x1E1A1A), Hex(0x2E3E6A), Hex(0x1E2440), Hex(0x1E2440), 0); } }
            public static CharacterLook Town(int i)
            {
                Color[] skins = { Skin1, Skin2, Skin3 };
                return new CharacterLook(skins[i % 3], Hex(Hairs[i % Hairs.Length]), Hex(Shirts[i % Shirts.Length]), Hex(i % 2 == 0 ? 0x2A2F45 : 0x4A3A2E),
                    i % 4 == 1 ? Hex(Shirts[(i + 3) % Shirts.Length]) : NoHat, i % 3 == 0 ? 1 : 0);
            }

            public static string TownName(int i) { return Names[i % Names.Length]; }
        }
    }
}
