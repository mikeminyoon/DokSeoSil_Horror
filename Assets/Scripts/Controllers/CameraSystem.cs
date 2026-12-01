using UnityEngine;

// 카메라 시스템: CCTV 과사용 처벌 (FNAF3 비디오 에러, §12.1 → 12-01 원작 방식으로 바꿈, 구현노트 §15.33)
// [카메라 수치] 0에서 시작 → -10이면 고장(완전 먹통, 스태틱)
//   CCTV를 켜고 있던 시간이 12초 쌓일 때마다 밤 숫자만큼 깎임 (2일 -2 … 5일 -5, 1일차 꺼짐)
//   CCTV를 꺼도 쌓인 시간은 그대로 (원작) → 고장까지 CCTV 시간: 2일 60초 / 3일 48초 / 4일 36초 / 5일 24초
//   고장 중·리셋 중엔 안 쌓임. 리셋하면 수치 0 (고장 안 났어도 예방적으로 가능)
// 종(오디오)은 이거랑 무관하게 계속 사용 가능. 리셋 패널에서 복구.
public class CameraSystem : MonoBehaviour
{
    [Header("참조 (비우면 자동으로 찾음)")]
    public CCTVController cctv;

    [Header("고장 상태")]
    public bool isCameraBroken = false;

    [Header("카메라 수치 (원작 FNAF3 — 유저 12-01)")]
    [Tooltip("CCTV를 켜고 있던 시간이 이만큼(초) 쌓일 때마다 한 번 깎음. CCTV를 꺼도 쌓인 시간은 그대로")]
    public float stepTime = 12f;
    [Tooltip("한 번에 깎는 양 (원작 = 밤 숫자). 0 = 그 밤엔 꺼짐. 인덱스 = 밤, [0]은 안 쓰는 칸")]
    public int[] stepAmountByNight = { 0, 0, 2, 3, 4, 5 };
    [Tooltip("카메라 수치가 이 값이 되면 고장 (원작 -10)")]
    public int errorAt = -10;

    [Header("카메라 수치 (확인용)")]
    public int cameraValue = 0;          // 0에서 시작 → errorAt이면 고장. 리셋하면 0
    public float cameraTime = 0f;        // 다음 깎기까지 쌓인 CCTV 시간 (CCTV 꺼도 유지)

    [Header("리셋")]
    public float resetDuration = 5f;

    private float resetTimer = 0f;
    private bool isResetting = false;
    private float activeResetDuration = 5f;  // 이번 리셋에 실제 적용되는 시간(전체 리셋이면 더 길어짐)

    void Start()
    {
        if (cctv == null) cctv = FindAnyObjectByType<CCTVController>();
    }

    void Update()
    {
        // 리셋 진행 중 — 최우선
        if (isResetting)
        {
            resetTimer += Time.deltaTime;
            if (resetTimer >= activeResetDuration)
                CompleteReset();
            return;
        }

        if (isCameraBroken) return;   // 고장 상태로 대기 (플레이어가 리셋 눌러야 함)

        int amount = GameManager.ByNight(stepAmountByNight);
        if (amount <= 0) return;      // 그 밤엔 꺼짐 (1일차)

        // CCTV 켜져 있을 때만 시간이 쌓임 (꺼도 쌓인 건 그대로 — 원작)
        if (cctv != null && cctv.isCameraDown)
        {
            cameraTime += Time.deltaTime;
            float step = Mathf.Max(0.1f, stepTime);
            while (cameraTime >= step && !isCameraBroken)
            {
                cameraTime -= step;
                cameraValue -= amount;
                if (cameraValue <= errorAt) BreakCamera();
            }
        }
    }

    void BreakCamera()
    {
        if (isCameraBroken) return;
        isCameraBroken = true;
        Debug.Log($"★★★ 카메라 시스템 고장! (CCTV 사용 시간 누적 — 수치 {cameraValue}) - 리셋 필요");
    }

    // 개별 리셋 (패널 버튼 OnClick이 호출) — 고장 안 났어도 예방적으로 실행 가능.
    // ⚠️ 버튼 OnClick은 매개변수 없는 함수만 찾으므로 여기엔 매개변수를 붙이지 말 것.
    public void StartReset()
    {
        // 리셋은 한 번에 하나만 (원작 정비 패널 규칙) — 다른 리셋(개별·전체)이 진행 중이면 안 먹힘
        var panel = FindAnyObjectByType<PanelController>();
        if (panel != null && panel.IsBusy)
        {
            Debug.Log("다른 리셋 진행 중 — 카메라 리셋은 끝난 뒤에 (한 번에 하나)");
            // TODO: 거부음 (Phase 8)
            return;
        }
        StartResetFor(resetDuration);
    }

    // 시간 지정 리셋 (전체 리셋이 호출 — §12.3 "둘 8s")
    public void StartResetFor(float duration)
    {
        if (isResetting) return;
        isResetting = true;
        resetTimer = 0f;
        activeResetDuration = duration;
        Debug.Log($"카메라 리셋 시작... ({activeResetDuration}초)");
    }

    void CompleteReset()
    {
        isCameraBroken = false;
        isResetting = false;
        resetTimer = 0f;
        cameraValue = 0;   // 수치 복구 (쌓인 시간은 그대로 — CCTV 시간은 원작처럼 계속 이어짐)
        Debug.Log("카메라 리셋 완료! (카메라 수치 0)");
    }

    public bool IsResetting() { return isResetting; }
    public bool IsCameraBroken() { return isCameraBroken; }
}
