using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 전기실 미니게임 (시스터 로케이션 브레이커 룸식) — 구현노트 §15.26~27, 기획서 §6
//
// [1단계 — 지금] 3일차판
//   - 조작: 마우스를 화면 아래로 "새로" 내리면 패널 올림/내림 (CCTV와 같은 조작)
//           방을 볼 땐 경비실처럼 시선이 마우스를 따라 살짝 움직임 (유저 11-27 — 양끝 회전은 불편해서 바꿈)
//           패널은 패널 쪽(panelYaw ± panelOpenTolerance)을 보고 있을 때만 열림 → 윤석 쪽을 보는 중엔 못 엶 (유저 11-27)
//   - 패널 올림 = 카메라가 브레이커 상자 앞으로(panelView) / 내림 = 방 전경(roomView)
//   - 패널이 다 올라온 동안 "왼쪽 버튼을 누른 채 RESTART 위에 마우스가 있으면" 수리 (holdTime초) — 원작처럼:
//     다른 데서 누르고 끌어와도 오르고, 누른 채 벗어나면 내려가고, 다시 올리면 또 오름 (유저 11-27)
//     → 버튼 이벤트(누른 버튼만 기억)를 안 쓰고, 매 프레임 "왼쪽 버튼 눌림 + 지금 마우스 아래 브레이커"를 직접 확인
//     퍼센트 글자: RESTART → 0%~99% (실시간) → 다 고치면 Complete
//   - 마우스 아래가 아닌(안 누르고 있는) 브레이커는 패널을 열었든 닫았든 조금씩 깎임 (decayPerSecond %/초, 유저 11-27)
//   - 브레이커 전부 수리해야 "나가기" 버튼이 켜짐 (유저: 전부 고쳐야 전기 돌아오고 나갈 수 있음)
//   - 방은 어둡고, 가끔 스파크가 번쩍 → 그 순간에만 윤석이 보임 (지금은 뒤에 서 있기만 — 3일차판)
// [2단계 — 4일차~ (구현노트 §15.28, 유저 결정 11-27)]
//   - 위험도(0~100, 숨겨진 값): 브레이커 누르는 중 빠르게↑ / 패널 올려만 둬도↑ / 패널 내려도 천천히↑ (원작 DANGER LV 1 —
//       유저 11-30 "A안, 원작처럼") → 내려가는 건 달래기(스페이스)뿐. 쉬는 동안에도 안심 못 함
//   - 윤석 자리: 무대(0칸, 처음 위치) → approachPoints 1~N칸(N = 바로 앞). "따라오기" (유저 11-30 — 주사위는 너무 예측 불가):
//       위험도마다 목표 칸이 정해짐 (칸 N개면 위험도 100/(N+1)마다 한 칸 — 5칸이면 17·33·50·67·83)
//       moveInterval(± moveJitter)마다 목표 쪽으로 한 칸씩만 움직임 → "한 만큼 다가오고, 달랜 만큼 물러난다"
//       한 칸씩 늦게 따라와서 정확한 위치는 스파크로 확인해야 함
//       다가올 때마다 키득(가까울수록 큼) — 패널 올린 중에도 들림. 정확한 위치는 스파크 때만 보임
//   - 달래기(스페이스, 원작 본본 음성 자리): 패널 내렸을 때만, 한 번에 -sootheAmount, 쿨 sootheCooldown
//   - 즉사: ① 윤석이 바로 앞(N칸)인데 패널을 내림 ② 위험도 100이 stallLimit초 이어짐 (패널 상관없이 —
//       A안에선 내려도 오르니까, 안 달래고 버티면 끝없이 멈춰 있는 상태가 생기는 걸 막음)
//   - 3일차(yunseokActiveByNight 0): 서 있기만 (튜토리얼)
//   - 위험도 표시: 원작 DANGER LV 블록 = "지금 오르는 정도"(내림 1 / 올림 2 / 수리 중 3), 100이면 빨갛게 깜빡. 막대(선택)는 원작엔 없음
//
// 창고런(StorageRun)이 Begin/End를 부름. 버튼 OnClick·EventTrigger는 연결 안 해도 됨 (코드가 붙임).
public class BreakerRoom : MonoBehaviour
{
    [Header("시점 (빈 오브젝트 — 위치 + 바라보는 방향)")]
    [Tooltip("패널 내렸을 때 눈 (방 전경)")]
    public Transform roomView;
    [Tooltip("패널 올렸을 때 눈 (브레이커 상자 바로 앞)")]
    public Transform panelView;
    public float moveSpeed = 6f;
    [Tooltip("마우스 Y가 화면 아래 이 비율 안으로 새로 들어오면 패널 올림/내림 (CCTV와 같은 값)")]
    public float bottomZone = 0.12f;
    public float fullyInPosDist = 0.03f;   // 패널 앞에 "다 도착" 판정 (이때부터 버튼 눌림)
    public float fullyInRotDeg = 1f;

    [Header("점프스케어 (12-04 — 구현노트 §15.43)")]
    [Tooltip("점프스케어용 윤석 (JumpscareActor, Ghost Id Yunseok) — 비우면 자동으로 찾음. 없으면 예전 보라 화면\n" +
             "죽는 순간 게임 속 윤석은 숨기고 이 윤석이 씬에 놓은 자리에서 덮침 (어두우니 얼굴 쪽 Point Light를 자식으로)")]
    public JumpscareActor jumpscareActor;

    [Header("방 시선 (경비실처럼 마우스를 따라 살짝)")]
    [Tooltip("마우스를 화면 왼쪽·오른쪽 끝까지 옮기면 Room View 정면에서 이만큼(도) 돎")]
    public float gazeYawRange = 35f;
    [Tooltip("마우스를 화면 위·아래 끝까지 옮기면 이만큼(도) 위아래로 봄")]
    public float gazePitchRange = 8f;
    [Tooltip("시선이 마우스를 따라가는 빠르기 (경비실 rotateSpeed와 같은 뜻)")]
    public float gazeFollowSpeed = 8f;

    [Header("패널 여는 방향 (이쪽을 볼 때만 패널이 열림)")]
    [Tooltip("패널이 있는 방향 — Room View 정면 기준 좌우 각도(도). 아래 '지금 시선 각도'를 보고 맞추면 됨")]
    public float panelYaw = 0f;
    [Tooltip("panelYaw에서 좌우로 이만큼(도)까지는 열림. 벗어나면(윤석 쪽 등) 안 열림")]
    public float panelOpenTolerance = 12f;

    [Header("브레이커 패널 (World 캔버스)")]
    [Tooltip("브레이커 캔버스의 Canvas Group — 패널이 다 올라왔을 때만 눌림")]
    public CanvasGroup panelGroup;
    [Tooltip("비우면 Canvas Group 아래에서 이름이 Breaker로 시작하는 버튼을 이름순으로 자동으로 씀. 각 버튼의 자식 Image \"Fill\" = 진행 막대")]
    public Button[] breakers;
    [Tooltip("비우면 Canvas Group 아래에서 이름에 Exit가 들어간 버튼을 씀")]
    public Button exitButton;
    [Tooltip("브레이커 하나 수리에 누르고 있어야 하는 시간(초)")]
    public float holdTime = 3f;
    [Tooltip("다 고친 브레이커 버튼 글자 (유저 11-27)")]
    public string completeText = "Complete";
    [Tooltip("누르고 있지 않은 브레이커 퍼센트가 깎이는 속도(%/초) — 패널을 열었든 닫았든. 0 = 안 깎임")]
    public float decayPerSecond = 8f;
    public Color doneColor = new Color(0.35f, 1f, 0.45f);

    [Header("스파크 + 윤석")]
    [Tooltip("번쩍이는 조명들 — 번쩍일 때마다 이 중 하나를 랜덤으로 (유저 11-30). 코드가 켰다 끔(평소엔 전부 꺼둠).\n" +
             "비우면 이 오브젝트 아래 이름이 spark로 시작하는 Light를 자동으로 다 씀")]
    public Light[] sparkLights;
    [HideInInspector] public Light sparkLight;   // 옛 칸(하나짜리) — 연결돼 있으면 위 목록에 자동으로 합쳐짐
    [Tooltip("윤석 (모델). 스파크 때만 보임")]
    public GameObject yunseok;
    public float sparkGapMin = 2.5f;       // 스파크 사이 간격 (랜덤)
    public float sparkGapMax = 6f;
    public float sparkFlashMin = 0.06f;    // 한 번 번쩍이는 시간
    public float sparkFlashMax = 0.15f;
    [Range(0f, 1f)] public float doubleFlashChance = 0.4f;   // 두 번 연달아 번쩍일 확률
    [Tooltip("번쩍일 때 그 조명 자리에서 불꽃 파티클 (12-01 유저, SparkBurst). 조명 아래에 SparkBurst가 없으면 자동으로 붙음(아래를 보게)")]
    public bool sparkParticles = true;

    [Header("윤석 (2단계 — 위험도·접근·즉사)")]
    [Tooltip("밤별: 0 = 서 있기만(3일차 튜토리얼), 1 = 위험도·접근·즉사. 인덱스 = 밤 숫자 ([0]은 안 쓰는 칸)")]
    public int[] yunseokActiveByNight = { 0, 0, 0, 0, 1, 1 };
    [Tooltip("테스트: 1 = 밤 상관없이 켜짐 / 0 = 서 있기만 / -1 = 밤대로(평소)")]
    public int testYunseokOverride = -1;
    [Tooltip("다가오는 자리 (먼 곳 → 바로 앞 순서). 무대(0칸) = 윤석의 처음 위치. 마지막 칸 = 바로 앞")]
    public Transform[] approachPoints;
    [Tooltip("위험도 오르는 속도(초당) — 브레이커 누르는 중. 인덱스 = 밤")]
    public float[] riseHoldingByNight = { 0f, 0f, 0f, 0f, 7f, 10f };
    [Tooltip("위험도 오르는 속도(초당) — 패널을 올려만 둠 (원작: 화면을 오래 올리면 잡힘)")]
    public float[] riseIdleByNight = { 0f, 0f, 0f, 0f, 2f, 3f };
    [Tooltip("위험도 오르는 속도(초당) — 패널 내려도 천천히 (원작 DANGER LV 1). 내리는 건 달래기(스페이스)뿐")]
    public float[] riseClosedByNight = { 0f, 0f, 0f, 0f, 1f, 1.5f };
    [Tooltip("윤석이 목표 칸 쪽으로 한 칸 움직이는 간격(초)")]
    public float[] moveIntervalByNight = { 0f, 0f, 0f, 0f, 2.5f, 2f };
    [Tooltip("간격 흔들림(초) — 매번 ±이만큼 랜덤 (0 = 딱 정해진 간격)")]
    public float moveJitter = 0.5f;
    [Tooltip("스파크 간격 배율 (클수록 드묾 — 5일차는 드묾)")]
    public float[] sparkGapScaleByNight = { 0f, 1f, 1f, 1f, 1f, 1.6f };

    [Header("달래기 (스페이스 — 원작 본본 음성 자리)")]
    public KeyCode sootheKey = KeyCode.Space;
    public float sootheAmount = 15f;
    public float sootheCooldown = 1.5f;

    [Header("즉사")]
    [Tooltip("위험도 100이 이 시간(초) 이어지면 즉사 — 패널 상관없이 (오래 버티기·안 달래기 막기)")]
    public float stallLimit = 3f;

    [Header("위험도 표시 (비워도 됨)")]
    [Tooltip("원작 DANGER LV 블록 — 지금 오르는 정도: 패널 내림 1칸 / 올림 2칸 / 수리 중 3칸. 위험도 100이면 빨갛게 깜빡")]
    public Image[] dangerBlocks;
    [Tooltip("위험도 막대(0~100, Image Type Filled). 원작엔 없는 정보(숨겨진 값) — 테스트용으로 써도 됨")]
    public Image dangerFill;
    public Color blockOnColor = new Color(0.85f, 0.45f, 0.1f);
    public Color blockOffColor = new Color(0.15f, 0.15f, 0.15f);
    public Color blockAlarmColor = new Color(1f, 0.15f, 0.1f);

    [Header("패널 장식 (원작처럼 — 비워도 됨)")]
    [Tooltip("브레이커마다 지도 위 아이콘 (순서 = 브레이커 순서) — 고장 동안 빙글빙글, 수리하면 사라짐")]
    public RectTransform[] breakerIcons;
    public float iconSpinSpeed = 180f;
    [Tooltip("원작처럼 계속 바뀌는 숫자 열 (TextMeshPro)")]
    public TMP_Text numberColumn;
    public int numberLines = 20;
    public float numberInterval = 0.12f;

    [Header("소리")]
    public YunseokSounds yunseokSounds;   // 비우면 자동으로 붙음 (임시 키득·달래기)

    [Header("상태 (확인용)")]
    public bool active = false;
    public bool panelUp = false;
    public int repairedCount = 0;
    [Tooltip("지금 시선 좌우 각도 — 플레이 중 패널을 바라보며 이 숫자를 적어뒀다가 Panel Yaw에 넣으면 됨")]
    public float currentGazeYaw = 0f;
    public bool facingPanel = false;      // 지금 패널 쪽을 보고 있나 (열 수 있나)
    public bool yunseokActive = false;    // 이번 창고런에서 윤석이 깨어 있나 (4일차~)
    public float danger = 0f;             // 위험도 0~100 (숨겨진 값)
    public int stage = 0;                 // 윤석 자리 0 = 무대 ~ 마지막 = 바로 앞

    // 브레이커가 하나도 없으면(설정 실수) 바로 나갈 수 있게 — 갇히는 것보다 나음 (경고 로그)
    public bool AllRepaired => breakers == null || breakers.Length == 0 || repairedCount >= breakers.Length;

    private StorageRun owner;
    private Transform camT;
    private bool setupDone = false;
    private bool wasInBottom = false;
    private bool fullyIn = false;
    private float gazeYaw = 0f;              // 시선 (Room View 정면 기준, -왼쪽 / +오른쪽)
    private float gazePitch = 0f;            // 시선 위아래 (+아래)
    private bool loggedNotFacing = false;

    private float[] progress;
    private bool[] done;
    private Image[] fills;
    private Color[] fillColors;
    private TMP_Text[] labelsTmp;          // 버튼 글자 (RESTART ↔ 퍼센트) — TextMeshPro
    private Text[] labelsUi;               // (옛 Text를 썼을 때)
    private string[] labelOriginal;        // 원래 글자 (RESTART)
    private int[] labelShown;              // 지금 보여주는 퍼센트 (-1 = 원래 글자) — 바뀔 때만 글자 갱신
    // 마우스 아래 브레이커 찾기 (매 프레임 직접 확인 — 버튼 이벤트 대신)
    private PointerEventData pointerData;
    private readonly List<RaycastResult> rayHits = new List<RaycastResult>();

    private Renderer[] yunseokRenderers;
    private float sparkTimer = 0f;
    private float flashLeft = 0f;
    private int extraFlashes = 0;
    private Light[] sparks;                  // 실제로 쓰는 스파크 조명들 (Setup에서 모음)
    private SparkBurst[] sparkFX;            // 조명마다 불꽃 파티클 (sparks와 같은 순서)
    private int currentSpark = 0;            // 이번에 번쩍이는 조명
    private bool pickNewSpark = true;        // 다음 번쩍임에서 조명을 새로 고를지 (두 번 연달아 번쩍임은 같은 조명)
    private float sparkGapScale = 1f;

    // 2단계 (윤석)
    private Vector3 yunseokStartPos;
    private Quaternion yunseokStartRot;
    private bool hasStartPose = false;
    private float moveTimer = 0f;
    private float sootheTimer = 0f;
    private float stallTimer = 0f;
    private bool loggedStall = false;
    private bool repairingNow = false;    // 이번 프레임에 브레이커를 수리 중인가 (위험도 빠르게↑)
    private bool dead = false;
    private bool leaving = false;         // 나가기 누름 (페이드 중 — 위험도·즉사 멈춤)
    private JumpscareOverlay jumpscare;
    private float numberTimer = 0f;
    private readonly StringBuilder numberBuilder = new StringBuilder();

    int FinalStage => (approachPoints != null) ? approachPoints.Length : 0;

    void Start()
    {
        Setup();
        HideAll();
    }

    // 버튼 찾기 + 누르기 판정 붙이기 (한 번만)
    void Setup()
    {
        if (setupDone) return;
        setupDone = true;

        if ((breakers == null || breakers.Length == 0) && panelGroup != null)
        {
            var list = new List<Button>();
            foreach (var b in panelGroup.GetComponentsInChildren<Button>(true))
                if (b.name.StartsWith("Breaker", System.StringComparison.OrdinalIgnoreCase)) list.Add(b);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            breakers = list.ToArray();
        }
        if (exitButton == null && panelGroup != null)
        {
            foreach (var b in panelGroup.GetComponentsInChildren<Button>(true))
                if (b.name.IndexOf("Exit", System.StringComparison.OrdinalIgnoreCase) >= 0) { exitButton = b; break; }
        }

        int n = (breakers != null) ? breakers.Length : 0;
        progress = new float[n];
        done = new bool[n];
        fills = new Image[n];
        fillColors = new Color[n];
        labelsTmp = new TMP_Text[n];
        labelsUi = new Text[n];
        labelOriginal = new string[n];
        labelShown = new int[n];
        for (int i = 0; i < n; i++)
        {
            if (breakers[i] == null) continue;
            labelsTmp[i] = breakers[i].GetComponentInChildren<TMP_Text>(true);
            if (labelsTmp[i] == null) labelsUi[i] = breakers[i].GetComponentInChildren<Text>(true);
            labelOriginal[i] = labelsTmp[i] != null ? labelsTmp[i].text : (labelsUi[i] != null ? labelsUi[i].text : "");
            labelShown[i] = -1;

            Transform f = FindChild(breakers[i].transform, "Fill");
            if (f != null) fills[i] = f.GetComponent<Image>();
            if (fills[i] != null)
            {
                fills[i].type = Image.Type.Filled;               // 혹시 Simple로 뒀어도 진행 막대로 보이게
                fills[i].fillMethod = Image.FillMethod.Horizontal;
                fillColors[i] = fills[i].color;
            }
            else
            {
                Debug.LogWarning($"전기실: {breakers[i].name}에 자식 Image \"Fill\"이 없어서 진행 막대가 안 보임 (수리는 됨)");
            }
        }

        if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);
        ClickArea.Ensure(exitButton, "전기실 나가기");   // 클릭 받을 그래픽이 없으면 투명 클릭 영역 (12-01: 글자 지워서 안 눌렸음)

        // 스파크 조명 모으기: 칸에 넣은 것 + 옛 칸 하나 + (칸이 비었으면) 이름이 spark로 시작하는 자식 Light
        var sparkList = new List<Light>();
        if (sparkLights != null) foreach (var l in sparkLights) if (l != null && !sparkList.Contains(l)) sparkList.Add(l);
        if (sparkLight != null && !sparkList.Contains(sparkLight)) sparkList.Add(sparkLight);
        if (sparkLights == null || sparkLights.Length == 0)
            foreach (var l in GetComponentsInChildren<Light>(true))
                if (l.name.StartsWith("spark", System.StringComparison.OrdinalIgnoreCase) && !sparkList.Contains(l)) sparkList.Add(l);
        sparks = sparkList.ToArray();
        if (sparks.Length == 0) Debug.LogWarning("전기실: 스파크 조명이 없음 — Spark Lights 칸에 넣거나 이름을 spark…로");

        // 조명마다 불꽃 파티클 (직접 붙여둔 SparkBurst가 있으면 그걸 씀 — 방향·양을 조명별로 다르게 하고 싶을 때)
        sparkFX = new SparkBurst[sparks.Length];
        if (sparkParticles)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i] == null) continue;
                var fx = sparks[i].GetComponentInChildren<SparkBurst>(true);
                if (fx == null)
                {
                    var go = new GameObject("SparkFX (자동)");
                    go.transform.SetParent(sparks[i].transform, false);
                    go.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);   // 아래로 튐
                    fx = go.AddComponent<SparkBurst>();
                }
                fx.autoLoop = false;   // 번쩍임은 BreakerRoom이 정함
                sparkFX[i] = fx;
            }
        }
        if (yunseok != null)
        {
            yunseokRenderers = yunseok.GetComponentsInChildren<Renderer>(true);
            yunseokStartPos = yunseok.transform.position;      // 무대(0칸) = 처음 서 있던 자리
            yunseokStartRot = yunseok.transform.rotation;
            hasStartPose = true;
        }
        if (yunseokSounds == null) yunseokSounds = GetComponent<YunseokSounds>();
        if (yunseokSounds == null) yunseokSounds = gameObject.AddComponent<YunseokSounds>();
        jumpscare = FindAnyObjectByType<JumpscareOverlay>();
        if (jumpscareActor == null)
            foreach (var act in FindObjectsByType<JumpscareActor>(FindObjectsInactive.Include))
            {
                string id = act.ghostId.Trim().ToLowerInvariant();
                if (id == "yunseok" || id == "yoonsuk" || id == "윤석") { jumpscareActor = act; break; }
            }

        if (n == 0) Debug.LogWarning("전기실: 브레이커 버튼을 못 찾음 — Breakers 칸에 넣거나 이름을 Breaker1, Breaker2...로 (지금은 바로 나갈 수 있음)");
        if (exitButton == null) Debug.LogWarning("전기실: 나가기 버튼을 못 찾음 — Exit Button 칸에 넣어주세요 (못 나감!)");
        if (roomView == null || panelView == null) Debug.LogWarning("전기실: Room View / Panel View 칸이 비어 있음");
    }

    // === 창고런이 부름 ===

    public void Begin(StorageRun runOwner, Transform cameraTransform)
    {
        Setup();
        owner = runOwner;
        camT = cameraTransform;
        active = true;
        panelUp = false;
        fullyIn = false;
        gazeYaw = 0f;
        gazePitch = 0f;

        // 새 정전 = 처음부터 수리
        repairedCount = 0;
        for (int i = 0; i < progress.Length; i++)
        {
            progress[i] = 0f;
            done[i] = false;
            if (breakers[i] != null) breakers[i].interactable = true;
            if (fills[i] != null) { fills[i].fillAmount = 0f; fills[i].color = fillColors[i]; }
            labelShown[i] = -2;            // 강제로 한 번 갱신 (원래 글자로)
            UpdateLabel(i);
        }

        // 페이드로 가려진 순간이라 바로 이동
        if (camT != null && roomView != null) camT.SetPositionAndRotation(roomView.position, roomView.rotation);
        wasInBottom = MouseInBottom();   // 들어오자마자 패널이 확 올라가지 않게 (아래에 있었으면 한 번 빼야 함)

        // 윤석 (2단계)
        yunseokActive = ComputeYunseokActive();
        danger = 0f;
        stage = 0;
        moveTimer = 0f;
        sootheTimer = 0f;
        stallTimer = 0f;
        loggedStall = false;
        repairingNow = false;
        dead = false;
        leaving = false;
        PlaceYunseok();
        if (breakerIcons != null) foreach (var icon in breakerIcons) if (icon != null) icon.gameObject.SetActive(true);
        if (yunseokActive && FinalStage == 0)
            Debug.LogWarning("전기실: 윤석 접근 자리(Approach Points)가 비어 있음 — 다가오지 않고 '바로 앞에서 내리면 즉사'도 안 됨");

        sparkGapScale = Mathf.Max(0.1f, NV(sparkGapScaleByNight));
        sparkTimer = Random.Range(sparkGapMin, sparkGapMax) * sparkGapScale;
        flashLeft = 0f;
        extraFlashes = 0;
        pickNewSpark = true;
        SetSpark(false);
        ApplyPanel();
        UpdateDangerUI();
        Debug.Log($"★ 전기실 — 브레이커 {progress.Length}개 수리 (마우스를 화면 아래로 = 패널 올림/내림, 버튼 꾹 누르기)"
                  + (yunseokActive ? " / 윤석 깨어 있음 — 키득 소리 들리면 내리고 스페이스" : " / 윤석은 서 있기만 (3일차)"));
    }

    public void End()
    {
        active = false;
        panelUp = false;
        fullyIn = false;
        danger = 0f;
        stage = 0;
        dead = false;
        leaving = false;
        PlaceYunseok();
        if (yunseokSounds != null) yunseokSounds.StopAll();
        HideAll();
    }

    void HideAll()
    {
        SetSpark(false);
        if (panelGroup != null)
        {
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
        }
    }

    void Update()
    {
        if (!active || camT == null || dead || leaving) return;

        // 윤석 깨어 있나 — 플레이 중에 Test Yunseok Override를 바꿔도 바로 반영 (테스트 편하게)
        bool nowActive = ComputeYunseokActive();
        if (nowActive != yunseokActive)
        {
            yunseokActive = nowActive;
            danger = 0f;
            stallTimer = 0f;
            if (!nowActive) { stage = 0; PlaceYunseok(); }
            Debug.Log(nowActive ? $"윤석 깨어남 (위험도·접근·즉사 켜짐 — {ValueNight()}일차 숫자)" : "윤석 서 있기만 (꺼짐)");
        }

        // 방을 볼 때만 시선이 마우스를 따라감 (패널 올린 동안은 그대로 둠)
        if (!panelUp) UpdateGaze();
        facingPanel = Mathf.Abs(Mathf.DeltaAngle(gazeYaw, panelYaw)) <= panelOpenTolerance;

        // 패널 올림/내림 (아래 영역에 새로 들어온 순간만) — 여는 건 패널 쪽을 볼 때만, 닫는 건 언제나
        bool inBottom = MouseInBottom();
        if (inBottom && !wasInBottom)
        {
            if (panelUp)
            {
                panelUp = false;
                // 즉사 ①: 윤석이 바로 앞에 와 있는데 패널을 내림 (눈앞에 서 있음)
                if (yunseokActive && FinalStage > 0 && stage >= FinalStage)
                {
                    Kill("바로 앞에 와 있는데 패널을 내림");
                    return;
                }
            }
            else if (facingPanel)
            {
                panelUp = true;
                loggedNotFacing = false;
            }
            else if (!loggedNotFacing)
            {
                loggedNotFacing = true;
                Debug.Log($"전기실: 패널 쪽을 봐야 열림 (지금 시선 {gazeYaw:F0}°, 패널 {panelYaw:F0}° ±{panelOpenTolerance:F0}°)");
            }
        }
        wasInBottom = inBottom;

        // 카메라 이동 (패널 ↔ 방, Lerp)
        Transform target = panelUp ? panelView : roomView;
        if (target != null)
        {
            Quaternion targetRot = panelUp ? target.rotation : target.rotation * Quaternion.Euler(gazePitch, gazeYaw, 0f);
            float rotSpeed = panelUp ? moveSpeed : gazeFollowSpeed;
            camT.position = Vector3.Lerp(camT.position, target.position, moveSpeed * Time.deltaTime);
            camT.rotation = Quaternion.Slerp(camT.rotation, targetRot, rotSpeed * Time.deltaTime);
            fullyIn = panelUp
                      && Vector3.Distance(camT.position, target.position) < fullyInPosDist
                      && Quaternion.Angle(camT.rotation, targetRot) < fullyInRotDeg;
        }
        else
        {
            fullyIn = panelUp;   // (시점 칸이 비었을 때 대비)
        }

        ApplyPanel();
        UpdateRepair();
        UpdateSpark();
        if (yunseokActive) UpdateYunseok();
        if (dead) return;
        UpdateDangerUI();
        UpdateDecor();
    }

    // ===== 윤석 (2단계) =====
    void UpdateYunseok()
    {
        float dt = Time.deltaTime;

        // 위험도: 수리 중 빠르게↑ / 올려만 둬도 천천히↑ / 내리면 천천히↓
        if (panelUp) danger += (repairingNow ? NV(riseHoldingByNight) : NV(riseIdleByNight)) * dt;
        else danger += NV(riseClosedByNight) * dt;   // 원작처럼: 내려도 천천히 다가옴 (A안)

        // 달래기 (패널 내렸을 때만)
        if (sootheTimer > 0f) sootheTimer -= dt;
        if (!panelUp && Input.GetKeyDown(sootheKey) && sootheTimer <= 0f)
        {
            danger -= sootheAmount;
            sootheTimer = sootheCooldown;
            if (yunseokSounds != null) yunseokSounds.PlaySoothe();
            Debug.Log($"달래기 — 위험도 {Mathf.Max(0f, danger):F0}");
            // TODO: 진짜 달래기 음성 (기획서 K4, Phase 8)
        }
        danger = Mathf.Clamp(danger, 0f, 100f);

        // 따라오기: 간격마다 목표 칸 쪽으로 한 칸씩
        moveTimer -= dt;
        if (moveTimer <= 0f)
        {
            moveTimer = Mathf.Max(0.2f, NV(moveIntervalByNight) + Random.Range(-moveJitter, moveJitter));
            int target = TargetStage();
            if (stage < target) StepTo(stage + 1);
            else if (stage > target) StepTo(stage - 1);
        }

        // 즉사 ②: 위험도 100이 너무 오래 이어짐 (패널 상관없이)
        if (danger >= 100f)
        {
            if (!loggedStall)
            {
                loggedStall = true;
                Debug.Log($"★★ 위험도 100! {stallLimit:F0}초 안에 패널 내리고 스페이스로 달래야 함");
            }
            stallTimer += dt;
            if (stallTimer >= stallLimit) Kill(panelUp ? "위험도 100인데 패널을 너무 오래 올림" : "위험도 100인데 안 달램");
        }
        else
        {
            stallTimer = 0f;
            loggedStall = false;
        }
    }

    // 위험도에 맞는 목표 칸 (칸 N개면 위험도 100/(N+1)마다 한 칸)
    int TargetStage()
    {
        int n = FinalStage;
        if (n <= 0) return 0;
        float step = 100f / (n + 1);
        return Mathf.Clamp(Mathf.FloorToInt(danger / step), 0, n);
    }

    void StepTo(int newStage)
    {
        int final = FinalStage;
        newStage = Mathf.Clamp(newStage, 0, final);
        if (newStage == stage) return;
        bool forward = newStage > stage;
        stage = newStage;
        PlaceYunseok();
        if (forward && yunseokSounds != null) yunseokSounds.PlayGiggle(final > 0 ? (float)stage / final : 1f);
        // TODO: 진짜 키득 소리 (기획서 K1, Phase 8)
        Debug.Log(forward
            ? $"윤석 다가옴 (키득) → {stage}/{final}칸{(stage >= final ? " — 바로 앞! 이때 패널 내리면 즉사" : "")}"
            : $"윤석 물러남 → {stage}/{final}칸");
    }

    // 지금 칸 자리로 (0칸 = 처음 서 있던 무대)
    void PlaceYunseok()
    {
        if (yunseok == null) return;
        if (stage <= 0 || FinalStage == 0)
        {
            if (hasStartPose) yunseok.transform.SetPositionAndRotation(yunseokStartPos, yunseokStartRot);
            return;
        }
        Transform pt = approachPoints[Mathf.Min(stage, FinalStage) - 1];
        if (pt != null) yunseok.transform.SetPositionAndRotation(pt.position, pt.rotation);
    }

    // 테스트 (12-04): 전기실 안에서 지금 윤석 즉사 — 점프스케어용 윤석 ⋮ "테스트: 점프스케어 재생"도 여기로 옴
    [ContextMenu("테스트: 지금 윤석 즉사 (전기실 안에서)")]
    public void TestKill()
    {
        if (!Application.isPlaying || !active || dead)
        {
            Debug.Log("윤석 즉사 테스트: 플레이 중 + 전기실 안에서 눌러야 함 (StorageRun ⋮ \"테스트: 지금 정전 내기\" → 뒤돌아 통로로 들어가기)");
            return;
        }
        Kill("테스트");
    }

    void Kill(string reason)
    {
        dead = true;
        Debug.Log($"☠☠☠ 윤석 즉사! ({reason}) 게임오버");
        SetSpark(false);   // 스파크 끄고 게임 속 윤석 숨김 — 점프스케어용 윤석이 대신 덮침 (12-04 유저)
        if (GameManager.Instance != null) GameManager.Instance.GameOver("윤석");

        // 3D 점프스케어 (구현노트 §15.43): 전기실 모드 — 패널 앞이었으면 방 자리로 물러나며 윤석 쪽으로 고개 휙 → 덮침
        //   → 덮친 화면 그대로 멈춤 → TV 지직 → GAME OVER (NightFlow가 지직까지 기다림)
        if (jumpscareActor != null)
        {
            jumpscareActor.lethal = true;   // 윤석은 언제나 즉사 (Lethal 체크를 깜빡해도)
            Transform home = roomView != null ? roomView : camT;
            if (JumpscareDirector.GetOrCreate().Play(jumpscareActor, home)) return;
        }
        if (jumpscare != null) jumpscare.PlayGameOver();   // 점프스케어용 윤석이 없으면 예전 보라 화면
        // TODO: 웃음 섞인 즉사 소리 (기획서 J2·K5, Phase 8 — 유저가 소리 넣을 때)
    }

    // 원작 DANGER LV: 지금 오르는 정도 (내림 1 / 올림 2 / 수리 중 3), 100이면 빨갛게 깜빡
    void UpdateDangerUI()
    {
        if (dangerFill != null) dangerFill.fillAmount = yunseokActive ? danger / 100f : 0f;
        if (dangerBlocks == null || dangerBlocks.Length == 0) return;

        int level = !yunseokActive ? 0 : (!panelUp ? 1 : (repairingNow ? 3 : 2));
        bool alarm = yunseokActive && danger >= 100f;
        bool flashOn = alarm && Mathf.Repeat(Time.time, 0.4f) < 0.2f;
        for (int i = 0; i < dangerBlocks.Length; i++)
        {
            if (dangerBlocks[i] == null) continue;
            Color c = alarm ? (flashOn ? blockAlarmColor : blockOffColor)
                            : (i < level ? blockOnColor : blockOffColor);
            dangerBlocks[i].color = c;
        }
    }

    // 원작 장식: 고장 난 브레이커 아이콘은 빙글빙글(수리하면 사라짐) + 계속 바뀌는 숫자 열
    void UpdateDecor()
    {
        if (breakerIcons != null)
        {
            for (int i = 0; i < breakerIcons.Length; i++)
            {
                var icon = breakerIcons[i];
                if (icon == null) continue;
                bool broken = done == null || i >= done.Length || !done[i];
                if (icon.gameObject.activeSelf != broken) icon.gameObject.SetActive(broken);
                if (broken) icon.Rotate(0f, 0f, -iconSpinSpeed * Time.deltaTime);
            }
        }

        if (numberColumn != null)
        {
            numberTimer -= Time.deltaTime;
            if (numberTimer <= 0f)
            {
                numberTimer = Mathf.Max(0.03f, numberInterval);
                numberBuilder.Clear();
                for (int i = 0; i < numberLines; i++)
                {
                    if (i > 0) numberBuilder.Append('\n');
                    numberBuilder.Append(Random.Range(1000, 60000));
                }
                numberColumn.text = numberBuilder.ToString();
            }
        }
    }

    // 경비실처럼: 마우스 위치(화면 가운데 = 0, 끝 = ±1)에 따라 시선이 살짝 따라감
    void UpdateGaze()
    {
        float mx = (Input.mousePosition.x / Mathf.Max(1, Screen.width)) * 2f - 1f;
        float my = (Input.mousePosition.y / Mathf.Max(1, Screen.height)) * 2f - 1f;
        mx = Mathf.Clamp(mx, -1f, 1f);
        my = Mathf.Clamp(my, -1f, 1f);
        gazeYaw = mx * gazeYawRange;          // 마우스 오른쪽 = 오른쪽을 봄
        gazePitch = -my * gazePitchRange;     // 마우스 위 = 위를 봄
        currentGazeYaw = gazeYaw;
    }

    // 패널이 다 올라왔을 때만 버튼이 눌림
    void ApplyPanel()
    {
        if (panelGroup != null)
        {
            panelGroup.interactable = fullyIn;
            panelGroup.blocksRaycasts = fullyIn;
        }
        if (exitButton != null) exitButton.interactable = AllRepaired;
    }

    void UpdateRepair()
    {
        repairingNow = false;
        float dt = Time.deltaTime;
        // 원작처럼: 왼쪽 버튼을 누른 채 마우스가 올라가 있는 브레이커만 오름 (어디서 눌렀든 상관없음)
        int pressedOn = (fullyIn && Input.GetMouseButton(0)) ? BreakerUnderMouse() : -1;
        for (int i = 0; i < progress.Length; i++)
        {
            if (done[i]) continue;

            bool held = (i == pressedOn);
            if (held)
            {
                repairingNow = true;
                progress[i] += dt / Mathf.Max(0.1f, holdTime);
            }
            else if (progress[i] > 0f && decayPerSecond > 0f)
            {
                // 마우스 아래가 아님(또는 안 누름) → 패널을 열었든 닫았든 조금씩 깎임
                progress[i] = Mathf.Max(0f, progress[i] - decayPerSecond / 100f * dt);
            }

            if (fills[i] != null) fills[i].fillAmount = Mathf.Clamp01(progress[i]);

            if (progress[i] >= 1f)
            {
                progress[i] = 1f;
                done[i] = true;
                repairedCount++;
                if (breakers[i] != null) breakers[i].interactable = false;
                if (fills[i] != null) fills[i].color = doneColor;
                Debug.Log($"★ 브레이커 수리 ({repairedCount}/{progress.Length}) — {breakers[i].name}");
                // TODO: 브레이커 켜지는 소리 (기획서 K3, Phase 8)
                if (AllRepaired) Debug.Log("★★ 브레이커 전부 수리 — 나가기 버튼 켜짐");
            }
            UpdateLabel(i);
        }
    }

    // 지금 마우스 아래(맨 위에 맞은 UI)가 어느 브레이커인가 (-1 = 없음). 클릭 판정과 같은 방식(EventSystem 레이캐스트)이라
    // 패널이 다 안 올라와서 막혀 있으면(blocksRaycasts 꺼짐) 자연히 안 맞음
    int BreakerUnderMouse()
    {
        var es = EventSystem.current;
        if (es == null || breakers == null) return -1;
        if (pointerData == null) pointerData = new PointerEventData(es);
        pointerData.position = Input.mousePosition;
        rayHits.Clear();
        es.RaycastAll(pointerData, rayHits);
        if (rayHits.Count == 0) return -1;

        Transform top = rayHits[0].gameObject.transform;   // 가장 앞에 맞은 것 (가려진 버튼은 안 침)
        for (int i = 0; i < breakers.Length; i++)
            if (breakers[i] != null && (top == breakers[i].transform || top.IsChildOf(breakers[i].transform)))
                return i;
        return -1;
    }

    // 버튼 글자: 0%면 원래 글자(RESTART) / 진행 중이면 퍼센트 / 다 고치면 completeText(Complete, 버튼은 흐려짐) — 바뀔 때만 갱신
    void UpdateLabel(int i)
    {
        if (labelShown == null || i >= labelShown.Length) return;
        const int Complete = -3;
        int show = done[i] ? Complete
                 : (progress[i] <= 0f) ? -1
                 : Mathf.Clamp(Mathf.FloorToInt(progress[i] * 100f), 0, 99);
        if (show == labelShown[i]) return;
        labelShown[i] = show;
        string txt = (show == Complete) ? completeText : (show < 0) ? labelOriginal[i] : $"{show}%";
        if (labelsTmp[i] != null) labelsTmp[i].text = txt;
        else if (labelsUi[i] != null) labelsUi[i].text = txt;
    }

    // 밤별 값 꺼내기 — 테스트로 강제로 깨웠는데 그 밤 칸이 0이면(3일차 등) 첫 활성 밤(4일차) 숫자로
    //   (11-27: 3일차에 Override 1로 깨웠더니 위험도 오르는 속도가 0이라 윤석이 안 왔음)
    int ValueNight()
    {
        if (testYunseokOverride > 0 && GameManager.ByNight(yunseokActiveByNight) <= 0 && yunseokActiveByNight != null)
            for (int i = 1; i < yunseokActiveByNight.Length; i++)
                if (yunseokActiveByNight[i] > 0) return i;
        return GameManager.Night;
    }

    float NV(float[] arr)
    {
        if (arr == null || arr.Length == 0) return 0f;
        return arr[Mathf.Clamp(ValueNight(), 0, arr.Length - 1)];
    }

    bool ComputeYunseokActive()
    {
        return (testYunseokOverride >= 0) ? testYunseokOverride > 0 : GameManager.ByNight(yunseokActiveByNight) > 0;
    }

    // 스파크: 가끔 번쩍(가끔 두 번 연달아) — 그 순간에만 윤석이 보임
    void UpdateSpark()
    {
        if (flashLeft > 0f)
        {
            flashLeft -= Time.deltaTime;
            if (flashLeft <= 0f)
            {
                SetSpark(false);
                if (extraFlashes > 0)
                {
                    extraFlashes--;
                    sparkTimer = Random.Range(0.05f, 0.12f);   // 바로 한 번 더
                }
                else
                {
                    sparkTimer = Random.Range(sparkGapMin, sparkGapMax) * sparkGapScale;
                    extraFlashes = (Random.value < doubleFlashChance) ? 1 : 0;
                    pickNewSpark = true;                         // 다음 번쩍임은 조명을 새로 고름
                }
            }
            return;
        }

        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            bool firstOfBurst = pickNewSpark;   // 두 번 연달아면 두 번째는 불꽃 작게
            if (pickNewSpark && sparks != null && sparks.Length > 0)
            {
                currentSpark = Random.Range(0, sparks.Length);   // 여러 개 중 하나를 랜덤으로
                pickNewSpark = false;
            }
            SetSpark(true);
            flashLeft = Random.Range(sparkFlashMin, sparkFlashMax);
            if (sparkFX != null && currentSpark < sparkFX.Length && sparkFX[currentSpark] != null)
                sparkFX[currentSpark].Burst(firstOfBurst ? 1f : 0.5f);
            // TODO: 스파크 소리 (기획서 K2, Phase 8)
        }
    }

    // 스파크 조명 + 윤석 모습 (켜고 끄기만)
    // 번쩍: 고른 조명 하나만 켬 / 끔: 전부 끔 (+ 윤석은 번쩍일 때만 보임)
    void SetSpark(bool on)
    {
        if (sparks != null)
            for (int i = 0; i < sparks.Length; i++)
                if (sparks[i] != null) sparks[i].enabled = on && i == currentSpark;
        if (yunseokRenderers != null)
            foreach (var r in yunseokRenderers) if (r != null) r.enabled = on;
    }

    void OnExitClicked()
    {
        if (!active || !AllRepaired || dead || leaving) return;
        leaving = true;                                   // 페이드 동안 위험도·즉사 멈춤
        if (owner == null || !owner.RequestExit()) leaving = false;
    }

    bool MouseInBottom()
    {
        return (Input.mousePosition.y / Mathf.Max(1, Screen.height)) < bottomZone;
    }

    static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform c in parent)
        {
            if (c.name == childName) return c;
            var deeper = FindChild(c, childName);
            if (deeper != null) return deeper;
        }
        return null;
    }
}
