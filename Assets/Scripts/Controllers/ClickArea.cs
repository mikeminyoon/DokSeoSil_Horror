using UnityEngine;
using UnityEngine.UI;

// 버튼이 클릭을 받을 수 있게 보장 (12-01 — 구현노트 §15.38)
//   버튼은 "클릭 판정을 받는 그래픽"(Image·글자 등, Raycast Target 켜짐)이 자기나 자식에 하나는 있어야 눌림.
//   12-01: 창고 통로 버튼(To Storage / To Security)의 Image를 꺼 두고(모양 숨기기) 자식 글자까지 지워서
//          클릭 받을 게 하나도 없어짐 → 버튼이 안 눌려서 창고로 못 들어감(나가기도 마찬가지).
//   → 그런 버튼이면 자기 Image를 켜고 색을 완전 투명으로 = 안 보이는 클릭 영역 (Image가 없으면 새로 붙임)
public static class ClickArea
{
    public static void Ensure(Button button, string what)
    {
        if (button == null) return;
        foreach (var g in button.GetComponentsInChildren<Graphic>())
            if (g.enabled && g.raycastTarget) return;   // 이미 클릭 받는 그래픽이 있음

        var img = button.GetComponent<Image>();
        if (img == null) img = button.gameObject.AddComponent<Image>();
        var c = img.color; c.a = 0f;
        img.color = c;                 // 안 보이게
        img.raycastTarget = true;
        img.enabled = true;
        if (button.targetGraphic == null) button.targetGraphic = img;
        Debug.LogWarning($"{what}: 버튼 '{button.name}'에 클릭 받을 그래픽이 없어서(Image 꺼짐 + 글자 없음) 투명 Image로 클릭 영역을 만듦 — " +
                         "Inspector에서 Image를 켜고 Color 알파를 0으로 해 두면 이 경고 안 뜸");
    }
}
