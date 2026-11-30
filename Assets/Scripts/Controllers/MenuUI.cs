using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 임시 화면(6시·게임오버·엔딩·밤 시작 밝아짐·Menu 노이즈)을 코드로 만드는 도구 (구현노트 §15.30)
// 나중에 UI 작업 때 직접 만든 UI로 바꾸면 이건 안 쓰게 됨.
// 글자는 영어(원작 FNAF식) — 프로젝트에 한글 TMP 폰트가 아직 없어서. font 비우면 TMP 기본 폰트.
public static class MenuUI
{
    // 화면 전체 캔버스 (sortingOrder 클수록 위) — 1920x1080 기준으로 크기 맞춤
    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var root = new GameObject(name);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Fill(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    // 화면 가득 단색 (클릭 막음 여부 선택)
    public static Image FullImage(Transform parent, Color color, bool blockClicks = true)
    {
        var go = new GameObject("Background", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Fill(go);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = blockClicks;
        return img;
    }

    // 화면 가득 사진 (엔딩 임시)
    public static RawImage FullPicture(Transform parent, Texture tex)
    {
        var go = new GameObject("Picture", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Fill(go);
        var raw = go.AddComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;
        if (tex != null && tex.height > 0)   // 비율 유지 (화면을 꽉 채우되 안 찌그러지게)
        {
            var fit = go.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
        }
        return raw;
    }

    // 글자 — pos는 화면 가운데 기준(px, 1920x1080)
    public static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 pos, TMP_FontAsset font,
                                        Vector2 boxSize = default, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = boxSize == default ? new Vector2(1600, size * 1.4f) : boxSize;
        rt.anchoredPosition = pos;
        return t;
    }
}
