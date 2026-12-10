using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 도박장 슬롯머신: 판돈 고르기 → 돌리기 → 릴 3개가 차례로 멈춤 → 배당.
    /// 결과는 RanchGame.SpinSlot이 먼저 정하고, 화면은 그 결과에 맞춰 멈추는 연출만 한다.
    /// 릴은 위에서 아래로 흘러내리다 통 튀며 멈추고, 옆 레버가 내려가고, 테두리 전구가 깜빡인다.
    /// 누적 잭팟(7 7 7)과 5번 연속 돌리기도 있다 (버튼 · 전구 · 레버는 실행 중에 만든다).
    /// </summary>
    public class SlotView : RanchViewBase
    {
        [SerializeField] private TMP_Text[] reelTexts;
        [SerializeField] private Image[] reelBacks;
        [SerializeField] private Button[] betButtons;
        [SerializeField] private TMP_Text[] betLabels;
        [SerializeField] private Button spinButton;
        [SerializeField] private TMP_Text spinLabel;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private TMP_Text payTableText;
        [SerializeField] private AudioManager audioManager;

        [Header("연출")]
        [Tooltip("그림이 바뀌는 간격 (초)")]
        [SerializeField] [Range(0.02f, 0.2f)] private float flickerTime = 0.06f;
        [Tooltip("릴이 멈추는 시각 (초): 첫째, 둘째, 셋째 (하나씩 차례로)")]
        [SerializeField] private float[] stopTimes = { 1.0f, 1.6f, 2.2f };
        [Tooltip("릴이 굴러가는 속도 (초당 그림 수)")]
        [SerializeField] [Range(4f, 30f)] private float reelSpeed = 14f;

        // 그림별 글자 색 (체리 빨강, 말굽 회색, 종 금색, BAR 검정, 말 갈색, 7 진홍)
        private static readonly string[] SymbolColor = { "#C8283C", "#6E7378", "#C89B1E", "#2B2B30", "#8A5A2E", "#D21E1E" };

        private int betIndex;
        private bool spinning;
        private readonly int[] reels = new int[3];

        // 실행 중에 만드는 장식 · 버튼
        private Button autoButton;
        private TMP_Text autoLabel;
        private int autoLeft;
        private RectTransform lever;
        private readonly Image[] bulbs = new Image[14];
        // 릴 그림띠: 릴마다 그림 4칸 (맨 위 숨김, 위, 가운데, 아래)
        private readonly Image[][] strip = new Image[3][];
        private readonly int[][] stripSym = { new int[4], new int[4], new int[4] };
        private readonly float[] stripOffset = new float[3];
        private TMP_Text jackpotText;
        private float bulbT;
        private bool bigWin;

        private void Awake()
        {
            for (int i = 0; i < betButtons.Length; i++)
            {
                int k = i;
                betButtons[i].onClick.AddListener(() => { if (!spinning) { betIndex = k; Refresh(); } });
            }
            spinButton.onClick.AddListener(() => { autoLeft = 0; Spin(); });
            BuildExtras();
        }

        /// <summary>릴 마스크 · 레버 · 전구 · 5번 연속 버튼</summary>
        private void BuildExtras()
        {
            BuildCabinetLook();
            for (int i = 0; i < reelBacks.Length; i++)
                if (reelBacks[i] != null && reelBacks[i].GetComponent<RectMask2D>() == null) reelBacks[i].gameObject.AddComponent<RectMask2D>();
            var frame = reelBacks.Length > 0 && reelBacks[0] != null ? reelBacks[0].transform.parent as RectTransform : null;
            if (frame != null)
            {
                // 테두리 전구 (위 · 아래 7개씩)
                for (int i = 0; i < bulbs.Length; i++)
                {
                    var go = new GameObject("Bulb" + i, typeof(RectTransform));
                    go.transform.SetParent(frame, false);
                    var img = go.AddComponent<Image>();
                    img.sprite = CasinoArt.Ball(); img.raycastTarget = false;
                    var rt = img.rectTransform;
                    bool top = i < 7;
                    rt.anchorMin = rt.anchorMax = new Vector2((i % 7 + 0.5f) / 7f, top ? 1f : 0f);
                    rt.anchoredPosition = new Vector2(0f, top ? -7f : 7f);
                    rt.sizeDelta = new Vector2(12f, 12f);
                    bulbs[i] = img;
                }
                // 오른쪽 레버
                var lv = new GameObject("Lever", typeof(RectTransform));
                lv.transform.SetParent(frame, false);
                lever = (RectTransform)lv.transform;
                lever.anchorMin = lever.anchorMax = new Vector2(1f, 0.5f);
                lever.pivot = new Vector2(0.5f, 0f);
                lever.anchoredPosition = new Vector2(18f, -10f);
                lever.sizeDelta = new Vector2(8f, 110f);
                var stick = lv.AddComponent<Image>(); stick.color = new Color(0.75f, 0.76f, 0.8f); stick.raycastTarget = false;
                var knob = new GameObject("Knob", typeof(RectTransform));
                knob.transform.SetParent(lever, false);
                var ki = knob.AddComponent<Image>(); ki.sprite = CasinoArt.Ball(); ki.color = new Color(0.85f, 0.15f, 0.2f); ki.raycastTarget = false;
                var krt = ki.rectTransform; krt.anchorMin = krt.anchorMax = new Vector2(0.5f, 1f); krt.sizeDelta = new Vector2(30f, 30f);
            }
            // 5번 연속 돌리기 (돌리기 버튼을 복제해 바로 아래에)
            var clone = Instantiate(spinButton.gameObject, spinButton.transform.parent);
            clone.name = "AutoSpin";
            autoButton = clone.GetComponent<Button>();
            autoButton.onClick.RemoveAllListeners();
            autoButton.onClick.AddListener(() => { if (spinning) { autoLeft = 0; return; } autoLeft = 5; Spin(); });
            autoLabel = clone.GetComponentInChildren<TMP_Text>();
            var cimg = clone.GetComponent<Image>(); if (cimg != null) cimg.color = UITheme.Panel2;
            if (autoLabel != null) autoLabel.color = UITheme.Ink;
            // 돌리기 | 5번 연속 을 한 줄로
            var row = new GameObject("SpinRow", typeof(RectTransform));
            var rowRt = (RectTransform)row.transform;
            rowRt.SetParent(spinButton.transform.parent, false);
            rowRt.SetSiblingIndex(spinButton.transform.GetSiblingIndex());
            var h = row.AddComponent<HorizontalLayoutGroup>(); h.spacing = 12f; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            SetHeight(rowRt, 64f);
            spinButton.transform.SetParent(rowRt, false);
            clone.transform.SetParent(rowRt, false);
            foreach (var b in new[] { spinButton.gameObject, clone })
            {
                var ble = b.GetComponent<LayoutElement>() ?? b.AddComponent<LayoutElement>();
                ble.preferredHeight = -1f; ble.minHeight = -1f; ble.flexibleWidth = 1f; ble.preferredWidth = -1f;
            }
        }

        private void Update()
        {
            LayoutStrips();
            // 전구: 평소엔 천천히 번갈아, 큰 당첨 뒤엔 빠르게
            bulbT += Time.deltaTime * (bigWin ? 9f : spinning ? 5f : 1.5f);
            for (int i = 0; i < bulbs.Length; i++)
                if (bulbs[i] != null) bulbs[i].color = ((int)bulbT + i) % 2 == 0 ? new Color(1f, 0.85f, 0.3f) : new Color(0.55f, 0.4f, 0.2f);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            spinning = false;
            autoLeft = 0;
            StopAllCoroutines();
        }

        public override void Refresh()
        {
            var b = Data.balance;
            betIndex = Mathf.Clamp(betIndex, 0, b.slotBets.Length - 1);
            for (int i = 0; i < betButtons.Length; i++)
            {
                bool on = i < b.slotBets.Length;
                betButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                betLabels[i].text = (i == betIndex ? "> " : "") + Gold(b.slotBets[i]);
                betButtons[i].interactable = !spinning;
            }
            int bet = b.slotBets[betIndex];
            spinButton.interactable = !spinning && Game.State.gold >= bet;
            spinLabel.text = spinning ? "돌아가는 중…" : Game.State.gold >= bet ? "돌리기 (" + Gold(bet) + ")" : "판돈이 부족해요";
            if (autoButton != null)
            {
                autoButton.interactable = spinning ? autoLeft > 0 : Game.State.gold >= bet * 5;
                autoLabel.text = autoLeft > 0 ? "연속 멈추기 (남은 " + autoLeft + "번)" : "5번 연속 돌리기 (" + Gold(bet * 5) + ")";
            }
            if (!spinning && string.IsNullOrEmpty(reelTexts[0].text)) for (int i = 0; i < 3; i++) SetReel(i, 5 - i);
            if (jackpotText != null) jackpotText.text = "JACKPOT  " + Gold(Game.SlotJackpot);

            var sb = new System.Text.StringBuilder();
            sb.Append("<b>누적 잭팟</b>  <color=#D21E1E><b>").Append(Gold(Game.SlotJackpot)).Append("</b></color>\n<size=85%><color=#566458>7 7 7이 나오면 배당에 잭팟까지 전부!</color></size>\n\n");
            sb.Append("<b>배당표</b> (판돈의 몇 배)\n");
            for (int s = RanchGame.SlotSymbols.Length - 1; s >= 0; s--)
                sb.Append(Sym(s)).Append(' ').Append(Sym(s)).Append(' ').Append(Sym(s)).Append("<pos=62%>").Append(b.slotTriple[s]).Append("배\n");
            sb.Append(Sym(0)).Append(" 2개<pos=62%>").Append(b.slotCherryPair.ToString("0.#")).Append("배\n");
            sb.Append("<size=85%><color=#566458>오늘 돌린 횟수와 상관없이 매번 같은 확률이에요. 지금까지 ").Append(Game.State.slotSpins).Append("번, 최고 ").Append(Gold(Game.State.slotBestWin)).Append("</color></size>");
            payTableText.text = sb.ToString();
        }

        private static string Sym(int s) { return "<color=" + SymbolColor[s] + "><b>" + RanchGame.SlotSymbols[s] + "</b></color>"; }

        /// <summary>릴 i의 가운데 그림을 s로 (위아래는 이웃 그림)</summary>
        private void SetReel(int i, int s)
        {
            reelTexts[i].text = RanchGame.SlotSymbols[s];   // 글자는 숨겨 두고 상태 확인용으로만
            int n = RanchGame.SlotSymbols.Length;
            stripSym[i][0] = (s + 3) % n; stripSym[i][1] = (s + 2) % n; stripSym[i][2] = s; stripSym[i][3] = (s + n - 1) % n;
            stripOffset[i] = 0f;
            ApplyStrip(i);
        }

        private void ApplyStrip(int i)
        {
            if (strip[i] == null) return;
            for (int k = 0; k < 4; k++) strip[i][k].sprite = CasinoArt.SlotSymbol(stripSym[i][k]);
        }

        /// <summary>그림띠 위치: 가운데 칸이 당첨선, offset만큼 아래로 흘러내림</summary>
        private void LayoutStrips()
        {
            for (int i = 0; i < 3; i++)
            {
                if (strip[i] == null) continue;
                float h = reelBacks[i].rectTransform.rect.height;
                float step = h * 0.42f, size = Mathf.Min(h * 0.36f, reelBacks[i].rectTransform.rect.width * 0.8f);
                for (int k = 0; k < 4; k++)
                {
                    var rt = strip[i][k].rectTransform;
                    rt.sizeDelta = new Vector2(size, size);
                    rt.anchoredPosition = new Vector2(0f, (2 - k) * step - stripOffset[i] * step);
                }
            }
        }

        /// <summary>그림띠를 한 칸 아래로 밀고 맨 위에 새 그림</summary>
        private void ShiftStrip(int i)
        {
            for (int k = 3; k > 0; k--) stripSym[i][k] = stripSym[i][k - 1];
            stripSym[i][0] = Random.Range(0, RanchGame.SlotSymbols.Length);
            ApplyStrip(i);
        }

        /// <summary>
        /// 빈티지 슬롯머신 모양: 위 장식판(잭팟) + 크롬 몸체 + 흰 드럼 릴 + 빨간 당첨선 + 아래 장식판.
        /// 돌리기 · 연속 버튼은 한 줄로 묶어 화면 높이를 아낀다. (씬을 다시 만들지 않아도 실행 중에 꾸밈)
        /// </summary>
        private void BuildCabinetLook()
        {
            if (reelBacks.Length == 0 || reelBacks[0] == null) return;
            var cabinet = reelBacks[0].transform.parent as RectTransform;
            var machine = cabinet.parent as RectTransform;
            var font = reelTexts[0].font;

            // 몸체: 크롬 테두리
            var cimg = cabinet.GetComponent<Image>();
            if (cimg != null) { cimg.sprite = CasinoArt.Chrome(); cimg.type = Image.Type.Sliced; cimg.color = Color.white; }
            SetHeight(cabinet, 250f);

            // 위 장식판 (잭팟 표시)
            var marquee = NewImage("Marquee", machine, CasinoArt.Marquee(), true);
            marquee.transform.SetSiblingIndex(cabinet.GetSiblingIndex());
            SetHeight(marquee.rectTransform, 96f);
            NewLabel(marquee.rectTransform, font, "LUCKY 777", 40f, new Color(1f, 0.85f, 0.3f), new Vector2(0f, 0.45f), new Vector2(1f, 1f));
            jackpotText = NewLabel(marquee.rectTransform, font, "", 26f, Color.white, new Vector2(0f, 0f), new Vector2(1f, 0.5f));

            // 릴: 흰 드럼 + 그림 4칸
            for (int i = 0; i < reelBacks.Length && i < 3; i++)
            {
                var back = reelBacks[i];
                back.sprite = CasinoArt.ReelDrum(); back.type = Image.Type.Simple; back.color = Color.white;
                reelTexts[i].enabled = false;
                strip[i] = new Image[4];
                for (int k = 0; k < 4; k++)
                {
                    var img = NewImage("Sym" + k, back.rectTransform, null, false);
                    img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    img.preserveAspect = true;
                    strip[i][k] = img;
                }
                SetReel(i, 5 - i);
            }

            // 가운데 빨간 당첨선
            var line = NewImage("Payline", cabinet, CasinoArt.Payline(), false);
            line.type = Image.Type.Sliced;
            var le = line.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
            var lrt = line.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0.5f); lrt.anchorMax = new Vector2(1f, 0.5f);
            lrt.offsetMin = new Vector2(10f, -4f); lrt.offsetMax = new Vector2(-10f, 4f);

            // 아래 장식판
            var bottom = NewImage("BottomPanel", machine, CasinoArt.BottomPanel(), true);
            bottom.transform.SetSiblingIndex(cabinet.GetSiblingIndex() + 1);
            SetHeight(bottom.rectTransform, 40f);
            NewLabel(bottom.rectTransform, font, "WINNER  -  7 7 7  -  JACKPOT", 22f, new Color(1f, 0.85f, 0.35f), Vector2.zero, Vector2.one);
        }

        private static void SetHeight(RectTransform rt, float h)
        {
            var le = rt.GetComponent<LayoutElement>() ?? rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h; le.flexibleHeight = 0f;
        }

        private static Image NewImage(string name, RectTransform parent, Sprite sprite, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        private static TMP_Text NewLabel(RectTransform parent, TMP_FontAsset font, string text, float size, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
            var rt = t.rectTransform; rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return t;
        }

        private static Color ColorFrom(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.black;
        }

        private void Spin()
        {
            if (spinning) return;
            int bet = Data.balance.slotBets[betIndex];
            int win = Game.SpinSlot(bet, reels);   // 결과 먼저 결정 (Changed → Refresh)
            if (win < 0) return;
            spinning = true;
            bigWin = false;
            if (autoLeft > 0) autoLeft--;
            Refresh();
            resultText.text = "";
            StartCoroutine(SpinRoutine(bet, win));
        }

        private IEnumerator SpinRoutine(int bet, int win)
        {
            float t = 0f, flick = 0f;
            bool[] stopped = new bool[3];
            float[] stopAt = new float[3];
            for (int i = 0; i < 3; i++) reelBacks[i].color = Color.white;
            if (audioManager != null) audioManager.PlaySfx(SfxId.Roulette, 0.35f);
            // 레버 당기기
            if (lever != null)
            {
                for (float k = 0f; k < 0.18f; k += Time.deltaTime) { lever.localScale = new Vector3(1f, Mathf.Lerp(1f, -0.6f, k / 0.18f), 1f); yield return null; }
                lever.localScale = Vector3.one;
            }
            // 릴 3개가 함께 굴러가다 왼쪽부터 하나씩 멈춤 (멈출 때 살짝 지나쳤다 되돌아옴)
            const float settle = 0.28f;
            while (!(stopped[2] && t >= stopAt[2] + settle))
            {
                t += Time.deltaTime; flick += Time.deltaTime;
                for (int i = 0; i < 3; i++)
                {
                    if (stopped[i])
                    {
                        float u = Mathf.Clamp01((t - stopAt[i]) / settle);
                        stripOffset[i] = Mathf.Sin(u * Mathf.PI) * 0.22f * (1f - u);   // 통 튀고 제자리
                        continue;
                    }
                    if (t >= stopTimes[i])
                    {
                        stopped[i] = true; stopAt[i] = t; SetReel(i, reels[i]);
                        if (audioManager != null) audioManager.PlaySfx(SfxId.Click, 0.9f);
                        continue;
                    }
                    // 멈출 차례가 가까울수록 조금 느려짐
                    float slow = Mathf.Clamp01((stopTimes[i] - t) / 0.5f) * 0.6f + 0.4f;
                    stripOffset[i] += Time.deltaTime * reelSpeed * slow;
                    while (stripOffset[i] >= 1f) { stripOffset[i] -= 1f; ShiftStrip(i); }
                }
                yield return null;
            }
            for (int i = 0; i < 3; i++) stripOffset[i] = 0f;
            for (int i = 0; i < 3; i++) reelTexts[i].rectTransform.anchoredPosition = Vector2.zero;
            spinning = false;
            int jackpot = Game.LastSlotJackpot;
            if (win > 0)
            {
                bool big = win >= bet * 20 || jackpot > 0;
                bigWin = big;
                if (audioManager != null) { audioManager.PlaySfx(SfxId.Coin); if (big) audioManager.PlaySfx(SfxId.Fanfare); }
                resultText.text = jackpot > 0 ? "<color=#D21E1E><b>잭팟!!! " + Gold(win) + "</b></color>"
                    : big ? "<color=#B8860B><b>대박! " + Gold(win) + "</b></color>" : "<color=#2A6A3D><b>당첨! " + Gold(win) + "</b></color>";
                var hit = new Color(1f, 0.92f, 0.6f);
                for (int i = 0; i < 3; i++) reelBacks[i].color = hit;
            }
            else resultText.text = "<color=#8B3A3A>꽝… 다시 한번?</color>";
            Refresh();
            // 연속 돌리기: 잠깐 보여 주고 다음 판
            if (autoLeft > 0 && Game.State.gold >= bet)
            {
                yield return new WaitForSeconds(bigWin ? 1.6f : 0.7f);
                if (autoLeft > 0 && isActiveAndEnabled) Spin();
            }
            else autoLeft = 0;
            Refresh();
        }
    }
}
