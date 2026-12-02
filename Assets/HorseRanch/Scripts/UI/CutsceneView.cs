using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 화면 전체를 덮는 연출용 글 (오프닝 · 엔딩 크레딧 · 게임 오버).
    /// 한 페이지씩 글자가 나오고 E/Space/Enter로 넘긴다. Esc는 남은 페이지 건너뛰기.
    /// Caption은 배경 없이 화면 위쪽에 잠깐 자막만 띄운다 (엔딩 질주 장면).
    /// </summary>
    public class CutsceneView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private TMP_Text pageText;
        [Header("자막 (배경 없음)")]
        [SerializeField] private GameObject captionRoot;
        [SerializeField] private TMP_Text captionText;
        [SerializeField] [Range(10f, 120f)] private float charsPerSecond = 30f;

        [Header("영화 연출 (CinemaDirector가 사용)")]
        [Tooltip("위 · 아래 검은 띠")]
        [SerializeField] private RectTransform letterTop;
        [SerializeField] private RectTransform letterBottom;
        [Tooltip("화면 색 보정 (회상 세피아, 노을 등)")]
        [SerializeField] private Image tint;
        [Tooltip("검은 / 흰 화면 전환")]
        [SerializeField] private Image fade;
        [Tooltip("아래 띠 안의 자막 (화자: 대사)")]
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private TMP_Text skipHint;
        [Tooltip("연출 중 숨길 HUD")]
        [SerializeField] private GameObject[] hudObjects;
        [SerializeField] [Range(40f, 220f)] private float letterboxHeight = 120f;

        private string[] pages;
        private int page;
        private float visible;
        private int total;
        private int openedFrame;
        private Action done;
        private float captionTime;
        private float letterT, letterGoal, letterSpeed = 1f;
        private Color fadeFrom, fadeTo; private float fadeT = 1f, fadeDur = 0.01f;
        private Color tintFrom, tintTo; private float tintT = 1f, tintDur = 0.01f;
        private bool cinema;

        public bool InCinema { get { return cinema; } }

        /// <summary>영화 모드 켜기/끄기: 띠, HUD 숨김, 건너뛰기 안내</summary>
        public void SetCinema(bool on)
        {
            cinema = on;
            letterGoal = on ? 1f : 0f;
            letterSpeed = 1.6f;
            if (hudObjects != null) for (int i = 0; i < hudObjects.Length; i++) if (hudObjects[i] != null) hudObjects[i].SetActive(!on);
            if (skipHint != null) { skipHint.text = on ? "Esc 건너뛰기 - E 다음 자막" : ""; skipHint.gameObject.SetActive(on); }
            if (!on) { Subtitle(null, null); FadeTo(Color.clear, 0.01f); TintTo(Color.clear, 0.01f); }
        }

        /// <summary>화면 전환 색으로 seconds 동안 바뀜 (알파 0 = 투명)</summary>
        public void FadeTo(Color c, float seconds) { fadeFrom = fade.color; fadeTo = c; fadeT = 0f; fadeDur = Mathf.Max(0.01f, seconds); fade.enabled = true; }
        public void TintTo(Color c, float seconds) { tintFrom = tint.color; tintTo = c; tintT = 0f; tintDur = Mathf.Max(0.01f, seconds); tint.enabled = true; }

        /// <summary>아래 띠 자막. speaker가 비면 지문(기울임)</summary>
        public void Subtitle(string speaker, string text)
        {
            if (subtitle == null) return;
            if (string.IsNullOrEmpty(text)) { subtitle.text = ""; return; }
            subtitle.text = string.IsNullOrEmpty(speaker) ? "<i>" + text + "</i>" : "<color=#F2D27A><b>" + speaker + "</b></color>  " + text;
        }

        public bool IsOpen { get { return root != null && root.activeSelf; } }

        private void Awake()
        {
            root.SetActive(false);
            captionRoot.SetActive(false);
            if (fade != null) { fade.color = Color.clear; fade.enabled = false; }
            if (tint != null) { tint.color = Color.clear; tint.enabled = false; }
            if (skipHint != null) skipHint.gameObject.SetActive(false);
            ApplyLetterbox();
        }

        private void ApplyLetterbox()
        {
            if (letterTop == null) return;
            float h = Mathf.SmoothStep(0f, 1f, letterT) * letterboxHeight;
            letterTop.sizeDelta = new Vector2(letterTop.sizeDelta.x, h);
            letterBottom.sizeDelta = new Vector2(letterBottom.sizeDelta.x, h);
            letterTop.gameObject.SetActive(h > 0.5f);
            letterBottom.gameObject.SetActive(h > 0.5f);
        }

        private void UpdateCinemaLayers()
        {
            float dt = Time.unscaledDeltaTime;
            if (letterTop != null && !Mathf.Approximately(letterT, letterGoal)) { letterT = Mathf.MoveTowards(letterT, letterGoal, dt * letterSpeed); ApplyLetterbox(); }
            if (fade != null && fadeT < 1f)
            {
                fadeT = Mathf.Min(1f, fadeT + dt / fadeDur);
                fade.color = Color.Lerp(fadeFrom, fadeTo, fadeT);
                if (fadeT >= 1f && fade.color.a <= 0.001f) fade.enabled = false;
            }
            if (tint != null && tintT < 1f)
            {
                tintT = Mathf.Min(1f, tintT + dt / tintDur);
                tint.color = Color.Lerp(tintFrom, tintTo, tintT);
                if (tintT >= 1f && tint.color.a <= 0.001f) tint.enabled = false;
            }
        }

        /// <summary>pages를 차례로 보여주고 끝나면 finished 실행. dark = 검은 배경(false면 반투명)</summary>
        public void Play(string[] texts, Action finished, bool dark = true)
        {
            pages = texts;
            done = finished;
            page = -1;
            background.color = dark ? new Color(0.03f, 0.03f, 0.05f, 1f) : new Color(0.03f, 0.03f, 0.05f, 0.82f);
            root.SetActive(true);
            openedFrame = Time.frameCount;
            Next();
        }

        public void Caption(string text, float seconds)
        {
            captionText.text = text;
            captionTime = seconds;
            captionRoot.SetActive(true);
        }

        private void Next()
        {
            page++;
            if (pages == null || page >= pages.Length) { Finish(); return; }
            bodyText.text = pages[page];
            total = pages[page].Length;
            visible = 0f;
            bodyText.maxVisibleCharacters = 0;
            pageText.text = (page + 1) + " / " + pages.Length;
            hintText.text = "E / Space 다음  -  Esc 건너뛰기";
        }

        private void Finish()
        {
            root.SetActive(false);
            var d = done; done = null;
            if (d != null) d();
        }

        private void Update()
        {
            UpdateCinemaLayers();
            if (captionRoot.activeSelf)
            {
                captionTime -= Time.unscaledDeltaTime;
                if (captionTime <= 0f) captionRoot.SetActive(false);
            }
            if (!IsOpen) return;
            if (visible < total)
            {
                visible += Time.unscaledDeltaTime * charsPerSecond;
                bodyText.maxVisibleCharacters = Mathf.Min(total, (int)visible);
            }
            if (Time.frameCount == openedFrame) return;
            if (GameInput.Cancel) { Finish(); return; }
            if (!GameInput.Interact) return;
            if (visible < total) { visible = total; bodyText.maxVisibleCharacters = total; return; }
            Next();
        }
    }
}
