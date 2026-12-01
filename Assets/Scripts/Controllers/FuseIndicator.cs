using UnityEngine;

// 관리실 퓨즈함 (현우 스택 표시, 12-01 유저 — 구현노트 §15.35)
//   퓨즈 3개 = 현우 스택 0. 현우에게 당할 때마다(스택 +1) 퓨즈 하나씩 도둑맞은 것처럼 사라짐 → 3스택이면 전부 없음
//   정전 복구(창고런)해도 안 돌아옴 (스택이 그날 밤 계속 남는 것과 같음, 유저 결정)
//   1스택 관리실 조명 깜빡임 대신 (연호 창문 복도 깜빡임과 헷갈려서 뺌)
// 퓨즈함 모델(Office_FusePanel)에 직접 붙임. 퓨즈 = 자식 Fuse_1 / Fuse_2 / Fuse_3 (칸 비우면 이름으로 자동, 이름순)
public class FuseIndicator : MonoBehaviour
{
    [Header("참조 (비우면 자동으로 찾음)")]
    public Hyunwoo hyunwoo;
    public GameObject[] fuses;            // 사라지는 순서대로 (비우면 자식 중 이름이 Fuse로 시작하는 것, 이름순)

    [Header("상태 (확인용)")]
    public int fusesLeft = 3;

    private int shown = -1;

    void Start()
    {
        if (hyunwoo == null) hyunwoo = FindAnyObjectByType<Hyunwoo>();
        if (fuses == null || fuses.Length == 0) AutoFind();
        if (fuses == null || fuses.Length == 0)
            Debug.LogWarning($"FuseIndicator: 퓨즈(Fuse_1~3) 자식을 못 찾음 — 퓨즈가 안 사라짐 ({name})");
    }

    void AutoFind()
    {
        var list = new System.Collections.Generic.List<GameObject>();
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t != transform && t.name.StartsWith("Fuse")) list.Add(t.gameObject);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        fuses = list.ToArray();
    }

    void Update()
    {
        int stacks = hyunwoo != null ? hyunwoo.stackCount : 0;
        int total = fuses != null ? fuses.Length : 0;
        int left = Mathf.Clamp(total - stacks, 0, total);
        if (left == shown) return;   // 바뀔 때만
        shown = left;
        fusesLeft = left;
        // 앞에서부터 사라짐 (Fuse_1 → Fuse_2 → Fuse_3)
        for (int i = 0; i < total; i++)
            if (fuses[i] != null) fuses[i].SetActive(i >= total - left);
        if (stacks > 0) Debug.Log($"★ 퓨즈 도둑맞음 — 남은 퓨즈 {left}개 (현우 {stacks}스택)");
    }
}
