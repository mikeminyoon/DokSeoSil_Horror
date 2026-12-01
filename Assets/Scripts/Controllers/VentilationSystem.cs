using UnityEngine;
using UnityEngine.UI;

// 환기 시스템 (산소순환장치) — 직접 죽이지 않는 "빈틈 여는" 장치 (기획서 ③, 구현노트 §12·§15)
//
// [고장 원인]
//  - 환기 수치 (원작 FNAF3 — 구현노트 §15.33): 0에서 시작, -10이면 오류
//      ① 기본 소모: 밤별 N초마다 -1 (2일 12 / 3일 10 / 4일 9 / 5일 8, 1일차 꺼짐)
//      ② 방치 소모: CCTV·패널을 10초 넘게 안 보면 매초 -1 추가 (보면 0부터 다시, 정전 중엔 멈춤)
//  - 셔터 장시간 폐쇄 (공기 게이지 — 우리 게임 고유, 따로 굴러감)
//  - 김욱 / 준영 공격 → BreakVent() (즉시)
//
// [고장 효과]
//  - 셔터 강제 개방 + 못 닫음 (질식 방지 안전장치) → 현우가 그 틈에 침투 가능
//  - 주기적으로 화면이 어두워졌다 돌아옴 = 강제 화면 전환 (연호 창문앞→빼꼼, 빼꼼→즉사, 현승 armed→즉시 STRIKE1)
//  - 연호 흉포: YeonhoAggression이 "환기 오류 중" 상태를 보고 자동으로 켬
//
// [리셋] 패널에서 5초 (고장 없어도 예방적으로 가능 — 환기 수치·공기 게이지 초기화)
public class VentilationSystem : MonoBehaviour
{
    [Header("참조")]
    public ShutterController shutter;
    public ScreenTransitionDetector transitionDetector;
    // ⚠️ 지금은 비워두는 게 정상 — Start에서 검은 화면을 자동 생성함.
    // Phase 8에서 직접 만든 흐려짐 연출(Canvas + CanvasGroup)로 바꾸고 싶을 때만 여기에 연결.
    // (이름은 blur지만 실제로는 "검게 어두워짐". 진짜 흐림은 Phase 8 포스트프로세싱)
    [Tooltip("비워두면 자동 생성. Phase 8에서 직접 만든 흐려짐 연출로 교체할 때만 연결 (CanvasGroup 필요)")]
    public CanvasGroup blurOverlay;

    [Header("고장 상태")]
    public bool isVentBroken = false;

    [Header("원인: 셔터 장시간 폐쇄 (공기 게이지)")]
    public float closedGrace = 5f;       // 이만큼은 닫아도 게이지 안 쌓임 (현우 격퇴 유지 시간)
    public float airLimit = 20f;         // 유예 이후 쌓인 게이지가 이만큼 되면 고장
    public float closedTime = 0f;        // (확인용) 닫힌 시간 — 열면 0이 아니라 연 만큼 줄어듦(깜빡 꼼수 방지)
    public float airGauge = 0f;          // (확인용) 공기 탁함 게이지 — 닫혀서 유예 넘으면 +, 열면 -

    [Header("원인: 환기 수치 (원작 FNAF3 — 유저 12-01, 구현노트 §15.33)")]
    [Tooltip("밤별 기본 소모 간격(초) — 이만큼마다 -1. 0 = 그 밤엔 환기 수치 꺼짐(방치 소모도 없음). " +
             "인덱스 = 밤, [0]은 안 쓰는 칸. 원작 2일 12 / 3일 10 / 4일 9 / 5일 8 (원작 6일 6은 우리 게임에 없음)")]
    public float[] drainIntervalByNight = { 0f, 0f, 12f, 10f, 9f, 8f };
    [Tooltip("CCTV·패널을 이만큼(초) 넘게 안 보면 '방치' — 그때부터 방치 소모 시작. CCTV를 올리거나 패널을 열면 0부터 다시")]
    public float idleLimit = 10f;
    [Tooltip("방치 소모 간격(초) — 원작 1초마다 -1")]
    public float idleDrainInterval = 1f;
    [Tooltip("환기 수치가 이 값이 되면 환기 오류 (원작 -10)")]
    public int errorAt = -10;

    [Header("환기 수치 (확인용)")]
    public int ventValue = 0;            // 0에서 시작 → errorAt이면 오류. 리셋하면 0
    public float idleTime = 0f;          // CCTV·패널을 안 본 시간
    private float drainTimer = 0f;
    private float idleDrainTimer = 0f;

    [Header("효과: 주기적 흐려짐 = 강제 화면 전환")]
    public float firstBlurDelay = 8f;    // 고장 후 첫 흐려짐까지
    public float blurInterval = 12f;     // 이후 반복 간격
    public float fadeTime = 0.5f;        // 어두워지는 시간 = 돌아오는 시간

    [Header("리셋")]
    public float resetDuration = 5f;

    private float blurTimer = 0f;
    private float fadeTimer = -1f;       // 흐려짐 진행 시간 (-1 = 흐려짐 없음)
    private bool transitionFired = false;
    private float resetTimer = 0f;
    private bool isResetting = false;
    private float activeResetDuration = 5f;

    void Start()
    {
        if (shutter == null) shutter = FindAnyObjectByType<ShutterController>();
        if (transitionDetector == null) transitionDetector = FindAnyObjectByType<ScreenTransitionDetector>();
        if (blurOverlay == null) blurOverlay = CreateBlurOverlay();
        blurOverlay.alpha = 0f;

        // 환기 오류 경보(경고등 + 사이렌) — 없으면 자동으로 붙임
        if (FindAnyObjectByType<VentAlarm>() == null) gameObject.AddComponent<VentAlarm>();
    }

    void Update()
    {
        UpdateFade();   // 진행 중인 흐려짐은 끝까지 (중간에 끊기면 어색)

        // 리셋 진행 중 — 고장 효과·게이지 모두 멈춤
        if (isResetting)
        {
            resetTimer += Time.deltaTime;
            if (resetTimer >= activeResetDuration)
                CompleteReset();
            return;
        }

        if (isVentBroken)
        {
            // 주기적 흐려짐
            blurTimer -= Time.deltaTime;
            if (blurTimer <= 0f)
            {
                StartFade();
                blurTimer = blurInterval;
            }
            return;   // 고장 중엔 셔터가 열려 있으니 게이지 안 돎
        }

        UpdateAirGauge();
        if (!isVentBroken) UpdateVentMeter();
    }

    // === 원인: 환기 수치 (원작 FNAF3) ===
    void UpdateVentMeter()
    {
        float interval = GameManager.ByNight(drainIntervalByNight);
        if (interval <= 0f) { idleTime = 0f; return; }   // 그 밤엔 꺼짐 (1일차)
        float dt = Time.deltaTime;

        // ① 기본 소모 — 시간이 지나면 저절로
        drainTimer += dt;
        while (drainTimer >= interval)
        {
            drainTimer -= interval;
            ventValue -= 1;
        }

        // ② 방치 소모 — CCTV·패널을 idleLimit초 넘게 안 보면 매초 -1 추가
        //    "보는 중" = CCTV 켬 또는 패널 엶 (창문·환풍구 보는 건 방치로 침 — 원작 그대로, 유저 A)
        //    정전 중엔 CCTV·패널이 꺼져서 볼 수가 없으니 멈춤
        bool viewing = transitionDetector != null && transitionDetector.PlayerIsUp;
        bool outage = WiringFailure.Instance != null && WiringFailure.Instance.IsActive;
        if (viewing || outage)
        {
            idleTime = 0f;
            idleDrainTimer = 0f;
        }
        else
        {
            idleTime += dt;
            if (idleTime > idleLimit)
            {
                idleDrainTimer += dt;
                float step = Mathf.Max(0.1f, idleDrainInterval);
                while (idleDrainTimer >= step)
                {
                    idleDrainTimer -= step;
                    ventValue -= 1;
                }
            }
        }

        if (ventValue <= errorAt)
            BreakVent($"환기 수치 {errorAt} (시간 + 방치)");
    }

    // === 원인: 공기 게이지 ===
    void UpdateAirGauge()
    {
        if (shutter == null) return;
        float dt = Time.deltaTime;

        if (shutter.isShutterClosed)
        {
            closedTime += dt;
            if (closedTime > closedGrace)
                airGauge += dt;          // 유예(5초) 넘은 뒤부터 쌓임
        }
        else
        {
            closedTime = Mathf.Max(0f, closedTime - dt);   // 깜빡 열었다 닫아도 유예가 다시 생기지 않게
            airGauge = Mathf.Max(0f, airGauge - dt);
        }

        if (airGauge >= airLimit)
            BreakVent("셔터 장시간 폐쇄");
    }

    // === 고장 발생 (김욱/준영도 나중에 이걸 호출) ===
    public void BreakVent(string reason)
    {
        if (isVentBroken) return;
        isVentBroken = true;
        blurTimer = firstBlurDelay;
        if (shutter != null) shutter.SetForcedOpen(true);
        Debug.Log($"★★ 환기 오류! ({reason}) — 셔터 강제 개방, 주기적 흐려짐. 리셋 필요");
        // 연호 흉포는 YeonhoAggression이 "환기 오류 중" 상태를 보고 자동으로 켬
        // 경보(경고등 + 사이렌)는 VentAlarm이 "환기 오류 중" 상태를 보고 자동으로 켬
    }

    // === 흐려짐 연출 (임시: 검은 화면) ===
    void StartFade()
    {
        fadeTimer = 0f;
        transitionFired = false;
    }

    void UpdateFade()
    {
        if (fadeTimer < 0f) return;

        fadeTimer += Time.deltaTime;
        float t = fadeTimer / fadeTime;   // 0~1 어두워짐, 1~2 돌아옴

        // 가장 어두운 순간 = 강제 화면 전환 (한 번만)
        if (!transitionFired && t >= 1f)
        {
            transitionFired = true;
            if (transitionDetector != null) transitionDetector.ForceTransition();
        }

        float alpha = (t <= 1f) ? t : 2f - t;
        if (blurOverlay != null) blurOverlay.alpha = Mathf.Clamp01(alpha) * 0.95f;

        if (t >= 2f)
        {
            fadeTimer = -1f;
            if (blurOverlay != null) blurOverlay.alpha = 0f;
        }
    }

    // 흐려짐용 검은 화면 자동 생성 (Inspector 연결 누락 방지)
    // sortingOrder 100 = 다른 UI 위 (임시 — 점프스케어와 겹치면 잠깐 가려질 수 있음, Phase 8에서 정리)
    CanvasGroup CreateBlurOverlay()
    {
        return ScreenOverlayFactory.CreateBlack("VentBlurOverlay (자동 생성)", 100);
    }

    // === 리셋 ===
    // 개별 리셋 (패널 버튼 OnClick) — ⚠️ 버튼용이라 매개변수 붙이지 말 것
    public void StartReset()
    {
        // 리셋은 한 번에 하나만 (원작 정비 패널 규칙) — 다른 리셋(개별·전체)이 진행 중이면 안 먹힘
        var panel = FindAnyObjectByType<PanelController>();
        if (panel != null && panel.IsBusy)
        {
            Debug.Log("다른 리셋 진행 중 — 환기 리셋은 끝난 뒤에 (한 번에 하나)");
            // TODO: 거부음 (Phase 8)
            return;
        }
        StartResetFor(resetDuration);
    }

    // 시간 지정 리셋 (전체 리셋이 호출)
    public void StartResetFor(float duration)
    {
        if (isResetting) return;
        isResetting = true;
        resetTimer = 0f;
        activeResetDuration = duration;
        Debug.Log($"환기 리셋 시작... ({activeResetDuration}초)");
    }

    void CompleteReset()
    {
        isVentBroken = false;
        isResetting = false;
        resetTimer = 0f;
        closedTime = 0f;
        airGauge = 0f;           // 예방적 리셋 효과: 공기 게이지 초기화
        ventValue = 0;           // 환기 수치도 0으로 (원작: 재부팅하면 복구)
        drainTimer = 0f;
        idleTime = 0f;
        idleDrainTimer = 0f;
        if (shutter != null) shutter.SetForcedOpen(false);   // 잠금만 풀림, 셔터는 열린 채
        Debug.Log("환기 리셋 완료! (셔터 잠금 해제, 환기 수치·공기 게이지 초기화)");
    }

    public bool IsResetting() { return isResetting; }
    public bool IsVentBroken() { return isVentBroken; }
}
