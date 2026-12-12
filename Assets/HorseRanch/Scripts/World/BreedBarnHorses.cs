using TMPro;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>교배소 실내: 교배실에 넣은 말 2마리와 육아방 망아지(최대 3)를 상태에 맞춰 보여 줌</summary>
    public class BreedBarnHorses : MonoBehaviour
    {
        [SerializeField] private RanchGameRunner runner;
        [Tooltip("교배실 말 자리 2개")] [SerializeField] private SpriteRenderer[] pair;
        [SerializeField] private TMP_Text[] pairPlates;
        [Tooltip("육아방 망아지 자리")] [SerializeField] private SpriteRenderer[] foals;
        [SerializeField] private TMP_Text[] foalPlates;
        [SerializeField] private TMP_Text roomStatus;
        [SerializeField] private Sprite[] gallopFrames;

        private float timer;

        private void OnEnable()
        {
            if (runner == null || runner.Game == null) return;
            runner.Game.Changed += Sync;
            Sync();
        }

        private void OnDisable()
        {
            if (runner != null && runner.Game != null) runner.Game.Changed -= Sync;
        }

        private void Sync()
        {
            var g = runner.Game;
            var room = g.BreedRoomHorses;
            for (int i = 0; i < pair.Length; i++)
            {
                bool on = i < room.Count;
                pair[i].gameObject.SetActive(on);
                if (on) { pair[i].color = runner.Database.CoatColor(room[i].coat); pairPlates[i].text = room[i].name + (room[i].male ? " (수)" : " (암)"); }
                else pairPlates[i].text = "빈 자리";
            }
            if (roomStatus != null)
                roomStatus.text = g.Pregnant ? "출산까지 " + g.BreedDaysLeft + "일" : room.Count == 2 ? "교배 대기 (교배료 필요)" : "수말 + 암말을 데려오세요";
            var fl = g.Foals;
            for (int i = 0; i < foals.Length; i++)
            {
                bool on = i < fl.Count;
                foals[i].gameObject.SetActive(on);
                foalPlates[i].text = on ? fl[i].name + "\n" + fl[i].foalDays + "일 뒤 다 자람" : "";
                if (on) foals[i].color = runner.Database.CoatColor(fl[i].coat);
            }
        }

        private void Update()
        {
            // 망아지가 가끔 뛰노는 정도의 움직임
            timer -= Time.deltaTime;
            if (timer > 0f || gallopFrames == null || gallopFrames.Length < 2) return;
            timer = Random.Range(0.3f, 1.2f);
            foreach (var f in foals) if (f.gameObject.activeSelf && Random.value < 0.5f) f.sprite = gallopFrames[f.sprite == gallopFrames[0] ? 1 : 0];
            foreach (var p in pair) if (p.gameObject.activeSelf && Random.value < 0.2f) p.sprite = gallopFrames[p.sprite == gallopFrames[0] ? 1 : 0];
        }

#if UNITY_EDITOR
        public void EditorSetup(RanchGameRunner r, SpriteRenderer[] p, TMP_Text[] pp, SpriteRenderer[] f, TMP_Text[] fp, TMP_Text status, Sprite[] frames)
        { runner = r; pair = p; pairPlates = pp; foals = f; foalPlates = fp; roomStatus = status; gallopFrames = frames; }
#endif
    }
}
