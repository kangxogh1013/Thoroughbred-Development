using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 시설 공사 단계에 따라 켜지는 장식 (마구간 외관 · 내부, 목초지, 훈련장).
    /// 각 항목은 시설 레벨이 minLevel 이상일 때만 보인다.
    /// </summary>
    public class FacilityVisuals : MonoBehaviour
    {
        [System.Serializable]
        public class Stage
        {
            public FacilityId facility;
            [Range(1, 3)] public int minLevel = 1;
            public GameObject target;
            [Tooltip("켜지면 반대로 숨길 오브젝트 (예: 낡은 외관)")] public GameObject hideWhenOn;
        }

        [SerializeField] private RanchGameRunner runner;
        [SerializeField] private Stage[] stages;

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
            if (stages == null) return;
            var g = runner.Game;
            foreach (var s in stages)
            {
                bool on = g.FacilityLevel(s.facility) >= s.minLevel;
                if (s.target != null && s.target.activeSelf != on) s.target.SetActive(on);
                if (s.hideWhenOn != null && on && s.hideWhenOn.activeSelf) s.hideWhenOn.SetActive(false);
            }
        }

        [ContextMenu("모든 단계 켜 보기 (에디터 확인용)")]
        private void ShowAll() { if (stages != null) foreach (var s in stages) if (s.target != null) s.target.SetActive(true); }

#if UNITY_EDITOR
        public void EditorSetup(RanchGameRunner r, Stage[] s) { runner = r; stages = s; }
#endif
    }
}
