using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 강가 낚시: 던지기 → 찌를 지켜보다가 → '입질!'이 뜨면 짧은 시간 안에 당기기(E 또는 버튼).
    /// 너무 일찍 당기면 놓치고, 늦어도 놓친다. 한 번 던질 때마다 게임 시간이 흐른다.
    /// 위쪽 그림 칸에는 하늘 · 언덕 · 흐르는 물결 · 갈대 · 낚싯대 · 찌를 실행 중에 그려서 움직인다 (FishingArt).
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

        // ----- 강 풍경 (런타임 생성) -----
        private RectTransform scene;
        private RawImage waterImg;
        private RectTransform rodRt, lineRt, bobberRt, ringRt, fishRt;
        private Image fishImg, flashImg;
        private float castT = -1f, ringT = -1f, fishT = -1f, flashT = -1f;
        private Vector2 bobberTarget;
        private const float RodAngle = 34f, RodLength = 320f;

        private void Awake()
        {
            castButton.onClick.AddListener(OnCast);
            sellButton.onClick.AddListener(OnSell);
            BuildScene();
        }

        private Image Piece(string name, Sprite s, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(scene, false);
            var img = go.AddComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return img;
        }

        /// <summary>하늘 · 언덕 · 물 · 갈대 · 낚싯대 · 낚싯줄 · 찌 · 물결 고리 · 물고기</summary>
        private void BuildScene()
        {
            if (bobberBack == null) return;
            var go = new GameObject("RiverScene", typeof(RectTransform));
            scene = (RectTransform)go.transform;
            scene.SetParent(bobberBack.rectTransform, false);
            scene.SetAsFirstSibling();   // 글자는 그림 위에
            scene.anchorMin = Vector2.zero; scene.anchorMax = Vector2.one; scene.offsetMin = scene.offsetMax = Vector2.zero;

            Piece("Sky", FishingArt.Sky(), new Vector2(0f, 0.4f), Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Piece("Hills", FishingArt.Hills(), new Vector2(0f, 0.42f), new Vector2(1f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var w = new GameObject("Water", typeof(RectTransform));
            w.transform.SetParent(scene, false);
            waterImg = w.AddComponent<RawImage>();
            waterImg.texture = FishingArt.Water(); waterImg.raycastTarget = false;
            var wr = waterImg.rectTransform;
            wr.anchorMin = Vector2.zero; wr.anchorMax = new Vector2(1f, 0.45f); wr.offsetMin = wr.offsetMax = Vector2.zero;
            Piece("ReedsL", FishingArt.Reeds(), Vector2.zero, Vector2.zero, new Vector2(0f, 0f), new Vector2(-10f, -6f), new Vector2(170f, 170f));
            Piece("ReedsR", FishingArt.Reeds(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(14f, -6f), new Vector2(130f, 130f));

            ringRt = Piece("Ring", FishingArt.Ring(), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 36f)).rectTransform;
            var line = Piece("Line", FishingArt.Pixel(), Vector2.zero, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 2f));
            line.color = new Color(0.15f, 0.15f, 0.18f, 0.85f);
            lineRt = line.rectTransform;
            bobberRt = Piece("Bobber", FishingArt.Bobber(), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(26f, 36f)).rectTransform;
            rodRt = Piece("Rod", FishingArt.Rod(), Vector2.zero, Vector2.zero, new Vector2(0f, 0.5f), new Vector2(70f, 30f), new Vector2(RodLength, 14f)).rectTransform;
            rodRt.localRotation = Quaternion.Euler(0f, 0f, RodAngle);
            fishImg = Piece("Fish", FishingArt.Fish(1), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(126f, 70f));
            fishRt = fishImg.rectTransform;
            flashImg = Piece("Flash", FishingArt.Pixel(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            flashImg.color = new Color(1f, 1f, 1f, 0f);
            ShowRig(false);
            fishImg.enabled = false;
            ringRt.gameObject.SetActive(false);
        }

        private void ShowRig(bool on)
        {
            if (lineRt == null) return;
            lineRt.gameObject.SetActive(on);
            bobberRt.gameObject.SetActive(on);
        }

        private Vector2 RodTip
        {
            get
            {
                float a = RodAngle * Mathf.Deg2Rad;
                return rodRt.anchoredPosition + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RodLength;
            }
        }

        /// <summary>매 프레임: 물결 흐르기, 찌 까딱이기, 줄 잇기, 물결 고리 · 물고기 점프 · 번쩍임</summary>
        private void AnimateScene()
        {
            if (scene == null) return;
            var size = scene.rect.size;
            if (waterImg != null)
            {
                var uv = waterImg.uvRect;
                uv.width = Mathf.Max(1f, size.x / 192f); uv.height = 1.4f;
                uv.x = (uv.x + Time.deltaTime * 0.05f) % 1f;
                waterImg.uvRect = uv;
            }
            if (bobberTarget == Vector2.zero || size.x > 1f) bobberTarget = new Vector2(size.x * 0.66f, size.y * 0.22f);
            float t = Time.time;
            Vector2 bob = bobberTarget + new Vector2(0f, Mathf.Sin(t * 2.2f) * 3f);
            if (phase == Phase.Bite) bob += new Vector2(Mathf.Sin(t * 40f) * 2f, -8f - Mathf.Abs(Mathf.Sin(t * 18f)) * 10f);   // 쑥쑥 잠김
            if (castT >= 0f)
            {
                castT += Time.deltaTime / 0.45f;
                float u = Mathf.Clamp01(castT);
                bob = Vector2.Lerp(RodTip, bobberTarget, u) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 90f);
                if (castT >= 1f) { castT = -1f; Ripple(); if (audioManager != null) audioManager.PlaySfx(SfxId.Splash, 0.6f); }
            }
            bobberRt.anchoredPosition = bob;
            // 낚싯줄: 대 끝에서 찌까지
            Vector2 tip = RodTip, d = bob + new Vector2(0f, 10f) - tip;
            lineRt.anchoredPosition = tip;
            lineRt.sizeDelta = new Vector2(d.magnitude, 2f);
            lineRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            // 물결 고리
            if (phase == Phase.Bite && ringT < 0f) Ripple();
            if (ringT >= 0f)
            {
                ringT += Time.deltaTime / 0.8f;
                ringRt.anchoredPosition = bobberTarget;
                ringRt.localScale = Vector3.one * (0.4f + ringT * 1.2f);
                var img = ringRt.GetComponent<Image>(); var c = img.color; c.a = 1f - ringT; img.color = c;
                if (ringT >= 1f) { ringT = -1f; ringRt.gameObject.SetActive(false); }
            }
            // 물고기 점프: 찌 자리에서 포물선으로 튀어 올라 위쪽에 멈춤
            if (fishT >= 0f)
            {
                fishT += Time.deltaTime / 0.9f;
                float u = Mathf.Clamp01(fishT);
                Vector2 from = bobberTarget, to = new Vector2(size.x * 0.5f, size.y * 0.62f);
                fishRt.anchoredPosition = Vector2.Lerp(from, to, u) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 70f);
                fishRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(50f, 0f, u) + (u >= 1f ? Mathf.Sin(t * 6f) * 6f : 0f));
                fishRt.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, u);
            }
            if (flashT >= 0f)
            {
                flashT += Time.deltaTime / 0.5f;
                flashImg.color = new Color(1f, 0.95f, 0.7f, Mathf.Clamp01(1f - flashT) * 0.6f);
                if (flashT >= 1f) flashT = -1f;
            }
        }

        private void Ripple()
        {
            ringT = 0f;
            ringRt.gameObject.SetActive(true);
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
            int ab = Game.ActiveBait;
            sb.Append("\n<size=85%><color=#566458>낚싯대: ").Append(RanchGame.RodNames[s.fishRod]).Append("  /  미끼: ")
              .Append(ab >= 0 ? RanchGame.BaitNames[ab] + " " + s.bait[ab] + "개" : "없음").Append("  /  도감 ").Append(Game.FishSpeciesSeen).Append("/").Append(RanchGame.FishNames.Length - 1).Append("</color></size>");
            sb.Append("\n<size=85%><color=#566458>날씨: ").Append(RanchGame.WeatherNames[s.weather])
              .Append(Game.Weather == WeatherKind.Rain ? " - 비 오는 날은 송어 · 메기가 잘 물어요" : "").Append("\n한 번 던질 때마다 ").Append(Game.FishingMinutesToday).Append("분이 흐릅니다. 지금까지 ").Append(s.fishCaught).Append("마리</color></size>");
            bucketText.text = sb.ToString();
            int v = Game.FishStockValue();
            sellButton.interactable = v > 0 || s.fish[0] > 0;
            sellLabel.text = v > 0 ? "모두 팔기 (" + Gold(v) + ")" : "팔 물고기 없음";
            castButton.interactable = phase == Phase.Idle || phase == Phase.Result || phase == Phase.Bite;
            castLabel.text = phase == Phase.Bite ? "당기기! (E)" : phase == Phase.Waiting ? "기다리는 중…" : "던지기 (E)";
            if (phase == Phase.Idle) SetState("물결이 잔잔하다. 찌를 던져 보자.", "", new Color(0.55f, 0.75f, 0.9f));
        }

        private void SetState(string state, string bobber, Color back)
        {
            stateText.text = state;
            bobberText.text = bobber;
            bobberBack.color = back;
            if (waterImg != null) waterImg.color = Color.Lerp(Color.white, back, 0.35f);   // 상황마다 물빛이 살짝 바뀜
        }

        private void OnCast()
        {
            if (phase == Phase.Bite) { Pull(); return; }
            if (phase == Phase.Waiting) { Miss("너무 일찍 당겼다! 물고기가 도망갔다."); return; }
            if (!Game.BeginCast()) { SetState("낚싯대가 없다. 옆 낚시점에서 사 오자.", "", new Color(0.75f, 0.75f, 0.78f)); return; }
            phase = Phase.Waiting;
            fishImg.enabled = false; fishT = -1f;
            ShowRig(true);
            castT = 0f;
            timer = Random.Range(waitRange.x, waitRange.y);
            fakeDone = Random.value > fakeChance;
            fakeAt = timer * Random.Range(0.3f, 0.7f);
            if (audioManager != null) audioManager.PlaySfx(SfxId.Cast, 0.8f);
            SetState("찌가 물 위에 떠 있다…", "", new Color(0.55f, 0.75f, 0.9f));
            Refresh();
        }

        private void Pull()
        {
            int kind = Game.CatchFish(salt++);
            phase = Phase.Result;
            int tier = RanchGame.FishTier[kind];
            bool gold = tier >= 3;   // 희귀 · 전설
            if (audioManager != null) { audioManager.PlaySfx(SfxId.Reel, 0.8f); audioManager.PlaySfx(kind == 0 ? SfxId.Trash : SfxId.Splash); if (gold) audioManager.PlaySfx(SfxId.Fanfare); }
            ShowRig(false);
            fishImg.sprite = FishingArt.Fish(kind); fishImg.enabled = true; fishT = 0f;
            if (gold) flashT = 0f;
            SetState(kind == 0 ? "…낡은 장화가 걸려 나왔다." : (gold ? "<color=#B8860B><b>" + RanchGame.FishTierNames[tier] + " 물고기 " + RanchGame.FishNames[kind] + "!!</b></color> (" + Gold(Game.FishValue(kind)) + ")" : "<b>" + RanchGame.FishNames[kind] + "</b>을(를) 낚았다! (" + Gold(Game.FishValue(kind)) + ")"),
                kind == 0 ? "장화" : RanchGame.FishNames[kind], gold ? new Color(1f, 0.86f, 0.4f) : new Color(0.7f, 0.9f, 0.7f));
            Refresh();
        }

        private void Miss(string why)
        {
            phase = Phase.Result;
            if (audioManager != null) audioManager.PlaySfx(SfxId.Click, 0.6f);
            SetState(why, "", new Color(0.75f, 0.75f, 0.78f));
            ShowRig(false);
            Refresh();
        }

        private void OnSell()
        {
            int v = Game.SellFish();
            if (audioManager != null && v > 0) audioManager.PlaySfx(SfxId.Coin);
            SetState(v > 0 ? "생선 장수에게 " + Gold(v) + "을 받았다." : "장화는 버렸다.", "", new Color(0.55f, 0.75f, 0.9f));
            fishImg.enabled = false;
            phase = Phase.Result;
            Refresh();
        }

        private void Update()
        {
            AnimateScene();
            if (GameInput.Interact && castButton.interactable && Time.frameCount > openFrame + 1) { OnCast(); return; }
            if (phase == Phase.Waiting)
            {
                timer -= Time.deltaTime;
                if (!fakeDone && timer <= fakeAt) { fakeDone = true; Ripple(); SetState("찌가 살짝 흔들렸다… 아직이야.", "", new Color(0.6f, 0.78f, 0.9f)); }
                if (timer <= 0f)
                {
                    phase = Phase.Bite;
                    biteLeft = Data.balance.biteWindow;
                    if (audioManager != null) audioManager.PlaySfx(SfxId.Warning, 0.35f);
                    SetState("<color=#C0392B><b>입질! 지금 당겨!</b></color>", "<color=#C0392B>!</color>", new Color(1f, 0.6f, 0.5f));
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
