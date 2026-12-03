using UnityEngine;
using UnityEngine.UI;

// 비상 종: 일반 종으로 연호를 못 막았을 때 쓰는 진짜 최후 수단.
// - 효과: 연호가 돌아다니는 중이든 창문앞이든 100% 스폰 전으로 (재등장 대기). 등장 전·빼꼼·관리실 안은 헛방.
//   (2026-11-26 유저: "A안 + 창문 상황이 아니더라도 쓰면 연호를 처음으로" — 구현노트 §15.24. 예전엔 창문앞일 때만)
// - 누르면 효과 여부와 상관없이 횟수·쿨·배터리 소모 (없는데 누른 건 플레이어 실수).
// - 오디오 시스템과 별개 장치: 오디오 고장 중에도 작동, 소진해도 오디오 고장 안 남, 리셋으로 안 채워짐.
// - 창문 옆 벽 World Space 버튼 (가운데 구역 볼 때만 표시).
public class EmergencyBell : MonoBehaviour
{
    [Header("참조")]
    public Yeonho yeonho;
    public ViewController viewController;
    public CanvasGroup buttonGroup;      // 비상 종 버튼 (가운데 볼 때만)
    public int centerZone = 1;           // 가운데 구역

    [Header("대가")]
    public float batteryCost = 20f;      // 배터리 왕창
    public float cooldown = 60f;         // 쿨 아주 길게 (연속 실패 방지)
    public int usesPerNight = 2;         // 하루 2번

    [HideInInspector] public bool inputLocked = false;   // 방전 암전: 버튼 숨김 + 작동 안 함 (BatteryBlackout가 세팅)

    // 3D 모델(EmergencyBellModel)용 (12-03) — 빨간 버튼 빛남·눌림
    public bool IsReady => !inputLocked && usesLeft > 0 && cooldownTimer <= 0f;   // 지금 누르면 작동하나
    public event System.Action OnPressed;                                         // 버튼이 눌린 순간 (작동 여부와 상관없이)

    private int usesLeft;
    private float cooldownTimer = 0f;

    void Start()
    {
        usesLeft = usesPerNight;
        if (viewController == null) viewController = FindAnyObjectByType<ViewController>();
        if (yeonho == null) yeonho = FindAnyObjectByType<Yeonho>();
        AttachModel();
    }

    // 씬에 놓은 비상 종 모델(Office_EmergencyBell…)에 EmergencyBellModel이 없으면 자동으로 붙임
    //   (12-01 창고 통로 환풍구 덮개를 안 붙여서 안 열렸던 일 — 모델만 놓으면 되게)
    void AttachModel()
    {
        if (FindAnyObjectByType<EmergencyBellModel>() != null) return;
        foreach (var t in FindObjectsByType<Transform>())
        {
            if (!t.name.StartsWith("Office_EmergencyBell") || t.Find("Bell_Button") == null) continue;
            var m = t.gameObject.AddComponent<EmergencyBellModel>();
            m.bell = this;
            Debug.Log($"비상 종 모델 '{t.name}'에 EmergencyBellModel 자동으로 붙임 (빨간 버튼 빛남·눌림)");
            return;
        }
    }

    void Update()
    {
        // 쿨 감소
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        // 가운데 구역 볼 때만 버튼 표시
        bool showBell = !inputLocked && (viewController != null && viewController.currentZone == centerZone);
        if (buttonGroup != null)
        {
            buttonGroup.alpha = showBell ? 1f : 0f;
            buttonGroup.interactable = showBell;
            buttonGroup.blocksRaycasts = showBell;
        }
    }

    // 버튼 OnClick이 호출
    public void PressEmergencyBell()
    {
        if (inputLocked) return;   // 방전 암전

        OnPressed?.Invoke();       // 모델 버튼이 쑥 들어감 (횟수·쿨이 없어도 눌리긴 함 — 작동만 안 함)

        // 횟수 소진 → 그냥 안 눌림 (오디오와 무관)
        if (usesLeft <= 0)
        {
            Debug.Log("비상 종 소진 - 작동 안 함");
            // TODO: 거부음 사운드 (Phase 8)
            return;
        }

        // 쿨타임 중
        if (cooldownTimer > 0f)
        {
            Debug.Log($"비상 종 쿨타임 중 ({cooldownTimer:F0}초 남음)");
            // TODO: 거부음 사운드 (Phase 8)
            return;
        }

        // 누른 순간 무조건 소모 (헛방이어도)
        usesLeft--;
        cooldownTimer = cooldown;
        if (BatteryManager.Instance != null) BatteryManager.Instance.Drain(batteryCost);
        // TODO: 비상 종소리 (Phase 8)

        bool effective = (yeonho != null) && yeonho.EmergencyPush();
        if (effective)
            Debug.Log($"★ 비상 종 발동! 연호 반응 중 → 곧 완전 후퇴 (남은 횟수 {usesLeft})");
        else
            Debug.Log($"비상 종 헛방 — 연호가 아직 안 나왔거나 이미 빼꼼·관리실 안 (남은 횟수 {usesLeft})");
    }
}
