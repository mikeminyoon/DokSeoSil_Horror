using UnityEngine;

// 창고런 환풍구 덮개 (12-01 유저 — 구현노트 §15.38) — 환풍구 모델(Office_StorageVent)에 붙임
//   창고에 갈 수 있을 때만 열려 있음: 정전(배선 고장) 중 + 배터리 살아 있음 + 6시 전 + 게임오버 아님
//   (StorageRun의 통로 버튼 조건과 같음 — 뒤를 보고 있는지만 뺌. 창고런 하는 동안에도 열린 채)
//   열림 = 덮개가 아래쪽 경첩을 축으로 방 쪽으로 툭 떨어져 바닥에 누움 / 복구되면 다시 닫힘
//   덮개 = 자식 Vent_Cover (원점 = 경첩선). 열리는 방향이 반대면 Open Angle을 음수로
//   + 열려 있는 동안 조명 켜짐 (12-01 유저) — 열리기 시작하면 켜지고, 다 닫히면 꺼짐. 켜고 끄기만 (밝기·색은 Light에서)
// 순수 연출 (덜컹 소리는 Phase 8)
public class StorageVentCover : MonoBehaviour
{
    [Header("덮개 (비우면 자식 Vent_Cover 자동)")]
    public Transform cover;
    public Vector3 hingeAxis = Vector3.right;   // 경첩 축 (덮개 기준)
    public float openAngle = 90f;               // 열렸을 때 각도 (방 쪽으로 눕기)
    public float openTime = 0.35f;              // 떨어지는 시간 (빠르게 — 툭)
    public float closeTime = 0.8f;              // 닫히는 시간

    [Header("열렸을 때 켜질 조명 (비우면 자동: 이 모델의 자식 Light + 씬에서 이름이 StorageVentLight로 시작하는 Light)")]
    [Tooltip("Light Mode는 Realtime/Mixed여야 꺼졌다 켜짐 (Baked는 안 꺼짐)")]
    public Light[] lights;

    [Header("상태 (확인용)")]
    public bool isOpen = false;

    private Quaternion closedRot;
    private float t = 0f;           // 0 = 닫힘 ~ 1 = 열림
    private bool lastWant = false;
    private bool lightsOn = true;   // 처음에 한 번 끄게 true로 시작

    void Start()
    {
        if (cover == null)
            foreach (var tr in GetComponentsInChildren<Transform>(true))
                if (tr != transform && tr.name.StartsWith("Vent_Cover")) { cover = tr; break; }
        if (cover == null) { Debug.LogWarning($"StorageVentCover: Vent_Cover 자식이 없음 ({name})"); enabled = false; return; }
        closedRot = cover.localRotation;

        if (lights == null || lights.Length == 0) lights = FindLights();
        foreach (var l in lights)
            if (l != null && !l.gameObject.activeSelf) l.gameObject.SetActive(true);   // 오브젝트째 꺼 뒀어도 켜고 끄기는 Light로
        SetLights(false);
        if (lights.Length == 0) Debug.Log($"창고 통로 환풍구: 켤 조명 없음 — '{name}' 자식으로 Light를 넣거나 이름을 StorageVentLight로");
    }

    // 자식 Light + 이름이 StorageVentLight로 시작하는 Light (스크립트가 자동으로 붙어도 찾게)
    Light[] FindLights()
    {
        var list = new System.Collections.Generic.List<Light>(GetComponentsInChildren<Light>(true));
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
            if (l.name.Replace(" ", "").StartsWith("StorageVentLight", System.StringComparison.OrdinalIgnoreCase) && !list.Contains(l))
                list.Add(l);
        return list.ToArray();
    }

    void SetLights(bool on)
    {
        if (lightsOn == on) return;
        lightsOn = on;
        foreach (var l in lights) if (l != null) l.enabled = on;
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
        SetLights(want || t > 0f);   // 열리기 시작하면 켜짐 → 다 닫히면 꺼짐

        // 열릴 땐 떨어지듯 점점 빠르게(툭), 닫힐 땐 부드럽게
        float k = want ? t * t : t * t * (3f - 2f * t);
        cover.localRotation = closedRot * Quaternion.AngleAxis(openAngle * k, hingeAxis);
    }

    // 씬에서 창고 통로 환풍구 모델(이름이 Office_StorageVent로 시작 + 자식 Vent_Cover)을 찾아 이 스크립트가 없으면 붙임
    //   (StorageRun.Start가 부름) → 모델을 씬에 놓기만 하면 작동. 직접 붙여 둔 건 그대로
    //   ⚠️ 12-01: 예전엔 "Vent_Cover" 이름만 봐서, SecurityRoom/Vents 바로 아래 다른 Vent_Cover의 부모(Vents)에도 붙음
    //      → 그 스크립트가 Vents 아래 조명(현우 환풍구 불빛)까지 정전 때 켜 버림. 그래서 모델 이름까지 확인
    public static void AttachMissing()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!t.name.StartsWith("Vent_Cover") || t.parent == null) continue;
            if (!t.parent.name.StartsWith("Office_StorageVent")) continue;
            if (t.GetComponentInParent<StorageVentCover>(true) != null) continue;
            Transform root = t.parent;   // 덮개의 부모 = 환풍구 모델
            root.gameObject.AddComponent<StorageVentCover>().cover = t;
            Debug.Log($"창고 통로 환풍구: '{root.name}'에 StorageVentCover 자동으로 붙임");
        }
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
