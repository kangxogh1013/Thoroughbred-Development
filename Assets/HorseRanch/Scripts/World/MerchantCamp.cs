using UnityEngine;

namespace HorseRanch
{
    /// <summary>서쪽 길 끝 떠돌이 말 상인의 마차 · 상인 · 말. 오는 날만 보인다 (안 오는 날엔 빈 공터 + 안내 표지판)</summary>
    public class MerchantCamp : MonoBehaviour
    {
        [SerializeField] private GameObject[] showOnVisit;

        public void Show(bool here)
        {
            for (int i = 0; i < showOnVisit.Length; i++) if (showOnVisit[i] != null && showOnVisit[i].activeSelf != here) showOnVisit[i].SetActive(here);
        }

#if UNITY_EDITOR
        public void EditorSetup(GameObject[] objs) { showOnVisit = objs; }
#endif
    }
}
