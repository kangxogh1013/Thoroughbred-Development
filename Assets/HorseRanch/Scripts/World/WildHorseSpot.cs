using UnityEngine;

namespace HorseRanch
{
    /// <summary>야생마 초원의 야생마: 있는 날만 보이고, 풀을 뜯다가 가끔 몸을 돌린다</summary>
    public class WildHorseSpot : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer horse;
        [SerializeField] private Sprite[] frames;
        [Tooltip("방향을 바꾸는 간격 (초)")]
        [SerializeField] private Vector2 turnEvery = new Vector2(3f, 7f);

        private float timer;

        public void Show(bool on, Color coat)
        {
            horse.enabled = on;
            horse.color = coat;
        }

        private void Update()
        {
            if (!horse.enabled) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Random.Range(turnEvery.x, turnEvery.y);
            horse.flipX = !horse.flipX;
            if (frames != null && frames.Length > 1) horse.sprite = frames[Random.Range(0, frames.Length)];
        }

#if UNITY_EDITOR
        public void EditorSetup(SpriteRenderer h, Sprite[] f) { horse = h; frames = f; }
#endif
    }
}
