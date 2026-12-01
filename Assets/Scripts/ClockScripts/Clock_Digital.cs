using UnityEngine;

// 디지털 시계 (에셋 개조): 게임 시간(GameManager)을 텍스처 오프셋으로 표시.
// 원본: Andre "AEG" Bürger / VIS-Games (2021) — 현실시간 → 게임시간으로 개조, URP 전용.
//
// [분 꺼짐] 현우 1스택부터 (구현노트 §15.22 → 12-01 유저: "분 그대로 멈추지 말고 분 부분은 꺼버리자", §15.34)
//   분 숫자 두 칸만 꺼짐(검게). 시는 계속 보이고 흐름, 콜론(:)도 계속 깜빡.
//   2스택에 또 당해도 그대로 꺼진 채. 배선 고장 복구 때 같이 고쳐짐 (조명처럼).
//   ⚠️ 표시만 고장 — 게임 시간(GameManager)은 그대로 흐름. 시간 판정은 전부 GameManager를 읽음.
//
// [색 관리] 처음 색을 한 번만 저장해 두고, 지금 상태(전기 나감 / 분 꺼짐)에 맞춰 매번 다시 칠함
//   → 분 꺼짐과 전기 나감이 겹쳐도 "검은색을 원래 색으로 잘못 저장"하는 일이 없음
public class Clock_Digital : MonoBehaviour
{
    [Header("분 꺼짐 (확인용)")]
    public bool minuteOff = false;      // 분 숫자 꺼짐 중 (현우 1스택~)

    // 재질 번호: [1] 시 1의 자리 / [2] 시 10의 자리 / [3] 분 10의 자리 / [4] 분 1의 자리 / [5] 콜론
    const int MinuteTens = 3, MinuteOnes = 4;

    Renderer objRenderer;
    float tickDelay;
    bool tick;
    bool poweredOff = false;   // 전기 나감(방전 암전 / 배선 고장) — 숫자 꺼짐 (게임 시간 자체는 GameManager에서 계속 흐름)
    bool colorsSaved = false;
    Color[] originalBase = new Color[6];       // 처음 색 (한 번만 저장)
    Color[] originalEmission = new Color[6];

    void Start()
    {
        objRenderer = GetComponent<Renderer>();
        SaveOriginalColors();
    }

    // 처음 색 저장 (한 번만) — Start 전에 불려도 되게
    void SaveOriginalColors()
    {
        if (colorsSaved) return;
        if (objRenderer == null) objRenderer = GetComponent<Renderer>();
        if (objRenderer == null) return;
        var mats = objRenderer.materials;
        for (int i = 1; i <= 5 && i < mats.Length; i++)
        {
            originalBase[i] = mats[i].GetColor("_BaseColor");
            originalEmission[i] = mats[i].GetColor("_EmissionColor");
        }
        colorsSaved = true;
    }

    // 지금 상태대로 숫자 색 칠하기 — 전기 나감이면 전부 검게, 분 꺼짐이면 분 두 칸만 검게, 아니면 원래 색
    void ApplyColors()
    {
        SaveOriginalColors();
        if (objRenderer == null) return;
        var mats = objRenderer.materials;
        for (int i = 1; i <= 5 && i < mats.Length; i++)
        {
            bool dark = poweredOff || (minuteOff && (i == MinuteTens || i == MinuteOnes));
            mats[i].SetColor("_BaseColor", dark ? Color.black : originalBase[i]);
            mats[i].SetColor("_EmissionColor", dark ? Color.black : originalEmission[i]);
        }
    }

    // === 분 꺼짐 (현우 스택) ===

    public void MinuteOff()
    {
        if (minuteOff) return;
        minuteOff = true;
        ApplyColors();
        Debug.Log("★ 시계 분 꺼짐 (현우 스택 — 시는 계속 보임)");
    }

    // 분 꺼짐 수리 (배선 고장 복구 때)
    public void MinuteOn()
    {
        if (!minuteOff) return;
        minuteOff = false;
        ApplyColors();
        Debug.Log("시계 분 꺼짐 수리됨");
    }

    // 씬의 디지털 시계 전부 분 꺼짐 (현우가 부름 — 시계 참조 칸 없이)
    public static void MinuteOffAll()
    {
        foreach (var c in FindObjectsByType<Clock_Digital>())
            c.MinuteOff();
    }

    // 전기 나감: 숫자·콜론을 검게 + 발광 끔 → 시계가 꺼진 것처럼
    public void PowerOff()
    {
        if (poweredOff) return;
        poweredOff = true;
        ApplyColors();
    }

    // 전기 복구 (배선 고장 수리): 원래 색으로 (분 꺼짐이 남아 있으면 분은 계속 꺼짐)
    public void PowerOn()
    {
        if (!poweredOff) return;
        poweredOff = false;
        ApplyColors();
    }

    void Update()
    {
        if (poweredOff) return;
        // GameManager 없으면 아무것도 안 함
        if (GameManager.Instance == null) return;

        int hour = GameManager.Instance.gameHour;      // 게임 시 (12→6)
        int minute = GameManager.Instance.gameMinute;  // 게임 분 (0~59) — 분 꺼짐이어도 계산은 그대로 (색만 검음)

        // --- 분 1의 자리 (materials[4]) ---
        float offset = 0.0f - 0.1f * (float)(minute % 10);
        objRenderer.materials[4].SetTextureOffset("_BaseMap", new Vector2(0.0f, offset));
        objRenderer.materials[4].SetTextureOffset("_EmissionMap", new Vector2(0.0f, offset));

        // --- 분 10의 자리 (materials[3]) ---
        offset = 0.0f - 0.1f * (float)((minute / 10) % 10);
        objRenderer.materials[3].SetTextureOffset("_BaseMap", new Vector2(0.0f, offset));
        objRenderer.materials[3].SetTextureOffset("_EmissionMap", new Vector2(0.0f, offset));

        // --- 시 1의 자리 (materials[1]) ---
        offset = 0.0f - 0.1f * (float)(hour % 10);
        objRenderer.materials[1].SetTextureOffset("_BaseMap", new Vector2(0.0f, offset));
        objRenderer.materials[1].SetTextureOffset("_EmissionMap", new Vector2(0.0f, offset));

        // --- 시 10의 자리 (materials[2]) ---
        offset = 0.0f - 0.1f * (float)((hour / 10) % 10);
        objRenderer.materials[2].SetTextureOffset("_BaseMap", new Vector2(0.0f, offset));
        objRenderer.materials[2].SetTextureOffset("_EmissionMap", new Vector2(0.0f, offset));

        // --- 콜론(:) 깜빡임 (materials[5]) ---
        tickDelay -= Time.deltaTime;
        if (tickDelay < 0.0f)
        {
            tickDelay += 0.5f;
            tick = !tick;
            float colonOffset = tick ? 0.0f : 0.9f;   // 켜짐/꺼짐
            objRenderer.materials[5].SetTextureOffset("_BaseMap", new Vector2(0.0f, colonOffset));
            objRenderer.materials[5].SetTextureOffset("_EmissionMap", new Vector2(0.0f, colonOffset));
        }
    }
}
