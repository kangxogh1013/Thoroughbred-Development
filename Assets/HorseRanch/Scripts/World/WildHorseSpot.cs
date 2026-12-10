using UnityEngine;

namespace HorseRanch
{
    /// <summary>야생마 초원의 야생마: 있는 날만 보이고 그 자리를 막는다 (없는 날엔 지나갈 수 있음). 풀을 뜯다가 가끔 몸을 돌린다</summary>
    public class WildHorseSpot : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer horse;
        [SerializeField] private Sprite[] frames;
        [Tooltip("방향을 바꾸는 간격 (초)")]
        [SerializeField] private Vector2 turnEvery = new Vector2(3f, 7f);
        [Tooltip("말이 있을 때만 막히는 칸")]
        [SerializeField] private WorldMap map;
        [SerializeField] private Vector2Int[] cells;

        private float timer;

        public void Show(bool on, Color coat)
        {
            horse.enabled = on;
            horse.color = coat;
            if (map != null && cells != null)
                for (int i = 0; i < cells.Length; i++) map.SetDynamicBlock(cells[i], on);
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
        public void EditorSetup(SpriteRenderer h, Sprite[] f, WorldMap m, Vector2Int[] c) { horse = h; frames = f; map = m; cells = c; }
#endif
    }
}
