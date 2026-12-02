using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// GameUI 확장: 수상한 사람(도둑 추격 · 현상금), 화가 집 책상 밑 암시장(불법약 · 혈청 · 지하 도박 3종),
    /// 전설의 괴도(소매치기 · 문따기), 암시장 안에서는 새벽 2시에도 쓰러지지 않음.
    /// </summary>
    public partial class GameUI
    {
        [Header("암시장 · 수상한 사람")]
        [SerializeField] private BlackMarketHatch hatch;
        [Tooltip("계단을 내려가면 도착하는 암시장 칸")]
        [SerializeField] private Vector2Int blackMarketEntry;
        [Tooltip("도둑이 달아날 때 이동 속도 배율 (플레이어 달리기로 따라잡을 수 있게)")]
        [SerializeField] [Range(1f, 2f)] private float thiefFleeSpeed = 1.45f;

        private const string BlackArea = "암시장";
        private Interactable thief;
        private float stealTimer, fleeTimer;
        private bool passOutPending;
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
                case InteractKind.Gamble: AskBet(it.Param); return true;
                case InteractKind.MasterThief: AskMasterThief(); return true;
            }
            return false;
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
        private void AskBlackShop(int shop, int page)
        {
            var g = Game;
            var items = new List<int>();
            for (int i = 0; i < RanchGame.BlackItems.Length; i++) if (RanchGame.BlackItems[i].raceOnly == (shop == 0)) items.Add(i);
            string who = shop == 0 ? "약장수" : "혈청 상인";
            int per = 3, pages = (items.Count + per - 1) / per;
            page = Mathf.Clamp(page, 0, pages - 1);
            var body = new StringBuilder(shop == 0 ? "효과는 확실하지. 대신 말이 버틸지는… 운이야. 다음 경주 한 번만 듣는다." : "한 번 맞으면 평생 가는 힘이야. 심장이 약한 말은 못 버티지만.");
            body.Append("\n<size=80%>");
            var opts = new List<ModalAction>();
            for (int k = page * per; k < Mathf.Min(items.Count, page * per + per); k++)
            {
                int idx = items[k];
                var it = RanchGame.BlackItems[idx];
                body.Append("<b>").Append(it.name).Append("</b> ").Append(it.desc).Append(" - ").Append(it.price.ToString("N0")).Append("G <color=#C0392B>사망 ").Append(it.deathPct).Append("%</color>\n");
                opts.Add(new ModalAction(it.name + " (" + it.price.ToString("N0") + "G)", () => ChooseHorse(it.name + "을(를) 누구에게?", 0, h => ApplyBlack(idx, h)), ModalStyle.Normal, g.State.gold >= it.price));
            }
            body.Append("</size>");
            if (pages > 1) opts.Add(new ModalAction(page + 1 < pages ? "다음 물건" : "처음 물건", () => AskBlackShop(shop, (page + 1) % pages)));
            else opts.Add(new ModalAction("나가기", null));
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

        // ===== 지하 도박 3종 =====
        private static readonly string[] GameNames = { "주사위 홀짝", "하이로우", "룰렛" };

        private void AskBet(int game)
        {
            var g = Game;
            var bets = g.Data.balance.blackBets;
            string rules = game == 0 ? "주사위 두 개를 굴려 합이 홀인지 짝인지. 맞히면 1.9배."
                : game == 1 ? "보여 준 카드(1~13)보다 다음 카드가 높을지 낮을지. 어려운 쪽일수록 배당이 커. 같으면 집이 이겨."
                : "0부터 12까지. 홀수 빨강 · 짝수 검정은 2배, 0 초록은 12배.";
            var opts = new List<ModalAction>();
            for (int i = 0; i < bets.Length && i < 3; i++)
            {
                int bet = bets[i];
                opts.Add(new ModalAction(bet.ToString("N0") + "G 걸기", () => PlayGame(game, bet), ModalStyle.Normal, g.State.gold >= bet));
            }
            opts.Add(new ModalAction("그만두기", null));
            dialogue.Show(GameNames[game] + " 딜러", rules + "\n<size=80%><color=#566458>소지금 " + g.State.gold.ToString("N0") + "G - 오늘 지하 도박 " + g.State.blackWins + "승 " + g.State.blackLosses + "패</color></size>", opts.ToArray());
        }

        private void PlayGame(int game, int bet)
        {
            var g = Game;
            string dealer = GameNames[game] + " 딜러";
            if (game == 0)
            {
                dialogue.Show(dealer, "홀이야, 짝이야?",
                    new ModalAction("홀", () => DiceResult(bet, true), ModalStyle.Primary), new ModalAction("짝", () => DiceResult(bet, false), ModalStyle.Primary), new ModalAction("그만두기", null));
            }
            else if (game == 1)
            {
                int shown = g.HighLowCard();
                float hi = RanchGame.HighLowOdds(shown, true), lo = RanchGame.HighLowOdds(shown, false);
                dialogue.Show(dealer, "카드는 <b>" + CardName(shown) + "</b>. 다음 카드는?",
                    new ModalAction(hi > 0f ? "높다 (" + hi.ToString("0.0") + "배)" : "높다 (불가)", () => CardResult(bet, shown, true), ModalStyle.Primary, hi > 0f),
                    new ModalAction(lo > 0f ? "낮다 (" + lo.ToString("0.0") + "배)" : "낮다 (불가)", () => CardResult(bet, shown, false), ModalStyle.Primary, lo > 0f),
                    new ModalAction("그만두기", null));
            }
            else
            {
                dialogue.Show(dealer, "어디에 걸겠어?",
                    new ModalAction("빨강 (2배)", () => WheelResult(bet, 0), ModalStyle.Primary),
                    new ModalAction("검정 (2배)", () => WheelResult(bet, 1), ModalStyle.Primary),
                    new ModalAction("초록 0 (12배)", () => WheelResult(bet, 2), ModalStyle.Normal),
                    new ModalAction("그만두기", null));
            }
        }

        private static string CardName(int c) { return c == 1 ? "A" : c == 11 ? "J" : c == 12 ? "Q" : c == 13 ? "K" : c.ToString(); }

        private void DiceResult(int bet, bool odd)
        {
            int d1, d2;
            int pay = Game.PlayDice(bet, odd, out d1, out d2);
            if (pay < 0) return;
            audioManager.PlaySfx(SfxId.Click);
            GambleOutcome(0, bet, pay, "딸그락… <b>" + d1 + "</b>과 <b>" + d2 + "</b>, 합 " + (d1 + d2) + " (" + ((d1 + d2) % 2 == 1 ? "홀" : "짝") + ")");
        }

        private void CardResult(int bet, int shown, bool high)
        {
            int next;
            int pay = Game.PlayHighLow(bet, shown, high, out next);
            if (pay < 0) return;
            audioManager.PlaySfx(SfxId.Click);
            GambleOutcome(1, bet, pay, CardName(shown) + " 다음 카드는 <b>" + CardName(next) + "</b>");
        }

        private void WheelResult(int bet, int pick)
        {
            int n;
            int pay = Game.PlayRoulette(bet, pick, out n);
            if (pay < 0) return;
            audioManager.PlaySfx(SfxId.Click);
            string color = n == 0 ? "<color=#2A8A3D>초록</color>" : n % 2 == 1 ? "<color=#C0392B>빨강</color>" : "검정";
            GambleOutcome(2, bet, pay, "구슬이 멈춘 곳은 <b>" + n + "</b> " + color);
        }

        private void GambleOutcome(int game, int bet, int pay, string what)
        {
            if (pay > 0) audioManager.PlaySfx(pay >= bet * 5 ? SfxId.Fanfare : SfxId.Coin);
            string res = pay > 0 ? "<color=#2A6A3D><b>" + pay.ToString("N0") + "G 획득!</b></color>" : "<color=#8B3A3A>판돈을 잃었다.</color>";
            dialogue.Show(GameNames[game] + " 딜러", what + "\n" + res,
                new ModalAction("한 판 더 (" + bet.ToString("N0") + "G)", () => PlayGame(game, bet), ModalStyle.Primary, Game.State.gold >= bet),
                new ModalAction("판돈 바꾸기", () => AskBet(game)),
                new ModalAction("그만두기", null));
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

        /// <summary>새벽 2시: 암시장 안이면 쓰러지지 않고, 밖으로 나가는 순간 쓰러진다</summary>
        private bool HoldPassOut()
        {
            if (currentArea != BlackArea) return false;
            if (!passOutPending) toast.Show("새벽 2시. 여기선 아무도 잠들지 않는다… (지상으로 나가면 바로 쓰러질 거다)", true);
            passOutPending = true;
            return true;
        }

        private void CheckPendingPassOut()
        {
            if (!passOutPending || currentArea == BlackArea || IsBusy) return;
            passOutPending = false;
            if (Game.ClockMinute >= Game.Data.balance.passOutMinute)
                dialogue.ShowThen("", "지상의 차가운 새벽 공기를 마시자 다리에 힘이 풀렸다…", PassOut);
        }
    }
}
