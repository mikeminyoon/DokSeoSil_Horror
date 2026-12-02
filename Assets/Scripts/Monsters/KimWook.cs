using UnityEngine;
using System.Text.RegularExpressions;

// 김욱 (팬텀 벌룬보이) — 엔진 B 큐형. 직접 죽이지 않는 "빈틈 만드는" 귀신. 기획서 §3 / 구현노트 §15.12
//
// 원작 팬텀 BB식 "기습형": 보던 화면에 끼어들고, 2초 안에 피하면 사라짐.
//
// [등장] 20초마다 주사위 rand(0~9) < 밤별 AI → 성공하면 등장 (지직 스태틱 한 번).
//        - CCTV 켜져 있으면 currentCamChance(50%) 확률로 "지금 보는 카메라"에 끼어듦
//        - 아니면 화면이 보이는 카메라 중 랜덤 (CAM02 창고는 화면이 원래 안 보여서 제외 — 12-02 새 맵: 윗복도·로비 포함 7대)
//        실패하면 그 20초는 안 나옴 → 리듬을 읽을 수 없음.
// [위험] 그 카메라 화면을 밤별 노출 한계(지금 2초) 보면 → 점프스케어(CCTV 강제로 내려감) + 환기 오류.
// [피함] 한 번 본 뒤 플레이어가 "직접" 다른 방으로 넘기거나 CCTV 끄면 → 그 자리에서 사라짐 (조용히).
//        다른 귀신 때문에 지직거리는 동안은 피한 게 아님 → 시간만 잠깐 멈춤.
// [안 마주침] 아무도 안 보면 다음 주사위 때 조용히 사라지거나 옮김 ("아직 있나?" 불안 유지 — 사라질 땐 지직 없음).
//
// [도는 카메라] 좌우로 도는 카메라(CctvPan)여도 김욱은 그 자리에 그대로 (12-02 유저 — 따라 돌지 않음)
//        ⚠️ 카메라 각도를 크게 하면 김욱이 화면 밖으로 밀려나도 노출 시간은 참 (지금 각도 3~8°에선 화면 안)
//
// KimWook 모델에 직접 붙임. 숨길 때는 오브젝트를 끄지 않고 렌더러만 끔(스크립트가 계속 돌아야 해서).
public class KimWook : MonoBehaviour
{
    [Header("엔진 B — 밤별 (인덱스 = 밤 숫자, [0]은 안 쓰는 칸)")]
    [Tooltip("rand(0~9) < AI 이면 등장. 0 = 비활성. 기획서: 1~2일 비활성 / 3일 낮음 / 4일 보통 / 5일 높음 (숫자는 임의로 3/5/7)")]
    public int[] aiByNight = { 0, 0, 0, 3, 5, 7 };
    [Tooltip("테스트용: 0 이상이면 밤 상관없이 이 AI 사용. -1 = 끔(평소)")]
    public int testAiOverride = -1;

    [Header("시간대 (구현노트 §15.31 — 몇 시부터 나오고, 밤이 깊을수록 세짐)")]
    [Tooltip("밤별 시작 시각 (인덱스 = 밤, 값 = 시, 12시 = 0). 그 시 전엔 쉼. 전부 12시~ (3일차 12~1시 첫 등장)")]
    public int[] startHourByNight = { 0, 0, 0, 0, 0, 0 };
    [Tooltip("시간대별 AI 가산 (인덱스 = 시, 12시 = 0 ~ 6시). 원작 FNAF1처럼 밤이 깊을수록 +")]
    public int[] aiAddByHour = { 0, 0, 0, 1, 1, 2, 2 };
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
    public float cycleTime = 20f;       // 주사위 굴리는 간격 (고정)
    [Range(0f, 1f)] public float currentCamChance = 0.5f;   // CCTV 켜져 있을 때 "지금 보는 카메라"에 끼어들 확률

    [Header("노출 — 밤별")]
    [Tooltip("이만큼 보면 공격(초). 기획서: 3일 김 → 5일 짧음 (숫자 미정이라 지금 값 2초로 채움)")]
    public float[] exposureLimitByNight = { 0f, 2f, 2f, 2f, 2f, 2f };
    float ExposureLimit => GameManager.ByNight(exposureLimitByNight);

    [Header("카메라 앞 위치")]
    [Tooltip("비워두면 nodeParent(없으면 'KW_MovePoint')의 자식들을 이름 속 CAM 번호로 자동 정렬해서 채움")]
    public Transform[] camNodes;        // 인덱스 = roomFeeds 인덱스 = CAM 번호 - 1 (0=CAM01 세로복도 ... 7=CAM08 로비)
    public Transform nodeParent;

    [Header("참조 (비워두면 자동으로 찾음)")]
    public MonitorDisplay monitor;
    public CCTVController cctv;
    public VentilationSystem vent;
    public JumpscareOverlay jumpscare;

    [Header("상태 (확인용)")]
    public int queuedRoom = -1;         // 지금 떠 있는 카메라 (-1 = 없음)
    public float exposure = 0f;
    public bool seen = false;           // 이번 등장에서 플레이어가 한 번이라도 봤나 (봤으면 넘기는 순간 사라짐)

    private float cycleTimer;
    private Renderer[] renderers;

    void Start()
    {
        if (monitor == null) monitor = FindAnyObjectByType<MonitorDisplay>();
        if (cctv == null) cctv = FindAnyObjectByType<CCTVController>();
        if (vent == null) vent = FindAnyObjectByType<VentilationSystem>();
        if (jumpscare == null) jumpscare = FindAnyObjectByType<JumpscareOverlay>();

        renderers = GetComponentsInChildren<Renderer>(true);
        if (camNodes == null || camNodes.Length == 0) AutoFillNodes();
        else if (monitor != null && monitor.roomFeeds != null && camNodes.Length != monitor.roomFeeds.Length)
        {
            // 칸 수가 CCTV 방 수와 다름 = 맵 바뀌기 전 목록 (12-02 — 옛 순서 6칸이 남아 있었음) → 이름으로 다시 채움
            Debug.LogWarning($"김욱: Cam Nodes {camNodes.Length}칸 ≠ CCTV 방 {monitor.roomFeeds.Length}개 → KW_MovePoint 이름(CAM 번호)으로 다시 채움. " +
                             "Inspector에서 Cam Nodes 크기를 0으로 해두면 이 경고 안 뜸");
            AutoFillNodes();
        }

        SetVisible(false);
        cycleTimer = cycleTime;
    }

    void Update()
    {
        if (AI <= 0) return;   // AI 0 = 비활성 (오늘 밤 안 나옴)

        cycleTimer -= Time.deltaTime;
        if (cycleTimer <= 0f)
        {
            cycleTimer = cycleTime;
            Roll();
        }

        if (queuedRoom >= 0) UpdateExposure();
    }

    // === 20초마다 주사위 ===
    void Roll()
    {
        Leave();   // 일단 사라짐 (계속 있을지는 이번 주사위로 다시 결정)

        if (Random.Range(0, 10) >= AI) return;   // 이번엔 안 나옴

        int room = PickRoom();
        if (room >= 0) Appear(room);
    }

    int PickRoom()
    {
        // CCTV 켜져 있으면 절반 확률로 "지금 보는 카메라"에 끼어듦 (그 방에 위치가 있을 때만, 창고 제외)
        if (cctv != null && cctv.isCameraDown && monitor != null && Random.value < currentCamChance)
        {
            int cur = monitor.currentRoom;
            if (IsValidRoom(cur)) return cur;
        }

        var candidates = new System.Collections.Generic.List<int>();
        for (int i = 0; i < camNodes.Length; i++)
            if (IsValidRoom(i)) candidates.Add(i);
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : -1;
    }

    bool IsValidRoom(int i)
    {
        return i >= 0 && i < camNodes.Length && camNodes[i] != null && i != StorageIndex;
    }

    int StorageIndex => (monitor != null) ? monitor.storageRoomIndex : 1;

    void Appear(int room)
    {
        queuedRoom = room;
        exposure = 0f;
        seen = false;
        transform.position = camNodes[room].position;
        transform.rotation = camNodes[room].rotation;
        SetVisible(true);
        if (monitor != null) monitor.GhostMoveStatic();   // 다른 귀신 이동처럼 지직 한 번
        Debug.Log($"★ 김욱 등장 — CAM{room + 1:00}");
    }

    void Leave()
    {
        if (queuedRoom < 0) return;
        queuedRoom = -1;
        exposure = 0f;
        seen = false;
        SetVisible(false);   // 조용히 (지직 없음)
    }

    // === 보고 있나 / 피했나 ===
    void UpdateExposure()
    {
        // 플레이어가 김욱 카메라에 "머물러" 있나 (CCTV 켜져 있고 그 방 선택 중)
        bool onHisCam = cctv != null && cctv.isCameraDown
                        && monitor != null && monitor.currentRoom == queuedRoom;

        // 실제로 화면에 보이나 (전환 스태틱·고장 스태틱 중엔 안 보임)
        bool cameraBroken = monitor != null && monitor.cameraSystem != null && monitor.cameraSystem.IsCameraBroken();
        bool visibleNow = onHisCam && monitor.state == MonitorDisplay.State.Active && !cameraBroken;

        if (visibleNow)
        {
            seen = true;
            exposure += Time.deltaTime;
            if (exposure >= ExposureLimit) Attack();
            return;
        }

        // 한 번 본 뒤 직접 다른 방으로 넘기거나 CCTV 끔 → 피함 → 그 자리에서 사라짐
        if (seen && !onHisCam)
        {
            Debug.Log($"김욱 피함 (CAM{queuedRoom + 1:00}에서 {exposure:F1}초 만에 빠져나감)");
            Leave();
            return;
        }

        // 그 외(아직 안 봄 / 다른 귀신 때문에 지직거리는 중 / 카메라 고장 중) → 시간만 멈춤
    }

    // === 공격: 점프스케어(CCTV 강제로 내려감) + 환기 오류 ===
    void Attack()
    {
        Debug.Log($"★★ 김욱 공격! CAM{queuedRoom + 1:00}를 너무 오래 봄 → 환기 오류");
        Leave();
        if (jumpscare != null) jumpscare.Play();        // CCTV/패널 강제 닫힘 → 그게 화면 전환이라 연호·현승 연쇄
        if (vent != null) vent.BreakVent("김욱");
        // 연호 흉포는 YeonhoAggression이 "환기 오류 중" 상태를 보고 자동으로 켬
    }

    void SetVisible(bool on)
    {
        if (renderers == null) return;
        foreach (var r in renderers) r.enabled = on;
    }

    // KW_MovePoint 자식들을 이름 속 "CAM숫자"로 정렬해서 채움 (예: "Bathroom(CAM4)" → 인덱스 3)
    void AutoFillNodes()
    {
        if (nodeParent == null)
        {
            var go = GameObject.Find("KW_MovePoint");
            if (go != null) nodeParent = go.transform;
        }
        if (nodeParent == null)
        {
            Debug.LogWarning("김욱: 카메라 앞 위치를 못 찾음 (camNodes 비어 있고 KW_MovePoint도 없음)");
            camNodes = new Transform[0];
            return;
        }

        // 칸 수 = CCTV 방 수 (12-02 새 맵 8개 — 예전엔 6으로 고정이라 CAM07·08이 빠졌음)
        int count = (monitor != null && monitor.roomFeeds != null && monitor.roomFeeds.Length > 0) ? monitor.roomFeeds.Length : 8;
        camNodes = new Transform[count];
        foreach (Transform child in nodeParent)
        {
            var m = Regex.Match(child.name, @"cam\s*0?(\d+)", RegexOptions.IgnoreCase);
            if (!m.Success) continue;
            int idx = int.Parse(m.Groups[1].Value) - 1;
            if (idx >= 0 && idx < camNodes.Length) camNodes[idx] = child;
        }

        // 확인용 한 줄 (창고 칸은 원래 비어 있음)
        var parts = new System.Collections.Generic.List<string>();
        for (int i = 0; i < camNodes.Length; i++)
            parts.Add($"CAM{i + 1}{(camNodes[i] != null ? "" : (i == StorageIndex ? " 창고(제외)" : " ★없음"))}");
        Debug.Log("김욱 카메라 자리: " + string.Join(" / ", parts));
    }
}
