using System.Collections.Generic;
using UnityEngine;

// 연호: 메인 빌런 — 원작 FNAF3 스프링트랩식 (구현노트 §15.23~24, 유저 결정 2026-11-26)
//
// [지도] 방 번호 = CCTV 방 번호(roomFeeds 인덱스) = CAM 번호 - 1 (12-02 새 맵 — 구현노트 §15.40):
//   0 세로복도(CAM1) / 1 창고(CAM2) / 2 가로복도(CAM3) / 3 화장실(CAM4) / 4 공부방1(CAM5) / 5 공부방2(CAM6) / 6 윗복도(CAM7) / 7 로비(CAM8)
//   rooms[번호] = 그 방에 서 있을 자리 + 붙은 방들 (유저 맵 그림 + 창고 뒷문). 붙은 관계는 한쪽만 적어도 양쪽으로 침.
//   창문까지 거리는 시작할 때 계산 (세로복도 1 / 가로복도·창고 2 / 공부방1·2·화장실 3 / 윗복도 4 / 로비 5칸). 출발 = 로비.
//   서 있을 자리가 빈 방은 지도에서 빠짐 (연호가 못 감, 경고 로그).
//   씬 값이 옛 지도면: Inspector ⋮ → "새 맵(12-02)으로 지도 채우기" (서 있을 자리는 같은 이름 방에서 그대로 가져옴)
// [이동 = 엔진A] 매초 카운터 > (10-AI) - 흉포 + 랜덤(1~15) - 멈춘 횟수 → 행동 굴림 (멈춤 / 후퇴 / 전진)
//   전진 = 창문에 더 가까운 옆방 (세로복도에서 전진 = 창문앞)
//   후퇴 = 더 먼 옆방 중 랜덤 (없으면 같은 거리 옆방, 그것도 없으면 멈춤으로 침 — 막다른 방)
// [일반 종 = 유인 (원작 오디오)] 지금 보는 CCTV 방에 종 → 연호가 그 방의 옆방에 있으면 종소리 뒤 그 방으로 걸어옴.
//   같은 방 / 안 붙은 방 = 헛방. 잘못 치면 창문 쪽으로 끌어옴. 무시 1/7은 어디서나 (비상 종이 100%라서 — 유저).
//   창문앞·빼꼼: 세로복도에 쳐야 세로복도로 돌아옴. 관리실 안 = 헛방(이미 늦음).
//   쿨·배터리·횟수(AudioSystem)는 헛방이어도 소모 (지금까지와 같음).
// [비상 종] 돌아다니는 중이든 창문앞이든 100% 스폰 전으로. 빼꼼부터는 헛방 (유저: A안 + 어디서든).
// [창문 쪽 3단계 — 원작의 창문 / 문간 / 사무실 안]
//   창문앞: 도착 순간 임시 숨소리. CCTV엔 안 보이고 창문 너머로만 보임. 화면 전환 상관없음(내려서 확인해도 안전).
//           windowFrontTime(밤별 windowFrontTimeByNight) 지나면 빼꼼.
//   빼꼼:   가만히 있으면 안 죽음. CCTV·패널을 올리면 doorEntryTime 안에 세로복도 종이 먹혀야 함 → 못 하면 관리실 안.
//           내리면 카운트 초기화. 시야 상실(환기 흐려짐 / 다른 귀신 잔상) = 즉사.
//   관리실 안: 안 보임. CCTV 내림·패널 닫음(강제 포함) 순간 즉사. 시야 상실도 즉사.
// [연속 즉사] 다른 귀신 잔상(점프스케어) 중이면 그 잔상이 끝난 뒤 연호 점프스케어 (유저: "연속으로 당하기")
// [창고] CAM02는 화면 X → 소리(YeonhoSounds): 들어갈 때 우당탕 / 안에 있을 때 CAM02 보면 부스럭 / 나갈 땐 조용.
// [2일차 맛보기] tasteHour부터 등장 → 창문앞·빼꼼에서 종으로 끌어내거나 비상 종을 쓰면 그날 퇴장.
public class Yeonho : MonoBehaviour
{
    [System.Serializable]
    public class Room
    {
        public string name;              // 표시용
        [Tooltip("연호가 서 있을 자리 (그 방 CCTV에 보이게). 비면 이 방은 못 감")]
        public Transform standPoint;
        [Tooltip("붙은 방 번호 (한쪽만 적어도 양쪽으로 침)")]
        public int[] neighbors;
        [Tooltip("이 방에서의 자세 = 연호 모델 애니메이터 상태 이름 (12-09 유저 B안 — 방마다 다르게). 비우면 Default Pose")]
        public string pose;
    }

    [Header("지도 (방 번호 = CCTV 방 번호 = roomFeeds 인덱스 = CAM 번호 - 1)")]
    [Tooltip("0 세로복도 / 1 창고 / 2 가로복도 / 3 화장실 / 4 공부방1 / 5 공부방2 / 6 윗복도 / 7 로비")]
    public Room[] rooms = NewMapRooms();
    [Tooltip("등장하는 방 (거점) — 로비(7). 12-02 새 맵: 연호만 로비 출발")]
    public int spawnRoom = 7;
    [Tooltip("창문앞과 붙은 방 — 세로복도(0). 창문앞·빼꼼에선 이 방에 친 종만 먹힘")]
    public int windowRoom = 0;

    // 새 맵 (12-02 유저 그림 — 구현노트 §15.40). 서 있을 자리는 씬에서 연결
    static Room[] NewMapRooms() => new[] {
        new Room { name = "세로복도", neighbors = new[] { 1, 2 } },        // + 창문앞 (windowRoom이라 자동)
        new Room { name = "창고",     neighbors = new[] { 0, 2 } },        // 문 2개: 세로복도 뒷문 + 가로복도
        new Room { name = "가로복도", neighbors = new[] { 0, 1, 3, 4, 5 } },
        new Room { name = "화장실",   neighbors = new[] { 2 } },           // 가로복도 끝 막다른 방
        new Room { name = "공부방1",  neighbors = new[] { 2, 6 } },        // 문 2개: 가로복도 + 윗복도
        new Room { name = "공부방2",  neighbors = new[] { 2, 6 } },
        new Room { name = "윗복도",   neighbors = new[] { 4, 5, 7 } },     // 오른쪽 끝 = 건물 입구
        new Room { name = "로비",     neighbors = new[] { 6 } },           // 윗복도에만
    };

    [Header("대치 위치")]
    public Transform windowFrontPos;
    public Transform peekPos;

    [Header("등장")]
    public GameObject model;

    [Header("자세 (12-09 — 애니메이터 상태 이름, 방별 자세는 지도의 각 방 Pose 칸)")]
    [Tooltip("연호 Animator (비우면 자동 — 이 오브젝트(yeono)나 그 밑 모델에서 찾음)")]
    public Animator animator;
    [Tooltip("방 Pose 칸이 빈 곳의 자세")]
    public string defaultPose = "Stand";
    [Tooltip("창문앞 자세 (방전 암전 때 창문앞도 이 자세). 비우면 Default Pose")]
    public string windowFrontPose = "";
    [Tooltip("빼꼼 자세. 비우면 Default Pose")]
    public string peekPose = "";
    private readonly HashSet<string> warnedPoses = new HashSet<string>();
    public float spawnDelayMin = 10f;
    public float spawnDelayMax = 25f;

    [Header("엔진A — 밤별 AI (인덱스 = 밤 숫자, [0]은 안 쓰는 칸)")]
    [Tooltip("기획서 §8: 1일 0(비활성) / 2일 2(맛보기) / 3일 5 / 4일 9 / 5일 16")]
    public int[] aiByNight = { 0, 0, 2, 5, 9, 16 };
    [Tooltip("테스트용: 0 이상이면 밤 상관없이 이 AI 사용. -1 = 끔(평소)")]
    public int testAiOverride = -1;

    [Header("시간대 (구현노트 §15.31 — 몇 시부터 나오고, 밤이 깊을수록 세짐)")]
    [Tooltip("밤별 시작 시각 (인덱스 = 밤, 값 = 시, 12시 = 0). 그 시 전엔 쉼. 3일차 4시~ (기획서 4~5시 연호 정식, 유저 A). 2일차 맛보기는 tasteHour")]
    public int[] startHourByNight = { 0, 0, 0, 4, 0, 0 };
    [Tooltip("시간대별 AI 가산 (인덱스 = 시, 12시 = 0 ~ 6시). 원작 FNAF1처럼 밤이 깊을수록 +")]
    public int[] aiAddByHour = { 0, 0, 0, 0, 1, 1, 1 };
    // 지금 AI = 밤별 AI + 시간대 가산 (시작 시각 전 = 0). 테스트 Override는 시간 상관없이 그 값
    public int AI
    {
        get
        {
            if (testAiOverride >= 0) return testAiOverride;
            int baseAi = GameManager.ByNight(aiByNight);
            if (baseAi <= 0 || !GameManager.HasStarted(startHourByNight)) return 0;
            return baseAi + GameManager.ByHour(aiAddByHour);
        }
    }
    [Tooltip("엔진A가 한 번 도는 간격(초). 원작 1초 — 클수록 연호가 느리게 옴 (유저 11-27: 템포가 빨라서 1.25, 약 20% 느림)")]
    public float engineTick = 1.25f;

    [Header("2일차 맛보기 (기획서: 4~5시 확정 1회 → 창문 접근 → 종 첫 학습)")]
    public int tasteNight = 2;       // 이 밤엔
    public int tasteHour = 4;        // 이 시부터 등장 대기 시작, 창문에서 한 번 밀려나면 오늘 밤 퇴장

    [Header("행동 굴림 가중치")]
    public int weightForward = 60;
    public int weightRetreat = 15;
    public int weightStay = 25;

    [Header("창문앞 머무르는 시간 (지나면 빼꼼)")]
    [Tooltip("밤별 창문앞 시간(초) — 인덱스 = 밤 숫자([0]은 안 쓰는 칸). 0이면 아래 Window Front Time\n" +
             "12-24 유저: 3일 10 / 4일 9 / 5일 7.6 (예전 14.6초는 길어서 빼꼼까지 간 적이 없었음). 2일차 맛보기는 아래 값")]
    public float[] windowFrontTimeByNight = { 0f, 0f, 0f, 10f, 9f, 7.6f };
    [Tooltip("밤별 값이 0인 밤(1·2일차 맛보기)의 창문앞 시간")]
    public float windowFrontTime = 6f;
    float WindowFrontTime { get { float v = GameManager.ByNight(windowFrontTimeByNight); return v > 0f ? v : windowFrontTime; } }

    [Header("빼꼼 (문간)")]
    [Tooltip("빼꼼일 때 CCTV·패널을 올리면 이 시간 안에 세로복도 종이 먹혀야 함 — 못 하면 관리실 안으로. 내리면 초기화")]
    public float doorEntryTime = 2.5f;

    [Header("종 (유인)")]
    public float bellCooldown = 5.4f;
    public float bellDrain = 8f;
    [Tooltip("무시 확률 1/N (원작 1/7) — 어디서나 (비상 종이 100%라서)")]
    public int ignoreChance = 7;

    [Header("종 반응 (종소리 + 랜덤 텀 뒤 이동)")]
    public float bellSoundDuration = 1.0f;   // 종소리 재생 시간 (나중에 실제 사운드 길이)
    public float bellReactMin = 0.2f;        // 추가 랜덤 텀 (최소)
    public float bellReactMax = 0.6f;        // (최대)

    [Header("종에 끌려온 뒤 쉼 (11-30 유저 — 너무 빡세서, 밤이 지날수록 짧게)")]
    [Tooltip("밤별 쉬는 시간(초) — 끌려온 뒤 이만큼 엔진이 안 돎. 인덱스 = 밤, [0]은 안 쓰는 칸")]
    public float[] lureRestByNight = { 0f, 0f, 25f, 20f, 14f, 8f };

    [Header("참조")]
    public MonitorDisplay monitor;
    public ScreenTransitionDetector transitionDetector;
    public JumpscareOverlay jumpscare;

    [Header("3D 점프스케어 (12-09 — 즉사 상황별 3개, 끝은 하얗게 → 스태틱 → GAME OVER)")]
    [Tooltip("관리실 안에서 CCTV·패널을 내렸을 때 / 관리실 안인데 시야 상실 — 갑툭튀 (Ghost Id = Yeonho_Inside). 비우면 이름으로 자동")]
    public JumpscareActor insideJumpscare;
    [Tooltip("빼꼼(문간)인데 시야 상실(환기 흐려짐·다른 귀신 잔상) — 덮치기 (Ghost Id = Yeonho_Peek). 비우면 자동")]
    public JumpscareActor peekJumpscare;
    [Tooltip("배터리 방전 암전 끝 — 검은 배경에 연호만 갑툭튀, 프레디 1식 (Ghost Id = Yeonho_Window). 검은 배경은 코드가 켬. 비우면 자동")]
    public JumpscareActor blackoutJumpscare;
    [Tooltip("방전 즉사를 영상으로 (12-11 유저 A안 — 녹화해 둔 갑툭튀 영상을 화면 가득 한 번 → 하얗게 → 스태틱 → GAME OVER)\n" +
             "넣으면 위 3D(Yeonho_Window) 대신 이 영상. 비우면 3D 갑툭튀")]
    public UnityEngine.Video.VideoClip blackoutJumpscareVideo;
    [Tooltip("방전 영상 뒤 스태틱 영상 — 비우면 Yeonho_Window의 Static Video, 그것도 없으면 코드 스태틱")]
    public UnityEngine.Video.VideoClip blackoutStaticVideo;
    public AudioSystem audioSystem;
    public YeonhoAggression aggression;   // 흉포 토글 (비어 있으면 자동으로 찾고, 없으면 붙임)
    public YeonhoSounds sounds;           // 임시 소리 (비어 있으면 자동으로 찾고, 없으면 붙임)

    [Header("창문앞 복도 조명 (연호가 창문 쪽이면 깜빡)")]
    [Tooltip("직접 만든 복도 조명(Light)을 여기에 끌어다 놓기. 비우면 임시 조명을 자동으로 만듦")]
    public Light[] corridorLights;
    private WindowCorridorLight windowLight;   // 깜빡임 담당 (자동 생성 — 위 칸의 조명을 받아서 씀)

    [Header("상태 (확인용)")]
    public string status = "";
    // (옛 고정 루트 nodes/nodeRoomIndex는 12-02에 지움 — 옛 방 번호라 새 맵에선 엉뚱한 자리를 채우게 됨)

    // 상태
    private enum State { Spawning, Moving, WindowFront, Peeking, Inside }
    private State state = State.Spawning;

    // 지도 (Start에서 만듦)
    private List<int>[] adj;          // 붙은 방 (양쪽, 자리 있는 방끼리만)
    private int[] dist;               // 창문까지 칸 수 (못 가는 방 = -1)
    private bool mapOk = false;
    private int currentRoom = -1;     // 지금 있는 방 (Moving일 때만, 창문 쪽이면 -1)
    private static readonly List<int> pickBuffer = new List<int>();

    private float spawnTimer = 0f;
    private float spawnWait = 0f;

    // 엔진A
    private float moveCounter = 0f;
    private int totalTurns = 0;
    private float secondTimer = 0f;

    private float confrontTimer = 0f;   // 창문앞 머문 시간
    private float entryTimer = 0f;      // 빼꼼: 올리고 있는 시간

    private float bellCooldownTimer = 0f;

    // 유인 예약 (종소리 + 텀 뒤 이동)
    private bool lurePending = false;
    private float lureRestLeft = 0f;          // 종에 끌려온 뒤 남은 쉬는 시간
    private float lureTimer = 0f;
    private int lureTarget = -1;
    private bool lureFromWindow = false;
    private bool lureToSpawn = false;         // 비상 종 반응 중 (끝나면 스폰 전으로)

    // 즉사 예약 (다른 귀신 잔상이 끝난 뒤 이어서)
    private bool killPending = false;
    private string killReason = "";
    private bool lastJumpscarePlaying = false;

    // 창문 쪽에 있음 (창문앞·빼꼼·종에 반응해 떠나는 중) → 복도 조명 깜빡 + 실루엣 (구현노트 §15.25)
    private bool atWindowSide = false;
    private Silhouette silhouette;           // 모델에 자동으로 붙임

    // 2일차 맛보기
    private bool IsTasteNight => GameManager.Night == tasteNight;
    private bool tasteDone = false;          // 오늘 밤 맛보기 끝 (더 안 나옴)

    private int StorageRoom => (monitor != null) ? monitor.storageRoomIndex : 1;
    private bool PlayerIsUp => transitionDetector != null && transitionDetector.PlayerIsUp;

    void Start()
    {
#if UNITY_EDITOR
        WarnRootMoveCurves();
#endif
        spawnWait = Random.Range(spawnDelayMin, spawnDelayMax);
        if (model != null) model.SetActive(false);
        if (monitor == null) monitor = FindAnyObjectByType<MonitorDisplay>();
        if (transitionDetector == null) transitionDetector = FindAnyObjectByType<ScreenTransitionDetector>();
        if (jumpscare == null) jumpscare = FindAnyObjectByType<JumpscareOverlay>();
        if (insideJumpscare == null) insideJumpscare = FindJumpscareActor("Yeonho_Inside");
        if (peekJumpscare == null) peekJumpscare = FindJumpscareActor("Yeonho_Peek");
        if (blackoutJumpscare == null) blackoutJumpscare = FindJumpscareActor("Yeonho_Window");
        if (audioSystem == null) audioSystem = FindAnyObjectByType<AudioSystem>();
        if (aggression == null) aggression = FindAnyObjectByType<YeonhoAggression>();
        if (aggression == null) aggression = gameObject.AddComponent<YeonhoAggression>();   // 씬에 없으면 기본값으로 붙임
        if (sounds == null) sounds = GetComponent<YeonhoSounds>();
        if (sounds == null) sounds = gameObject.AddComponent<YeonhoSounds>();             // 씬에 없으면 임시 소리로 붙임
        windowLight = WindowCorridorLight.GetOrCreate(windowFrontPos);   // 깜빡임 담당 (씬에 없으면 자동 생성)
        windowLight.UseLights(corridorLights);                            // 직접 만든 조명이 있으면 그걸로 (없으면 임시 조명)
        if (model != null)
        {
            silhouette = model.GetComponent<Silhouette>();
            if (silhouette == null) silhouette = model.AddComponent<Silhouette>();          // 창문 쪽에선 검은 모양만
        }

        BuildMap();

        if (transitionDetector != null)
        {
            transitionDetector.OnLowered += HandleLowered;
            transitionDetector.OnVisionLost += HandleVisionLost;
        }
        else
        {
            Debug.LogWarning("연호: ScreenTransitionDetector가 없음 — 빼꼼·관리실 안 판정이 안 됨");
        }

        SetStatus("등장 대기");
    }

    void OnDestroy()
    {
        if (transitionDetector != null)
        {
            transitionDetector.OnLowered -= HandleLowered;
            transitionDetector.OnVisionLost -= HandleVisionLost;
        }
    }

    // 꺼질 때(방전 암전) 정리 — 창고 부스럭이 계속 나거나 복도 조명이 계속 깜빡이지 않게
    void OnDisable()
    {
        if (sounds != null) sounds.StopAll();
        SetWindowPresence(false);
    }

    // 다시 켜질 때(창고런 멈춤에서 돌아옴) — 창문 쪽에 있었으면 깜빡임·실루엣 다시 (OnDisable이 꺼뒀음)
    //   게임 시작 때도 불리지만 그땐 등장 전이라 아무 일 없음
    void OnEnable()
    {
        bool windowSide = state == State.WindowFront || state == State.Peeking || (lurePending && lureFromWindow);
        if (windowSide) SetWindowPresence(true);
    }

    void Update()
    {
        if (AI <= 0) return;      // AI 0 = 비활성 (오늘 밤 안 나옴)
        if (!mapOk) return;       // 지도 설정 오류 (Start에서 에러 로그)

        // 6시 생존 / 다른 귀신으로 게임오버 → 연호도 멈춤
        if (GameManager.Instance != null && (GameManager.Instance.isNightOver || GameManager.Instance.isGameOver))
        {
            if (sounds != null) sounds.SetStorageListening(false);
            if (GameManager.Instance.isNightOver) SetWindowPresence(false);   // 6시 — 창문 깜빡임 멈춤
            return;
        }

        if (bellCooldownTimer > 0f) bellCooldownTimer -= Time.deltaTime;

        WatchJumpscare();         // 다른 귀신 잔상 시작 = 시야 상실
        if (killPending)          // 즉사 확정 — 잔상 끝나길 기다렸다 덮침
        {
            TryFinishKill();
            return;
        }

        // 종 유인 예약 처리 (종소리 + 텀 뒤 이동)
        if (lurePending)
        {
            lureTimer -= Time.deltaTime;
            if (lureTimer <= 0f) DoLure();
        }

        switch (state)
        {
            case State.Spawning:    UpdateSpawning();    break;
            case State.Moving:      UpdateMoving();      break;
            case State.WindowFront: UpdateWindowFront(); break;
            case State.Peeking:     UpdatePeeking();     break;
            // Inside: 기다림 — 내림/시야 상실 신호가 오면 즉사
        }

        UpdateStorageListening();
    }

    // ================= 지도 =================

    void BuildMap()
    {
        int n = (rooms != null) ? rooms.Length : 0;

        // 지도 방 수와 CCTV 방 수가 다르면 = 옛 지도 그대로 (12-02 맵 확장 뒤 안 바꿈) → 종 유인이 엉뚱한 방으로 감
        if (monitor != null && monitor.roomFeeds != null && monitor.roomFeeds.Length != n)
            Debug.LogError($"연호 지도 오류: 지도 방 {n}개 ≠ CCTV 방 {monitor.roomFeeds.Length}개 — " +
                           "Yeonho Inspector ⋮ → \"새 맵(12-02)으로 지도 채우기\" 누르고 씬 저장");

        // 붙은 관계 (양쪽으로) — 자리가 있는 방끼리만
        adj = new List<int>[n];
        for (int i = 0; i < n; i++) adj[i] = new List<int>();
        for (int i = 0; i < n; i++)
        {
            if (!HasPoint(i) || rooms[i].neighbors == null) continue;
            foreach (int j in rooms[i].neighbors)
            {
                if (j < 0 || j >= n || j == i || !HasPoint(j)) continue;
                if (!adj[i].Contains(j)) adj[i].Add(j);
                if (!adj[j].Contains(i)) adj[j].Add(i);
            }
        }

        // 창문까지 거리 (세로복도 = 1칸부터 퍼져 나감)
        dist = new int[n];
        for (int i = 0; i < n; i++) dist[i] = -1;
        if (!HasPoint(windowRoom))
        {
            Debug.LogError($"연호 지도 오류: 창문과 붙은 방(windowRoom {windowRoom})에 서 있을 자리가 없음 — 연호가 안 움직임");
            mapOk = false;
            return;
        }
        var queue = new Queue<int>();
        dist[windowRoom] = 1;
        queue.Enqueue(windowRoom);
        while (queue.Count > 0)
        {
            int c = queue.Dequeue();
            foreach (int nb in adj[c])
            {
                if (dist[nb] >= 0) continue;
                dist[nb] = dist[c] + 1;
                queue.Enqueue(nb);
            }
        }

        // 등장 방이 못 가는 방이면 → 창문에서 제일 먼 방으로 대신
        if (!Reachable(spawnRoom))
        {
            int far = windowRoom;
            for (int i = 0; i < n; i++) if (Reachable(i) && dist[i] > dist[far]) far = i;
            Debug.LogWarning($"연호: 등장 방({RoomName(spawnRoom)})에 자리가 없어서 {RoomName(far)}에서 등장");
            spawnRoom = far;
        }
        mapOk = true;

        // 지도 요약 (한 번만)
        var parts = new List<string>();
        for (int i = 0; i < n; i++)
            parts.Add(Reachable(i) ? $"{RoomName(i)} {dist[i]}칸" : $"{RoomName(i)} (자리 없음 — 못 감)");
        Debug.Log("연호 지도: " + string.Join(" / ", parts));
    }

    bool HasPoint(int r) => rooms != null && r >= 0 && r < rooms.Length && rooms[r] != null && rooms[r].standPoint != null;
    bool Reachable(int r) => dist != null && r >= 0 && r < dist.Length && dist[r] > 0;
    bool IsNeighbor(int a, int b) => adj != null && a >= 0 && a < adj.Length && adj[a].Contains(b);
    string RoomName(int r) => (rooms != null && r >= 0 && r < rooms.Length && rooms[r] != null) ? rooms[r].name : $"방{r}";

    // 지금 방의 옆방 중 조건(창문까지 칸 수)에 맞는 방 하나를 랜덤으로 (없으면 -1)
    int PickNeighbor(System.Func<int, bool> distCondition)
    {
        pickBuffer.Clear();
        if (!IsValidRoom(currentRoom)) return -1;
        foreach (int nb in adj[currentRoom])
            if (Reachable(nb) && distCondition(dist[nb])) pickBuffer.Add(nb);
        return pickBuffer.Count > 0 ? pickBuffer[Random.Range(0, pickBuffer.Count)] : -1;
    }

    bool IsValidRoom(int r) => adj != null && r >= 0 && r < adj.Length && Reachable(r);

    // ================= 새 맵 적용 (12-02 — 에디터에서 한 번) =================
    // Inspector ⋮ → "새 맵(12-02)으로 지도 채우기": 방 8개·옆방·출발(로비)·창문 쪽(세로복도)을 새 맵으로
    //   서 있을 자리 = 지금 지도에서 이름이 같은 방의 자리를 그대로 가져옴 (번호만 바뀌니까)
    //   없으면 Main_MovePoint 아래에서 이름으로 찾음 (윗복도 = 이름에 "Upper")
    //   Ctrl+Z로 되돌릴 수 있음. 누른 뒤 씬 저장(Ctrl+S)
    [ContextMenu("새 맵(12-02)으로 지도 채우기")]
    void ApplyNewMap()
    {
        if (Application.isPlaying) { Debug.LogWarning("연호: 플레이 중이 아닐 때 눌러야 씬에 저장됨"); return; }

        var fresh = NewMapRooms();
        var missing = new List<string>();
        foreach (var r in fresh)
        {
            if (rooms != null)
                foreach (var old in rooms)
                    if (old != null && old.name == r.name && old.standPoint != null) { r.standPoint = old.standPoint; break; }
            if (r.standPoint == null) r.standPoint = FindStandPoint(r.name);
            if (r.standPoint == null) missing.Add(r.name);
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "연호 새 맵 지도");
#endif
        rooms = fresh;
        spawnRoom = 7;    // 로비
        windowRoom = 0;   // 세로복도
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif

        var lines = new List<string>();
        for (int i = 0; i < rooms.Length; i++)
            lines.Add($"[{i}] CAM{i + 1} {rooms[i].name} = {(rooms[i].standPoint != null ? rooms[i].standPoint.name : "★ 자리 없음")}");
        Debug.Log("연호 새 맵 지도 채움 (씬 저장 잊지 말기):\n" + string.Join("\n", lines));
        if (missing.Count > 0)
            Debug.LogWarning("연호: 서 있을 자리를 못 찾은 방 — " + string.Join(", ", missing) + " → Inspector Rooms에서 직접 넣어줘");
    }

    // 이름으로 서 있을 자리 찾기 (지금 지도에 없던 방 — 주로 윗복도)
    Transform FindStandPoint(string roomName)
    {
        string key = roomName switch
        {
            "세로복도" => "quridoor_d", "창고" => "storage", "가로복도" => "quridoor_m", "화장실" => "bathroom",
            "공부방1" => "r1_", "공부방2" => "r2_", "윗복도" => "upper", "로비" => "lobby", _ => null
        };
        if (key == null) return null;

        // 찾을 곳 = 다른 방 자리들의 부모 (Main_MovePoint), 없으면 이름으로
        Transform parent = null;
        if (rooms != null)
            foreach (var r in rooms)
                if (r != null && r.standPoint != null && r.standPoint.parent != null) { parent = r.standPoint.parent; break; }
        if (parent == null) { var go = GameObject.Find("Main_MovePoint"); if (go != null) parent = go.transform; }
        if (parent == null) return null;

        foreach (Transform c in parent)
            if (c.name.ToLowerInvariant().Contains(key)) return c;
        return null;
    }

    // ================= 등장 =================

    void UpdateSpawning()
    {
        // 2일차 맛보기: 정해진 시 전엔 안 나오고, 한 번 끝났으면 다시 안 나옴
        if (IsTasteNight && (tasteDone || GameManager.Hour < tasteHour)) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnWait)
        {
            state = State.Moving;
            moveCounter = 0f;
            totalTurns = 0;
            secondTimer = 0f;
            if (model != null) model.SetActive(true);
            MoveToRoom(spawnRoom, "등장");
            Debug.Log($"★ 연호 등장 ({RoomName(spawnRoom)})");
        }
    }

    // ================= 이동 (엔진A) =================

    void UpdateMoving()
    {
        // 종 반응 중이면 엔진 멈춤 (멈칫)
        if (lurePending) return;
        // 종에 끌려온 뒤 쉬는 중 (그동안 엔진 안 돎)
        if (lureRestLeft > 0f) { lureRestLeft -= Time.deltaTime; return; }

        secondTimer += Time.deltaTime;
        float tick = Mathf.Max(0.1f, engineTick);   // 원작 1초 (클수록 느림)
        if (secondTimer >= tick)
        {
            secondTimer -= tick;
            TickSecond();
        }
    }

    void TickSecond()
    {
        // 흉포: 카운터 2배(+2/초) + 판정 기준 -1 (기획서 §2.5 — 이동에만 영향, 종과 무관)
        bool fury = aggression != null && aggression.IsAggressive;
        moveCounter += fury ? 2f : 1f;
        int threshold = (10 - AI) - (fury ? 1 : 0) + Random.Range(1, 16) - totalTurns;
        if (moveCounter > threshold)
        {
            moveCounter = 0f;
            DoActionRoll();
        }
    }

    void DoActionRoll()
    {
        int total = weightForward + weightRetreat + weightStay;
        int r = Random.Range(0, total);

        if (r < weightStay)
        {
            totalTurns += 1;                                  // 멈춤 — 다음 행동이 빨라짐
        }
        else if (r < weightStay + weightRetreat)
        {
            if (TryRetreat()) totalTurns = 0;
            else totalTurns += 1;                             // 막다른 방 — 후퇴할 곳 없음 = 멈춤으로 침
        }
        else
        {
            if (Forward()) totalTurns = 0;
            else totalTurns += 1;                             // (지도 설정 실수 대비)
        }
    }

    // 전진: 창문에 더 가까운 옆방 (세로복도면 창문앞으로)
    bool Forward()
    {
        if (!IsValidRoom(currentRoom)) return false;   // (안전장치) 방 밖이면 안 움직임
        if (currentRoom == windowRoom)
        {
            EnterWindowFront();
            return true;
        }
        int my = dist[currentRoom];
        int next = PickNeighbor(d => d < my);
        if (next < 0) return false;
        MoveToRoom(next, "전진");
        return true;
    }

    // 후퇴: 더 먼 옆방 중 랜덤 → 없으면 같은 거리 옆방 → 그것도 없으면 실패(멈춤)
    bool TryRetreat()
    {
        if (!IsValidRoom(currentRoom)) return false;   // (안전장치)
        int my = dist[currentRoom];
        int next = PickNeighbor(d => d > my);
        if (next < 0) next = PickNeighbor(d => d == my);
        if (next < 0) return false;
        MoveToRoom(next, "후퇴");
        return true;
    }

    void MoveToRoom(int room, string why)
    {
        if (!IsValidRoom(room)) return;

        int prev = currentRoom;
        currentRoom = room;
        Transform p = rooms[room].standPoint;
        transform.SetPositionAndRotation(p.position, p.rotation);
        PlayPose(rooms[room].pose);   // 그 방 자세 (12-09)
        if (monitor != null) monitor.GhostMoveStatic();

        // 창고는 화면이 안 보임 → 들어가는 순간 우당탕 (어디서든 들림). 나갈 땐 소리 없음
        bool intoStorage = room == StorageRoom && prev != StorageRoom;
        if (intoStorage && sounds != null) sounds.PlayStorageEnter();

        Debug.Log($"연호 {why} → {RoomName(room)} (창문까지 {dist[room]}칸){(intoStorage ? " — 우당탕!" : "")}");
        SetStatus($"{RoomName(room)} ({dist[room]}칸)");
    }

    // 창고 안 부스럭: 연호가 창고에 있고 플레이어가 CCTV로 CAM02를 보고 있을 때만
    void UpdateStorageListening()
    {
        if (sounds == null) return;
        bool listen = state == State.Moving && currentRoom == StorageRoom
                      && monitor != null && monitor.IsShowingRoom(StorageRoom);
        sounds.SetStorageListening(listen);
    }

    // ================= 창문 쪽 3단계 =================

    // ① 창문앞: CCTV엔 안 보임, 창문 너머로만. 화면 전환 상관없음
    void EnterWindowFront()
    {
        state = State.WindowFront;
        currentRoom = -1;
        confrontTimer = 0f;
        if (windowFrontPos != null) transform.SetPositionAndRotation(windowFrontPos.position, windowFrontPos.rotation);
        PlayPose(windowFrontPose);
        if (monitor != null) monitor.GhostMoveStatic();   // 세로복도에서 사라지는 순간도 지직 (눈앞 순간이동 안 보이게)
        if (sounds != null) sounds.PlayWindowArrive();     // 임시 숨소리
        SetWindowPresence(true);                           // 창문앞 복도 조명 깜빡 + 실루엣 (유저 요청)
        Debug.Log("★★ 연호 창문앞! (숨소리 + 복도 조명 깜빡) — 세로복도 종 / 비상 종");
        SetStatus("창문앞");
    }

    void UpdateWindowFront()
    {
        confrontTimer += Time.deltaTime;
        if (confrontTimer >= WindowFrontTime)
            EnterPeeking();
    }

    // ② 빼꼼 (문간): 가만히 있으면 안 죽음. 올리면 doorEntryTime 카운트
    void EnterPeeking()
    {
        state = State.Peeking;
        entryTimer = 0f;
        if (peekPos != null) transform.SetPositionAndRotation(peekPos.position, peekPos.rotation);
        PlayPose(peekPose);
        Debug.Log($"★★★ 연호 빼꼼! — CCTV·패널 올리면 {doorEntryTime:F1}초 안에 세로복도 종 / 시야 잃으면 즉사");
        SetStatus("빼꼼");
    }

    void UpdatePeeking()
    {
        if (PlayerIsUp)
        {
            entryTimer += Time.deltaTime;
            if (entryTimer >= doorEntryTime)
                EnterInside();
        }
        else
        {
            entryTimer = 0f;   // 내리면 초기화 (유저 OK)
        }
    }

    // ③ 관리실 안: 안 보임. 내리는 순간 즉사
    void EnterInside()
    {
        state = State.Inside;
        if (model != null) model.SetActive(false);
        SetWindowPresence(false);   // 복도 조명이 멀쩡해짐 — "간 줄 알았는데" (어차피 올리고 있는 중이라 못 봄)
        Debug.Log("☠ 연호 관리실 안으로 숨어듦 — CCTV 내리거나 패널 닫으면 즉사");
        SetStatus("관리실 안");
    }

    // ================= 즉사 판정 =================

    // CCTV 내림 / 패널 닫음 (강제 포함)
    void HandleLowered()
    {
        if (!enabled) return;
        if (state == State.Inside)
            RequestKill("관리실 안 — 화면을 내림");
    }

    // 환기 흐려짐 (강제 전환) = 시야 상실
    void HandleVisionLost()
    {
        if (!enabled) return;
        if (state == State.Peeking || state == State.Inside)
            RequestKill("시야 상실 — 화면 어두워짐 (환기 흐려짐·점프스케어)");
    }

    // 다른 귀신 잔상(점프스케어)이 시작되는 순간 = 시야 상실
    void WatchJumpscare()
    {
        bool playing = jumpscare != null && jumpscare.IsPlaying;
        if (playing && !lastJumpscarePlaying && (state == State.Peeking || state == State.Inside))
            RequestKill("시야 상실 — 다른 귀신 잔상");
        lastJumpscarePlaying = playing;
    }

    void RequestKill(string reason)
    {
        if (killPending) return;
        killPending = true;
        killReason = reason;
    }

    // 잔상 중이면 끝날 때까지 기다렸다 덮침 (연속으로 당하기)
    void TryFinishKill()
    {
        if (jumpscare != null && jumpscare.IsPlaying) return;
        Kill();
    }

    void Kill()
    {
        killPending = false;
        Debug.Log($"☠☠☠ 연호 즉사! ({killReason}) 게임오버");
        if (GameManager.Instance != null)
            GameManager.Instance.GameOver("연호");

        // 3D 점프스케어 (12-09, 구현노트 §15.48): 관리실 안 = 갑툭튀 / 빼꼼 = 문간에서 덮치기.
        //   게임 속 연호는 숨김 (빼꼼 자리에 서 있던 모습과 점프스케어용이 둘로 안 보이게). 없으면 예전 보라 화면
        JumpscareActor actor = state == State.Inside ? insideJumpscare : peekJumpscare;
        if (model != null) model.SetActive(false);
        if (actor != null)
        {
            actor.lethal = true;   // 연호는 언제나 즉사
            if (JumpscareDirector.GetOrCreate().Play(actor)) return;
        }
        if (jumpscare != null) jumpscare.PlayGameOver();
    }

    // 배터리 방전 암전 끝 (BatteryBlackout가 부름 — 연호가 꺼진 상태여도 됨): 프레디 1식 — 검은 배경에 연호만 갑툭튀
    //   (12-11) Blackout Jumpscare Video가 있으면 그 영상, 없으면 3D(Yeonho_Window)
    //   창문앞에 서 있던 게임 속 연호는 숨김. 점프스케어용이 없으면 false (부르는 쪽이 예전 보라 화면)
    public bool PlayBlackoutJumpscare()
    {
        if (model != null) model.SetActive(false);   // (창문 연출은 안 건드림 — 끄면 꺼져 있던 복도 조명이 다시 켜짐)
        if (blackoutJumpscare == null) blackoutJumpscare = FindJumpscareActor("Yeonho_Window");

        // 영상이 있으면 영상으로 (12-11 유저 — 프레디 1처럼 미리 만든 장면). 끝 설정(하얗게·스태틱)은 3D 연호 것을 빌려 씀
        if (blackoutJumpscareVideo != null)
        {
            var act = blackoutJumpscare;
            var stat = blackoutStaticVideo != null ? blackoutStaticVideo : (act != null ? act.staticVideo : null);
            float wf = act != null ? act.whiteFade : 0.18f;
            float ls = act != null ? act.lethalStatic : 0.9f;
            if (JumpscareDirector.GetOrCreate().PlayVideoJumpscare(blackoutJumpscareVideo, stat, wf, ls, "연호 (방전 영상)")) return true;
        }
        if (blackoutJumpscare == null) return false;
        blackoutJumpscare.lethal = true;
        blackoutJumpscare.blackBackground = true;   // 유저 12-09: "배경 검은색에 여노만 뿅"
        return JumpscareDirector.GetOrCreate().Play(blackoutJumpscare);
    }

    // ---- 테스트 (플레이 중 ⋮ — 2초 뒤: 메뉴 누른 직후 편집기 렉을 피하려고) ----
    [ContextMenu("테스트: 2초 뒤 즉사 — 관리실 안 (갑툭튀)")]
    void TestKillInside() { TestDelayed(nameof(DoTestKillInside)); }
    [ContextMenu("테스트: 2초 뒤 즉사 — 빼꼼 (문간 덮치기)")]
    void TestKillPeek() { TestDelayed(nameof(DoTestKillPeek)); }
    [ContextMenu("테스트: 2초 뒤 즉사 — 방전 (검은 배경)")]
    void TestKillBlackout() { TestDelayed(nameof(DoTestKillBlackout)); }

    void TestDelayed(string method)
    {
        if (!Application.isPlaying) { Debug.Log("플레이 중에 눌러야 함"); return; }
        Debug.Log("연호: 2초 뒤 즉사 테스트 (그 사이 게임 화면을 클릭해 두기)");
        Invoke(method, 2f);
    }
    void DoTestKillInside() { state = State.Inside; killReason = "테스트 — 관리실 안"; Kill(); }
    void DoTestKillPeek() { state = State.Peeking; killReason = "테스트 — 빼꼼"; Kill(); }
    void DoTestKillBlackout()
    {
        Debug.Log("☠☠☠ 연호 즉사! (테스트 — 방전) 게임오버");
        if (GameManager.Instance != null) GameManager.Instance.GameOver("배터리 방전 — 연호 (테스트)");
        if (!PlayBlackoutJumpscare() && jumpscare != null) jumpscare.PlayGameOver();
    }

    // 씬에서 Ghost Id로 점프스케어용 연호 찾기 (대소문자·앞뒤 공백 무시, 꺼진 오브젝트도)
    static JumpscareActor FindJumpscareActor(string id)
    {
        string want = id.Trim().ToLowerInvariant();
        foreach (var act in FindObjectsByType<JumpscareActor>(FindObjectsInactive.Include))
            if (act.ghostId != null && act.ghostId.Trim().ToLowerInvariant() == want) return act;
        return null;
    }

    // ================= 종 (모니터 종 버튼 → MonitorDisplay.RingBellCurrentRoom → 여기) =================

    public void RingBell(int room)
    {
        if (!enabled) return;   // 방전 암전 등으로 꺼짐

        // 오디오 고장 중이면 아예 못 침
        if (audioSystem != null && audioSystem.IsAudioBroken())
        {
            Debug.Log("오디오 고장 중 - 종 사용 불가 (리셋 필요)");
            return;
        }

        // 쿨 중이면 무시
        if (bellCooldownTimer > 0f)
        {
            Debug.Log("종 쿨타임 중");
            return;
        }

        // 쿨·배터리는 헛방이어도 소모 (종 횟수는 제대로 친 종만 — 아래 UseBellCount)
        bellCooldownTimer = bellCooldown;
        if (BatteryManager.Instance != null) BatteryManager.Instance.Drain(bellDrain);
        // TODO: 종소리 (Phase 8) — bellSoundDuration이 그 길이

        if (AI <= 0 || !mapOk)
        {
            Debug.Log("종 헛방 (연호 없음)");
            return;
        }

        switch (state)
        {
            case State.WindowFront:
            case State.Peeking:
                // 창문 쪽: 세로복도에 쳐야 세로복도로 돌아옴
                if (room != windowRoom)
                {
                    Debug.Log($"종 헛방 ({RoomName(room)} — 연호는 창문 쪽, {RoomName(windowRoom)}에 쳐야 함)");
                    return;
                }
                if (!UseBellCount()) return;
                if (Ignored()) return;
                Debug.Log($"★ 종! 연호 창문 쪽에서 반응 중... ({RoomName(windowRoom)}로)");
                // 빼꼼이었으면 바로 창문앞으로 움찔 물러남 — 반응 텀(1.5~4초) 동안 빼꼼 자세로 서 있다 가면
                // "종 쳤는데 빼꼼했다가 감"처럼 보임 (유저 11-27: 창문앞 시간이 끝나는 순간 종이 겹치면 생김)
                if (state == State.Peeking && windowFrontPos != null)
                {
                    transform.SetPositionAndRotation(windowFrontPos.position, windowFrontPos.rotation);
                    PlayPose(windowFrontPose);
                }
                state = State.Moving;     // 떠나는 중 — 빼꼼 카운트·즉사 판정 멈춤 (모습은 반응 텀 동안 창문앞)
                currentRoom = -1;
                ScheduleLure(windowRoom, true);
                return;

            case State.Moving:
                if (lurePending)
                {
                    Debug.Log("종 헛방 (연호 이미 종에 반응 중)");
                    return;
                }
                if (room == currentRoom)
                {
                    Debug.Log($"종 헛방 ({RoomName(room)} — 연호가 있는 그 방. 옆방에 쳐야 끌려옴)");
                    return;
                }
                if (!IsNeighbor(currentRoom, room))
                {
                    Debug.Log($"종 헛방 ({RoomName(room)} — 연호는 {RoomName(currentRoom)}, 안 붙은 방)");
                    return;
                }
                if (!UseBellCount()) return;
                if (Ignored()) return;
                Debug.Log($"★ 종! 연호 반응 중... ({RoomName(currentRoom)} → {RoomName(room)})");
                ScheduleLure(room, false);
                return;

            case State.Inside:
                Debug.Log("종 헛방 (연호 이미 관리실 안)");
                return;

            default:
                Debug.Log("종 헛방 (연호 아직 안 나옴)");
                return;
        }
    }

    // 종 횟수 (11-30 유저: 헛방은 횟수에서 안 뺌) — 제대로 친 종(연호 옆방 / 창문 쪽이면 세로복도)만 셈.
    // 무시(1/7)당해도 셈 (제대로 쳤는데 연호가 버틴 것). 한도 초과 시 오디오 고장 → 이번 종은 안 먹힘
    bool UseBellCount()
    {
        if (audioSystem != null && !audioSystem.TryUseBell())
        {
            Debug.Log("★★★ 종 과사용으로 오디오 고장 - 이번 종은 안 먹힘");
            return false;
        }
        return true;
    }

    bool Ignored()
    {
        if (ignoreChance > 1 && Random.Range(0, ignoreChance) == 0)
        {
            Debug.Log($"종 무시됨! (1/{ignoreChance}) — 안 끌려옴");
            return true;
        }
        return false;
    }

    // 유인 예약 (종소리 + 랜덤 텀 뒤 실행)
    void ScheduleLure(int target, bool fromWindow)
    {
        lurePending = true;
        lureToSpawn = false;   // 일반 종 유인 (비상 종 아님)
        lureTarget = target;
        lureFromWindow = fromWindow;
        lureTimer = bellSoundDuration + Random.Range(bellReactMin, bellReactMax);
    }

    void DoLure()
    {
        // 비상 종 반응 끝 — 스폰 전으로 완전 후퇴
        if (lureToSpawn)
        {
            Debug.Log("★★ 연호 완전 후퇴 (비상 종 — 스폰 전으로)");
            ResetToSpawnWait();             // lurePending·lureToSpawn·창문 깜빡임 다 정리
            if (IsTasteNight) EndTaste();   // 맛보기 밤: 비상 종으로 밀어냈으면 오늘은 끝
            return;
        }

        lurePending = false;
        int target = lureTarget;
        bool fromWindow = lureFromWindow;
        lureTarget = -1;
        lureFromWindow = false;

        if (!IsValidRoom(target))
        {
            // (안전장치) 갈 방이 없음 — 창문 쪽에서 떠나던 중이었으면 길을 잃으니 스폰 전으로
            if (!IsValidRoom(currentRoom)) ResetToSpawnWait();
            return;
        }

        state = State.Moving;
        if (fromWindow) SetWindowPresence(false);   // 창문 쪽을 떠남 → 조명 정상 + 원래 모습
        MoveToRoom(target, "종에 끌려옴");
        moveCounter = 0f;   // 바로 다시 안 움직이게
        secondTimer = 0f;
        // 끌려온 뒤 쉼 (11-30 유저: "3일밤이 6일밤 같음" — 초반 밤일수록 길게)
        lureRestLeft = GameManager.ByNight(lureRestByNight);
        if (lureRestLeft > 0f) Debug.Log($"연호 쉼 {lureRestLeft:F0}초 (종에 끌려온 뒤)");

        // 맛보기 밤: 창문 쪽에서 종으로 끌어낸 거면 오늘은 끝 (물러나며 사라짐)
        if (IsTasteNight && fromWindow) EndTaste();
    }

    // ================= 비상 종 (EmergencyBell이 호출) =================
    // 돌아다니는 중(유인 반응 중 포함)이든 창문앞이든 100% 스폰 전으로. 등장 전·빼꼼·관리실 안은 헛방(false).
    // 비용(횟수·쿨·배터리)은 EmergencyBell이 무조건 소모.
    //   12-01 유저: 누르자마자 "띡" 사라지면 웃김 → 일반 종처럼 종소리 + 반응 텀 뒤에 사라짐 (DoLure에서 lureToSpawn)
    //   반응 텀 동안: 창문앞이었으면 모습은 그대로지만 "떠나는 중" — 창문앞 시간·빼꼼 넘어감·즉사 판정 멈춤
    public bool EmergencyPush()
    {
        if (!enabled || AI <= 0) return false;
        if (state == State.Spawning || state == State.Peeking || state == State.Inside) return false;
        if (lurePending && lureToSpawn) return false;   // 이미 비상 종에 반응 중

        bool fromWindow = state == State.WindowFront || (lurePending && lureFromWindow);
        if (state == State.WindowFront)
        {
            state = State.Moving;   // 떠나는 중 (UpdateMoving은 lurePending이라 멈춰 있음)
            currentRoom = -1;
        }
        lurePending = true;         // 일반 종 반응 중이었어도 비상 종이 덮어씀
        lureToSpawn = true;
        lureFromWindow = fromWindow;
        lureTarget = -1;
        lureTimer = bellSoundDuration + Random.Range(bellReactMin, bellReactMax);
        Debug.Log("★★ 비상 종! 연호 반응 중... (곧 스폰 전으로 완전 후퇴)");
        return true;
    }

    // 스폰 전으로 (모습 숨기고 등장 대기부터 다시)
    void ResetToSpawnWait()
    {
        if (model != null) model.SetActive(false);
        state = State.Spawning;
        lureRestLeft = 0f;
        spawnTimer = 0f;
        spawnWait = Random.Range(spawnDelayMin, spawnDelayMax);
        currentRoom = -1;
        moveCounter = 0f;
        totalTurns = 0;
        secondTimer = 0f;
        confrontTimer = 0f;
        entryTimer = 0f;
        lurePending = false;
        lureTarget = -1;
        lureFromWindow = false;
        lureToSpawn = false;
        if (sounds != null) sounds.SetStorageListening(false);
        SetWindowPresence(false);
        SetStatus("등장 대기");
    }

    // 창문 쪽에 있나 → 창문앞 복도 조명 깜빡 + 실루엣 (바뀔 때만)
    void SetWindowPresence(bool on)
    {
        if (atWindowSide == on) return;
        atWindowSide = on;
        if (windowLight != null) windowLight.SetFlicker(on);
        if (silhouette != null) silhouette.SetOn(on);
    }

    // 2일차 맛보기 끝 — 오늘 밤 더 안 나옴
    void EndTaste()
    {
        tasteDone = true;
        ResetToSpawnWait();
        SetStatus("오늘 밤 끝 (맛보기)");
        Debug.Log("★ 연호 맛보기 끝 (창문에서 밀어냄) — 오늘 밤 더 안 나옴");
    }

    // 배터리 방전 암전 연출용 (BatteryBlackout가 호출) — AI는 꺼진 상태(enabled=false)에서 창문앞에 모습만 드러냄
    public void AppearAtWindowForBlackout()
    {
        if (windowFrontPos != null)
            transform.SetPositionAndRotation(windowFrontPos.position, windowFrontPos.rotation);
        if (model != null) model.SetActive(true);
        PlayPose(windowFrontPose);
    }

#if UNITY_EDITOR
    // ================= 자세 미리보기 (편집 모드, 12-09 — 현승과 같은 도구) =================
    //   연호를 각 자리(방 8개 + 창문앞 + 빼꼼)에 그 자세로 세워 봄 → 연호(이 오브젝트)를 위아래·앞뒤로 옮겨 맞춤
    //   → "지금 자리를 이 지점에 저장" (자리 = Main_MovePoint 지점들, 연호만 씀)
    //   지점들이 옛 캡슐 기준이라 리깅 모델이 뜨거나 묻힐 수 있음 (모델은 yeono 밑 (0, -1, 0)에 둠 = 캡슐 발 높이)
    [Header("자세 미리보기 (편집 모드) — 확인용")]
    public int previewIndex = -1;
    private bool previewing = false;
    private Vector3 previewHomePos;
    private Quaternion previewHomeRot;
    private bool previewModelWasActive;
    private List<(Transform t, Vector3 p, Quaternion r, Vector3 s)> previewBones;

    List<(Transform point, string pose, string label)> PreviewPoints()
    {
        var list = new List<(Transform, string, string)>();
        if (rooms != null)
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i] != null && rooms[i].standPoint != null)
                    list.Add((rooms[i].standPoint, string.IsNullOrEmpty(rooms[i].pose) ? defaultPose : rooms[i].pose, $"{i} {rooms[i].name}"));
        if (windowFrontPos != null) list.Add((windowFrontPos, string.IsNullOrEmpty(windowFrontPose) ? defaultPose : windowFrontPose, "창문앞"));
        if (peekPos != null) list.Add((peekPos, string.IsNullOrEmpty(peekPose) ? defaultPose : peekPose, "빼꼼"));
        return list;
    }

    // 애니메이터 컨트롤러에서 상태 이름으로 클립 찾아 첫 프레임 자세로
    bool PreviewSamplePose(string pose)
    {
        var anim = animator != null ? animator : FindPoseAnimator();
        var ctrl = anim != null ? anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
        if (ctrl == null || string.IsNullOrEmpty(pose)) return false;
        foreach (var st in ctrl.layers[0].stateMachine.states)
            if (st.state.name == pose && st.state.motion is AnimationClip clip) { clip.SampleAnimation(anim.gameObject, 0f); return true; }
        return false;
    }

    [ContextMenu("자세 미리보기: 다음 지점")]
    void PreviewNext()
    {
        if (Application.isPlaying) { Debug.Log("연호 미리보기: 플레이 중이 아닐 때만"); return; }
        var list = PreviewPoints();
        if (list.Count == 0) { Debug.LogWarning("연호 미리보기: 지점이 없음 (지도 자리를 먼저 채울 것)"); return; }
        if (!previewing)
        {
            previewing = true;
            previewHomePos = transform.position;
            previewHomeRot = transform.rotation;
            previewModelWasActive = model != null && model.activeSelf;
            previewBones = new List<(Transform, Vector3, Quaternion, Vector3)>();
            foreach (var b in GetComponentsInChildren<Transform>(true)) previewBones.Add((b, b.localPosition, b.localRotation, b.localScale));
            previewIndex = -1;
        }
        if (model != null && !model.activeSelf) model.SetActive(true);
        previewIndex = (previewIndex + 1) % list.Count;
        var (point, pose, label) = list[previewIndex];
        UnityEditor.Undo.RecordObject(transform, "연호 자세 미리보기");
        transform.SetPositionAndRotation(point.position, point.rotation);
        bool ok = PreviewSamplePose(pose);
        UnityEditor.Selection.activeGameObject = gameObject;
        UnityEditor.SceneView.lastActiveSceneView?.Frame(new Bounds(point.position, Vector3.one * 3f), false);
        Debug.Log($"연호 미리보기 {previewIndex + 1}/{list.Count}: {label} ({point.name}) — 자세 {pose}{(ok ? "" : " (상태를 못 찾음)")}\n" +
                  "→ 연호(yeono, 이 오브젝트)를 옮겨 발을 바닥에 맞춤 → ⋮ \"자세 미리보기: 지금 자리를 이 지점에 저장\"");
    }

    [ContextMenu("자세 미리보기: 지금 자리를 이 지점에 저장")]
    void PreviewSave()
    {
        if (!previewing || previewIndex < 0) { Debug.Log("연호 미리보기: 먼저 \"다음 지점\"으로 세워 볼 것"); return; }
        var list = PreviewPoints();
        if (previewIndex >= list.Count) return;
        var (point, _, label) = list[previewIndex];
        UnityEditor.Undo.RecordObject(point, "연호 지점 저장");
        Vector3 before = point.position;
        point.SetPositionAndRotation(transform.position, transform.rotation);
        UnityEditor.EditorUtility.SetDirty(point);
        Debug.Log($"연호 지점 저장: {label} ({point.name}) y {before.y:F2} → {point.position.y:F2} (씬 저장 잊지 말기)");
    }

    // 모델이 연호(yeono)에서 멀리 떨어져 있을 때 정리 (12-09): 모델 위치·회전을 (0,0,0)으로 되돌리고,
    //   그만큼 지점들을 옮겨서 화면에 보이는 자리는 그대로 — 지점 = 연호 발 자리가 됨 (소리·나중 작업 기준점이 맞게)
    //   예: 녹화 키를 지운 뒤 모델이 (−0.16, −3.33, −4.38)·180° 돌아간 채 남아서, 지점들이 발보다 3.3m 위·4m 옆에 저장됐음
    [ContextMenu("모델 위치 정리: 지점 = 발 자리, 모델 = 0")]
    void NormalizeModelOffset()
    {
        if (Application.isPlaying) { Debug.Log("연호: 플레이 중이 아닐 때만"); return; }
        if (previewing) { Debug.Log("연호: 미리보기를 먼저 끝낼 것 (⋮ 자세 미리보기: 끝)"); return; }
        if (model == null) return;
        var m = model.transform;
        Vector3 lp = m.localPosition;
        Quaternion lr = m.localRotation;
        if (lp.sqrMagnitude < 1e-6f && Quaternion.Angle(lr, Quaternion.identity) < 0.01f) { Debug.Log("연호: 모델이 이미 (0,0,0) — 할 것 없음"); return; }
        Vector3 sc = transform.lossyScale;
        var done = new HashSet<Transform>();
        foreach (var (point, _, label) in PreviewPoints())
        {
            if (point == null || !done.Add(point)) continue;
            UnityEditor.Undo.RecordObject(point, "연호 모델 위치 정리");
            Vector3 feet = point.position + point.rotation * Vector3.Scale(sc, lp);   // 그 지점에서 모델(발)이 실제로 있던 자리
            point.SetPositionAndRotation(feet, point.rotation * lr);
            UnityEditor.EditorUtility.SetDirty(point);
        }
        UnityEditor.Undo.RecordObject(m, "연호 모델 위치 정리");
        m.localPosition = Vector3.zero;
        m.localRotation = Quaternion.identity;
        UnityEditor.EditorUtility.SetDirty(m);
        Debug.Log($"연호 모델 위치 정리: 지점 {done.Count}개를 발 자리로 옮기고 모델을 (0,0,0)으로 — 화면에 보이는 자리는 그대로 (씬 저장 잊지 말기, Ctrl+Z로 되돌리기 가능)");
    }

    [ContextMenu("자세 미리보기: 끝 (원래 자리로)")]
    void PreviewEnd()
    {
        if (!previewing) return;
        UnityEditor.Undo.RecordObject(transform, "연호 자세 미리보기 끝");
        transform.SetPositionAndRotation(previewHomePos, previewHomeRot);
        if (previewBones != null)
            foreach (var (t, p, r, sc) in previewBones)
                if (t != null) { t.localPosition = p; t.localRotation = r; t.localScale = sc; }
        if (model != null) model.SetActive(previewModelWasActive);
        previewing = false;
        previewIndex = -1;
        Debug.Log("연호 미리보기 끝 — 원래 자리·자세로 (씬 저장 잊지 말기)");
    }
#endif

    // 연호 애니메이터 찾기 — 이 오브젝트(yeono)에 붙였든 모델에 붙였든 (12-09: 유저는 yeono에 붙임 → 예전엔 모델 밑만 봐서 못 찾았음)
    Animator FindPoseAnimator()
    {
        var a = GetComponent<Animator>();
        if (a == null && model != null) a = model.GetComponentInChildren<Animator>(true);
        if (a == null) a = GetComponentInChildren<Animator>(true);
        return a;
    }

#if UNITY_EDITOR
    // 자세 애니에 연호(yeono) 자체나 모델(YeonoModel) 자체의 위치·회전 키가 있으면 코드가 정한 자리·방향이 덮어써짐
    //   (12-09: DownStand·R1Stand·R2Stand에 모델 위치 키(-3.33 아래, 몇 m 옆)·연호 회전 키 → 미리보기에서 "완전 딴판"
    //    + Write Defaults 때문에 키가 없는 다른 자세에서도 그 값의 기본값을 계속 씀). Animation 창 녹화 중에 모델을 옮기면 생김
    List<(AnimationClip clip, UnityEditor.EditorCurveBinding b)> FindRootMoveCurves()
    {
        var list = new List<(AnimationClip, UnityEditor.EditorCurveBinding)>();
        var anim = animator != null ? animator : FindPoseAnimator();
        if (anim == null || anim.runtimeAnimatorController == null) return list;
        var paths = new HashSet<string>();
        if (transform == anim.transform || transform.IsChildOf(anim.transform))
            paths.Add(UnityEditor.AnimationUtility.CalculateTransformPath(transform, anim.transform));
        if (model != null && (model.transform == anim.transform || model.transform.IsChildOf(anim.transform)))
            paths.Add(UnityEditor.AnimationUtility.CalculateTransformPath(model.transform, anim.transform));
        var seen = new HashSet<AnimationClip>();
        foreach (var c in anim.runtimeAnimatorController.animationClips)
        {
            if (c == null || !seen.Add(c)) continue;
            foreach (var bnd in UnityEditor.AnimationUtility.GetCurveBindings(c))
            {
                if (bnd.type != typeof(Transform) || !paths.Contains(bnd.path)) continue;
                string pn = bnd.propertyName;
                if (pn.StartsWith("m_LocalPosition") || pn.StartsWith("m_LocalRotation") || pn.StartsWith("localEulerAngles"))
                    list.Add((c, bnd));
            }
        }
        return list;
    }

    void WarnRootMoveCurves()
    {
        var found = FindRootMoveCurves();
        if (found.Count == 0) return;
        var names = new HashSet<string>();
        foreach (var (c, _) in found) names.Add(c.name);
        Debug.LogWarning($"연호 자세 애니 {string.Join(", ", names)}에 연호/모델 자체의 위치·회전 키가 있음 — 방 자리·방향이 덮어써짐. " +
                         "Yeonho ⋮ \"자세 애니에서 연호·모델 위치·회전 키 지우기\"로 지울 것 (뼈 자세는 그대로)");
    }

    [ContextMenu("자세 애니에서 연호·모델 위치·회전 키 지우기")]
    void RemoveRootMoveCurves()
    {
        var found = FindRootMoveCurves();
        if (found.Count == 0) { Debug.Log("연호 자세 애니: 지울 위치·회전 키 없음"); return; }
        var names = new HashSet<string>();
        foreach (var (c, bnd) in found)
        {
            UnityEditor.Undo.RecordObject(c, "연호 자세 애니 위치·회전 키 지우기");
            UnityEditor.AnimationUtility.SetEditorCurve(c, bnd, null);
            UnityEditor.EditorUtility.SetDirty(c);
            names.Add(c.name);
        }
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log($"연호 자세 애니 위치·회전 키 {found.Count}줄 지움 — {string.Join(", ", names)} (뼈 자세는 그대로, 자리는 미리보기로 맞출 것)");
    }
#endif

    // ================= 자세 (12-09 유저 B안 — 현승 nodePoses와 같은 방식) =================
    // 1프레임 자세 애니를 애니메이터 상태로 → 바로 그 상태로 (전환선 필요 없음). 비우면 Default Pose, 이름이 틀리면 한 번만 경고
    void PlayPose(string pose)
    {
        if (string.IsNullOrEmpty(pose)) pose = defaultPose;
        if (animator == null) animator = FindPoseAnimator();
        if (animator == null || string.IsNullOrEmpty(pose) || !animator.isActiveAndEnabled) return;
        int hash = Animator.StringToHash(pose);
        if (!animator.HasState(0, hash))
        {
            if (warnedPoses.Add(pose))
                Debug.LogWarning($"연호 자세: 애니메이터에 '{pose}' 상태가 없음 — 방 Pose / Default·Window Front·Peek Pose 이름을 컨트롤러 상태 이름과 똑같이 (대소문자도)");
            return;
        }
        animator.Play(hash, 0, 0f);
    }

    void SetStatus(string s)
    {
        status = s;
    }
}
