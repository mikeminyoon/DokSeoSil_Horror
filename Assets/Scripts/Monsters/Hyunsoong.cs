using UnityEngine;

// 현승: 노드 이동 → 창문 워크패스 → 응시 대응
// R3(환풍구 루트, 3밤~ 가끔): 창문 대신 관리실 환풍구로 옴 → 현우처럼 셔터 판정 A (구현노트 §15.21)
//  - 관리실 환풍구는 한 번에 한 귀신 (VentOccupancy). 막혔으면 기다리지 않고 창문으로 돌아감 (R1 뒷부분으로 갈아탐).
//  - 현우 우선: 현승이 쓰는 중에 현우가 오면 armed 전까지는 비켜주고 창문으로 (환풍구 안이면 플레이어가 못 볼 때만).
//  - 관리실 환풍구에선 불빛에만 보임 (VentLightReveal 자동으로 붙음). 불빛으로 보고 있으면 끄는 순간 도착.
//  - 못 막으면 창문과 같은 armed → 화면 전환 또는 armedAutoDelay → STRIKE1
public class Hyunsoong : MonoBehaviour
{
    // 루트 = 12-02 새 맵 (구현노트 §15.40 — 화장실을 더 자주 가게). 씬 값이 옛 루트면: Inspector ⋮ → "새 맵(12-02)으로 루트 채우기"
    [Header("루트 (각각 노드 배열)")]
    public Transform[] routeR1;    // [허공,착석,기립,가로복도,화장실,화장실안,가로복도,세로복도,창문]
    public Transform[] routeR2;    // [허공,착석,기립,윗복도,공부방2,가로복도,화장실,화장실안,가로복도,세로복도,창문]
    [Tooltip("R3 환풍구: [허공, 착석, 기립, 윗복도, 공부방2, 환풍구(CAM), 화장실 안, 관리실 환풍구] — 마지막 = 관리실 환풍구 (창문 대신).\n" +
             "⚠️ 화장실 안은 R1과 같은 노드(Hs_Bathroom_Inside)를 넣어야 환풍구가 막혔을 때 창문으로 돌아갈 수 있음")]
    public Transform[] routeR3;
    public Transform[] routeR4;     // [허공,착석,기립,가로복도,창고,세로복도(뒷문),창문]
    public Transform[] routeR1p;    // ← 로비 잠복 [허공,착석,기립,윗복도,로비,윗복도,공부방2,가로복도,세로복도,창문]

    [Header("로비 잠복")]
    public Transform lobbyNode;         // Node_로비 연결
    public float lobbyLurkMin = 8f;     // 잠복 최소 시간
    public float lobbyLurkMax = 15f;    // 잠복 최대 시간

    private float lurkTimer = 0f;       // 잠복 경과
    private bool isLurking = false;     // 잠복 중?
    private float lurkDuration = 0f;

    // 날짜는 GameManager.Night에서 직접 읽음 (자기 필드 없음). 1밤=R1만 / 2밤~=R1·R2·R4 / 3밤~=+R1' (+R3는 확률)
    private Transform[] nodes;

    [Header("창고 노드 (소리 판별용)")]
    public Transform storageNode;  // ← Node_창고 연결

    [Header("등장 연출 (허공·착석·기립) 대기시간")]
    [Tooltip("앞에서부터 몇 개 노드를 '정해진 랜덤 시간'으로 기다릴지 (그 뒤는 엔진B 주사위). 후퇴도 이 구간으로는 안 돌아감")]
    public int fixedNodeCount = 3;   // 허공/착석/기립
    public Vector2[] fixedNodeWaits = {
        new Vector2(10f, 30f),   // 노드0: 허공 (등장 대기)
        new Vector2(10f, 20f),   // 노드1: 착석
        new Vector2(3f, 7f),     // 노드2: 기립
    };

    [Header("창문 워크패스")]
    public Transform windowStart;      // 창문 왼쪽 끝
    public Transform windowEnd;        // 창문 오른쪽 끝
    [Tooltip("밤별 워크패스 총 시간(초) = 응시 대응 시간. [0]은 안 쓰는 칸. 기획서: 1일 김 → 5일 가장 짧음 (밤별 숫자 미정 — 지금은 유저가 정한 8초로 통일)")]
    public float[] walkPathTimeByNight = { 0f, 8f, 8f, 8f, 8f, 8f };

    // 위치별 자세 (12-05 유저 — 지점마다 1프레임짜리 자세 애니를 만들어 둠)
    //   Node Poses: "이 지점 → 이 자세(애니메이터 상태 이름)". 지점에 도착하는 순간 그 상태로 바뀜 (전환선·파라미터 필요 없음)
    //   ⋮ "위치별 자세 목록 채우기" = 루트에 쓰이는 지점을 한 번에 넣음 (이름이 맞으면 자세도 짐작해서 채움 — 확인할 것)
    [System.Serializable]
    public class NodePose
    {
        [Tooltip("현승 이동 지점 (HS_Movepoint 아래)")]
        public Transform node;
        [Tooltip("그 자리 자세 = 애니메이터 상태 이름 (예: Sit, Stand1, Bathroom) — 비우면 Default Pose")]
        public string pose;
    }

    [Header("위치별 자세 (12-05 — 애니메이터 상태 이름)")]
    [Tooltip("현승 모델의 Animator (비우면 자동)")]
    public Animator animator;
    public NodePose[] nodePoses;
    [Tooltip("목록에 없거나 자세를 비운 지점의 자세 (상태 이름) — 비우면 그대로 둠")]
    public string defaultPose = "Stand1";
    [Tooltip("창문 앞을 지나갈 때(워크패스) 상태 이름 — 예: Walk (믹사모 걷기 애니를 컨트롤러에 넣은 상태). 비우면 그 지점 자세 그대로")]
    public string walkPose = "";
    [Tooltip("창문 앞을 지나갈 때 걷는 방향(창문 시작 → 끝)을 보게 — 끄면 창문 시작 지점이 보는 방향 그대로\n" +
             "(12-05: 시작 지점이 반대를 보고 있어서 뒤로 걷는 모양이었음)")]
    public bool faceWalkDirection = true;
    [Tooltip("걷는 동안 몸을 이만큼(도) 더 돌림 — 걷기 애니(Injured Walk)의 엉덩이가 원래 오른쪽으로 약 32° 돌아가 있어서\n" +
             "몸이 대각선으로 걷는 것처럼 보였음(12-05). 음수 = 왼쪽으로. 미리보기(⋮ 자세 미리보기)로 창문 시작 지점에서 확인하며 조절")]
    public float walkYawOffset = -32f;
    private readonly System.Collections.Generic.HashSet<string> warnedPoses = new System.Collections.Generic.HashSet<string>();

    [Header("1일차 확정 출현 (기획서 §7 — 모든 플레이어가 응시를 한 번은 배움)")]
    public int guaranteeNight = 1;     // 이 밤엔
    public int guaranteeHour = 3;      // 이 시까지 창문에 한 번도 안 왔으면 → 창문으로 바로 보냄

    [Header("응시 게이지")]
    public float gazeFillSpeed = 1f;   // 응시 중 초당 채움
    public float gazeDrainSpeed = 2f;  // 놓쳤을 때 초당 감소(빠르게)
    public float gazeRequired = 4f;    // 필요 누적량

    [Header("armed 발동 (§14 변형 — 화면 전환 즉시 OR 자동)")]
    public float armedAutoDelay = 5f;  // armed 후 아무것도 안 해도 이 시간 지나면 자동 STRIKE1

    [Header("R3 환풍구 루트 (기획서 §2 — 가끔만 오는 변칙)")]
    [Tooltip("밤별 R3 확률 (인덱스 = 밤 숫자, [0]은 안 쓰는 칸). 루트 고를 때 이 확률로 R3, 아니면 나머지 루트 중 랜덤. 0 = 안 옴")]
    public float[] r3ChanceByNight = { 0f, 0f, 0f, 0.15f, 0.15f, 0.15f };
    [Tooltip("테스트용: 0~1이면 밤 상관없이 이 확률로 R3 (1 = 항상). -1 = 끔(평소)")]
    public float testR3ChanceOverride = -1f;
    [Tooltip("환풍구 자리 우선순위 — 현우(2)보다 낮게. 막히면 기다리지 않고 창문으로 돌아감")]
    public int ventPriority = 1;

    [Header("R3 셔터 판정 A (현우와 같은 방식, 숫자는 따로 조절)")]
    [Tooltip("셔터 열린 동안 이만큼 지나면 침투(armed)")]
    public float ventInfiltrationLimit = 15f;
    [Tooltip("셔터 닫고 이만큼 유지하면 격퇴")]
    public float ventHoldRequired = 5f;
    [Tooltip("셔터 닫힌 동안 초당 조기 이탈 확률 (FNAF2식 1/10)")]
    public float ventEarlyLeaveChance = 0.1f;

    [Header("엔진B 확률 이동 — 밤별 (인덱스 = 밤 숫자, [0]은 안 쓰는 칸)")]
    [Tooltip("기획서 §8: 1일 3 / 2일 5 / 3일 8 / 4일 11 / 5일 14. rand(0~19) < AI 이면 이동. 0 = 비활성")]
    public int[] aiByNight = { 0, 3, 5, 8, 11, 14 };
    [Tooltip("기획서 §8 이동판정 간격: 1일 8초 → 5일 4초")]
    public float[] cycleTimeByNight = { 0f, 8f, 7f, 6f, 5f, 4f };
    [Tooltip("테스트용: 0 이상이면 밤 상관없이 이 AI 사용. -1 = 끔(평소)")]
    public int testAiOverride = -1;


    [Header("시간대 (구현노트 §15.31 — 몇 시부터 나오고, 밤이 깊을수록 세짐)")]
    [Tooltip("밤별 시작 시각 (인덱스 = 밤, 값 = 시, 12시 = 0). 그 시 전엔 쉼. 1일차 1시~ (12~1시 정적, 기획서 §7)")]
    public int[] startHourByNight = { 0, 1, 0, 0, 0, 0 };
    [Tooltip("시간대별 AI 가산 (인덱스 = 시, 12시 = 0 ~ 6시). 원작 FNAF1처럼 밤이 깊을수록 +")]
    public int[] aiAddByHour = { 0, 0, 1, 1, 2, 2, 2 };
    [Tooltip("이 시부터 느려짐 (인덱스 = 밤, 값 = 시, 0 = 없음). 1일차 5시~ = 잔잔 (기획서 §7 '4~6시 잔잔'을 유저가 5시로, 11-30)")]
    public int[] calmFromHourByNight = { 0, 5, 0, 0, 0, 0 };
    public int calmAi = 1;                   // 느려진 뒤 AI
    // 지금 AI = 밤별 AI + 시간대 가산 (시작 시각 전 = 0). 테스트 Override는 시간 상관없이 그 값
    public int AI
    {
        get
        {
            if (testAiOverride >= 0) return testAiOverride;
            int baseAi = GameManager.ByNight(aiByNight);
            if (baseAi <= 0 || !GameManager.HasStarted(startHourByNight)) return 0;
            int calmFrom = GameManager.ByNight(calmFromHourByNight);
            if (calmFrom > 0 && GameManager.Hour >= calmFrom) return Mathf.Min(calmAi, baseAi);
            return baseAi + GameManager.ByHour(aiAddByHour);
        }
    }
    float CycleTime => GameManager.ByNight(cycleTimeByNight);
    float WalkPathTime => GameManager.ByNight(walkPathTimeByNight);
    float R3Chance => (testR3ChanceOverride >= 0f) ? testR3ChanceOverride : GameManager.ByNight(r3ChanceByNight);

    [Header("행동 굴림 가중치")]
    public int weightForward = 85;   // 전진
    public int weightStay = 10;      // 제자리
    public int weightRetreat = 5;    // 후퇴

    [Header("참조")]
    public CCTVController cctv;         // CCTV 내림 여부 확인용
    public MonitorDisplay monitor;   // 스태틱 요청용
    public ScreenTransitionDetector transitionDetector;   // armed 중 화면 전환 = 즉시 STRIKE1
    public JumpscareOverlay jumpscare;
    public AudioSystem audioSystem;
    public ShutterController shutter;   // R3: 셔터 닫힘·불빛 상태 읽기 (비워두면 자동)

    [Header("3D 점프스케어 (12-08 — 덮치는 곳 두 군데)")]
    [Tooltip("창문에서 당할 때 덮치는 점프스케어용 현승 (JumpscareActor, Ghost Id = Hyunsoong_Window)\n비우면 그 이름으로 자동으로 찾음. 없으면 예전 빨간 화면")]
    public JumpscareActor windowJumpscare;
    [Tooltip("관리실 환풍구(R3)에서 당할 때 덮치는 점프스케어용 현승 (Ghost Id = Hyunsoong_Vent)\n비우면 자동으로 찾음. 없으면 예전 빨간 화면")]
    public JumpscareActor ventJumpscare;
    [Tooltip("STRIKE2(퍼펫 즉사) 때 덮치는 점프스케어용 현승 — 다른 모습(구현노트 §9.2) (Ghost Id = Hyunsoong_Puppet)\n" +
             "즉사라 Lethal은 코드가 항상 켬 → 애니 끝나면 하얗게 → 스태틱 영상 → GAME OVER. 비우면 자동으로 찾음, 없으면 예전 보라 화면")]
    public JumpscareActor puppetJumpscare;
    [Tooltip("퍼펫이 덮치기 전에 창문 앞을 달려 지나감 (12-08 유저) — 워크패스와 같은 길: 창문 시작(Window Start) → 창문 끝(Window End)\n" +
             "다 달리면 퍼펫을 씬에 놓은 자리에서 덮침. 퍼펫 컨트롤러의 달리기 상태 이름 (In Place 애니). 비우면 달리기 없이 바로 덮침")]
    public string puppetRunState = "Run";
    [Tooltip("달리기 속도 (m/초)")]
    public float puppetRunSpeed = 5f;
    [Tooltip("달리는 동안 몸을 이만큼(도) 더 돌림 — 달리기 애니가 비스듬하면 조절 (걷기의 Walk Yaw Offset처럼). 음수 = 왼쪽")]
    public float puppetRunYawOffset = 0f;
    private bool puppetRunning = false;    // 퍼펫이 창문 앞을 달려오는 중
    private bool walkFacing = false;       // 창문 앞을 걷는 중(+ 끝에서 armed) — 방향을 애니메이터보다 나중에 다시 씀 (12-24 문워크)
    private bool strike2Done = false;      // STRIKE2는 한 번만
    private Vector3[] runPoints;           // 달리는 길: 창문 시작 → 창문 끝 (창문 앞에서만 — 유저 12-08)
    private float runTimer, runDuration, runLength;

    [Header("상태 플래그")]
    public bool isAudioBroken = false;

    // 상태
    private enum State { Moving, WalkPath, VentJudge, Armed, Gone }
    private State state = State.Moving;

    private float currentWait = 0f;   // 이번 노드에서 기다릴 시간 (랜덤 뽑은 값)
    private int currentNode = 0;
    private float timer = 0f;
    private float walkTimer = 0f;       // 워크패스 경과
    private float gazeGauge = 0f;       // 응시 누적
    private bool beingGazed = false;    // 지금 GazeBox가 닿아있나 (Trigger가 갱신)
    private float armedTimer = 0f;      // armed 후 경과
    private bool walkedTonight = false; // 오늘 밤 창문 워크패스 한 번이라도 했나 (1일차 확정 출현용)

    // R3 환풍구
    private VentOccupancy vent;             // 환풍구 자리 (씬에 없으면 만듦)
    private VentLightReveal reveal;         // 관리실 환풍구에선 불빛에만 보이게
    private bool pendingVent = false;       // 자리는 잡았는데 불빛 켜져 있어서 도착 대기 중
    private bool loggedLightWait = false;   // "불빛 때문에 대기" 로그 한 번만
    private float ventInfiltrationTimer = 0f;   // 침투까지 (셔터 열린 동안 참)
    private float ventHoldTimer = 0f;           // 셔터 유지 (닫힌 동안 참)
    private float ventEarlyLeaveTimer = 0f;     // 조기 이탈 굴림용 (초당)

    // 지금 R3(환풍구 루트)인가 — 창문으로 돌아가면(R1으로 갈아타면) false
    bool OnVentRoute => nodes != null && nodes == routeR3 && routeR3.Length > 0;
    int VentNode => nodes.Length - 1;   // R3의 마지막 노드 = 관리실 환풍구

    void Start()
    {
        if (cctv == null) cctv = FindAnyObjectByType<CCTVController>();
        if (monitor == null) monitor = FindAnyObjectByType<MonitorDisplay>();
        if (audioSystem == null) audioSystem = FindAnyObjectByType<AudioSystem>();
        if (transitionDetector == null) transitionDetector = FindAnyObjectByType<ScreenTransitionDetector>();
        if (jumpscare == null) jumpscare = FindAnyObjectByType<JumpscareOverlay>();
        if (shutter == null) shutter = FindAnyObjectByType<ShutterController>();
        if (windowJumpscare == null) windowJumpscare = FindJumpscareActor("Hyunsoong_Window");
        if (ventJumpscare == null) ventJumpscare = FindJumpscareActor("Hyunsoong_Vent");
        if (puppetJumpscare == null) puppetJumpscare = FindJumpscareActor("Hyunsoong_Puppet");
        vent = VentOccupancy.GetOrCreate();

        // 관리실 환풍구에선 불빛에만 보임 (현우와 같은 방식) — 없으면 자동으로 붙임
        reveal = GetComponent<VentLightReveal>();
        if (reveal == null) reveal = gameObject.AddComponent<VentLightReveal>();
        reveal.shutter = shutter;
        if (animator == null) animator = GetComponentInChildren<Animator>();

        SelectRoute();   // 루트 선택
        if (nodes.Length > 0) MoveToNode(0);

        // 화면 전환 방송 구독 — armed 중이면 즉시 STRIKE1
        if (transitionDetector != null)
            transitionDetector.OnScreenTransition += HandleScreenTransition;
    }

    void OnDestroy()
    {
        if (transitionDetector != null)
            transitionDetector.OnScreenTransition -= HandleScreenTransition;
    }

    void Update()
    {
        if (puppetRunning) { UpdatePuppetRun(); return; }   // STRIKE2: 퍼펫이 달려오는 중 (게임 속 현승은 허공)
        if (AI <= 0) return;   // AI 0 = 비활성 (오늘 밤 안 나옴)

        CheckGuarantee();

        switch (state)
        {
            case State.Moving: UpdateMoving(); break;
            case State.WalkPath: UpdateWalkPath(); break;
            case State.VentJudge: UpdateVentJudge(); break;
            case State.Armed: UpdateArmed(); break;
        }
    }

    // --- 노드 이동 ---
    void UpdateMoving()
    {
        // R3: 관리실 환풍구 자리는 잡았고, 플레이어가 불빛 끄는 순간 도착
        if (pendingVent)
        {
            // 아직 환풍구 밖(화장실)이라 안 보임 → 현우가 오면 바로 비켜줌
            if (vent != null && vent.ShouldYield(this))
            {
                YieldVent();
                return;
            }
            UpdatePendingVent();
            return;
        }

        if (currentNode >= nodes.Length - 1)
        {
            // (안전장치) R3 마지막 노드는 MoveToNode에서 판정을 시작하므로 여기 올 일 없음
            if (OnVentRoute) StartVentJudge();
            else StartWalkPath();
            return;
        }

        // 시작 시각 전 = 허공에서 쉼 (1일차 12~1시 정적 — 허공 대기는 AI와 상관없이 흘러서 따로 막음, §15.31)
        if (currentNode == 0 && testAiOverride < 0 && !GameManager.HasStarted(startHourByNight)) return;

        timer += Time.deltaTime;

        // 허공·착석·기립 = 랜덤 고정 시간
        if (currentNode < fixedNodeCount)
        {
            if (timer >= currentWait)
            {
                timer = 0f;
                Forward();
            }
        }
        // 그 이후 = 엔진B 확률 이동
        else
        {
            // 로비 잠복 중이면 타이머 다 될 때까지 안 움직임
            if (isLurking)
            {
                lurkTimer += Time.deltaTime;
                if (lurkTimer >= lurkDuration)
                {
                    isLurking = false;
                    Debug.Log("★ 현승 로비 잠복 종료 → 이동 재개");
                }
                return;
            }

            if (timer >= CycleTime)
            {
                timer = 0f;
                int roll = Random.Range(0, 20);
                if (roll < AI)
                    DoActionRoll();
            }
        }
    }

    // 한 칸 전진 — R3에서 다음이 관리실 환풍구면 바로 안 가고 자리부터 확인
    void Forward()
    {
        int next = currentNode + 1;
        if (OnVentRoute && next == VentNode)
        {
            TryEnterVent();
            return;
        }
        MoveToNode(next);
    }

    // 1일차 확정 출현: 정해진 시까지 창문에 한 번도 안 왔으면 창문 바로 앞(마지막 노드)으로 보냄 (스태틱 → 곧 워크패스)
    void CheckGuarantee()
    {
        if (walkedTonight || state != State.Moving) return;
        if (GameManager.Night != guaranteeNight || GameManager.Hour < guaranteeHour) return;
        if (nodes == null || nodes.Length == 0) return;

        Debug.Log($"★ 현승 1일차 확정 출현 ({guaranteeHour}시까지 창문에 안 와서 창문으로 보냄)");
        isLurking = false;

        // R3(환풍구)였으면 창문 루트(R1)로 갈아탐 — 확정 출현은 "창문 응시"를 배우는 것 (테스트로 1일차에 R3를 켰을 때 대비)
        if (OnVentRoute)
        {
            pendingVent = false;
            loggedLightWait = false;
            if (vent != null) vent.Release(this);
            nodes = routeR1;
        }

        MoveToNode(nodes.Length - 1);   // 다음 프레임 UpdateMoving이 워크패스 시작
    }

    // 그날 허용된 루트 중 하나를 랜덤 선택
    void SelectRoute()
    {
        // R3(환풍구)는 "가끔만" — 먼저 밤별 확률 주사위, 실패하면 나머지 루트 중 랜덤 (기획서 §2)
        if (routeR3 != null && routeR3.Length >= 2 && Random.value < R3Chance)
        {
            nodes = routeR3;
            Debug.Log("현승 루트 선택: R3 (환풍구)");
            return;
        }

        int night = GameManager.Night;
        var allowed = new System.Collections.Generic.List<Transform[]>();
        allowed.Add(routeR1);                                  // R1은 항상
        if (night >= 2 && routeR2 != null && routeR2.Length > 0)
            allowed.Add(routeR2);                              // 2밤부터 R2
        if (night >= 2 && routeR4 != null && routeR4.Length > 0)
            allowed.Add(routeR4);                              // 2밤부터 R4
        if (night >= 3 && routeR1p != null && routeR1p.Length > 0)
            allowed.Add(routeR1p);      // ← 3밤부터 로비 잠복

        nodes = allowed[Random.Range(0, allowed.Count)];

        // string routeName = nodes == routeR1 ? "R1"
        //                  : nodes == routeR2 ? "R2"
        //                  : nodes == routeR4 ? "R4(창고)"
        //                  : "R1'(로비잠복)";
        // Debug.Log($"현승 루트 선택: {routeName} (밤 {night})");
    }

    void MoveToNode(int index)
    {
        walkFacing = false;   // 지점으로 가면 그 지점(자세) 방향
        currentNode = index;
        transform.position = nodes[index].position;
        transform.rotation = nodes[index].rotation;
        ApplyNodePose(nodes[index]);   // 그 지점 자세로 (12-05)

        bool atRoomVent = OnVentRoute && index == VentNode;
        if (reveal != null) reveal.inRoomVent = atRoomVent;   // 관리실 환풍구에선 불빛에만 보임
        Debug.Log($"현승 이동 → 노드 {index} ({nodes[index].name})");   // 이동할 때만 (매 프레임 아님)

        // 허공(0)은 안 보이니 스태틱 X. 노드1(착석)부터 = 등장 지직. (관리실 환풍구 도착 = 화장실에서 사라지는 순간도 지직 — 현우와 같음)
        if (index > 0)
        {
            if (monitor != null) monitor.GhostMoveStatic();
        }

        // 창고 노드면 와당탕 소리 (CAM02 소리만)
        if (storageNode != null && nodes[index] == storageNode)
        {
            Debug.Log("와장창소리");
            // TODO: phase 8 소리 재생 시스템
        }

        // 로비 도착 → 잠복 시작
        if (lobbyNode != null && nodes[index] == lobbyNode)
        {
            isLurking = true;
            lurkTimer = 0f;
            lurkDuration = Random.Range(lobbyLurkMin, lobbyLurkMax);
            Debug.Log($"★ 현승 로비 잠복 시작 ({lurkDuration:F1}초)");
        }

        // 고정 노드(허공/착석/기립)면 배열에서 랜덤 대기시간
        if (index < fixedNodeCount && index < fixedNodeWaits.Length)
            currentWait = Random.Range(fixedNodeWaits[index].x, fixedNodeWaits[index].y);

        // 관리실 환풍구 도착 = 바로 셔터 판정 시작
        if (atRoomVent) StartVentJudge();

        // TODO: 이동 사운드 / 착석·기립 애니
    }

    // --- R3: 관리실 환풍구 들어가기 ---
    // 자리(VentOccupancy)부터 확인 → 막혔으면 창문으로 돌아감 / 비었으면 자리 잡고 불빛 확인
    void TryEnterVent()
    {
        if (vent != null && !vent.TryEnter(this, ventPriority, false))   // false = 기다리지 않음
        {
            string why = (vent.Occupant != null) ? $"환풍구 막힘 ({vent.Occupant.name} 사용 중)"
                                                 : "환풍구 막힘 (비운 뒤 간격 / 현우 대기 중)";
            DetourToWindow(why);   // 돌아갈 길 없으면 이번엔 제자리 (다음 굴림에 다시 시도)
            return;
        }

        pendingVent = true;
        UpdatePendingVent();   // 바로 한 번 확인 (불빛 안 보고 있으면 이번 프레임에 도착)
    }

    // 자리는 잡았음 — 플레이어가 불빛으로 보고 있으면 끄는 순간 도착 ("눈앞에서 나타나면 안 됨", 현우와 같음)
    void UpdatePendingVent()
    {
        if (VentLightReveal.PlayerSeesVent(shutter))
        {
            if (!loggedLightWait)
            {
                loggedLightWait = true;
                Debug.Log("현승: 불빛 켜져 있어서 환풍구 도착 대기 (끄는 순간 도착)");
            }
            return;
        }

        pendingVent = false;
        loggedLightWait = false;
        MoveToNode(VentNode);
    }

    // 창문으로 돌아감: R3의 화장실 노드(관리실 환풍구 바로 앞)를 R1에서 찾아서 R1 뒷부분으로 갈아탐
    // (화장실 → 세로복도 → 창문). R3 화장실 노드가 R1에 없으면 돌아갈 길이 없음 → false
    bool DetourToWindow(string why)
    {
        int bathIndex = VentNode - 1;   // ⚠️ nodes가 아직 R3일 때 계산
        Transform bath = (bathIndex >= 0) ? nodes[bathIndex] : null;
        int idx = (routeR1 != null && bath != null) ? System.Array.IndexOf(routeR1, bath) : -1;
        if (idx < 0 || idx >= routeR1.Length - 1)
        {
            Debug.Log($"현승: {why} — 그런데 돌아갈 길 없음 (R3 화장실 노드가 R1에 없음)");
            return false;
        }

        Debug.Log($"★ 현승: {why} → 창문으로 돌아감");
        nodes = routeR1;
        MoveToNode(idx + 1);
        return true;
    }

    // 현우가 와서 환풍구를 비켜줌 → 창문으로 (현우 우선, 유저 요청)
    // 부르는 곳: 화장실에서 불빛 대기 중(안 보임) / 환풍구 판정 중 + 플레이어가 못 봄(불빛 꺼짐 또는 셔터 닫힘 — 격퇴랑 똑같이 보임)
    // armed면 안 부름 — 침투 성공한 벌(STRIKE1)은 그대로 받음 (현우가 와도 공짜로 빠져나갈 수 없게)
    void YieldVent()
    {
        pendingVent = false;
        loggedLightWait = false;
        state = State.Moving;
        timer = 0f;

        bool moved = DetourToWindow("현우가 와서 환풍구 비켜줌");   // nodes가 R3일 때 먼저 (화장실 노드 찾기)
        if (vent != null) vent.Release(this);                       // 자리 넘김 (비운 뒤 간격 7초 뒤 현우 들어옴)
        if (!moved) ResetToStart();                                 // 돌아갈 길 없으면 처음으로
    }

    // --- R3: 셔터 판정 A (현우와 같은 방식) ---
    void StartVentJudge()
    {
        state = State.VentJudge;
        ventInfiltrationTimer = 0f;
        ventHoldTimer = 0f;
        ventEarlyLeaveTimer = 0f;
        Debug.Log("★ 현승 관리실 환풍구 도착! 셔터 판정 시작 (R3)");
    }

    void UpdateVentJudge()
    {
        // 현우 우선: 현우가 오면 비켜줌 — 단 플레이어가 환풍구를 보고 있으면(불빛 켜짐 + 셔터 열림) 끌 때까지 그대로
        if (vent != null && vent.ShouldYield(this) && !VentLightReveal.PlayerSeesVent(shutter))
        {
            YieldVent();
            return;
        }

        bool shutterClosed = (shutter != null) && shutter.isShutterClosed;

        if (shutterClosed)
        {
            // 셔터 닫힘: 침투타이머 정지(그대로), 유지타이머 참
            ventHoldTimer += Time.deltaTime;

            // 조기 이탈 굴림 (초당 1회)
            ventEarlyLeaveTimer += Time.deltaTime;
            if (ventEarlyLeaveTimer >= 1f)
            {
                ventEarlyLeaveTimer = 0f;
                if (Random.value < ventEarlyLeaveChance)
                {
                    VentRepel("조기 이탈(운)");
                    return;
                }
            }

            // 유지 성공 → 격퇴
            if (ventHoldTimer >= ventHoldRequired)
            {
                VentRepel($"{ventHoldRequired:F0}초 유지 성공");
                return;
            }
        }
        else
        {
            // 셔터 열림: 유지타이머 리셋, 침투타이머 참
            ventHoldTimer = 0f;
            ventEarlyLeaveTimer = 0f;

            ventInfiltrationTimer += Time.deltaTime;
            if (ventInfiltrationTimer >= ventInfiltrationLimit)
            {
                // 창문과 같은 armed — 화면 전환 즉시 OR armedAutoDelay 뒤 자동 STRIKE1
                state = State.Armed;
                armedTimer = 0f;
                Debug.Log($"현승 ARMED (환풍구 침투) — 화면 전환 시 즉시 / 안 해도 {armedAutoDelay:F0}초 뒤 STRIKE1");
            }
        }
    }

    // 격퇴: 셔터 닫혀 있어서 사라지는 게 안 보임 → 처음으로 (루트 다시 뽑음)
    void VentRepel(string reason)
    {
        Debug.Log($"★ 현승 환풍구 격퇴! 쿵쿵 ({reason})");
        // TODO: 쿵쿵 사운드 (Phase 8 — 비운 뒤 간격 7초가 이 소리 자리)
        ResetToStart();
    }

    // --- 창문 워크패스 ---
    void StartWalkPath()
    {
        state = State.WalkPath;
        walkTimer = 0f;
        gazeGauge = 0f;
        walkedTonight = true;
        if (!string.IsNullOrEmpty(walkPose)) PlayPose(walkPose);   // 창문 앞을 걸어서 지나감 (12-05)
        walkFacing = faceWalkDirection && windowStart != null && windowEnd != null;
        if (walkFacing) transform.rotation = WalkRotation(transform.rotation);
    }

    // 걷는 방향은 애니메이터가 끝난 뒤에 다시 씀 (12-24 유저 "문워크처럼 반대 방향 보며 걸음"):
    //   자세 애니(Stand1·Sit 등)가 현승 자체 회전 키를 갖고 있어서, 그 키가 없는 Walk 상태에선
    //   애니메이터가 회전 기본값(씬에 놓인 방향)을 매 프레임 써 넣음(Write Defaults) → Update에서 돌려 놔도 덮어써졌음
    void LateUpdate()
    {
        if (walkFacing) transform.rotation = WalkRotation(transform.rotation);
    }

    // 걷는 방향(창문 시작 → 끝)을 보는 회전 + 걷기 애니 엉덩이 틀어짐 보정 (미리보기도 같이 씀)
    Quaternion WalkRotation(Quaternion fallback)
    {
        Vector3 dir = windowEnd.position - windowStart.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-4f) return fallback;
        return Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, walkYawOffset, 0f);
    }

    // --- 위치별 자세 (12-05) ---
    // 지점에 맞는 자세 (목록에 없거나 비었으면 Default Pose)
    void ApplyNodePose(Transform node)
    {
        string pose = defaultPose;
        if (nodePoses != null)
            foreach (var np in nodePoses)
                if (np != null && np.node == node) { if (!string.IsNullOrEmpty(np.pose)) pose = np.pose; break; }
        PlayPose(pose);
    }

    // 애니메이터 상태로 바로 (1프레임짜리 자세면 그 자세로 딱) — 이름이 틀리면 한 번만 경고
    void PlayPose(string pose)
    {
        if (animator == null || string.IsNullOrEmpty(pose)) return;
        int hash = Animator.StringToHash(pose);
        if (!animator.HasState(0, hash))
        {
            if (warnedPoses.Add(pose))
                Debug.LogWarning($"현승 자세: 애니메이터에 '{pose}' 상태가 없음 — Node Poses / Default Pose / Walk Pose의 이름을 컨트롤러 상태 이름과 똑같이 (대소문자도)");
            return;
        }
        animator.Play(hash, 0, 0f);
    }

    // ⋮ 위치별 자세 목록 채우기 — 루트에 쓰이는 지점 전부 (이미 적어 둔 자세는 그대로, 새 지점은 이름으로 짐작)
    [ContextMenu("위치별 자세 목록 채우기")]
    void FillNodePoses()
    {
        var list = new System.Collections.Generic.List<NodePose>();
        var seen = new System.Collections.Generic.HashSet<Transform>();
        var old = new System.Collections.Generic.Dictionary<Transform, string>();
        if (nodePoses != null) foreach (var np in nodePoses) if (np != null && np.node != null) old[np.node] = np.pose;

        void Add(Transform n)
        {
            if (n == null || !seen.Add(n)) return;
            string pose = old.TryGetValue(n, out var p) ? p : GuessPose(n.name);
            list.Add(new NodePose { node = n, pose = pose });
        }
        foreach (var route in new[] { routeR1, routeR2, routeR3, routeR4, routeR1p })
            if (route != null) foreach (var n in route) Add(n);
        Add(lobbyNode); Add(storageNode); Add(windowStart);

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "현승 위치별 자세 목록");
#endif
        nodePoses = list.ToArray();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        var lines = new System.Collections.Generic.List<string>();
        foreach (var np in nodePoses) lines.Add($"{np.node.name} → {(string.IsNullOrEmpty(np.pose) ? $"(기본 {defaultPose})" : np.pose)}");
        Debug.Log("현승 위치별 자세 목록 (이름으로 짐작한 건 확인해 줘, 씬 저장 잊지 말기):\n" + string.Join("\n", lines));
    }

#if UNITY_EDITOR
    // === 자세 미리보기 (편집 모드, 12-05 — 지점마다 높이 맞추기) ===
    //   현승을 지점에 그 자세로 세워 봄 → 모델을 위아래로 옮겨 바닥·의자에 맞춤 → "지금 자리를 이 지점에 저장"
    //   (지점들이 예전 임시 캡슐 기준 높이라 리깅 모델이 떠 있거나 묻힘 — 복도 바닥은 프리팹 안이라 숫자로 못 맞춤)
    //   창문 시작·끝은 걷기 자세로. HS_Movepoint 밖 지점(현우와 같이 쓰는 관리실 환풍구 등)은 저장 안 함
    [Header("자세 미리보기 (편집 모드) — 확인용")]
    public int previewIndex = -1;
    private bool previewing = false;
    private Vector3 previewHomePos;
    private Quaternion previewHomeRot;
    private System.Collections.Generic.List<(Transform t, Vector3 p, Quaternion r, Vector3 s)> previewBones;

    System.Collections.Generic.List<Transform> PreviewNodes()
    {
        var list = new System.Collections.Generic.List<Transform>();
        void Add(Transform n) { if (n != null && !list.Contains(n) && !n.name.ToLowerInvariant().Contains("void")) list.Add(n); }
        foreach (var route in new[] { routeR1, routeR2, routeR3, routeR4, routeR1p })
            if (route != null) foreach (var n in route) Add(n);
        Add(lobbyNode); Add(storageNode); Add(windowStart); Add(windowEnd);
        return list;
    }

    string PoseFor(Transform node)
    {
        if ((node == windowStart || node == windowEnd) && !string.IsNullOrEmpty(walkPose)) return walkPose;
        string pose = defaultPose;
        if (nodePoses != null)
            foreach (var np in nodePoses)
                if (np != null && np.node == node) { if (!string.IsNullOrEmpty(np.pose)) pose = np.pose; break; }
        return pose;
    }

    // 애니메이터 컨트롤러에서 상태 이름으로 클립 찾아 첫 프레임 자세로
    bool SamplePose(string pose)
    {
        var anim = animator != null ? animator : GetComponentInChildren<Animator>();
        var ctrl = anim != null ? anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
        if (ctrl == null || string.IsNullOrEmpty(pose)) return false;
        foreach (var st in ctrl.layers[0].stateMachine.states)
            if (st.state.name == pose && st.state.motion is AnimationClip clip) { clip.SampleAnimation(anim.gameObject, 0f); return true; }
        return false;
    }

    [ContextMenu("자세 미리보기: 다음 지점")]
    void PreviewNext()
    {
        if (Application.isPlaying) { Debug.Log("현승 미리보기: 플레이 중이 아닐 때만"); return; }
        var list = PreviewNodes();
        if (list.Count == 0) { Debug.LogWarning("현승 미리보기: 지점이 없음 (루트를 먼저 채울 것)"); return; }
        if (!previewing)
        {
            previewing = true;
            previewHomePos = transform.position;
            previewHomeRot = transform.rotation;
            previewBones = new System.Collections.Generic.List<(Transform, Vector3, Quaternion, Vector3)>();
            foreach (var b in GetComponentsInChildren<Transform>(true)) previewBones.Add((b, b.localPosition, b.localRotation, b.localScale));
            previewIndex = -1;
        }
        previewIndex = (previewIndex + 1) % list.Count;
        var node = list[previewIndex];
        UnityEditor.Undo.RecordObject(transform, "현승 자세 미리보기");
        Quaternion rot = node.rotation;
        if ((node == windowStart || node == windowEnd) && faceWalkDirection && windowStart != null && windowEnd != null)
            rot = WalkRotation(rot);
        transform.SetPositionAndRotation(node.position, rot);
        string pose = PoseFor(node);
        bool ok = SamplePose(pose);
        UnityEditor.Selection.activeGameObject = gameObject;
        UnityEditor.SceneView.lastActiveSceneView?.Frame(new Bounds(node.position + Vector3.up, Vector3.one * 3f), false);
        Debug.Log($"현승 미리보기 {previewIndex + 1}/{list.Count}: {node.name} — 자세 {pose}{(ok ? "" : " (상태를 못 찾음)")}\n" +
                  "→ 현승(이 오브젝트)을 위아래로 옮겨 발이 바닥에(앉는 자세는 엉덩이가 의자에) 닿게 → ⋮ \"자세 미리보기: 지금 자리를 이 지점에 저장\"");
    }

    [ContextMenu("자세 미리보기: 지금 자리를 이 지점에 저장")]
    void PreviewSave()
    {
        if (!previewing || previewIndex < 0) { Debug.Log("현승 미리보기: 먼저 \"다음 지점\"으로 세워 볼 것"); return; }
        var list = PreviewNodes();
        if (previewIndex >= list.Count) return;
        var node = list[previewIndex];
        Transform hsParent = (routeR1 != null && routeR1.Length > 0 && routeR1[0] != null) ? routeR1[0].parent : null;
        if (hsParent != null && node.parent != hsParent)
        {
            Debug.LogWarning($"현승 미리보기: {node.name}은 HS_Movepoint 밖 지점(다른 귀신과 같이 씀)이라 저장 안 함 — 필요하면 직접 옮길 것");
            return;
        }
        UnityEditor.Undo.RecordObject(node, "현승 지점 높이 저장");
        Vector3 before = node.position;
        node.position = transform.position;
        if (node != windowStart && node != windowEnd) node.rotation = transform.rotation;   // 창문은 걷는 방향을 코드가 정하니 위치만
        UnityEditor.EditorUtility.SetDirty(node);
        Debug.Log($"현승 지점 저장: {node.name} y {before.y:F2} → {node.position.y:F2} (씬 저장 잊지 말기)");
    }

    [ContextMenu("자세 미리보기: 끝 (원래 자리로)")]
    void PreviewEnd()
    {
        if (!previewing) return;
        UnityEditor.Undo.RecordObject(transform, "현승 자세 미리보기 끝");
        transform.SetPositionAndRotation(previewHomePos, previewHomeRot);
        if (previewBones != null)
            foreach (var (t, p, r, s) in previewBones)
                if (t != null) { t.localPosition = p; t.localRotation = r; t.localScale = s; }
        previewing = false;
        previewIndex = -1;
        Debug.Log("현승 미리보기 끝 — 원래 자리·자세로 (씬 저장 잊지 말기)");
    }
#endif

    // 지점 이름으로 자세 짐작 (유저가 만든 상태 이름: Sit·Stand1·Stand2·Bathroom·UpCoridor·VentHang)
    static string GuessPose(string nodeName)
    {
        string n = nodeName.ToLowerInvariant();
        if (n.Contains("desk")) return "Sit";
        if (n.Contains("bathroom")) return "Bathroom";
        if (n.Contains("upper")) return "UpCoridor";
        if (n.Contains("vent")) return "VentHang";
        if (n.Contains("r1_stand")) return "Stand1";
        if (n.Contains("r2_stand")) return "Stand2";
        return "";
    }

    void UpdateWalkPath()
    {
        walkTimer += Time.deltaTime;
        float t = walkTimer / WalkPathTime;
        if (windowStart != null && windowEnd != null)
            transform.position = Vector3.Lerp(windowStart.position, windowEnd.position, t);

        bool cctvDown = (cctv == null) || !cctv.isCameraDown;
        bool gazingNow = beingGazed && cctvDown;

        if (gazingNow)
            gazeGauge += gazeFillSpeed * Time.deltaTime;
        else
            gazeGauge -= gazeDrainSpeed * Time.deltaTime;
        gazeGauge = Mathf.Clamp(gazeGauge, 0f, gazeRequired);

        if (gazeGauge >= gazeRequired)
        {
            Disappear();
        }
        else if (walkTimer >= WalkPathTime)
        {
            state = State.Armed;
            armedTimer = 0f;
            Debug.Log($"현승 ARMED (화면 전환 시 즉시 / 안 해도 {armedAutoDelay:F0}초 뒤 STRIKE1)");
        }
    }

    // --- armed: 둘 중 먼저 오는 쪽으로 STRIKE1 (창문·환풍구 공용) ---
    //  ① 화면 전환(CCTV·패널 올림/내림, 환기 흐려짐) → 즉시 (HandleScreenTransition)
    //  ② 아무것도 안 해도 armedAutoDelay 지나면 자동 → "가만히 버티면 안 터지는" 구멍 없음
    // CCTV/패널 보고 있었으면 jumpscare.Play()가 강제로 정면 복귀시킴.
    void UpdateArmed()
    {
        armedTimer += Time.deltaTime;
        if (armedTimer >= armedAutoDelay)
        {
            Debug.Log("현승 armed 시간 초과 → 자동 STRIKE1");
            Strike1();
        }
    }

    void HandleScreenTransition()
    {
        if (!enabled) return;
        if (state == State.Armed)
            Strike1();
    }

    void Disappear()
    {
        Debug.Log("현승 응시 성공 → 공부방1 복귀");
        ResetToStart();
    }

    void ResetToStart()
    {
        state = State.Moving;
        currentNode = 0;
        timer = 0f;
        walkTimer = 0f;
        gazeGauge = 0f;

        isLurking = false;
        lurkTimer = 0f;

        // R3: 사건 끝 → 환풍구 자리 비움 (환풍구에 없었어도 안전)
        pendingVent = false;
        loggedLightWait = false;
        if (vent != null) vent.Release(this);

        SelectRoute();
        MoveToNode(0);
    }

    void Strike1()
    {
        bool atVent = OnVentRoute && currentNode == VentNode;   // 관리실 환풍구에서 당함 (아니면 창문)
        Debug.Log($"★★ 현승 STRIKE1! ({(atVent ? "환풍구" : "창문")}) 점프스케어 → 오디오 고장");
        PlayStrike1Jumpscare(atVent);
        if (audioSystem != null) audioSystem.BreakAudio();
        ResetToStart();   // 게임 속 현승은 같은 프레임에 허공으로 → 점프스케어용 현승만 보임
    }

    // STRIKE1 점프스케어 (12-08, 구현노트 §15.39): 덮친 곳(창문/환풍구)의 점프스케어용 현승이 있으면 3D
    //   (그쪽으로 고개 휙 → 덮침 → 색 반전 잔상 = 화면 전환 → 연호 연쇄), 없으면 예전 빨간 화면
    //   비즉사라서 Lethal은 코드가 항상 끔 (체크를 잘못해도 GAME OVER로 안 가게)
    void PlayStrike1Jumpscare(bool atVent)
    {
        JumpscareActor actor = atVent ? ventJumpscare : windowJumpscare;
        if (actor != null)
        {
            actor.lethal = false;
            if (JumpscareDirector.GetOrCreate().Play(actor)) return;
        }
        if (jumpscare != null) jumpscare.Play();
    }

    // 씬에서 Ghost Id로 점프스케어용 현승 찾기 (대소문자·앞뒤 공백 무시, 꺼진 오브젝트도)
    static JumpscareActor FindJumpscareActor(string id)
    {
        string want = id.Trim().ToLowerInvariant();
        foreach (var act in FindObjectsByType<JumpscareActor>(FindObjectsInactive.Include))
            if (act.ghostId != null && act.ghostId.Trim().ToLowerInvariant() == want) return act;
        return null;
    }

    public void Strike2()
    {
        if (strike2Done) return;
        strike2Done = true;
        Debug.Log("☠☠☠ 현승 STRIKE2 - 퍼펫 즉사! 게임오버");

        // 게임 속 현승은 허공으로 — 창문 등에 서 있다가 퍼펫과 둘이 보이지 않게 (12-08)
        ResetToStart();

        // 시계 멈춤 = 6시가 와도 못 삶 (달리는 1초 남짓 동안에도)
        if (GameManager.Instance != null)
            GameManager.Instance.GameOver("현승퍼펫");

        // 3D 점프스케어 (12-08 유저, 구현노트 §15.45): 퍼펫이 창문 앞을 달려온 뒤(Update) → 퍼펫 쪽으로 고개 휙 → 덮침
        //   → 하얗게 → 스태틱 영상 → GAME OVER (NightFlow가 끝까지 기다림 — 윤석과 같음). 달리는 동안 조작은 그대로(유저)
        //   달리는 길 = 창문 워크패스와 같은 무브포인트 (창문 시작 → 창문 끝)
        if (puppetJumpscare != null)
        {
            puppetJumpscare.lethal = true;   // 퍼펫은 언제나 즉사 (Lethal 체크를 깜빡해도)
            if (StartPuppetRun()) return;    // 달리기 → 끝나면 UpdatePuppetRun이 덮침
            enabled = false;
            if (JumpscareDirector.GetOrCreate().Play(puppetJumpscare)) return;
        }
        enabled = false;
        if (jumpscare != null) jumpscare.PlayGameOver();   // 퍼펫이 없으면 예전 보라 화면
    }

    // 퍼펫 달리기 시작 (유저 12-08): 창문 워크패스와 같은 길(창문 시작 → 창문 끝)만 달림 → 끝나면 퍼펫을 놓은 자리에서 덮침
    //   (덮치는 자리까지 이어 달리기는 해 봤다가 유저가 되돌림 — 덮치는 건 환풍구식으로). 못 하면 false
    bool StartPuppetRun()
    {
        if (string.IsNullOrEmpty(puppetRunState) || windowStart == null || windowEnd == null || puppetRunSpeed <= 0f) return false;
        if (!puppetJumpscare.BeginPreRun(puppetRunState)) return false;

        runPoints = new[] { windowStart.position, windowEnd.position };
        runLength = 0f;
        for (int i = 1; i < runPoints.Length; i++) runLength += Vector3.Distance(runPoints[i - 1], runPoints[i]);
        runDuration = runLength / puppetRunSpeed;
        runTimer = 0f;
        PlaceOnRun(0f);

        puppetRunning = true;
        JumpscareDirector.GetOrCreate().ExpectLethal();   // 달리는 동안 GAME OVER 화면이 먼저 뜨지 않게
        Debug.Log($"☠ 퍼펫 현승 — 창문 앞을 달려 지나감 ({runLength:F1}m, {runDuration:F1}초) → 덮침");
        return true;
    }

    // 달리는 중 → 창문 끝에 닿으면 바로 덮침 (점프스케어는 퍼펫을 씬에 놓은 자리·자세에서 시작)
    void UpdatePuppetRun()
    {
        runTimer += Time.deltaTime;
        float traveled = Mathf.Min(runTimer * puppetRunSpeed, runLength);
        PlaceOnRun(traveled);
        if (traveled < runLength) return;

        Debug.Log($"☠ 퍼펫 달리기 끝 — 덮치기 직전 달리기 애니: {puppetJumpscare.CurrentAnimFrameText()}");   // 모션 이어 맞추기용 (유저)
        puppetRunning = false;
        enabled = false;
        var director = JumpscareDirector.GetOrCreate();
        if (director.IsPlaying) puppetJumpscare.Hide();   // 다른 잔상 재생 중이면 숨겨 두고 그 뒤에 이어서 (즉사가 우선)
        if (!director.Play(puppetJumpscare) && jumpscare != null) jumpscare.PlayGameOver();
    }

    // 달린 거리(m) → 그 구간 위의 자리 + 그 구간 방향을 봄 (꺾이는 곳에서 몸도 같이 꺾임)
    void PlaceOnRun(float traveled)
    {
        for (int i = 1; i < runPoints.Length; i++)
        {
            Vector3 a = runPoints[i - 1], b = runPoints[i];
            float len = Vector3.Distance(a, b);
            bool last = i == runPoints.Length - 1;
            if (traveled > len && !last) { traveled -= len; continue; }   // 다음 구간으로

            Vector3 pos = len > 1e-4f ? Vector3.Lerp(a, b, Mathf.Clamp01(traveled / len)) : b;
            Vector3 dir = b - a;
            dir.y = 0f;
            Quaternion rot = dir.sqrMagnitude > 1e-4f
                ? Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, puppetRunYawOffset, 0f)
                : puppetJumpscare.transform.rotation;
            puppetJumpscare.transform.SetPositionAndRotation(pos, rot);
            return;
        }
    }

    // 테스트: 오디오 고장 32초를 안 기다리고 바로 퍼펫 즉사 (플레이 중 컴포넌트 ⋮ 메뉴)
    [ContextMenu("테스트: STRIKE2 (퍼펫 즉사)")]
    void TestStrike2()
    {
        if (!Application.isPlaying) { Debug.Log("플레이 중에 눌러야 함"); return; }
        Strike2();
    }

    // ⋮ 메뉴를 누른 직후엔 편집기 때문에 한 프레임이 0.33초쯤 길어짐 → 달리기 끝 프레임·렉을 볼 땐 2초 뒤로 (12-08)
    [ContextMenu("테스트: 2초 뒤 STRIKE2 (퍼펫 즉사)")]
    void TestStrike2Delayed()
    {
        if (!Application.isPlaying) { Debug.Log("플레이 중에 눌러야 함"); return; }
        Debug.Log("현승: 2초 뒤 STRIKE2 (그 사이 게임 화면을 클릭해 두기)");
        Invoke(nameof(TestStrike2), 2f);
    }

    // 달리는 도중 꺼지면(방전 암전 등) 퍼펫도 숨김 — 창문 앞에 멈춘 채 남지 않게
    void OnDisable()
    {
        if (!puppetRunning) return;
        puppetRunning = false;
        if (puppetJumpscare != null) puppetJumpscare.Hide();
    }

    void DoActionRoll()
    {
        int total = weightForward + weightStay + weightRetreat;
        int r = Random.Range(0, total);

        if (r < weightForward)
        {
            Forward();                                    // 전진 (R3 환풍구 앞이면 자리부터 확인)
        }
        else if (r < weightForward + weightStay)
        {
            // 멈춤
        }
        else
        {
            // 후퇴 (허공/착석/기립 구간으로는 안 돌아감)
            if (currentNode > fixedNodeCount)
                MoveToNode(currentNode - 1);
        }
    }

    public void SetGazed(bool value)
    {
        beingGazed = value;
    }

    // ================= 새 맵 적용 (12-02 — 에디터에서 한 번, 구현노트 §15.40) =================
    // Inspector ⋮ → "새 맵(12-02)으로 루트 채우기": HS_Movepoint 아래 노드를 이름으로 찾아서 루트 5개를 새로 채움
    //   새로 필요한 노드 = 윗복도 하나 (이름에 "Upper"나 "윗복도"가 들어가면 됨). 관리실 환풍구는 지금 R3 마지막 노드 그대로(없으면 HW_VEnt)
    //   하나라도 못 찾으면 아무것도 안 바꿈. Ctrl+Z로 되돌릴 수 있음. 누른 뒤 씬 저장(Ctrl+S)
    [ContextMenu("새 맵(12-02)으로 루트 채우기")]
    void ApplyNewMapRoutes()
    {
        if (Application.isPlaying) { Debug.LogWarning("현승: 플레이 중이 아닐 때 눌러야 씬에 저장됨"); return; }

        Transform parent = (routeR1 != null && routeR1.Length > 0 && routeR1[0] != null) ? routeR1[0].parent : null;
        if (parent == null) { var go = GameObject.Find("HS_Movepoint"); if (go != null) parent = go.transform; }
        if (parent == null) { Debug.LogError("현승: HS_Movepoint를 못 찾음 — 루트 안 바꿈"); return; }

        var missing = new System.Collections.Generic.List<string>();
        // 이름이 똑같은 노드 (Hs_Bathroom과 Hs_Bathroom_Inside가 헷갈리지 않게 정확히 비교)
        Transform Exact(string name)
        {
            foreach (Transform c in parent)
                if (string.Equals(c.name.Trim(), name, System.StringComparison.OrdinalIgnoreCase)) return c;
            missing.Add(name);
            return null;
        }
        // 이름에 이 글자가 들어간 노드 (윗복도 — 유저가 새로 만든 이름 그대로 받게: "Upper" 또는 "윗복도")
        Transform Contains(string key, string key2, string label)
        {
            foreach (Transform c in parent)
            {
                string n = c.name.ToLowerInvariant();
                if (n.Contains(key) || n.Contains(key2)) return c;
            }
            missing.Add(label);
            return null;
        }

        Transform voidN  = Exact("Hs_Void");
        Transform desk   = Exact("Hs_R1_Desk");
        Transform stand  = Exact("Hs_R1_Stand");
        Transform upper  = Contains("upper", "윗복도", "윗복도 노드(이름에 Upper 또는 윗복도)");
        Transform r2     = Exact("Hs_R2_Stand");
        Transform r2Vent = Exact("Hs_R2_VentIn");
        Transform qm     = Exact("Hs_Quridoor_M");
        Transform bath   = Exact("Hs_Bathroom");
        Transform bathIn = Exact("Hs_Bathroom_Inside");
        Transform qd     = Exact("Hs_Quridoor_D");
        Transform lobby  = lobbyNode != null ? lobbyNode : Exact("Hs_Lobby");
        Transform store  = storageNode != null ? storageNode : Exact("Hs_StorageRoom");
        Transform window = windowStart != null ? windowStart : Exact("Hs_SecurityR_Start");
        Transform vent   = (routeR3 != null && routeR3.Length > 0) ? routeR3[routeR3.Length - 1] : null;
        if (vent == null) { var v = GameObject.Find("HW_VEnt"); if (v != null) vent = v.transform; else missing.Add("관리실 환풍구(HW_VEnt)"); }

        if (missing.Count > 0)
        {
            Debug.LogError("현승: 노드를 못 찾아서 루트 안 바꿈 — " + string.Join(", ", missing));
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "현승 새 맵 루트");
#endif
        routeR1  = new[] { voidN, desk, stand, qm, bath, bathIn, qm, qd, window };                   // 1일~
        routeR2  = new[] { voidN, desk, stand, upper, r2, qm, bath, bathIn, qm, qd, window };        // 2일~ 우회
        routeR3  = new[] { voidN, desk, stand, upper, r2, r2Vent, bathIn, vent };                    // 3일~ 15% 환풍구
        routeR4  = new[] { voidN, desk, stand, qm, store, qd, window };                              // 2일~ 창고 → 뒷문
        routeR1p = new[] { voidN, desk, stand, upper, lobby, upper, r2, qm, qd, window };            // 3일~ 로비 잠복
        lobbyNode = lobby;
        storageNode = store;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif

        string Names(Transform[] r) => string.Join(" → ", System.Array.ConvertAll(r, t => t.name));
        Debug.Log("현승 새 맵 루트 채움 (씬 저장 잊지 말기):\n" +
                  "R1  " + Names(routeR1) + "\nR2  " + Names(routeR2) + "\nR3  " + Names(routeR3) +
                  "\nR4  " + Names(routeR4) + "\nR1' " + Names(routeR1p));
    }
}
