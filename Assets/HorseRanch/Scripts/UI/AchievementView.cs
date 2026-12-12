using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 업적 탭: 종류(경주 · 목장 · 도박 · 탐험 · 범죄 · 낚시 · 생활)별로 나눠 보여 준다.
    /// 달성 전에는 이름만 보이고 내용과 보상은 ???, 달성하면 내용 · 보상 · 카드 그림이 보이고 카드를 누르면 크게 본다.
    /// </summary>
    public class AchievementView : RanchViewBase
    {
        [Header("업적 카드 (texts: 0 상태, 1 이름, 2 조건, 3 보상)")]
        [SerializeField] private UIRow[] cards;
        [Tooltip("카드마다 작은 카드 그림 자리")]
        [SerializeField] private Image[] thumbs;
        [SerializeField] private TMP_Text[] thumbLocks;
        [Header("종류 탭")]
        [SerializeField] private Button[] tabs;
        [SerializeField] private TMP_Text[] tabLabels;
        [Header("업적 카드 그림 (번호 = AchievementId)")]
        [SerializeField] private Sprite[] cardSprites;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button resetButton;

        private int category;
        private readonly AchievementDefinition[] shown = new AchievementDefinition[8];

        public Sprite CardSprite(AchievementId id)
        {
            int i = (int)id;
            return cardSprites != null && i >= 0 && i < cardSprites.Length ? cardSprites[i] : null;
        }

        private void Awake()
        {
            resetButton.onClick.AddListener(() =>
                ui.Modal.Show("새 게임", "현재 목장의 모든 기록이 사라집니다.",
                    new ModalAction("새로 시작", ui.RestartGame, ModalStyle.Danger),
                    new ModalAction("취소", null)));
            for (int i = 0; i < tabs.Length; i++)
            {
                int c = i;
                tabs[i].onClick.AddListener(() => { category = c; Refresh(); });
            }
            for (int i = 0; i < cards.Length; i++) cards[i].Bind(i, OnCardClick);
        }

        private void OnCardClick(int slot)
        {
            var a = slot < shown.Length ? shown[slot] : null;
            if (a == null) return;
            if (Game.IsAchieved(a.id)) ui.ShowAchievementCard(a, false);
            else ui.Toast("아직 달성하지 못한 업적입니다");
        }

        public override void Refresh()
        {
            var s = Game.State;
            // 탭: 종류별 달성 수
            for (int c = 0; c < tabs.Length; c++)
            {
                int total = 0, got = 0;
                foreach (var a in Data.achievements)
                {
                    if ((int)RanchGame.CategoryOf(a.id) != c) continue;
                    total++;
                    if (Game.IsAchieved(a.id)) got++;
                }
                tabLabels[c].text = RanchGame.CategoryNames[c] + " " + got + "/" + total;
                var img = tabs[c].GetComponent<Image>();
                if (img != null) img.color = c == category ? UITheme.Accent : UITheme.Panel2;
                tabLabels[c].color = c == category ? Color.white : UITheme.Ink;
            }
            // 카드: 고른 종류만
            int slot = 0;
            for (int i = 0; i < shown.Length; i++) shown[i] = null;
            foreach (var a in Data.achievements)
            {
                if ((int)RanchGame.CategoryOf(a.id) != category || slot >= cards.Length) continue;
                shown[slot] = a;
                bool got = Game.IsAchieved(a.id);
                int day = s.achievementDays[(int)a.id];
                var c = cards[slot];
                c.gameObject.SetActive(true);
                c.SetText(0, got ? "<color=#B8860B>" + day + "일차 달성</color>  <color=#566458>(눌러서 카드 보기)</color>" : "미달성" + Progress(a.id));
                c.SetText(1, a.displayName);
                c.SetText(2, got ? a.description : "???");
                c.SetText(3, "보상: " + (got ? a.rewardText : "???"));
                c.SetBackground(got ? UITheme.Panel2 : UITheme.Panel);
                c.SetSwatch(0, got ? UITheme.Accent : UITheme.Line);
                if (slot < thumbs.Length)
                {
                    thumbs[slot].sprite = got ? CardSprite(a.id) : null;
                    thumbs[slot].color = got ? Color.white : new Color(0.27f, 0.25f, 0.24f);
                    thumbs[slot].preserveAspect = true;
                    thumbLocks[slot].text = got ? "" : "?";
                }
                slot++;
            }
            for (int i = slot; i < cards.Length; i++) cards[i].gameObject.SetActive(false);
            int all = 0, done = 0;
            foreach (var a in Data.achievements) { all++; if (Game.IsAchieved(a.id)) done++; }
            summaryText.text = "업적 " + done + "/" + all + " · 누적 사망 " + s.deadCount + "두 · 칭호 " + s.titles.Count + "개 · 플레이 " + s.day + "일차";
        }

        /// <summary>달성 전 진행도 (내용은 숨기고 숫자만)</summary>
        private string Progress(AchievementId id)
        {
            var s = Game.State;
            switch (id)
            {
                case AchievementId.Angler: return " · " + System.Math.Min(s.fishCaught, 30) + "/30";
                case AchievementId.FishCollector: return " · " + Game.FishSpeciesSeen + "/" + (RanchGame.FishNames.Length - 1);
                case AchievementId.CleanTown: return " · " + System.Math.Min(s.trashDisposed, Data.balance.cleanTownGoal) + "/" + Data.balance.cleanTownGoal;
                case AchievementId.Pickpocket: return " · " + System.Math.Min(s.pickCount, 20) + "/20";
                case AchievementId.Lockpicker: return " · " + System.Math.Min(s.lockCount, 15) + "/15";
                case AchievementId.TreasureHunter: return " · " + Game.SecretsFound + "/" + RanchConst.SecretCount;
                case AchievementId.HorseHunter: return " · " + System.Math.Min(s.deadCount, 10) + "/10";
                default: return "";
            }
        }
    }
}
