using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 타이틀 (Menu 씬, 구현노트 §15.30) — 유저가 만든 UI에 붙임
//   NEW GAME(1일차, 저장 덮어씀) / CONTINUE(저장된 밤, 저장 없으면 못 누름) 누르면:
//     노이즈 지직 → 밤 카드(LoadingGroup: "12 : 00 AM / 1st Night") → Loading 씬 → MainGame
//   6시 생존 뒤엔 Menu가 "카드 모드"로 열림: 버튼 없이 바로 노이즈 → 다음 밤 카드 → Loading
//   ESC = 게임 종료 (원작처럼)
public class TitleMenu : MonoBehaviour
{
    [Header("버튼")]
    public Button newGameButton;
    public Button continueButton;
    public Button quitButton;                 // 없어도 됨 (ESC로 종료)

    [Header("밤 카드 (원작 12:00 AM 카드)")]
    public CanvasGroup loadingGroup;          // 비우면 이름에 "Loading"이 들어간 CanvasGroup 자동
    [FormerlySerializedAs("continueNightLabel")]
    public TMP_Text nightLabel;               // "1st Night" 글자
    public string nightLabelFormat = "{0} Night";   // {0} = 1st, 2nd, 3rd ...
    public float cardTime = 2.5f;             // 카드가 보이는 시간 (그 뒤 Loading)

    [Header("노이즈 번쩍 (가로 띠 — 직접 만든 그림을 넣으면 그걸 씀)")]
    public Texture noiseTexture;              // 비우면 코드가 지직 노이즈를 만듦
    public float noiseTime = 0.2f;            // 꽉 찬 노이즈 시간
    public float noiseFadeTime = 0.25f;       // 카드 위로 사라지는 시간
    [Range(0f, 1f)] public float noiseAlpha = 0.85f;
    [Range(0.01f, 1f)] public float noiseHeight = 0.2f;     // 띠 세로 폭 (화면 높이 비율, 1 = 화면 전체)
    [Range(0f, 1f)] public float noisePosition = 0.5f;      // 띠 위치 (0 = 아래 끝, 1 = 위 끝)
    public bool noiseRandomPosition = true;                 // 켜면 매 프레임 띠가 아무 높이로 튐 (지직 느낌)

    [Header("상태 (확인용)")]
    public string phaseText = "Menu";

    enum Phase { Menu, Noise, Card, Leaving }
    private Phase phase = Phase.Menu;
    private float t = 0f;
    private int night = 1;
    private RawImage noise;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (loadingGroup == null)
            foreach (var g in FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include))
                if (g.name.Contains("Loading")) { loadingGroup = g; break; }
        SetCard(false);   // 카드는 숨기고 시작 (버튼을 덮지 않게)
        BuildNoise();

        if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGame);
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinue);
            continueButton.interactable = GameSession.HasSave;
        }
        if (quitButton != null) quitButton.onClick.AddListener(GameSession.Quit);

        // 6시 생존 → 다음 밤: 버튼 없이 바로 카드
        if (GameSession.ShowCardOnMenu)
        {
            GameSession.ConsumeCardMode();
            int n = GameSession.PendingNight > 0 ? GameSession.PendingNight : GameSession.SavedNight;
            Begin(n, true);
        }
    }

    void OnNewGame()
    {
        if (phase != Phase.Menu) return;
        GameSession.SaveNextNight(1);
        Begin(1, false);
    }

    void OnContinue()
    {
        if (phase != Phase.Menu) return;
        Begin(GameSession.SavedNight, false);
    }

    // 노이즈 → 카드 → Loading
    void Begin(int n, bool cardRightAway)
    {
        night = n;
        if (newGameButton != null) newGameButton.interactable = false;   // 두 번 눌림 방지
        if (continueButton != null) continueButton.interactable = false;
        if (nightLabel != null) nightLabel.text = string.Format(nightLabelFormat, GameSession.Ordinal(night));
        if (cardRightAway) SetCard(true);   // 카드 모드: 메뉴가 안 보이게 처음부터 카드
        phase = Phase.Noise; t = 0f; phaseText = "Noise";
        Debug.Log($"=== {night}일차 카드 ===");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { GameSession.Quit(); return; }

        // 한 프레임 최대 0.05초 — 씬을 막 불러온 첫 프레임은 로딩 때문에 시간이 크게 튀어서
        // 카드 모드(6시 → 다음 밤)에서 노이즈가 한두 프레임 만에 지나가 버렸음 (12-01 유저 발견)
        t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        switch (phase)
        {
            case Phase.Noise:
                // 노이즈 꽉 → (끝나는 순간 카드 켜짐) → 카드 위로 사라짐
                float a = t < noiseTime ? 1f : 1f - Mathf.Clamp01((t - noiseTime) / Mathf.Max(0.01f, noiseFadeTime));
                ShowNoise(a);
                if (t >= noiseTime) SetCard(true);
                if (a <= 0f) { phase = Phase.Card; t = 0f; phaseText = "Card"; }
                break;

            case Phase.Card:
                if (t >= cardTime)
                {
                    phase = Phase.Leaving; phaseText = "Leaving";
                    GameSession.LoadNight(night);
                }
                break;
        }
    }

    // 카드 켜기/끄기 — 오브젝트 자체를 켜고 끔 (씬에서 꺼둔 채 저장돼 있어도 보이게, 11-30 유저 발견)
    void SetCard(bool on)
    {
        if (loadingGroup == null) return;
        loadingGroup.gameObject.SetActive(on);
        loadingGroup.alpha = on ? 1f : 0f;
        loadingGroup.blocksRaycasts = on;
        loadingGroup.interactable = false;
    }

    // === 노이즈 ===
    void BuildNoise()
    {
        var c = MenuUI.CreateCanvas("NoiseFlash", 300);
        var go = new GameObject("Noise", typeof(RectTransform));
        go.transform.SetParent(c.transform, false);
        MenuUI.Fill(go);
        noise = go.AddComponent<RawImage>();
        noise.raycastTarget = false;
        noise.texture = noiseTexture != null ? noiseTexture : MakeNoiseTexture();
        noise.enabled = false;
    }

    void ShowNoise(float alpha)
    {
        if (noise == null) return;
        noise.enabled = alpha > 0f;
        if (!noise.enabled) return;
        noise.color = new Color(1f, 1f, 1f, alpha * noiseAlpha);

        // 가로 띠: 세로 폭 = noiseHeight, 위치 = noisePosition (또는 매 프레임 아무 높이)
        float h = Mathf.Clamp(noiseHeight, 0.01f, 1f);
        float y = noiseRandomPosition ? Random.Range(h / 2f, 1f - h / 2f) : Mathf.Clamp(noisePosition, h / 2f, 1f - h / 2f);
        var rt = noise.rectTransform;
        rt.anchorMin = new Vector2(0f, y - h / 2f);
        rt.anchorMax = new Vector2(1f, y + h / 2f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // 매 프레임 무늬 위치를 바꿔서 지직거리게 (띠가 좁아도 노이즈 알갱이가 안 늘어나게 세로 비율 맞춤)
        noise.uvRect = new Rect(Random.value, Random.value, 1f, h);
    }

    static Texture2D MakeNoiseTexture()
    {
        const int w = 320, h = 180;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            byte band = (byte)(Random.value < 0.08f ? 60 : 0);   // 가끔 밝은 가로줄
            for (int x = 0; x < w; x++)
            {
                byte v = (byte)Mathf.Clamp(Random.Range(0, 200) + band, 0, 255);
                px[y * w + x] = new Color32(v, v, v, 255);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
