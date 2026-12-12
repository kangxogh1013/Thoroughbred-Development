using UnityEngine;

namespace HorseRanch
{
    public enum InteractKind
    {
        Talk,        // 대사만
        Door,        // 다른 구역으로 이동 (밟으면 작동)
        Sleep,       // 집: 잠자기 → 다음 날
        Stable,      // 마구간지기: 말 관리
        Training,    // 트레이너: 훈련
        Shop,        // 상점 주인
        Breed,       // 교배소
        BetCounter,  // 마권 판매소
        Exchange,    // 교환소
        Bulletin,    // 게시판 / 전광판
        Entry,       // 경기장 출전 접수
        RaceStaff,   // 경기장 진행요원: 경주 관람
        HallStaff,   // 도박장 진행요원: 경기장 안내
        Tipster,     // 정보통 (유료 예상)
        Fountain,    // 분수: 동전 던지기 (하루 행운)
        GambleMaster,// 숨은 도박 고수 (3번 중 1번 정답)
        Search,      // 책장·볏짚·연못 살펴보기 (param = SecretId, -1이면 아무것도 없음)
        TrashBin,    // 쓰레기통: 연타로 뒤지기 / 쓰레기 버리기 (param = 쓰레기통 번호)
        Bench,       // 벤치: 앉아서 쉬기 (주민들 수다가 들림)
        Market,      // 시장 상인: 음식 창
        Bank,        // 광장 은행원: 아버지의 빚 확인 · 미리 갚기
        Grave,       // 언덕 위 아버지의 묘 (엔딩 장소)
        Thicket,     // 북쪽 큰길 끝 가시덤불: 그랑프리 우승 후 깊은 숲으로 (WarpCell)
        Thunder,     // 깊은 숲의 천둥: 목장으로 데려오기
        StallHorse,  // 마구간 칸의 내 말: 쓰다듬기 · 이름 바꾸기 · 타고 나가기 (param = 칸 번호)
        RequestBoard,// 광장 의뢰 게시판: 주민 의뢰 수락 · 보고
        Records,     // 경기장 기록실 (트로피 진열장)
        SlotMachine, // 도박장 슬롯머신
        Merchant,    // 서쪽 길 끝 떠돌이 말 상인 (오는 날만)
        Fishing,     // 동쪽 길 끝 강가 낚시터
        WildHorse,   // 남쪽 야생마 초원의 야생마
        Thief,       // 마을의 수상한 사람 (도둑)
        BlackDesk,   // 화가 집 책상 (밀면 암시장 계단)
        BlackShop,   // 암시장 가게 (param 0 불법약, 1 혈청)
        Gamble,      // 지하 도박 (param 0 주사위 홀짝, 1 하이로우, 2 룰렛, 3 블랙잭, 4 야바위, 5 달팽이 경주, 6 복권 긁기)
        MasterThief, // 전설의 괴도 (비밀 기술)
        TavernPatron,// 주점 손님: 공짜 경주 힌트 (param = 손님 번호)
        TavernBar,   // 주점 주인: 메뉴를 사면 강한 경주 힌트
        JailGate,    // 마을 서쪽 끝 감옥 정문 (밖에선 못 들어감)
        JailBars,    // 감방 창살 · 간수: 보석금 · 작업 · 탈옥
        JailBed,     // 감방 침대: 자고 다음 날
        TavernTable, // 주점 테이블: 메뉴를 시키면 손님들이 경주 힌트
        BreedStall,  // 교배소 교배실: 타고 온 말 넣기 / 꺼내기
        BreedNursery,// 교배소 육아방: 망아지 상태
        TrainAssist, // 훈련장 허들: 훈련 중인 말과 같이 훈련
        PastureHay,  // 방목장 건초 더미: 모든 말 먹이 주기
        HomeDesk,    // 집 책상: 메모 · 집 꾸미기
        FurnitureShop,// 가구점 주인: 가구 사기 (param = 진열 가구 번호, -1 = 주인)
        Lake,        // 북쪽 연못: 물수제비 · 말 씻기기 · 살펴보기
        FishShop,    // 강가 낚시점 주인: 낚싯대 · 미끼
    }

    /// <summary>
    /// 플레이어가 바라보고 E를 누르면 반응하는 대상. NPC에 붙으면 NPC 위치로, 오브젝트면 cells에 등록된다.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [SerializeField] private InteractKind kind = InteractKind.Talk;
        [SerializeField] private string displayName = "주민";
        [Tooltip("대화 대사 (여러 개면 무작위 1개)")]
        [SerializeField] [TextArea] private string[] lines;
        [Header("고정 오브젝트일 때 차지하는 전역 타일")]
        [SerializeField] private Vector2Int[] cells;
        [Header("문 (Door)")]
        [SerializeField] private bool triggerOnStep;
        [SerializeField] private Vector2Int warpCell;
        [SerializeField] private Vector2Int warpFacing = new Vector2Int(0, -1);
        [Header("기타")]
        [Tooltip("종류별 번호 (Search = SecretId, TrashBin = 쓰레기통 번호, -1 = 없음)")]
        [SerializeField] private int param = -1;
        [SerializeField] private WorldMap map;

        public InteractKind Kind { get { return kind; } }
        public string DisplayName { get { return displayName; } }
        public string[] Lines { get { return lines; } }
        public bool TriggerOnStep { get { return triggerOnStep; } }
        public Vector2Int WarpCell { get { return warpCell; } }
        public Vector2Int WarpFacing { get { return warpFacing; } }
        public int Param { get { return param; } }
        /// <summary>고정 오브젝트의 첫 칸 (벤치 앉는 자리 등)</summary>
        public Vector2Int FirstCell { get { return cells != null && cells.Length > 0 ? cells[0] : Vector2Int.zero; } }

        public string RandomLine()
        {
            if (lines == null || lines.Length == 0) return "...";
            return lines[Random.Range(0, lines.Length)];
        }

        private void OnEnable()
        {
            if (map == null || cells == null) return;
            for (int i = 0; i < cells.Length; i++) map.Register(this, cells[i]);
        }

        private void OnDisable()
        {
            if (map == null || cells == null) return;
            for (int i = 0; i < cells.Length; i++) map.Unregister(this, cells[i]);
        }

#if UNITY_EDITOR
        public void EditorSetup(WorldMap m, InteractKind k, string name, string[] talk, Vector2Int[] occupied, bool onStep, Vector2Int warp, Vector2Int face)
        {
            map = m; kind = k; displayName = name; lines = talk; cells = occupied; triggerOnStep = onStep; warpCell = warp; warpFacing = face;
        }

        public void EditorSetParam(int p) { param = p; }
#endif

        private void OnDrawGizmos()
        {
            if (cells == null) return;
            Gizmos.color = triggerOnStep ? Color.cyan : Color.green;
            for (int i = 0; i < cells.Length; i++)
                Gizmos.DrawWireCube(new Vector3(cells[i].x + 0.5f, cells[i].y + 0.5f, 0f), new Vector3(0.8f, 0.8f, 0f));
        }
    }
}
