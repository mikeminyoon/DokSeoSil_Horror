using UnityEngine;

// 창고런 환풍구 덮개 (12-01 유저 — 구현노트 §15.38) — 환풍구 모델(Office_StorageVent)에 붙임
//   창고에 갈 수 있을 때만 열려 있음: 정전(배선 고장) 중 + 배터리 살아 있음 + 6시 전 + 게임오버 아님
//   (StorageRun의 통로 버튼 조건과 같음 — 뒤를 보고 있는지만 뺌. 창고런 하는 동안에도 열린 채)
//   열림 = 덮개가 아래쪽 경첩을 축으로 방 쪽으로 툭 떨어져 바닥에 누움 / 복구되면 다시 닫힘
//   덮개 = 자식 Vent_Cover (원점 = 경첩선). 열리는 방향이 반대면 Open Angle을 음수로
// 순수 연출 (덜컹 소리는 Phase 8)
public class StorageVentCover : MonoBehaviour
{
    [Header("덮개 (비우면 자식 Vent_Cover 자동)")]
    public Transform cover;
    public Vector3 hingeAxis = Vector3.right;   // 경첩 축 (덮개 기준)
    public float openAngle = 90f;               // 열렸을 때 각도 (방 쪽으로 눕기)
    public float openTime = 0.35f;              // 떨어지는 시간 (빠르게 — 툭)
    public float closeTime = 0.8f;              // 닫히는 시간

    [Header("상태 (확인용)")]
    public bool isOpen = false;

    private Quaternion closedRot;
    private float t = 0f;           // 0 = 닫힘 ~ 1 = 열림
    private bool lastWant = false;

    void Start()
    {
        if (cover == null)
            foreach (var tr in GetComponentsInChildren<Transform>(true))
                if (tr != transform && tr.name.StartsWith("Vent_Cover")) { cover = tr; break; }
        if (cover == null) { Debug.LogWarning($"StorageVentCover: Vent_Cover 자식이 없음 ({name})"); enabled = false; return; }
        closedRot = cover.localRotation;
    }

    void Update()
    {
        bool want = CanGoToStorage();
        if (want != lastWant)
        {
            lastWant = want;
            Debug.Log(want ? "★ 창고 통로 환풍구 열림 (정전)" : "창고 통로 환풍구 닫힘");
        }

        float dur = want ? openTime : closeTime;
        t = Mathf.MoveTowards(t, want ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, dur));
        isOpen = t >= 1f;

        // 열릴 땐 떨어지듯 점점 빠르게(툭), 닫힐 땐 부드럽게
        float k = want ? t * t : t * t * (3f - 2f * t);
        cover.localRotation = closedRot * Quaternion.AngleAxis(openAngle * k, hingeAxis);
    }

    // 창고에 갈 수 있나 (StorageRun 통로 버튼 조건에서 "뒤를 보고 있나"만 뺌)
    static bool CanGoToStorage()
    {
        var wiring = WiringFailure.Instance;
        if (wiring == null || !wiring.IsActive) return false;
        if (BatteryManager.Instance != null && BatteryManager.Instance.isDead) return false;
        var gm = GameManager.Instance;
        if (gm != null && (gm.isNightOver || gm.isGameOver)) return false;
        return true;
    }
}
