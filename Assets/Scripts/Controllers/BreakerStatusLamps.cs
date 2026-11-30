using UnityEngine;

// 전기실 빨간 램프 패널 (장식, 유저 11-30)
//   정전(배선 고장) 중 = 빨간색으로 일정하게 깜빡 / 전기실에서 브레이커를 다 고치면 = 초록색으로 켜져 있음
//   정전이 아닐 때(평소·복구 뒤)도 초록색.
// 모델(Elec_LampPanel)에 직접 붙임. 램프 = 모델의 "Panel_Lamp" 재질 칸 — 그 칸만 색·발광을 바꿈
//   (MaterialPropertyBlock이라 머티리얼 파일은 안 바뀜. 빛 번짐(Bloom)·주변을 물들이는 조명은 Phase 8)
// 창고런 멈춤 목록에 없음 → 전기실 안에서도 계속 깜빡임.
public class BreakerStatusLamps : MonoBehaviour
{
    [Header("참조 (비우면 자동으로 찾음)")]
    public Renderer lampRenderer;                 // 비우면 이 오브젝트(자식 포함)의 렌더러
    public string lampMaterialName = "Panel_Lamp"; // 램프 재질 이름 (이 이름의 칸만 바꿈)
    public BreakerRoom breakerRoom;

    [Header("고장 (빨강, 깜빡)")]
    public Color brokenColor = new Color(1f, 0.1f, 0.07f);
    [ColorUsage(false, true)] public Color brokenEmission = new Color(2.2f, 0.12f, 0.08f);
    public Color brokenOffColor = new Color(0.25f, 0.03f, 0.03f);                          // 깜빡 꺼진 순간 (꺼진 빨간 유리)
    [ColorUsage(false, true)] public Color brokenOffEmission = new Color(0.08f, 0.005f, 0.005f);
    public float blinkOnTime = 0.5f;     // 켜져 있는 시간
    public float blinkOffTime = 0.5f;    // 꺼져 있는 시간

    [Header("정상 (초록)")]
    public Color fixedColor = new Color(0.1f, 0.9f, 0.3f);
    [ColorUsage(false, true)] public Color fixedEmission = new Color(0.2f, 1.8f, 0.45f);

    [Header("상태 (확인용)")]
    public bool broken = false;

    private int lampIndex = -1;
    private MaterialPropertyBlock block;
    private float blinkTimer = 0f;
    private bool blinkLit = true;
    private int shown = -1;   // 0 = 고장 켜짐 / 1 = 고장 꺼짐 / 2 = 정상 — 바뀔 때만 적용

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        if (lampRenderer == null) lampRenderer = GetComponentInChildren<Renderer>();
        if (breakerRoom == null) breakerRoom = FindAnyObjectByType<BreakerRoom>();
        block = new MaterialPropertyBlock();

        if (lampRenderer != null)
        {
            var mats = lampRenderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].name.StartsWith(lampMaterialName)) { lampIndex = i; break; }
        }
        if (lampIndex < 0)
            Debug.LogWarning($"BreakerStatusLamps: '{lampMaterialName}' 재질 칸을 못 찾음 — 램프 색이 안 바뀜 ({name})");
    }

    void Update()
    {
        // 정전 중이고, 전기실에서 아직 다 못 고쳤으면 = 고장
        var wiring = WiringFailure.Instance;
        bool doneInRoom = breakerRoom != null && breakerRoom.active && breakerRoom.AllRepaired;
        broken = wiring != null && wiring.IsActive && !doneInRoom;

        int want;
        if (broken)
        {
            blinkTimer += Time.deltaTime;
            float limit = blinkLit ? blinkOnTime : blinkOffTime;
            if (blinkTimer >= limit)
            {
                blinkTimer -= limit;
                blinkLit = !blinkLit;
            }
            want = blinkLit ? 0 : 1;
        }
        else
        {
            blinkTimer = 0f;
            blinkLit = true;   // 다음 정전은 켜진 상태로 시작
            want = 2;
        }

        if (want != shown) Apply(want);
    }

    void Apply(int state)
    {
        shown = state;
        if (lampIndex < 0 || lampRenderer == null) return;

        Color baseCol = state == 0 ? brokenColor : state == 1 ? brokenOffColor : fixedColor;
        Color emit = state == 0 ? brokenEmission : state == 1 ? brokenOffEmission : fixedEmission;

        lampRenderer.GetPropertyBlock(block, lampIndex);
        block.SetColor(BaseColorId, baseCol);
        block.SetColor(EmissionId, emit);
        lampRenderer.SetPropertyBlock(block, lampIndex);
    }
}
