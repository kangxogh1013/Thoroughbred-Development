using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 쯔꾸르식 하단 대화창. 글자가 한 자씩 나오고(E로 건너뛰기), 선택지는 숫자키 1~4 또는 클릭.
    /// 선택지가 없으면 E/Space/Enter/Esc로 닫는다.
    /// </summary>
    public class DialogueView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button[] choiceButtons;
        [SerializeField] private TMP_Text[] choiceLabels;
        [SerializeField] [Range(10f, 200f)] private float charsPerSecond = 60f;

        private ModalAction[] choices;
        private float autoClose, autoTimer;

        /// <summary>NPC 잡담: 다 보여준 뒤 seconds가 지나면 저절로 닫힘 (E로 바로 닫아도 됨)</summary>
        public void ShowAuto(string speaker, string body, float seconds)
        {
            Show(speaker, body);
            autoClose = seconds;
            hintText.text = "E / Space 닫기 - 잠시 후 자동으로 닫힘";
        }
        private Action onClosed;   // ShowThen: 닫히면 이어서 실행 (연출용 대사 이어 붙이기)
        private int openedFrame;
        private float visible;
        private int total;

        public bool IsOpen { get { return root != null && root.activeSelf; } }

        private void Awake()
        {
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int captured = i;
                choiceButtons[i].onClick.AddListener(() => Choose(captured));
            }
            root.SetActive(false);
        }

        /// <summary>선택지 없이 보여주고, 닫히면 next 실행 (엔딩 같은 연속 대사)</summary>
        public void ShowThen(string speaker, string body, Action next)
        {
            Show(speaker, body);
            onClosed = next;
        }

        public void Show(string speaker, string body, params ModalAction[] options)
        {
            onClosed = null;
            autoClose = 0f; autoTimer = 0f;
            choices = options;
            // 화자가 없으면 (침대 · 책장 같은 사물, 혼잣말) 이름표를 숨긴다
            bool hasName = !string.IsNullOrEmpty(speaker);
            nameText.text = hasName ? speaker : "";
            var tag = nameText.transform.parent.gameObject;
            if (tag.activeSelf != hasName) tag.SetActive(hasName);
            bodyText.text = body;
            total = body.Length;
            visible = 0f;
            bodyText.maxVisibleCharacters = 0;
            bool hasChoices = options != null && options.Length > 0;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool on = hasChoices && i < options.Length;
                choiceButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                choiceLabels[i].text = (i + 1) + ". " + options[i].label;
                choiceButtons[i].interactable = options[i].interactable;
            }
            hintText.text = hasChoices ? "숫자키 1~" + options.Length + " 또는 클릭" : "E / Space 닫기";
            openedFrame = Time.frameCount;
            root.SetActive(true);
        }

        private void Update()
        {
            if (!IsOpen) return;
            // 타자 효과
            if (visible < total)
            {
                visible += Time.unscaledDeltaTime * charsPerSecond;
                bodyText.maxVisibleCharacters = Mathf.Min(total, (int)visible);
            }
            if (Time.frameCount == openedFrame) return; // 연 프레임의 E 입력 무시

            bool hasChoices = choices != null && choices.Length > 0;
            if (GameInput.Interact && visible < total) { visible = total; bodyText.maxVisibleCharacters = total; return; }
            if (hasChoices)
            {
                int n = GameInput.Number;
                if (n > 0 && n <= choices.Length && choices[n - 1].interactable) Choose(n - 1);
                else if (GameInput.Cancel) Close(null);
            }
            else if (GameInput.Interact || GameInput.Cancel) Close(null);
            else if (autoClose > 0f && visible >= total)
            {
                autoTimer += Time.unscaledDeltaTime;
                if (autoTimer >= autoClose) Close(null);
            }
        }

        private void Choose(int i)
        {
            if (choices == null || i >= choices.Length) return;
            Close(choices[i].action);
        }

        public void Close(Action after)
        {
            root.SetActive(false);
            choices = null;
            var next = onClosed;
            onClosed = null;
            if (after != null) after();
            if (next != null) next();
        }
    }
}
