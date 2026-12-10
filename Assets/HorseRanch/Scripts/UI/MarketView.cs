using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 시장 가게 하나: 분식집(사람 음식, 오늘 하루 효과 + 조합) 또는 사료 가게(말 음식, 고른 말에게 바로 먹임).
    /// GameUI가 창을 열기 전에 SetShop으로 어느 가게인지 정한다.
    /// 비싼 말 음식은 스탯을 영구히 올리지만 하루 구매 개수 제한이 있다.
    /// </summary>
    public class MarketView : RanchViewBase
    {
        [Header("먹일 말 고르기")]
        [SerializeField] private Button prevHorse;
        [SerializeField] private Button nextHorse;
        [SerializeField] private TMP_Text horseText;
        [Header("고급 사료용 스탯 고르기 (6개)")]
        [SerializeField] private Button[] statButtons;
        [SerializeField] private TMP_Text[] statLabels;
        [Header("음식 행 (texts: 0 이름·제한, 1 가격, 2 설명, 3 버튼)")]
        [SerializeField] private UIRow[] foodRows;
        [SerializeField] private TMP_Text noteText;

        private int horseIndex;
        private int stat;
        private bool feedShop = true;
        private readonly List<int> shown = new List<int>();   // 이 가게에서 보여 주는 음식 번호

        /// <summary>true = 사료 가게 (말 음식), false = 분식집 (사람 음식)</summary>
        public void SetShop(bool feed) { feedShop = feed; }

        private void Awake()
        {
            prevHorse.onClick.AddListener(() => { horseIndex--; Refresh(); });
            nextHorse.onClick.AddListener(() => { horseIndex++; Refresh(); });
            for (int i = 0; i < statButtons.Length; i++)
            {
                int s = i;
                statButtons[i].onClick.AddListener(() => { stat = s; Refresh(); });
            }
            for (int i = 0; i < foodRows.Length; i++) foodRows[i].Bind(i, OnBuy);
        }

        private HorseData Selected
        {
            get
            {
                var hs = Game.State.horses;
                if (hs.Count == 0) return null;
                horseIndex = ((horseIndex % hs.Count) + hs.Count) % hs.Count;
                return hs[horseIndex];
            }
        }

        public override void Refresh()
        {
            var h = Selected;
            if (h == null) horseText.text = "<color=#B3342A>먹일 말이 없습니다</color>";
            else horseText.text = "<b>" + h.name + "</b>  <size=80%><color=#566458>합계 " + h.Total.ToString("0.0") + " · 컨디션 " + h.condition.ToString("0") + " · 피로 " + h.fatigue.ToString("0") + "</color></size>";

            for (int i = 0; i < statButtons.Length && i < RanchConst.StatCount; i++)
            {
                string v = h != null ? h.stats[i].ToString("0.0") : "-";
                statLabels[i].text = Data.stats[i].displayName + " " + v;
                ((Image)statButtons[i].targetGraphic).color = i == stat ? UITheme.Accent : UITheme.Panel2;
            }

            // 분식집이면 말 고르기 · 스탯 고르기 줄을 숨김
            prevHorse.transform.parent.gameObject.SetActive(feedShop);
            if (statButtons.Length > 0) statButtons[0].transform.parent.gameObject.SetActive(feedShop);

            var foods = Data.foods;
            shown.Clear();
            for (int i = 0; i < foods.Length; i++) if (foods[i].forHorse == feedShop) shown.Add(i);
            for (int r = 0; r < foodRows.Length; r++)
            {
                var row = foodRows[r];
                bool has = r < shown.Count;
                row.gameObject.SetActive(has);
                if (!has) continue;
                int i = shown[r];
                var f = foods[i];
                int left = Game.FoodLeftToday(i);
                string limit = f.dailyLimit > 0 ? "  <size=75%><color=#B8860B>오늘 " + left + "/" + f.dailyLimit + "개 남음</color></size>" : "";
                row.SetText(0, (f.forHorse ? "<color=#8A6A44>[말]</color> " : "<color=#2E6FB8>[나]</color> ") + f.displayName + limit);
                row.SetText(1, Gold(f.price));
                row.SetText(2, f.description + (f.effect == FoodEffect.PermanentStat ? " > <b>" + Data.stats[stat].displayName + "</b>" : ""));
                string reason;
                bool ok = Game.CanBuyFood(i, h != null ? h.id : 0, stat, out reason);
                row.SetText(3, ok ? (f.forHorse ? "사서 먹이기" : "사서 먹기") : reason);
                row.SetInteractable(ok);
                row.SetBackground(f.dailyLimit > 0 ? UITheme.Panel2 : UITheme.Panel);
            }
            if (feedShop) noteText.text = "말 음식은 위에서 고른 말에게 바로 먹입니다. 비싼 사료는 스탯이 <b>영구히</b> 오르지만 하루 구매 개수가 정해져 있어요 (자고 나면 초기화).";
            else
            {
                var sb = new System.Text.StringBuilder("음식은 하루 한 번씩. <b>두 가지를 같이 먹으면 조합 효과</b>가 붙어요. 오늘 행운 <b>" + Game.LuckToday + "</b>\n");
                for (int c = 0; c < Game.ComboCount; c++)
                {
                    sb.Append(Game.HasCombo(c) ? "<color=#2A6A3D>[완료] " : "- ")
                      .Append(RanchGame.FoodCombos[c, 0]).Append(" + ").Append(RanchGame.FoodCombos[c, 1])
                      .Append(" = ").Append(RanchGame.FoodCombos[c, 2]).Append(" (").Append(RanchGame.FoodCombos[c, 3]).Append(")")
                      .Append(Game.HasCombo(c) ? "</color>" : "").Append(c % 2 == 1 ? "\n" : "    ");
                }
                noteText.text = sb.ToString();
            }
        }

        private void OnBuy(int r)
        {
            if (r < 0 || r >= shown.Count) return;
            var h = Selected;
            Game.BuyFood(shown[r], h != null ? h.id : 0, stat);
        }
    }
}
