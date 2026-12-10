using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// GameUI 확장: 수상한 사람(도둑 추격 · 현상금), 화가 집 책상 밑 암시장(불법약 · 혈청 · 지하 도박 7종),
    /// 전설의 괴도(소매치기 · 문따기), 암시장 안에서는 새벽 2시에도 쓰러지지 않음.
    /// </summary>
    public partial class GameUI
    {
        [Header("암시장 · 수상한 사람")]
        [SerializeField] private BlackMarketHatch hatch;
        [Tooltip("지하 도박장 테이블 창 (주사위 · 카드 · 룰렛 · 블랙잭 · 야바위 · 달팽이 · 복권)")]
        [SerializeField] private CasinoView casino;
        [Tooltip("계단을 내려가면 도착하는 암시장 칸")]
        [SerializeField] private Vector2Int blackMarketEntry;
        [Tooltip("도둑이 달아날 때 이동 속도 배율 (플레이어 달리기로 따라잡을 수 있게)")]
        [SerializeField] [Range(1f, 2f)] private float thiefFleeSpeed = 1.45f;

        private const string BlackArea = "암시장";
        private Interactable thief;
        private float stealTimer, fleeTimer;
        private readonly HashSet<string> pickedToday = new HashSet<string>();
        private int pickedDay = -1;

        // =====================================================================
        // 매 틱 (UpdateNpcSchedule에서 0.25초마다)
        // =====================================================================
        private void UpdateUnderworld(int playerAreaIndex)
        {
            var g = Game;
            if (hatch != null) hatch.Sync(g.State.blackMarketFound);
            if (pickedDay != g.State.day) { pickedDay = g.State.day; pickedToday.Clear(); }
            if (thief == null)
            {
                thief = FindTarget(InteractKind.Thief, null);
                if (thief == null) return;
            }
            bool abroad = g.ThiefAbroad && !g.IsBedtime;
            if (!abroad && g.ThiefFleeing) { ThiefGone(false); return; }
            if (thief.gameObject.activeSelf != abroad) thief.gameObject.SetActive(abroad);
            if (!abroad) return;

            var npc = thief.GetComponent<NpcController>();
            var tc = npc.Mover.Cell;
            var pc = player.Mover.Cell;
            if (!g.ThiefFleeing)
            {
                // 바짝 붙어 있으면 지갑을 노린다
                bool close = map.AreaAt(tc) == map.AreaAt(pc) && Mathf.Abs(tc.x - pc.x) + Mathf.Abs(tc.y - pc.y) <= 1 && !IsBusy;
                stealTimer = close ? stealTimer + 0.25f : 0f;
                if (stealTimer >= 0.5f)
                {
                    stealTimer = 0f;
                    int amount = g.ThiefSteal();
                    if (amount <= 0) return;
                    audioManager.PlaySfx(SfxId.Shout, 0.7f);
                    toast.Show("수상한 사람이 지갑을 털어 달아났다! (" + amount.ToString("N0") + "G) 쫓아가 E로 붙잡아라!", true);
                    fleeTimer = g.Data.balance.thiefEscapeSeconds;
                    npc.Mover.SpeedScale = thiefFleeSpeed;
                    RunAway(npc);
                    UpdateGuide();
                }
                return;
            }
            // 달아나는 중
            fleeTimer -= 0.25f;
            if (!npc.OnRoute) RunAway(npc);
            if (fleeTimer <= 0f) { ThiefGone(true); return; }
            UpdateGuide();
        }

        /// <summary>도둑: 플레이어에게서 먼 길 위 칸으로 달아남</summary>
        private void RunAway(NpcController npc)
        {
            var from = npc.Mover.Cell;
            var area = map.AreaAt(from);
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var q = new Queue<Vector2Int>();
            q.Enqueue(from); prev[from] = from;
            Vector2Int best = from; float bestScore = -1f;
            var pc = player.Mover.Cell;
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            int steps = 0;
            while (q.Count > 0 && steps++ < 4000)
            {
                var c = q.Dequeue();
                float score = (c - pc).sqrMagnitude + UnityEngine.Random.value * 40f;
                if (score > bestScore && (c - from).sqrMagnitude > 64) { bestScore = score; best = c; }
                for (int i = 0; i < 4; i++)
                {
                    var nb = c + dirs[i];
                    if (prev.ContainsKey(nb) || !map.IsWalkable(nb) || map.AreaAt(nb) != area) continue;
                    prev[nb] = c;
                    q.Enqueue(nb);
                }
            }
            if (best == from) return;
            var path = new List<Vector2Int>();
            for (var k = best; k != from; k = prev[k]) path.Add(k);
            path.Reverse();
            if (path.Count > 30) path.RemoveRange(30, path.Count - 30);   // 조금씩 끊어서 방향을 자주 바꿈
            npc.FollowRoute(path, null);
        }

        private void ThiefGone(bool escaped)
        {
            if (escaped) { toast.Show("도둑을 놓쳤다… 돈은 영영 돌아오지 않는다.", true); audioManager.PlaySfx(SfxId.Boo, 0.4f); }
            Game.ThiefEscaped();
            if (thief != null) { var npc = thief.GetComponent<NpcController>(); npc.CancelRoute(); npc.Mover.SpeedScale = 1f; thief.gameObject.SetActive(false); }
            UpdateGuide();
        }

        /// <summary>길 안내: 도둑이 달아나는 중이면 도둑을 가리킴</summary>
        private Interactable ThiefTarget()
        {
            var g = Game;
            if (g == null || thief == null || !g.ThiefFleeing || !thief.gameObject.activeSelf) return null;
            return thief;
        }

        // =====================================================================
        // 상호작용 (LifeInteract에서 분기)
        // =====================================================================
        private bool UnderworldInteract(Interactable it)
        {
            var g = Game;
            switch (it.Kind)
            {
                case InteractKind.Thief: TalkThief(); return true;
                case InteractKind.BlackDesk: AskDesk(); return true;
                case InteractKind.BlackShop: AskBlackShop(it.Param, 0); return true;
                case InteractKind.Gamble: OpenCasino(it.Param); return true;
                case InteractKind.MasterThief: g.MetHidden(2); AskMasterThief(); return true;
                case InteractKind.TavernPatron:
                    dialogue.Show(it.DisplayName, g.PatronHint(it.Param) + "\n<size=80%><color=#566458>손님마다 하루 한 가지 이야기를 해요. 더 확실한 이야기는 테이블에서 안주를 시키면 들려줘요.</color></size>");
                    return true;
                case InteractKind.TavernBar: AskTavernOwner(it.DisplayName); return true;
                case InteractKind.TavernTable: AskTavernTable(); return true;
            }
            return false;
        }

        /// <summary>주점 주인: 음식 (내 효과) + 골든벨 (손님 전원에게 한턱)</summary>
        private void AskTavernOwner(string name)
        {
            var g = Game;
            var opts = new List<ModalAction>();
            for (int i = 0; i < RanchGame.TavernDishes.Length; i++)
            {
                int k = i, price = RanchGame.TavernDishPrices[i];
                bool done = g.Dish(i);
                string label = RanchGame.TavernDishes[i] + " " + price.ToString("N0") + "G - " + (done ? "오늘 먹음" : RanchGame.TavernDishDesc[i]);
                opts.Add(new ModalAction(label, () =>
                {
                    if (!g.BuyTavernDish(k)) return;
                    audioManager.PlaySfx(SfxId.Coin, 0.6f);
                    if (k == 3) RingGoldenBell();
                    else toast.Show(RanchGame.TavernDishes[k] + " 한 그릇 뚝딱! " + RanchGame.TavernDishDesc[k], false);
                }, k == 3 ? ModalStyle.Primary : ModalStyle.Normal, !done && g.State.gold >= price));
            }
            opts.Add(new ModalAction("나중에", null));
            dialogue.Show(name, "어서 와요. 따뜻한 거 한 그릇 할래요? 기분 좋으면 골든벨도 울려 보고.\n<size=80%><color=#566458>경주 이야기가 듣고 싶으면 손님들 테이블에서 안주를 시켜 봐요.</color></size>", opts.ToArray());
        }

        /// <summary>골든벨: 손님 전원 환호 + 손님 이야기를 한꺼번에</summary>
        private void RingGoldenBell()
        {
            var g = Game;
            audioManager.PlaySfx(SfxId.Bell, 0.9f);
            audioManager.PlaySfx(SfxId.Cheer, 0.7f);
            var sb = new StringBuilder("\"오늘 술값은 내가 낸다!\" 주점이 떠나가라 환호성이 터진다.\n<size=85%>");
            for (int i = 0; i < 5; i++) sb.Append("- ").Append(g.PatronHint(i)).Append("\n");
            sb.Append("</size><size=80%><color=#2A6A3D>오늘 행운 +15, 테이블 힌트 2번 공짜</color></size>");
            dialogue.Show("골든벨", sb.ToString());
        }

        /// <summary>주점 테이블: 안주를 시키면 테이블 손님이 더 확실한 경주 힌트를 들려줌</summary>
        private void AskTavernTable() { AskTavernBar("테이블 주문"); }

        private void AskTavernBar(string name)
        {
            var g = Game;
            int free = g.TavernFreeLeft;
            string[] what = { "1등 후보 둘", "1, 2등 (순서 모름)", "1 ~ 3등 순서" };
            var opts = new List<ModalAction>();
            for (int i = 0; i < RanchGame.TavernMenu.Length; i++)
            {
                int k = i, price = g.TavernPrice(i);
                string label = RanchGame.TavernMenu[i] + " " + (free > 0 ? "(공짜)" : price.ToString("N0") + "G") + " - " + what[i];
                opts.Add(new ModalAction(label, () =>
                {
                    string hint = g.BuyTavernHint(k);
                    if (hint == null) return;
                    audioManager.PlaySfx(SfxId.Coin, 0.6f);
                    dialogue.Show("옆 테이블 손님", hint);
                }, k == 2 ? ModalStyle.Primary : ModalStyle.Normal, free > 0 || g.State.gold >= price));
            }
            opts.Add(new ModalAction("나중에", null));
            dialogue.Show(name, "손님들이 슬쩍 쳐다본다. 안주를 하나 시켜 주면 입이 풀릴 것 같다. 비싼 걸 시킬수록 확실한 얘기가 나온다."
                + (free > 0 ? "\n<size=85%><color=#2A6A3D>오늘 먹은 튀김 덕에 " + free + "번은 공짜!</color></size>" : ""), opts.ToArray());
        }

        private void TalkThief()
        {
            var g = Game;
            var npc = thief.GetComponent<NpcController>();
            if (g.ThiefFleeing)
            {
                int stolen = g.State.thiefStolen;
                int bounty = g.CatchThief();
                npc.CancelRoute(); npc.Mover.SpeedScale = 1f;
                thief.gameObject.SetActive(false);
                audioManager.PlaySfx(SfxId.Coin); audioManager.PlaySfx(SfxId.Fanfare, 0.6f);
                dialogue.Show("수상한 사람", "끄악! 잘못했어요, 돈 돌려드릴게요!\n<size=85%><color=#2A6A3D>되찾은 돈 " + stolen.ToString("N0") + "G + 경비대 현상금 " + bounty.ToString("N0") + "G</color></size>");
                UpdateGuide();
                return;
            }
            dialogue.Show("수상한 사람", "…뭘 봐? 갈 길 가.\n<size=80%><color=#566458>모자를 푹 눌러쓰고 주머니를 자꾸 만지작거린다.</color></size>",
                new ModalAction("정체를 캐묻기", () =>
                {
                    if (UnityEngine.Random.value < 0.4f)
                    {
                        int bounty = g.CatchThiefEarly();
                        thief.gameObject.SetActive(false);
                        audioManager.PlaySfx(SfxId.Coin);
                        dialogue.Show("수상한 사람", "제, 젠장… 주머니에서 남의 지갑이 우르르 쏟아졌다.\n<size=85%><color=#2A6A3D>경비대에 넘겼다. 현상금 " + bounty.ToString("N0") + "G</color></size>");
                    }
                    else
                    {
                        g.State.thiefDoneDay = g.State.day;
                        thief.gameObject.SetActive(false);
                        dialogue.Show("수상한 사람", "생사람 잡지 마! 기분 나쁘게.\n<size=80%><color=#566458>화를 내며 골목으로 사라졌다. 오늘은 다시 안 보일 것 같다.</color></size>");
                    }
                }, ModalStyle.Primary),
                new ModalAction("그냥 지나가기", null));
        }

        // ===== 화가 집 책상 =====
        private void AskDesk()
        {
            var g = Game;
            if (g.State.blackMarketFound)
            {
                dialogue.Show("", "밀어 둔 책상 아래로 어두운 계단이 이어진다. 아래에서 웅성거리는 소리와 주사위 구르는 소리가 들린다.",
                    new ModalAction("내려가기", () => WarpBlackMarket(), ModalStyle.Primary), new ModalAction("그만두기", null));
                return;
            }
            dialogue.Show("", "낡은 책상이다. 다리 밑 바닥에 끌린 자국이 나 있다… 바람도 조금 새어 나오는 것 같다.",
                new ModalAction("책상을 밀어 본다", () =>
                {
                    g.FindBlackMarket();
                    hatch.Sync(true);
                    audioManager.PlaySfx(SfxId.Door);
                    dialogue.Show("", "끼이익… 책상이 밀려나자 바닥에 숨겨진 문이 드러났다!\n지하로 내려가는 계단이다.",
                        new ModalAction("내려가기", () => WarpBlackMarket(), ModalStyle.Primary), new ModalAction("나중에", null));
                }, ModalStyle.Primary),
                new ModalAction("그만두기", null));
        }

        private void WarpBlackMarket()
        {
            Warp(blackMarketEntry, Vector2Int.up);
        }

        // ===== 불법약 · 혈청 (말 고르기 → 바로 사용) =====
        /// <summary>노점 하나 = 물건 2개 (RanchGame.BlackStallItems)</summary>
        private void AskBlackShop(int shop, int page)
        {
            var g = Game;
            shop = Mathf.Clamp(shop, 0, RanchGame.BlackStallCount - 1);
            string who = RanchGame.BlackStallNames[shop];
            var body = new StringBuilder("싸게는 못 줘. 대신 확실하지. 말이 버틸지는… 운이야.");
            body.Append("\n<size=80%>");
            var opts = new List<ModalAction>();
            for (int k = 0; k < 2; k++)
            {
                int idx = RanchGame.BlackStallItems[shop, k];
                var it = RanchGame.BlackItems[idx];
                body.Append("<b>").Append(it.name).Append("</b> ").Append(it.desc).Append(it.raceOnly ? " (다음 경주 1회)" : " (영구)")
                    .Append(" - ").Append(it.price.ToString("N0")).Append("G <color=#C0392B>사망 ").Append(it.deathPct).Append("%</color>\n");
                opts.Add(new ModalAction(it.name + " (" + it.price.ToString("N0") + "G)", () => ChooseHorse(it.name + "을(를) 누구에게?", 0, h => ApplyBlack(idx, h)), ModalStyle.Normal, g.State.gold >= it.price));
            }
            body.Append("</size>");
            opts.Add(new ModalAction("나가기", null));
            dialogue.Show(who, body.ToString().TrimEnd(), opts.ToArray());
        }

        private void ApplyBlack(int idx, HorseData h)
        {
            bool died;
            string msg = Game.UseBlackItem(idx, h.id, out died);
            if (msg == null) return;
            audioManager.PlaySfx(died ? SfxId.Warning : SfxId.Snort);
            if (died) audioManager.PlaySfx(SfxId.Neigh, 0.6f);
            dialogue.Show("", msg);
        }

        /// <summary>말 고르기 (3마리씩 넘김). 훈련 중인 말은 빼고</summary>
        private void ChooseHorse(string question, int page, System.Action<HorseData> pick)
        {
            var list = new List<HorseData>();
            foreach (var h in Game.State.horses) if (!h.IsTraining) list.Add(h);
            if (list.Count == 0) { dialogue.Show("", "고를 수 있는 말이 없다. (훈련 중인 말은 안 됨)"); return; }
            int pages = (list.Count + 2) / 3;
            page = page % pages;
            var opts = new List<ModalAction>();
            for (int i = page * 3; i < Mathf.Min(list.Count, page * 3 + 3); i++)
            {
                var h = list[i];
                opts.Add(new ModalAction(h.name + " (총합 " + (int)h.Total + ")", () => pick(h)));
            }
            opts.Add(pages > 1 ? new ModalAction("다른 말", () => ChooseHorse(question, page + 1, pick)) : new ModalAction("그만두기", null));
            dialogue.Show("", question, opts.ToArray());
        }

        // ===== 지하 도박장: 테이블마다 전용 창에서 직접 보여 주는 연출 =====
        private void OpenCasino(int game)
        {
            if (casino == null) return;
            casino.SetGame(game);
            OpenWindow(WindowId.Casino, RanchGame.CasinoGames[Mathf.Clamp(game, 0, RanchGame.CasinoGames.Length - 1)] + " 테이블");
        }

        // ===== 전설의 괴도 =====
        private void AskMasterThief()
        {
            var g = Game;
            var b = g.Data.balance;
            if (g.State.skillPickpocket && g.State.skillLockpick)
            {
                dialogue.ShowAuto("전설의 괴도", "가르칠 건 다 가르쳤다. 이제 네 손이 기억할 거다. 단, 착한 사람 주머니는 털지 마라.", 4f);
                return;
            }
            dialogue.Show("전설의 괴도", "후후… 여기까지 찾아오다니 제법이구나. 한때 이 나라 금고란 금고는 다 열어 봤지.\n돈만 낸다면 내 기술을 하나씩 가르쳐 주마.\n"
                + "<size=80%><color=#566458>소매치기: 주민에게 말을 걸 때 주머니를 털 수 있음 (성공 " + b.pickpocketChance + "%, 들키면 벌금)\n"
                + "문따기: 밤 10시 이후 잠긴 문을 열 수 있음 (성공 " + b.lockpickChance + "%)</color></size>",
                new ModalAction(g.State.skillPickpocket ? "소매치기 (배움)" : "소매치기 배우기 (" + b.pickpocketFee.ToString("N0") + "G)", () => Learn(true), ModalStyle.Primary, !g.State.skillPickpocket && g.State.gold >= b.pickpocketFee),
                new ModalAction(g.State.skillLockpick ? "문따기 (배움)" : "문따기 배우기 (" + b.lockpickFee.ToString("N0") + "G)", () => Learn(false), ModalStyle.Primary, !g.State.skillLockpick && g.State.gold >= b.lockpickFee),
                new ModalAction("그만두기", null));
        }

        private void Learn(bool pickpocket)
        {
            if (!Game.LearnSkill(pickpocket)) return;
            audioManager.PlaySfx(SfxId.Fanfare, 0.7f);
            dialogue.Show("전설의 괴도", pickpocket
                ? "손목에 힘을 빼라. 눈은 상대의 눈을, 손은 상대의 주머니를. …그래, 그거다.\n<size=80%><color=#2A6A3D>기술 습득: 소매치기 - 주민에게 말을 걸면 '주머니 털기'를 고를 수 있다</color></size>"
                : "자물쇠는 귀로 여는 거다. 딸깍 소리가 두 번 나면… 열렸지?\n<size=80%><color=#2A6A3D>기술 습득: 문따기 - 밤에 잠긴 문 앞에서 '문 따기'를 고를 수 있다</color></size>");
        }

        // =====================================================================
        // 소매치기 · 문따기 · 암시장 새벽
        // =====================================================================
        /// <summary>주민 잡담 대신 고를 수 있는 '주머니 털기' (하루 한 사람 한 번)</summary>
        private bool OfferPickpocket(Interactable it, string line)
        {
            var g = Game;
            if (!g.State.skillPickpocket || it.GetComponent<NpcController>() == null) return false;
            if (pickedToday.Contains(it.DisplayName + it.GetInstanceID())) return false;
            string key = it.DisplayName + it.GetInstanceID();
            dialogue.Show(it.DisplayName, line,
                new ModalAction("대화 끝내기", null, ModalStyle.Primary),
                new ModalAction("주머니 털기 (" + g.Data.balance.pickpocketChance + "%)", () =>
                {
                    pickedToday.Add(key);
                    int r = g.Pickpocket(it.DisplayName);
                    if (r > 0) { audioManager.PlaySfx(SfxId.Coin, 0.5f); toast.Show("슬쩍… " + r.ToString("N0") + "G를 챙겼다.", false); }
                    else { audioManager.PlaySfx(SfxId.Shout, 0.6f); dialogue.Show(it.DisplayName, "어딜 손대! 경비대 불러!\n<size=80%><color=#C0392B>벌금 " + (-r).ToString("N0") + "G</color></size>"); }
                }));
            return true;
        }

        /// <summary>밤에 잠긴 문: 문따기 기술이 있으면 시도</summary>
        private bool OfferLockpick(Interactable door)
        {
            var g = Game;
            if (!g.State.skillLockpick) return false;
            dialogue.Show("", "문이 잠겨 있다. 주머니 속 철사를 만지작거린다…",
                new ModalAction("문 따기 (" + g.Data.balance.lockpickChance + "%)", () =>
                {
                    if (g.TryLockpick()) { audioManager.PlaySfx(SfxId.Door, 0.5f); Warp(door.WarpCell, door.WarpFacing); }
                    else { audioManager.PlaySfx(SfxId.Click); dialogue.Show("", "딸깍… 철사가 미끄러졌다. 어디선가 개 짖는 소리가 난다. 오늘은 그만두자."); }
                }, ModalStyle.Primary),
                new ModalAction("그만두기", null));
            return true;
        }

        /// <summary>새벽 2시: 암시장 안이면 쓰러지지 않고 밤샘 시작 (시간은 아침 6시까지 계속 흐르고, 중간에 나가도 그대로 흐름)</summary>
        private bool HoldPassOut()
        {
            if (currentArea == JailArea && Game.InJail) { SleepInJail(); return true; }   // 감옥에선 그대로 잠듦
            if (currentArea != BlackArea && currentArea != MazeArea) return false;
            Game.BeginAllNighter();
            toast.Show("새벽 2시. 암시장은 이제부터가 본게임이다. 아침 6시까지 시간이 계속 흐른다", true);
            return true;
        }

        /// <summary>밤샘 끝 아침 6시: 그 자리에서 날짜만 넘어감. 암시장 안이면 밤샘 횟수 +1 (2번 연속이면 단속)</summary>
        private void AllNighterDawn()
        {
            bool inBlack = currentArea == BlackArea || currentArea == MazeArea;
            Game.NextDay();   // 못 본 경주 정산 + 날짜 넘김 (아침 6시)
            if (inBlack)
            {
                Game.State.blackNights++;
                if (raid != null && Game.State.blackNights < 2) raid.RestoreCrowd();
                toast.Show("암시장에서 밤을 꼬박 새웠다. " + Game.State.day + "일차 아침…", true);
            }
            else toast.Show("밤을 꼬박 새웠다. 날이 밝았다 (" + Game.State.day + "일차)", true);
            while (autoRaceNews.Count > 0) toast.Show(autoRaceNews.Dequeue(), false);
            RefreshHud();
            if (inBlack) OnBlackMarketDawn();
        }

        /// <summary>암시장 밤샘 다음 날 아침 (연속 2번이면 경비대 단속)</summary>
        partial void OnBlackMarketDawn();

        private void CheckPendingPassOut() { }
    }
}
