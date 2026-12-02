using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 강가 낚시: 던지기 → 찌를 지켜보다가 → '입질!'이 뜨면 짧은 시간 안에 당기기(E 또는 버튼).
    /// 너무 일찍 당기면 놓치고, 늦어도 놓친다. 한 번 던질 때마다 게임 시간이 흐른다.
    /// </summary>
    public class FishingView : RanchViewBase
    {
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text bobberText;
        [SerializeField] private Image bobberBack;
        [SerializeField] private Button castButton;
        [SerializeField] private TMP_Text castLabel;
        [SerializeField] private Button sellButton;
        [SerializeField] private TMP_Text sellLabel;
        [SerializeField] private TMP_Text bucketText;
        [SerializeField] private AudioManager audioManager;

        [Header("타이밍")]
        [Tooltip("던진 뒤 입질까지 (초, 최소 ~ 최대)")]
        [SerializeField] private Vector2 waitRange = new Vector2(1.6f, 4.5f);
        [Tooltip("입질 전에 찌가 살짝 흔들리는 가짜 입질 확률")]
        [SerializeField] [Range(0f, 1f)] private float fakeChance = 0.4f;

        private enum Phase { Idle, Waiting, Bite, Result }
        private Phase phase;
        private float timer, biteLeft, fakeAt;
        private bool fakeDone;
        private int salt;

        private void Awake()
        {
            castButton.onClick.AddListener(OnCast);
            sellButton.onClick.AddListener(OnSell);
        }

        private int openFrame;

        protected override void OnEnable()
        {
            openFrame = Time.frameCount;   // 창을 연 E가 바로 '던지기'로 눌리지 않게
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            phase = Phase.Idle;
        }

        public override void Refresh()
        {
            var s = Game.State;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>오늘 잡은 물고기</b>\n");
            int n = 0;
            for (int i = 1; i < RanchGame.FishNames.Length; i++)
            {
                if (s.fish[i] <= 0) continue;
                n++;
                sb.Append(RanchGame.FishNames[i]).Append(" x").Append(s.fish[i]).Append("<pos=60%>").Append(Gold(s.fish[i] * Game.FishValue(i))).Append('\n');
            }
            if (s.fish[0] > 0) sb.Append("<color=#566458>장화 x").Append(s.fish[0]).Append(" (팔 수 없음)</color>\n");
            if (n == 0 && s.fish[0] == 0) sb.Append("<color=#566458>아직 없음</color>\n");
            sb.Append("\n<size=85%><color=#566458>날씨: ").Append(RanchGame.WeatherNames[s.weather])
              .Append(Game.Weather == WeatherKind.Rain ? " - 비 오는 날은 송어 · 메기가 잘 물어요" : "").Append("\n한 번 던질 때마다 ").Append(Data.balance.fishingMinutes).Append("분이 흐릅니다. 지금까지 ").Append(s.fishCaught).Append("마리</color></size>");
            bucketText.text = sb.ToString();
            int v = Game.FishStockValue();
            sellButton.interactable = v > 0 || s.fish[0] > 0;
            sellLabel.text = v > 0 ? "모두 팔기 (" + Gold(v) + ")" : "팔 물고기 없음";
            castButton.interactable = phase == Phase.Idle || phase == Phase.Result || phase == Phase.Bite;
            castLabel.text = phase == Phase.Bite ? "당기기! (E)" : phase == Phase.Waiting ? "기다리는 중…" : "던지기 (E)";
            if (phase == Phase.Idle) SetState("물결이 잔잔하다. 찌를 던져 보자.", "~ ~ ~", new Color(0.55f, 0.75f, 0.9f));
        }

        private void SetState(string state, string bobber, Color back)
        {
            stateText.text = state;
            bobberText.text = bobber;
            bobberBack.color = back;
        }

        private void OnCast()
        {
            if (phase == Phase.Bite) { Pull(); return; }
            if (phase == Phase.Waiting) { Miss("너무 일찍 당겼다! 물고기가 도망갔다."); return; }
            Game.SpendFishingTime();
            phase = Phase.Waiting;
            timer = Random.Range(waitRange.x, waitRange.y);
            fakeDone = Random.value > fakeChance;
            fakeAt = timer * Random.Range(0.3f, 0.7f);
            if (audioManager != null) audioManager.PlaySfx(SfxId.Search, 0.6f);
            SetState("찌가 물 위에 떠 있다…", "o", new Color(0.55f, 0.75f, 0.9f));
            Refresh();
        }

        private void Pull()
        {
            int kind = Game.CatchFish(salt++);
            phase = Phase.Result;
            bool gold = kind == RanchGame.FishNames.Length - 1;
            if (audioManager != null) { audioManager.PlaySfx(kind == 0 ? SfxId.Trash : SfxId.Coin); if (gold) audioManager.PlaySfx(SfxId.Fanfare); }
            SetState(kind == 0 ? "…낡은 장화가 걸려 나왔다." : (gold ? "<color=#B8860B><b>황금 잉어다!!</b></color>" : "<b>" + RanchGame.FishNames[kind] + "</b>을(를) 낚았다! (" + Gold(Game.FishValue(kind)) + ")"),
                kind == 0 ? "장화" : RanchGame.FishNames[kind], gold ? new Color(1f, 0.86f, 0.4f) : new Color(0.7f, 0.9f, 0.7f));
            Refresh();
        }

        private void Miss(string why)
        {
            phase = Phase.Result;
            if (audioManager != null) audioManager.PlaySfx(SfxId.Click, 0.6f);
            SetState(why, "...", new Color(0.75f, 0.75f, 0.78f));
            Refresh();
        }

        private void OnSell()
        {
            int v = Game.SellFish();
            if (audioManager != null && v > 0) audioManager.PlaySfx(SfxId.Coin);
            SetState(v > 0 ? "생선 장수에게 " + Gold(v) + "을 받았다." : "장화는 버렸다.", "~ ~ ~", new Color(0.55f, 0.75f, 0.9f));
            phase = Phase.Result;
            Refresh();
        }

        private void Update()
        {
            if (GameInput.Interact && castButton.interactable && Time.frameCount > openFrame + 1) { OnCast(); return; }
            if (phase == Phase.Waiting)
            {
                timer -= Time.deltaTime;
                if (!fakeDone && timer <= fakeAt) { fakeDone = true; SetState("찌가 살짝 흔들렸다… 아직이야.", "o.", new Color(0.6f, 0.78f, 0.9f)); }
                if (timer <= 0f)
                {
                    phase = Phase.Bite;
                    biteLeft = Data.balance.biteWindow;
                    if (audioManager != null) audioManager.PlaySfx(SfxId.Warning, 0.35f);
                    SetState("<color=#C0392B><b>입질! 지금 당겨!</b></color>", "!", new Color(1f, 0.6f, 0.5f));
                    Refresh();
                }
            }
            else if (phase == Phase.Bite)
            {
                biteLeft -= Time.deltaTime;
                if (biteLeft <= 0f) Miss("한발 늦었다. 미끼만 빼먹고 도망갔다.");
            }
        }
    }
}
