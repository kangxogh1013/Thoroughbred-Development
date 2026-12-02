using UnityEngine;

namespace HorseRanch
{
    /// <summary>화가 집 책상: 찾기 전엔 제자리, 밀고 나면 한 칸 위로 밀려나고 그 자리에 지하 계단이 드러난다</summary>
    public class BlackMarketHatch : MonoBehaviour
    {
        [SerializeField] private Transform desk;
        [SerializeField] private SpriteRenderer stairs;
        [Tooltip("밀린 책상 위치 (원래 위치에서)")]
        [SerializeField] private Vector3 pushedOffset = new Vector3(0f, 1f, 0f);

        private Vector3 home;
        private bool homeSet;

        public void Sync(bool found)
        {
            if (!homeSet) { home = desk.localPosition; homeSet = true; }
            desk.localPosition = found ? home + pushedOffset : home;
            stairs.enabled = found;
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform d, SpriteRenderer s) { desk = d; stairs = s; }
#endif
    }
}
