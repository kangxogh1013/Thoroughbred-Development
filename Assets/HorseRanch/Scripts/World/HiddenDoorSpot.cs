using UnityEngine;

namespace HorseRanch
{
    /// <summary>지하 도박장 벽의 숨겨진 문: 지하 도박에서 일정 금액을 따거나 잃으면 나타나고, 그 전엔 그냥 벽</summary>
    public class HiddenDoorSpot : MonoBehaviour
    {
        [SerializeField] private GameObject doorSprite;
        [SerializeField] private GameObject doorInteract;

        public void Show(bool open)
        {
            if (doorSprite != null && doorSprite.activeSelf != open) doorSprite.SetActive(open);
            if (doorInteract != null && doorInteract.activeSelf != open) doorInteract.SetActive(open);
        }

#if UNITY_EDITOR
        public void EditorSetup(GameObject sprite, GameObject interact) { doorSprite = sprite; doorInteract = interact; }
#endif
    }
}
