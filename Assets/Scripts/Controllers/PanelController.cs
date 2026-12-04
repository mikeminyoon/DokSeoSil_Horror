using UnityEngine;

// 리셋 패널 컨트롤러: 왼쪽 구역 가면 카메라가 패널로 전진(자동),
// Exit 버튼으로 패널 끄고 가운데 복귀.
// Player에 붙인다.
public class PanelController : MonoBehaviour
{
    [Header("참조")]
    public ViewController viewController;
    public Transform panelViewPoint;        // 카메라가 다가갈 목표점 (패널 앞)
    public CCTVController cctv;
    public AudioSystem audioSystem;
    public CameraSystem cameraSystem;
    public VentilationSystem ventSystem;

    [Header("패널 구역")]
    public CanvasGroup panelButtons;        // 패널 UI CanvasGroup (패널 열릴 때만 활성화)

    [Header("작동 조건")]
    public int panelZone = 0;               // 왼쪽 구역
    public int centerZone = 1;              // 끄면 돌아갈 구역

    [Header("전진 속도")]
    public float moveSpeed = 6f;

    [Header("전체 리셋 (오디오+카메라+환기 동시 — 몇 개든 8초, 따로 하는 것보다 빠름)")]
    public float resetAllDuration = 8f;

    public bool isPanelOpen = false;        // 다른 스크립트가 읽을 수 있게
    public bool inputLocked = false;        // 방전 암전 등: 패널 자동 열림 막음 (카메라 복귀 이동은 계속 처리)
    private Camera cam;
    private Transform camT;

    // 카메라 원래 집 위치 (고정 — 저장 안 하고 이걸로 복귀)
    private Vector3 homeLocalPos;
    private Quaternion homeLocalRot;

    private bool returning = false;
    private bool resetAllActive = false;    // 전체 리셋 버튼으로 시작한 리셋이 진행 중
    private float powerCutCloseTimer = -1f; // 정전: 꺼진 패널을 잠깐 보고 있다가 Exit처럼 물러남 (-1 = 없음)

    // 전체 리셋 진행 중인가 (ResetPanelMenu가 "reboot all" 옆에만 rebooting 띄울 때 씀)
    public bool IsResettingAll => resetAllActive;

    // 카메라 집 자리 (플레이어 기준) — 점프스케어가 카메라를 여기로 되돌려 놓고 시작함 (JumpscareDirector)
    public Vector3 HomeLocalPos => homeLocalPos;
    public Quaternion HomeLocalRot => homeLocalRot;

    // 리셋은 한 번에 하나만 (원작 FNAF3 정비 패널 규칙) — 개별이든 전체든 진행 중이면 다른 리셋 버튼은 안 먹힘.
    // 각 시스템의 StartReset()이 이걸 보고 거절함.
    public bool IsBusy => AnySystemResetting();

    bool AnySystemResetting()
    {
        return (audioSystem != null && audioSystem.IsResetting())
            || (cameraSystem != null && cameraSystem.IsResetting())
            || (ventSystem != null && ventSystem.IsResetting());
    }

    void Start()
    {
        cam = GetComponentInChildren<Camera>();
        camT = cam.transform;
        if (audioSystem == null) audioSystem = FindAnyObjectByType<AudioSystem>();
        if (cameraSystem == null) cameraSystem = FindAnyObjectByType<CameraSystem>();
        if (ventSystem == null) ventSystem = FindAnyObjectByType<VentilationSystem>();
        if (viewController == null) viewController = GetComponent<ViewController>();

        // 처음 위치 = 영원한 집 (구역 전환은 부모 회전이라 카메라 자식 위치는 안 바뀜)
        homeLocalPos = camT.localPosition;
        homeLocalRot = camT.localRotation;

        SetButtons(false);   // 시작 시 꺼둠
    }

    void Update()
    {
        // 전체 리셋: 세 시스템 리셋이 다 끝나면 표시 해제
        if (resetAllActive && !AnySystemResetting()) resetAllActive = false;

        // 정전으로 꺼진 패널 — 잠깐 뒤 Exit와 똑같이 닫힘
        if (powerCutCloseTimer >= 0f)
        {
            powerCutCloseTimer -= Time.deltaTime;
            if (powerCutCloseTimer < 0f && isPanelOpen) DoClose();
        }

        if (!isPanelOpen && !returning)
        {
            if (!inputLocked && viewController.enabled && viewController.currentZone == panelZone)
                OpenPanel();
        }
        else if (isPanelOpen)
        {
            // 패널로 전진 (위치 + 회전 둘 다) — ViewController가 꺼져있으므로 패널이 책임
            camT.position = Vector3.Lerp(camT.position, panelViewPoint.position, moveSpeed * Time.deltaTime);
            camT.rotation = Quaternion.Slerp(camT.rotation, panelViewPoint.rotation, moveSpeed * Time.deltaTime);
        }

        if (returning)
        {
            // 복귀: 항상 고정된 집으로 (어중간한 위치 저장 문제 없음)
            camT.localPosition = Vector3.Lerp(camT.localPosition, homeLocalPos, moveSpeed * Time.deltaTime);
            camT.localRotation = Quaternion.Slerp(camT.localRotation, homeLocalRot, moveSpeed * Time.deltaTime);

            float posDist = Vector3.Distance(camT.localPosition, homeLocalPos);
            float rotDist = Quaternion.Angle(camT.localRotation, homeLocalRot);

            if (posDist < 0.02f && rotDist < 0.5f)
            {
                camT.localPosition = homeLocalPos;
                camT.localRotation = homeLocalRot;
                returning = false;
            }
        }
    }

    // 패널 열기 (왼쪽 구역 진입 시 자동)
    void OpenPanel()
    {
        isPanelOpen = true;
        returning = false;

        // CCTV가 복귀 중이었으면 중단 (카메라 뺏기)
        if (cctv != null) cctv.CancelReturn();

        viewController.enabled = false;

        SetButtons(true);
    }

    // 패널 닫기 (Exit 버튼)
    public void ClosePanel()
    {
        // 리셋 중이면 못 나감 (손 묶임) — 오디오/카메라/환기 어느 쪽이든
        if (audioSystem != null && audioSystem.IsResetting())
        {
            Debug.Log("오디오 리셋 중 - 패널 못 나감");
            return;
        }
        if (cameraSystem != null && cameraSystem.IsResetting())
        {
            Debug.Log("카메라 리셋 중 - 패널 못 나감");
            return;
        }
        if (ventSystem != null && ventSystem.IsResetting())
        {
            Debug.Log("환기 리셋 중 - 패널 못 나감");
            return;
        }

        DoClose();
    }

    // 리셋 잠금 무시하고 강제로 닫기 (방전 암전 — 패널도 전원이 나가서 리셋이 의미 없음)
    public void ForceCloseIgnoringReset()
    {
        if (isPanelOpen) DoClose();
    }

    // 정전(배선 고장)으로 패널 화면이 꺼짐 (12-05 유저 — "뚝 끊기면서 가운데로 돌아옴, Exit 누를 때처럼"):
    //   화면(버튼)은 바로 꺼지고, delay초 동안 꺼진 패널을 보고 있다가 → Exit와 똑같이 물러나며 정면으로
    //   (예전엔 조명이 꺼지는 같은 프레임에 바로 물러나서 어두워지는 것과 겹쳐 뚝 끊긴 것처럼 보였음)
    public void PowerCutClose(float delay)
    {
        if (!isPanelOpen) return;
        SetButtons(false);
        if (delay <= 0f) { DoClose(); return; }
        powerCutCloseTimer = delay;
    }

    void DoClose()
    {
        powerCutCloseTimer = -1f;
        isPanelOpen = false;
        returning = true;

        viewController.currentZone = centerZone;
        viewController.enabled = true;
        viewController.SuppressEdgeUntilRelease();

        SetButtons(false);
    }

    // 전체 리셋 버튼이 호출 — 오디오+카메라+환기 동시 시작(8초, 고장 여부 무관 예방적 가능)
    public void ResetAll()
    {
        if (IsBusy)
        {
            Debug.Log("리셋 진행 중 — 끝나야 전체 리셋 가능 (한 번에 하나)");
            // TODO: 거부음 (Phase 8)
            return;
        }

        if (audioSystem != null) audioSystem.StartResetFor(resetAllDuration);
        if (cameraSystem != null) cameraSystem.StartResetFor(resetAllDuration);
        if (ventSystem != null) ventSystem.StartResetFor(resetAllDuration);
        if (AnySystemResetting()) resetAllActive = true;
    }

    // 점프스케어 등으로 강제 취소
    public void ForceCancel()
    {
        if (isPanelOpen)
            ClosePanel();
    }

    // 다른 기기(CCTV)가 카메라를 가져갈 때 호출 → 패널은 손 뗌
    public void CancelReturn()
    {
        returning = false;
    }

    void SetButtons(bool on)
    {
        if (panelButtons == null) return;
        panelButtons.alpha = on ? 1f : 0f;
        panelButtons.interactable = on;
        panelButtons.blocksRaycasts = on;
    }
}