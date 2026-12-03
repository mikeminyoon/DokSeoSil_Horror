using UnityEngine;

// 비상 종 3D 모델 (12-03 유저 — 구현노트 §15.42) — Office_EmergencyBell 모델 루트에 붙임
//   (안 붙여도 EmergencyBell이 시작할 때 이름 "Office_EmergencyBell…" + 자식 Bell_Button으로 찾아 자동으로 붙임)
//
// ① 빛남: 비상 종을 지금 쓸 수 있으면(남은 횟수 있음 + 쿨타임 아님 + 방전 아님) 빨간 버튼이 빛남, 못 쓰면 꺼짐
//    - 배선 고장(정전) 중에도 비상 종은 살아 있으니 계속 빛남 = 어두운 관리실에서 "이건 된다" 표시
//    - 누르면 쿨타임(60초) 동안 꺼졌다가 다시 켜짐 / 2번 다 쓰면 그날 밤 꺼진 채 / 방전 땐 꺼짐
//    - 빛은 재질 발광(_EmissionColor)만 — MaterialPropertyBlock이라 재질 파일은 안 바뀜. 빛 번짐(Bloom)은 Phase 8
//    - (선택) Glow Light 칸에 작은 빨간 조명을 넣으면 같이 켜지고 꺼짐
// ② 눌림: 버튼을 누르면(EmergencyBell.OnPressed) 빨간 버튼이 쑥 들어갔다 올라옴
//    - 횟수가 없거나 쿨타임이어도 눌리긴 함(작동만 안 함) / 방전 암전 중엔 안 눌림
public class EmergencyBellModel : MonoBehaviour
{
    [Header("참조 (비워두면 자동)")]
    public EmergencyBell bell;
    [Tooltip("빨간 버튼 (비우면 자식 중 이름 Bell_Button)")]
    public Transform button;
    [Tooltip("(선택) 버튼과 같이 켜고 끌 작은 조명")]
    public Light glowLight;

    [Header("빛남")]
    [ColorUsage(false, true)] public Color glowColor = new Color(1.6f, 0.06f, 0.04f);
    [Tooltip("켜지고 꺼지는 속도 (초당, 클수록 빠름)")]
    public float fadeSpeed = 6f;
    [Range(0f, 0.5f), Tooltip("빛날 때 숨쉬듯 밝기가 오르내리는 정도 (0 = 일정)")]
    public float pulse = 0.15f;
    [Tooltip("숨쉬기 한 번 도는 시간(초)")]
    public float pulsePeriod = 2.5f;

    [Header("눌림 (버튼 부모 기준 거리 — 모델 크기를 키우면 같이 커짐)")]
    public float pressDepth = 0.006f;
    public float pressDownTime = 0.06f;
    public float pressHoldTime = 0.08f;
    public float pressUpTime = 0.18f;

    [Header("상태 (확인용)")]
    public bool lit;

    private Renderer buttonRenderer;
    private MaterialPropertyBlock block;
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private Vector3 home;
    private float glow;              // 0 = 꺼짐 ~ 1 = 다 켜짐
    private float lastShown = -1f;   // 마지막으로 칠한 밝기 (안 바뀌면 다시 안 칠함)
    private float pressT = -1f;      // 누른 뒤 지난 시간 (-1 = 안 누름)
    private float lightBase;
    private bool subscribed = false;

    void Start()
    {
        if (bell == null) bell = FindAnyObjectByType<EmergencyBell>();
        if (button == null) button = FindChild(transform, "Bell_Button");
        if (button == null)
        {
            Debug.LogWarning($"EmergencyBellModel({name}): 빨간 버튼(Bell_Button)을 못 찾음 — Button 칸에 넣어줘");
            enabled = false;
            return;
        }
        buttonRenderer = button.GetComponentInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        home = button.localPosition;
        if (glowLight != null) lightBase = glowLight.intensity;
        if (bell != null) { bell.OnPressed += Press; subscribed = true; }
        else Debug.LogWarning("EmergencyBellModel: 씬에 EmergencyBell이 없음 — 빛남·눌림이 안 됨");
        Apply(0f);
    }

    void OnDestroy()
    {
        if (subscribed && bell != null) bell.OnPressed -= Press;
    }

    // 버튼이 눌린 순간 (EmergencyBell이 부름)
    public void Press()
    {
        pressT = 0f;
    }

    void Update()
    {
        // ① 빛남 — 쓸 수 있으면 켜짐, 부드럽게 켜지고 꺼짐
        lit = bell != null && bell.IsReady;
        glow = Mathf.MoveTowards(glow, lit ? 1f : 0f, fadeSpeed * Time.deltaTime);
        float breathe = 1f - pulse * 0.5f * (1f + Mathf.Sin(Time.time * 2f * Mathf.PI / Mathf.Max(0.1f, pulsePeriod)));
        Apply(glow * breathe);

        // ② 눌림 — 쑥 들어감 → 잠깐 멈춤 → 올라옴
        if (pressT >= 0f)
        {
            pressT += Time.deltaTime;
            float down;
            if (pressT < pressDownTime) down = pressT / Mathf.Max(0.001f, pressDownTime);
            else if (pressT < pressDownTime + pressHoldTime) down = 1f;
            else down = 1f - (pressT - pressDownTime - pressHoldTime) / Mathf.Max(0.001f, pressUpTime);
            if (down <= 0f) { down = 0f; pressT = -1f; }
            button.localPosition = home - Vector3.up * (pressDepth * Mathf.Clamp01(down));
        }
    }

    // 버튼 재질 발광 밝기 (0~1)
    void Apply(float k)
    {
        if (Mathf.Abs(k - lastShown) < 0.002f) return;
        lastShown = k;
        if (buttonRenderer != null)
        {
            buttonRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionId, glowColor * k);
            buttonRenderer.SetPropertyBlock(block);
        }
        if (glowLight != null)
        {
            glowLight.enabled = k > 0.01f;
            glowLight.intensity = lightBase * k;
        }
    }

    static Transform FindChild(Transform root, string childName)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == childName) return t;
        return null;
    }
}
