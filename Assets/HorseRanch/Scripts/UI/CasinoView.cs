using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 지하 도박장 테이블 창: 판돈 고르기 → 행동 버튼 → 테이블 위에서 직접 움직이는 연출.
    /// 0 주사위 홀짝 (통 흔들기 → 열기), 1 하이로우 (카드 뒤집기), 2 룰렛 (휠과 구슬),
    /// 3 블랙잭 (카드 나눠 주기), 4 야바위 (컵 섞기 → 고르기), 5 달팽이 경주, 6 복권 긁기 (칸을 눌러 긁기).
    /// 결과와 돈 계산은 RanchGame이 먼저 하고, 여기서는 그 결과대로 보여 주기만 한다.
    /// </summary>
    public class CasinoView : RanchViewBase
    {
        [Header("테이블")]
        [Tooltip("게임 소품이 올라가는 무대 (가운데 기준 좌표)")]
        [SerializeField] private RectTransform stage;
        [SerializeField] private Image stageBack;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private TMP_Text rulesText;
        [SerializeField] private TMP_Text goldText;
        [Tooltip("런타임에 만드는 글자(카드 숫자 등)에 쓸 글꼴")]
        [SerializeField] private TMP_FontAsset font;

        [Header("버튼")]
        [SerializeField] private Button[] betButtons;
        [SerializeField] private TMP_Text[] betLabels;
        [SerializeField] private Button[] actionButtons;
        [SerializeField] private TMP_Text[] actionLabels;
        [SerializeField] private AudioManager audioManager;

        [Header("연출 속도")]
        [Tooltip("주사위 통 흔드는 시간 (초)")] [SerializeField] [Range(0.4f, 2.5f)] private float shakeTime = 1.2f;
        [Tooltip("룰렛이 도는 시간 (초)")] [SerializeField] [Range(2f, 7f)] private float wheelTime = 4.2f;
        [Tooltip("달팽이 1등이 들어오는 시간 (초)")] [SerializeField] [Range(3f, 12f)] private float snailTime = 6.5f;

        // 테이블 색 (게임별)
        private static readonly Color[] Felt =
        {
            new Color32(92, 52, 34, 255),    // 주사위: 진한 나무
            new Color32(26, 104, 74, 255),   // 하이로우: 초록 펠트
            new Color32(24, 96, 64, 255),    // 룰렛
            new Color32(20, 110, 96, 255),   // 블랙잭: 청록 펠트
            new Color32(110, 30, 40, 255),   // 야바위: 자주색 천
            new Color32(150, 120, 80, 255),  // 달팽이: 모래 트랙
            new Color32(58, 50, 92, 255),    // 복권: 남보라 진열대
        };

        private int game;
        private int betIndex;
        private bool busy;
        private readonly Action[] actions = new Action[5];
        private readonly List<GameObject> pieces = new List<GameObject>();

        // ----- 게임별 소품 참조 -----
        private Image diceCup; private readonly Image[] dice = new Image[2];
        private CardUI hiShown, hiNext; private int shownCard;
        private RectTransform wheel; private Image wheelBall; private readonly Image[] rouletteBoxes = new Image[3];
        private readonly List<CardUI> bjDealer = new List<CardUI>(), bjPlayer = new List<CardUI>();
        private TMP_Text bjDealerTotal, bjPlayerTotal; private RectTransform bjDeck;
        private readonly Image[] cups = new Image[3]; private readonly int[] cupAt = { 0, 1, 2 }; private Image shellBall;
        private readonly Image[] snailImgs = new Image[5]; private readonly TMP_Text[] snailLabels = new TMP_Text[5];
        private readonly Image[] scratchCovers = new Image[9]; private readonly TMP_Text[] scratchLabels = new TMP_Text[9];
        private readonly int[] scratchCells = new int[9]; private readonly bool[] scratchOpen = new bool[9];
        private bool ticketOpen; private int ticketBet, ticketPay, ticketPrize;

        private class CardUI
        {
            public Image img;
            public TMP_Text label;
            public RectTransform rt { get { return img.rectTransform; } }
        }

        // 배치 상수 (무대 가운데 기준 px)
        private static readonly float[] ShellX = { -230f, 0f, 230f };
        private const float ShellY = -20f, ShellLift = 120f;
        private const float SnailStartX = -250f, SnailFinishX = 330f;

        private void Awake()
        {
            for (int i = 0; i < betButtons.Length; i++)
            {
                int k = i;
                betButtons[i].onClick.AddListener(() => { if (!busy && !HandOpen()) { betIndex = k; Refresh(); } });
            }
            for (int i = 0; i < actionButtons.Length; i++)
            {
                int k = i;
                actionButtons[i].onClick.AddListener(() => { if (!busy && k < actions.Length && actions[k] != null) actions[k](); });
            }
        }

        protected override void OnDisable()
        {
            // 연출 도중 창을 닫아도 돈은 이미 정산됨. 블랙잭은 그 자리에서 멈춤(스탠드), 야바위는 자리를 뜨면 판돈을 잃음
            StopAllCoroutines();
            busy = false;
            ticketOpen = false;   // 복권은 살 때 이미 정산됨
            if (runner != null && runner.Game != null)
            {
                var g = runner.Game;
                if (g.Blackjack != null && g.Blackjack.active) g.BlackjackStand();
                if (g.Shell != null && g.Shell.active) g.ShellPick(-1);
            }
            base.OnDisable();
        }

        /// <summary>창을 열기 전에 GameUI가 호출: 어떤 테이블인지 정하고 소품을 새로 놓는다</summary>
        public void SetGame(int g)
        {
            game = Mathf.Clamp(g, 0, RanchGame.CasinoGames.Length - 1);
            StopAllCoroutines();
            busy = false;
            ClearStage();
            if (stageBack != null) stageBack.color = Felt[game];
            switch (game)
            {
                case 0: BuildDice(); break;
                case 1: BuildHighLow(); break;
                case 2: BuildRoulette(); break;
                case 3: BuildBlackjack(); break;
                case 4: BuildShell(); break;
                case 5: BuildSnails(); break;
                default: BuildScratch(); break;
            }
            resultText.text = "판돈을 고르고 아래 버튼을 누르세요.";
        }

        // =====================================================================
        // 새로고침: 소지금 · 판돈 · 행동 버튼
        // =====================================================================
        public override void Refresh()
        {
            if (Game == null) return;
            var bets = Data.balance.blackBets;
            betIndex = Mathf.Clamp(betIndex, 0, bets.Length - 1);
            bool lockBet = busy || HandOpen();
            for (int i = 0; i < betButtons.Length; i++)
            {
                bool on = i < bets.Length;
                betButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                betLabels[i].text = (i == betIndex ? "> " : "") + Gold(bets[i]);
                betButtons[i].interactable = !lockBet;
            }
            goldText.text = "소지금 <b>" + Gold(Game.State.gold) + "</b>\n<size=80%>오늘 지하 도박 " + Game.State.blackWins + "승 " + Game.State.blackLosses + "패</size>";
            rulesText.text = Rules();
            UpdateActions();
        }

        private int Bet { get { return Data.balance.blackBets[Mathf.Clamp(betIndex, 0, Data.balance.blackBets.Length - 1)]; } }
        private bool CanPay { get { return Game.State.gold >= Bet; } }

        /// <summary>판이 진행 중이라 판돈을 바꿀 수 없음 (블랙잭 손패 · 야바위 고르기 대기)</summary>
        private bool HandOpen()
        {
            if (runner == null || Game == null) return false;
            return (game == 3 && Game.Blackjack != null && Game.Blackjack.active) || (game == 4 && Game.Shell != null && Game.Shell.active)
                || (game == 6 && ticketOpen);
        }

        private void SetAction(int i, string label, Action act, bool enabled)
        {
            if (i >= actionButtons.Length) return;
            actions[i] = act;
            actionButtons[i].gameObject.SetActive(true);
            actionLabels[i].text = label;
            actionButtons[i].interactable = enabled && !busy;
        }

        private void UpdateActions()
        {
            for (int i = 0; i < actionButtons.Length; i++) { actions[i] = null; actionButtons[i].gameObject.SetActive(false); }
            var g = Game;
            switch (game)
            {
                case 0:
                    SetAction(0, "홀 (1.9배)", () => RollDice(true), CanPay);
                    SetAction(1, "짝 (1.9배)", () => RollDice(false), CanPay);
                    SetAction(2, "같은 눈 (" + Data.balance.diceDoublePay.ToString("0.#") + "배)", RollDouble, CanPay);
                    break;
                case 1:
                    float hi = RanchGame.HighLowOdds(shownCard, true), lo = RanchGame.HighLowOdds(shownCard, false);
                    SetAction(0, hi > 0f ? "높다 (" + hi.ToString("0.0") + "배)" : "높다 (불가)", () => GuessCard(true), CanPay && hi > 0f);
                    SetAction(1, lo > 0f ? "낮다 (" + lo.ToString("0.0") + "배)" : "낮다 (불가)", () => GuessCard(false), CanPay && lo > 0f);
                    break;
                case 2:
                    SetAction(0, "빨강 (2배)", () => SpinWheel(0), CanPay);
                    SetAction(1, "검정 (2배)", () => SpinWheel(1), CanPay);
                    SetAction(2, "초록 0 (12배)", () => SpinWheel(2), CanPay);
                    break;
                case 3:
                    if (g.Blackjack != null && g.Blackjack.active)
                    {
                        SetAction(0, "히트 (한 장 더)", BjHit, true);
                        SetAction(1, "스탠드 (멈춤)", BjStand, true);
                        SetAction(2, "더블 다운", BjDouble, g.CanDouble);
                    }
                    else SetAction(0, "딜 (카드 받기)", BjDeal, CanPay);
                    break;
                case 4:
                    if (g.Shell != null && g.Shell.active)
                    {
                        SetAction(0, "왼쪽 컵", () => PickShell(0), true);
                        SetAction(1, "가운데 컵", () => PickShell(1), true);
                        SetAction(2, "오른쪽 컵", () => PickShell(2), true);
                    }
                    else SetAction(0, "섞기 시작 (" + g.ShellSwapCount(betIndex) + "번 섞음)", StartShell, CanPay);
                    break;
                case 5:
                    for (int i = 0; i < RanchGame.SnailNames.Length; i++)
                    {
                        int k = i;
                        SetAction(i, (i + 1) + "번 (" + g.SnailOdds(i).ToString("0.0") + "배)", () => RunSnails(k), CanPay);
                    }
                    break;
                default:
                    if (ticketOpen) SetAction(0, "남은 칸 모두 긁기", ScratchAll, true);
                    else SetAction(0, "복권 사기 (" + Gold(Bet) + ")", BuyTicket, CanPay);
                    break;
            }
        }

        private string Rules()
        {
            var b = Data.balance;
            switch (game)
            {
                case 0: return "<b>주사위 홀짝</b>\n딜러가 통 안에 주사위 두 개를 넣고 흔든다. 두 눈의 합이 홀인지 짝인지 맞히면 판돈의 1.9배.\n두 눈이 똑같이 나오는 데 걸면 " + b.diceDoublePay.ToString("0.#") + "배.";
                case 1: return "<b>하이로우</b>\n펼친 카드(A=1 ~ K=13)보다 다음 카드가 높을지 낮을지. 맞히기 어려운 쪽일수록 배당이 크다. 같은 숫자가 나오면 집이 이긴다.";
                case 2: return "<b>룰렛</b>\n0부터 12까지 13칸. 홀수는 빨강, 짝수는 검정, 0은 초록.\n빨강 · 검정 2배, 초록 12배.";
                case 3:
                    return "<b>블랙잭</b>\n카드 합을 21에 가깝게. 넘으면 버스트로 진다.\nJ · Q · K는 10, A는 11 또는 1.\n딜러는 " + b.blackjackDealerStand + " 미만이면 더 받는다.\n이기면 " + b.blackjackWin.ToString("0.#") + "배, 처음 두 장이 21이면 " + b.blackjackNatural.ToString("0.#") + "배, 비기면 판돈을 돌려받는다.\n더블 다운: 판돈을 두 배로 올리고 딱 한 장만 더.";
                case 4: return "<b>야바위 (컵 돌리기)</b>\n공을 컵 하나에 넣고 딜러가 섞는다. 공이 든 컵을 맞히면 " + b.shellPay.ToString("0.#") + "배.\n판돈이 클수록 더 많이, 더 빨리 섞는다. 눈을 떼지 마.\n컵을 직접 눌러도 된다.";
                case 6:
                    var ts = new System.Text.StringBuilder("<b>복권 긁기</b>\n한 장 사서 9칸을 눌러 긁는다. 같은 그림이 3개 나오면 당첨.\n<size=90%>");
                    for (int i = 0; i < b.scratchPay.Length && i < RanchGame.ScratchSymbols.Length; i++)
                        ts.Append(RanchGame.ScratchSymbols[i]).Append(" 3개<pos=55%>").Append(b.scratchPay[i].ToString("0.#")).Append("배\n");
                    return ts.Append("</size>").ToString();
                default:
                    var sb = new System.Text.StringBuilder("<b>달팽이 경주</b>\n1등을 맞히면 배당만큼. 날마다 달팽이 컨디션이 바뀐다.\n<size=90%>");
                    for (int i = 0; i < RanchGame.SnailNames.Length; i++)
                        sb.Append(i + 1).Append("번 ").Append(RanchGame.SnailNames[i]).Append("<pos=62%>우승 ").Append((int)Mathf.Round(Game.SnailChance(i) * 100f)).Append("% - ").Append(Game.SnailOdds(i).ToString("0.0")).Append("배\n");
                    return sb.Append("</size>").ToString();
            }
        }

        // =====================================================================
        // 소품 만들기 (게임을 바꿀 때만)
        // =====================================================================
        private void ClearStage()
        {
            for (int i = 0; i < pieces.Count; i++) if (pieces[i] != null) Destroy(pieces[i]);
            pieces.Clear();
            bjDealer.Clear(); bjPlayer.Clear();
        }

        private Image NewImage(string name, Sprite s, Vector2 size, Vector2 pos, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : stage, false);
            if (parent == null) pieces.Add(go);
            var img = go.AddComponent<Image>();
            img.sprite = s;
            img.raycastTarget = false;
            img.preserveAspect = s != null;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return img;
        }

        private TMP_Text NewLabel(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : stage, false);
            if (parent == null) pieces.Add(go);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = box; rt.anchoredPosition = pos;
            return t;
        }

        private CardUI NewCard(string name, Vector2 pos, Vector2 size)
        {
            var c = new CardUI { img = NewImage(name, CasinoArt.CardBack(), size, pos) };
            c.img.preserveAspect = false;
            c.label = NewLabel("Rank", c.img.transform, "", size.y * 0.42f, Color.black, Vector2.zero, size);
            c.label.gameObject.SetActive(false);
            return c;
        }

        private static void ShowFace(CardUI c, int rank)
        {
            c.img.sprite = CasinoArt.Card();
            c.label.gameObject.SetActive(true);
            c.label.text = RanchGame.CardName(rank);
            // 무늬 기호 대신 숫자 색만 빨강 / 검정으로 번갈아
            c.label.color = (rank % 2 == 1) ? (Color)CasinoArt.Red : (Color)CasinoArt.Black;
        }

        private static void ShowBack(CardUI c)
        {
            c.img.sprite = CasinoArt.CardBack();
            c.label.gameObject.SetActive(false);
        }

        private void BuildDice()
        {
            dice[0] = NewImage("Die0", CasinoArt.Die(1), new Vector2(78f, 78f), new Vector2(-50f, -40f));
            dice[1] = NewImage("Die1", CasinoArt.Die(6), new Vector2(78f, 78f), new Vector2(50f, -40f));
            diceCup = NewImage("DiceCup", CasinoArt.DiceCup(), new Vector2(230f, 196f), new Vector2(0f, 0f));
            dice[0].gameObject.SetActive(false); dice[1].gameObject.SetActive(false);
            NewLabel("Odd", null, "홀", 40f, new Color(1f, 0.85f, 0.5f, 0.55f), new Vector2(-300f, -10f), new Vector2(120f, 80f));
            NewLabel("Even", null, "짝", 40f, new Color(1f, 0.85f, 0.5f, 0.55f), new Vector2(300f, -10f), new Vector2(120f, 80f));
        }

        private void BuildHighLow()
        {
            hiShown = NewCard("Shown", new Vector2(-120f, 0f), new Vector2(150f, 204f));
            hiNext = NewCard("Next", new Vector2(120f, 0f), new Vector2(150f, 204f));
            NewLabel("Arrow", null, ">", 60f, new Color(1f, 1f, 1f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
            shownCard = Game.HighLowCard();
            ShowFace(hiShown, shownCard);
        }

        private void BuildRoulette()
        {
            var w = NewImage("Wheel", CasinoArt.Wheel(), new Vector2(320f, 320f), new Vector2(-150f, 0f));
            wheel = w.rectTransform;
            int n = CasinoArt.WheelOrder.Length;
            for (int k = 0; k < n; k++)
            {
                float a = k * 360f / n * Mathf.Deg2Rad;
                int num = CasinoArt.WheelOrder[k];
                var t = NewLabel("N" + num, wheel, num.ToString(), 17f, Color.white, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 112f, new Vector2(40f, 26f));
                t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -k * 360f / n);
            }
            wheelBall = NewImage("Ball", CasinoArt.Ball(), new Vector2(22f, 22f), new Vector2(-150f, 140f));
            string[] names = { "빨강  x2", "검정  x2", "초록 0  x12" };
            Color[] cols = { CasinoArt.Red, CasinoArt.Black, CasinoArt.Green };
            for (int i = 0; i < 3; i++)
            {
                rouletteBoxes[i] = NewImage("Box" + i, null, new Vector2(230f, 80f), new Vector2(240f, 100f - i * 100f));
                rouletteBoxes[i].color = cols[i];
                NewLabel("Text", rouletteBoxes[i].transform, names[i], 26f, Color.white, Vector2.zero, new Vector2(230f, 80f));
            }
        }

        private void BuildBlackjack()
        {
            NewLabel("DealerTag", null, "딜러", 22f, new Color(1f, 1f, 1f, 0.75f), new Vector2(-350f, 150f), new Vector2(140f, 30f));
            NewLabel("PlayerTag", null, "나", 22f, new Color(1f, 1f, 1f, 0.75f), new Vector2(-350f, -40f), new Vector2(140f, 30f));
            bjDealerTotal = NewLabel("DealerTotal", null, "", 34f, Color.white, new Vector2(-350f, 105f), new Vector2(140f, 50f));
            bjPlayerTotal = NewLabel("PlayerTotal", null, "", 34f, new Color(1f, 0.9f, 0.5f), new Vector2(-350f, -85f), new Vector2(140f, 50f));
            bjDeck = NewImage("Deck", CasinoArt.CardBack(), new Vector2(96f, 130f), new Vector2(340f, 100f)).rectTransform;
            NewImage("Deck2", CasinoArt.CardBack(), new Vector2(96f, 130f), new Vector2(344f, 104f));
            bjDeck.SetAsLastSibling();
            for (int i = 0; i < 7; i++)
            {
                var d = NewCard("D" + i, BjSlot(true, i), new Vector2(96f, 130f)); d.img.gameObject.SetActive(false); bjDealer.Add(d);
                var p = NewCard("P" + i, BjSlot(false, i), new Vector2(96f, 130f)); p.img.gameObject.SetActive(false); bjPlayer.Add(p);
            }
        }

        private static Vector2 BjSlot(bool dealer, int i) { return new Vector2(-220f + i * 66f, dealer ? 100f : -90f); }

        private void BuildShell()
        {
            shellBall = NewImage("Ball", CasinoArt.Ball(), new Vector2(40f, 40f), new Vector2(0f, ShellY - 42f));
            for (int i = 0; i < 3; i++)
            {
                cups[i] = NewImage("Cup" + i, CasinoArt.ShellCup(), new Vector2(140f, 140f), new Vector2(ShellX[i], ShellY));
                cups[i].raycastTarget = true;
                var btn = cups[i].gameObject.AddComponent<Button>();
                int k = i;
                btn.onClick.AddListener(() => ClickCup(k));
                cupAt[i] = i;
            }
            shellBall.gameObject.SetActive(false);
        }

        private void BuildSnails()
        {
            int n = RanchGame.SnailNames.Length;
            for (int i = 0; i < n; i++)
            {
                var lane = NewImage("Lane" + i, null, new Vector2(720f, 54f), new Vector2(40f, LaneY(i)));
                lane.color = i % 2 == 0 ? new Color32(122, 94, 60, 255) : new Color32(132, 102, 66, 255);
            }
            var fl = NewImage("Finish", CasinoArt.FinishLine(), new Vector2(14f, 330f), new Vector2(SnailFinishX + 30f, 0f));
            fl.preserveAspect = false;
            for (int i = 0; i < n; i++)
            {
                float y = LaneY(i);
                snailLabels[i] = NewLabel("Name" + i, null, (i + 1) + " " + RanchGame.SnailNames[i], 17f, Color.white, new Vector2(-400f, y), new Vector2(150f, 40f), TextAlignmentOptions.Left);
                snailImgs[i] = NewImage("Snail" + i, CasinoArt.Snail(i), new Vector2(78f, 52f), new Vector2(SnailStartX, y));
            }
        }

        private static float LaneY(int i) { return 136f - i * 68f; }

        /// <summary>복권: 3 x 3칸. 칸마다 그림 글자 위에 은색 긁는 면 (누르면 긁힘)</summary>
        private void BuildScratch()
        {
            var ticket = NewImage("Ticket", null, new Vector2(560f, 400f), new Vector2(0f, 0f));
            ticket.color = new Color32(244, 228, 170, 255);
            NewLabel("Head", ticket.transform, "행운의 말굽 복권", 26f, new Color32(120, 60, 30, 255), new Vector2(0f, 168f), new Vector2(520f, 40f));
            for (int i = 0; i < 9; i++)
            {
                Vector2 pos = new Vector2(-170f + (i % 3) * 170f, 75f - (i / 3) * 110f);
                var cell = NewImage("Cell" + i, null, new Vector2(150f, 96f), pos, ticket.transform);
                cell.color = new Color32(255, 250, 236, 255);
                scratchLabels[i] = NewLabel("Symbol", cell.transform, "", 30f, new Color32(60, 40, 30, 255), Vector2.zero, new Vector2(150f, 96f));
                scratchCovers[i] = NewImage("Cover", null, new Vector2(150f, 96f), Vector2.zero, cell.transform);
                scratchCovers[i].color = new Color32(176, 178, 190, 255);
                scratchCovers[i].raycastTarget = true;
                NewLabel("Q", scratchCovers[i].transform, "?", 40f, new Color32(120, 122, 136, 255), Vector2.zero, new Vector2(150f, 96f));
                int k = i;
                scratchCovers[i].gameObject.AddComponent<Button>().onClick.AddListener(() => ScratchCell(k));
            }
            ticketOpen = false;
        }

        // =====================================================================
        // 공통
        // =====================================================================
        private void Begin()
        {
            busy = true;
            Refresh();
        }

        /// <summary>결과 표시. keepBusy = 다음 판 준비 연출이 남아 버튼을 계속 잠가 둠</summary>
        private void Finish(int bet, int pay, string what, bool keepBusy = false)
        {
            busy = keepBusy;
            if (pay > bet) Sfx(pay >= bet * 5 ? SfxId.Fanfare : SfxId.Coin);
            else if (pay < bet) Sfx(SfxId.Boo, 0.35f);
            string res = pay > bet ? "<color=#2A6A3D><b>" + Gold(pay) + " 획득!</b></color>"
                : pay == bet && pay > 0 ? "<color=#566458>판돈을 돌려받았다.</color>"
                : "<color=#8B3A3A>판돈 " + Gold(bet) + "을(를) 잃었다.</color>";
            resultText.text = what + "\n" + res;
            Refresh();
        }

        private void Sfx(SfxId id, float vol = 1f) { if (audioManager != null) audioManager.PlaySfx(id, vol); }

        private static float EaseOut(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

        private IEnumerator Move(RectTransform rt, Vector2 to, float time, float arc = 0f)
        {
            Vector2 from = rt.anchoredPosition;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / time);
                rt.anchoredPosition = Vector2.Lerp(from, to, u) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * arc);
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        /// <summary>카드 뒤집기: 가로로 줄었다가 앞면 / 뒷면 바꿔서 다시 펴짐</summary>
        private IEnumerator Flip(CardUI c, int rank)
        {
            const float half = 0.13f;
            for (float t = 0f; t < half; t += Time.deltaTime) { c.rt.localScale = new Vector3(1f - t / half, 1f, 1f); yield return null; }
            if (rank > 0) ShowFace(c, rank); else ShowBack(c);
            Sfx(SfxId.CardFlip, 0.7f);
            for (float t = 0f; t < half; t += Time.deltaTime) { c.rt.localScale = new Vector3(t / half, 1f, 1f); yield return null; }
            c.rt.localScale = Vector3.one;
        }

        // =====================================================================
        // 0. 주사위 홀짝
        // =====================================================================
        private void RollDice(bool odd)
        {
            int bet = Bet, d1, d2;
            int pay = Game.PlayDice(bet, odd, out d1, out d2);
            if (pay < 0) return;
            StartCoroutine(DiceRoutine(bet, pay, odd ? "홀" : "짝", false, d1, d2));
        }

        private void RollDouble()
        {
            int bet = Bet, d1, d2;
            int pay = Game.PlayDiceDouble(bet, out d1, out d2);
            if (pay < 0) return;
            StartCoroutine(DiceRoutine(bet, pay, "같은 눈", true, d1, d2));
        }

        private IEnumerator DiceRoutine(int bet, int pay, string pick, bool doubles, int d1, int d2)
        {
            Begin();
            resultText.text = pick + "에 " + Gold(bet) + ". 딸그락 딸그락…";
            var cup = diceCup.rectTransform;
            var c = diceCup.color; c.a = 1f; diceCup.color = c;
            // 통을 덮고 흔들기
            if (cup.anchoredPosition.y > 1f) yield return Move(cup, Vector2.zero, 0.22f);
            dice[0].gameObject.SetActive(false); dice[1].gameObject.SetActive(false);
            float tick = 0f;
            for (float t = 0f; t < shakeTime; t += Time.deltaTime)
            {
                cup.anchoredPosition = new Vector2(Mathf.Sin(t * 31f) * 20f, Mathf.Abs(Mathf.Sin(t * 24f)) * 18f);
                cup.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 14f);
                tick += Time.deltaTime;
                if (tick > 0.42f || t == 0f) { tick = 0f; Sfx(SfxId.DiceRattle, 0.7f); }
                yield return null;
            }
            cup.anchoredPosition = Vector2.zero; cup.localRotation = Quaternion.identity;
            Sfx(SfxId.Door, 0.5f);   // 탁 내려놓기
            yield return new WaitForSeconds(0.45f);
            // 통 열기
            dice[0].sprite = CasinoArt.Die(d1); dice[1].sprite = CasinoArt.Die(d2);
            dice[0].gameObject.SetActive(true); dice[1].gameObject.SetActive(true);
            yield return Move(cup, new Vector2(0f, 175f), 0.35f);
            int sum = d1 + d2;
            string what = doubles ? "<b>" + d1 + "</b> 과 <b>" + d2 + "</b> - " + (d1 == d2 ? "<b>같은 눈!</b>" : "서로 다른 눈")
                                  : "<b>" + d1 + "</b> 과 <b>" + d2 + "</b>, 합 " + sum + " - <b>" + (sum % 2 == 1 ? "홀" : "짝") + "</b>";
            Finish(bet, pay, what);
        }

        // =====================================================================
        // 1. 하이로우
        // =====================================================================
        private void GuessCard(bool high)
        {
            int bet = Bet, next, shown = shownCard;
            int pay = Game.PlayHighLow(bet, shown, high, out next);
            if (pay < 0) return;
            StartCoroutine(HighLowRoutine(bet, pay, shown, high, next));
        }

        private IEnumerator HighLowRoutine(int bet, int pay, int shown, bool high, int next)
        {
            Begin();
            resultText.text = RanchGame.CardName(shown) + "보다 " + (high ? "높다" : "낮다") + "에 " + Gold(bet) + "…";
            yield return new WaitForSeconds(0.35f);
            yield return Flip(hiNext, next);
            string what = RanchGame.CardName(shown) + " 다음 카드는 <b>" + RanchGame.CardName(next) + "</b>";
            Finish(bet, pay, what, true);
            yield return new WaitForSeconds(1.4f);
            // 다음 판: 새 카드를 펼치고 다음 카드는 뒤집어 둠
            shownCard = Game.HighLowCard();
            yield return Flip(hiNext, 0);
            yield return Flip(hiShown, shownCard);
            busy = false;
            Refresh();
        }

        // =====================================================================
        // 2. 룰렛
        // =====================================================================
        private void SpinWheel(int pick)
        {
            int bet = Bet, n;
            int pay = Game.PlayRoulette(bet, pick, out n);
            if (pay < 0) return;
            StartCoroutine(WheelRoutine(bet, pay, pick, n));
        }

        private IEnumerator WheelRoutine(int bet, int pay, int pick, int number)
        {
            Begin();
            for (int i = 0; i < 3; i++) rouletteBoxes[i].rectTransform.localScale = i == pick ? Vector3.one * 1.08f : Vector3.one * 0.92f;
            resultText.text = "구슬이 돈다…";
            Sfx(SfxId.Roulette, 0.6f);
            Vector2 center = wheel.anchoredPosition;
            float w0 = wheel.localEulerAngles.z;
            float wEnd = w0 - 720f - UnityEngine.Random.Range(0f, 360f);   // 휠은 시계 방향으로
            // 화면에서 칸의 각도 = 칸 각도 - 휠 회전값. 구슬은 반대 방향으로 돌다가 그 칸에 멈춤
            float ballEnd = CasinoArt.PocketAngle(number) - wEnd;
            float tick = 0f, lastSlot = 0f;
            for (float t = 0f; t < wheelTime; t += Time.deltaTime)
            {
                float u = t / wheelTime, e = EaseOut(u);
                wheel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(w0, wEnd, e));
                float ang = (ballEnd + 1080f * (1f - e)) * Mathf.Deg2Rad;
                float r = Mathf.Lerp(142f, 96f, Mathf.SmoothStep(0f, 1f, (u - 0.65f) / 0.35f));
                wheelBall.rectTransform.anchoredPosition = center + new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * r;
                // 구슬이 칸을 지날 때마다 딸깍 (느려질수록 드물게)
                float slot = Mathf.Floor((ballEnd + 1080f * (1f - e)) / (360f / 13f));
                tick += Time.deltaTime;
                if (slot != lastSlot && tick > 0.06f && u > 0.92f) { Sfx(SfxId.Click, 0.25f); tick = 0f; }
                lastSlot = slot;
                yield return null;
            }
            wheel.localRotation = Quaternion.Euler(0f, 0f, wEnd);
            float a = ballEnd * Mathf.Deg2Rad;
            wheelBall.rectTransform.anchoredPosition = center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 96f;
            string col = number == 0 ? "<color=#2A8A3D>초록</color>" : number % 2 == 1 ? "<color=#C0392B>빨강</color>" : "검정";
            Finish(bet, pay, "구슬이 멈춘 곳은 <b>" + number + "</b> " + col);
            for (int i = 0; i < 3; i++) rouletteBoxes[i].rectTransform.localScale = Vector3.one;
        }

        // =====================================================================
        // 3. 블랙잭
        // =====================================================================
        private void BjDeal()
        {
            int bet = Bet;
            if (!Game.BlackjackDeal(bet)) return;
            StartCoroutine(BjDealRoutine());
        }

        private IEnumerator BjDealRoutine()
        {
            Begin();
            resultText.text = "카드를 나눈다…";
            for (int i = 0; i < bjDealer.Count; i++) { bjDealer[i].img.gameObject.SetActive(false); bjPlayer[i].img.gameObject.SetActive(false); }
            bjDealerTotal.text = ""; bjPlayerTotal.text = "";
            var h = Game.Blackjack;
            // 나 - 딜러 - 나 - 딜러(엎어 둠) 순서
            yield return DealCard(bjPlayer, 0, h.player[0], false);
            yield return DealCard(bjDealer, 0, h.dealer[0], true);
            yield return DealCard(bjPlayer, 1, h.player[1], false);
            yield return DealCard(bjDealer, 1, 0, true);
            ShowTotals(false);
            if (!h.active) { yield return BjReveal(); yield break; }
            busy = false;
            resultText.text = "히트할까, 멈출까?";
            Refresh();
        }

        /// <summary>덱에서 i번째 자리로 카드가 미끄러져 와서 뒤집힘 (rank 0 = 뒷면 그대로)</summary>
        private IEnumerator DealCard(List<CardUI> row, int i, int rank, bool dealer)
        {
            if (i >= row.Count) yield break;
            var c = row[i];
            ShowBack(c);
            c.img.gameObject.SetActive(true);
            c.rt.SetAsLastSibling();
            c.rt.anchoredPosition = bjDeck.anchoredPosition;
            Sfx(SfxId.CardFlip, 0.5f);
            yield return Move(c.rt, BjSlot(dealer, i), 0.22f);
            if (rank > 0) yield return Flip(c, rank);
        }

        private void ShowTotals(bool revealDealer)
        {
            var h = Game.Blackjack;
            if (h == null) return;
            bjPlayerTotal.text = RanchGame.HandTotal(h.player).ToString();
            bjDealerTotal.text = revealDealer ? RanchGame.HandTotal(h.dealer).ToString() : "?";
        }

        private void BjHit()
        {
            var h = Game.Blackjack;
            if (h == null || !h.active) return;
            int before = h.player.Count;
            Game.BlackjackHit();
            StartCoroutine(BjMoreRoutine(before));
        }

        private void BjDouble()
        {
            var h = Game.Blackjack;
            if (h == null || !Game.CanDouble) return;
            int before = h.player.Count;
            Game.BlackjackDouble();
            StartCoroutine(BjMoreRoutine(before));
        }

        private void BjStand()
        {
            Game.BlackjackStand();
            StartCoroutine(BjRevealOnly());
        }

        private IEnumerator BjMoreRoutine(int before)
        {
            Begin();
            var h = Game.Blackjack;
            for (int i = before; i < h.player.Count; i++) yield return DealCard(bjPlayer, i, h.player[i], false);
            ShowTotals(false);
            if (!h.active) { yield return BjReveal(); yield break; }
            busy = false;
            resultText.text = "지금 " + RanchGame.HandTotal(h.player) + "점. 더 받을까?";
            Refresh();
        }

        private IEnumerator BjRevealOnly()
        {
            Begin();
            yield return BjReveal();
        }

        /// <summary>딜러 엎은 카드 공개 → 딜러가 더 받은 카드 → 결과</summary>
        private IEnumerator BjReveal()
        {
            busy = true;
            var h = Game.Blackjack;
            yield return new WaitForSeconds(0.3f);
            yield return Flip(bjDealer[1], h.dealer[1]);
            for (int i = 2; i < h.dealer.Count; i++)
            {
                yield return new WaitForSeconds(0.35f);
                yield return DealCard(bjDealer, i, h.dealer[i], true);
            }
            ShowTotals(true);
            Finish(h.bet, h.payout, h.result);
        }

        // =====================================================================
        // 4. 야바위 (컵 돌리기)
        // =====================================================================
        private void StartShell()
        {
            var r = Game.ShellStart(Bet, betIndex);
            if (r == null) return;
            StartCoroutine(ShellRoutine(r));
        }

        private IEnumerator ShellRoutine(RanchGame.ShellRound r)
        {
            Begin();
            // 컵을 들어 공 위치 보여 주기
            for (int i = 0; i < 3; i++) { cupAt[i] = i; cups[i].rectTransform.anchoredPosition = new Vector2(ShellX[i], ShellY + ShellLift); }
            shellBall.rectTransform.anchoredPosition = new Vector2(ShellX[r.start], ShellY - 42f);
            shellBall.gameObject.SetActive(true);
            resultText.text = "공은 여기. 잘 봐…";
            yield return new WaitForSeconds(1.0f);
            // 컵 덮기
            StartCoroutine(Move(cups[0].rectTransform, new Vector2(ShellX[0], ShellY), 0.25f));
            StartCoroutine(Move(cups[1].rectTransform, new Vector2(ShellX[1], ShellY), 0.25f));
            yield return Move(cups[2].rectTransform, new Vector2(ShellX[2], ShellY), 0.25f);
            shellBall.gameObject.SetActive(false);
            Sfx(SfxId.Door, 0.4f);
            yield return new WaitForSeconds(0.4f);
            resultText.text = "섞는다!";
            // 섞기: 두 컵이 서로 자리를 바꿈 (한 컵은 위로, 한 컵은 아래로 돌아감). 판돈이 클수록 빠름
            float dur = Mathf.Max(0.15f, 0.42f - betIndex * 0.1f);
            for (int i = 0; i < r.swapA.Length; i++)
            {
                int a = r.swapA[i], b = r.swapB[i];
                var ca = cups[cupAt[a]].rectTransform; var cb = cups[cupAt[b]].rectTransform;
                ca.SetAsLastSibling();
                StartCoroutine(Move(ca, new Vector2(ShellX[b], ShellY), dur, 46f));
                yield return Move(cb, new Vector2(ShellX[a], ShellY), dur, -34f);
                int tmp = cupAt[a]; cupAt[a] = cupAt[b]; cupAt[b] = tmp;
                Sfx(SfxId.CupShuffle, 0.6f);
                dur = Mathf.Max(0.12f, dur * 0.96f);
            }
            busy = false;
            resultText.text = "자, 공은 어느 컵에? (컵을 눌러도 됨)";
            Refresh();
        }

        private void ClickCup(int cup)
        {
            if (busy || game != 4 || Game.Shell == null || !Game.Shell.active) return;
            for (int p = 0; p < 3; p++) if (cupAt[p] == cup) { PickShell(p); return; }
        }

        private void PickShell(int pos)
        {
            var r = Game.Shell;
            if (r == null || !r.active) return;
            int pay = Game.ShellPick(pos);
            if (pay < 0) return;
            StartCoroutine(ShellRevealRoutine(r, pos, pay));
        }

        private IEnumerator ShellRevealRoutine(RanchGame.ShellRound r, int pos, int pay)
        {
            Begin();
            shellBall.rectTransform.anchoredPosition = new Vector2(ShellX[r.ball], ShellY - 42f);
            shellBall.gameObject.SetActive(true);
            yield return Move(cups[cupAt[pos]].rectTransform, new Vector2(ShellX[pos], ShellY + ShellLift), 0.3f);
            if (pos != r.ball)
            {
                yield return new WaitForSeconds(0.45f);
                yield return Move(cups[cupAt[r.ball]].rectTransform, new Vector2(ShellX[r.ball], ShellY + ShellLift), 0.3f);
            }
            string[] where = { "왼쪽", "가운데", "오른쪽" };
            Finish(r.bet, pay, pos == r.ball ? "맞혔다! 공은 " + where[r.ball] + " 컵에." : "꽝! 공은 " + where[r.ball] + " 컵에 있었다.");
        }

        // =====================================================================
        // 5. 달팽이 경주
        // =====================================================================
        private void RunSnails(int pick)
        {
            int bet = Bet, winner;
            int pay = Game.PlaySnail(bet, pick, out winner);
            if (pay < 0) return;
            StartCoroutine(SnailRoutine(bet, pay, pick, winner));
        }

        private IEnumerator SnailRoutine(int bet, int pay, int pick, int winner)
        {
            Begin();
            int n = snailImgs.Length;
            for (int i = 0; i < n; i++)
            {
                snailImgs[i].rectTransform.anchoredPosition = new Vector2(SnailStartX, LaneY(i));
                snailLabels[i].color = i == pick ? new Color(1f, 0.9f, 0.4f) : Color.white;
            }
            resultText.text = (pick + 1) + "번 " + RanchGame.SnailNames[pick] + "에 " + Gold(bet) + ". 출발!";
            Sfx(SfxId.Gate, 0.6f);
            // 달팽이마다 도착 시간과 구간별 속도를 정함 (1등은 결과대로 가장 먼저 도착)
            const int K = 10;
            var finishT = new float[n];
            var marks = new float[n, K + 1];
            for (int i = 0; i < n; i++)
            {
                finishT[i] = i == winner ? snailTime : snailTime + UnityEngine.Random.Range(0.35f, 2.2f);
                float sum = 0f;
                for (int k = 1; k <= K; k++) { sum += UnityEngine.Random.Range(0.35f, 1.65f); marks[i, k] = sum; }
                for (int k = 1; k <= K; k++) marks[i, k] /= sum;
            }
            float last = 0f;
            for (int i = 0; i < n; i++) last = Mathf.Max(last, finishT[i]);
            for (float t = 0f; t < last; t += Time.deltaTime)
            {
                for (int i = 0; i < n; i++)
                {
                    float u = Mathf.Clamp01(t / finishT[i]) * K;
                    int k = Mathf.Min(K - 1, (int)u);
                    float p = Mathf.Lerp(marks[i, k], marks[i, k + 1], u - k);
                    var rt = snailImgs[i].rectTransform;
                    rt.anchoredPosition = new Vector2(Mathf.Lerp(SnailStartX, SnailFinishX, p), LaneY(i));
                    float bob = t < finishT[i] ? Mathf.Sin(t * 9f + i) * 0.08f : 0f;   // 꿈틀꿈틀
                    rt.localScale = new Vector3(1f + bob, 1f - bob, 1f);
                }
                yield return null;
            }
            snailImgs[winner].rectTransform.localScale = Vector3.one * 1.15f;
            Finish(bet, pay, "1등은 <b>" + (winner + 1) + "번 " + RanchGame.SnailNames[winner] + "</b>!");
        }
        // =====================================================================
        // 6. 복권 긁기
        // =====================================================================
        private void BuyTicket()
        {
            int bet = Bet, prize;
            int pay = Game.BuyScratch(bet, scratchCells, out prize);
            if (pay < 0) return;
            ticketBet = bet; ticketPay = pay; ticketPrize = prize;
            for (int i = 0; i < 9; i++)
            {
                scratchOpen[i] = false;
                scratchLabels[i].text = RanchGame.ScratchSymbols[scratchCells[i]];
                scratchLabels[i].color = new Color32(60, 40, 30, 255);
                scratchLabels[i].rectTransform.localScale = Vector3.one;
                scratchCovers[i].gameObject.SetActive(true);
                scratchCovers[i].rectTransform.localScale = Vector3.one;
            }
            ticketOpen = true;
            Sfx(SfxId.Click, 0.6f);
            resultText.text = "복권을 샀다. 칸을 눌러 긁어 보자.";
            Refresh();
        }

        private void ScratchCell(int i)
        {
            if (busy || game != 6 || !ticketOpen || scratchOpen[i]) return;
            scratchOpen[i] = true;
            StartCoroutine(ScratchRoutine(i, true));
        }

        private void ScratchAll()
        {
            if (busy || !ticketOpen) return;
            StartCoroutine(ScratchAllRoutine());
        }

        private IEnumerator ScratchAllRoutine()
        {
            Begin();
            for (int i = 0; i < 9; i++)
            {
                if (scratchOpen[i]) continue;
                scratchOpen[i] = true;
                yield return ScratchRoutine(i, false);
            }
            busy = false;
            CheckTicket();
        }

        /// <summary>은색 면이 위에서부터 벗겨지듯 줄어듦</summary>
        private IEnumerator ScratchRoutine(int i, bool check)
        {
            var rt = scratchCovers[i].rectTransform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, -48f);
            Sfx(SfxId.Scratch, 0.7f);
            for (float t = 0f; t < 0.2f; t += Time.deltaTime) { rt.localScale = new Vector3(1f, 1f - t / 0.2f, 1f); yield return null; }
            scratchCovers[i].gameObject.SetActive(false);
            if (check) CheckTicket();
        }

        private void CheckTicket()
        {
            for (int i = 0; i < 9; i++) if (!scratchOpen[i]) { Refresh(); return; }
            ticketOpen = false;
            if (ticketPrize >= 0)
                for (int i = 0; i < 9; i++)
                    if (scratchCells[i] == ticketPrize) { scratchLabels[i].color = new Color32(200, 120, 20, 255); scratchLabels[i].rectTransform.localScale = Vector3.one * 1.2f; }
            Finish(ticketBet, ticketPay, ticketPrize >= 0 ? RanchGame.ScratchSymbols[ticketPrize] + " 3개! 당첨!" : "같은 그림 3개가 없다. 꽝.");
        }
    }
}
