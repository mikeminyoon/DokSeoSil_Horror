using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 밤 진행 화면 (구현노트 §15.30, 유저 11-30) — GameManager 오브젝트에 붙임 (없으면 GameManager가 자동으로 붙임)
//   ① 밤 시작: 검은 화면에서 짧게 밝아짐 (밤 카드 "12:00 AM / 1st Night"는 Menu 씬에 있음 — 유저가 만듦)
//   ② 6시 생존: 게임 멈춤 + "5 AM → 6 AM" 숫자 넘어가는 화면 → 저장(다음 밤) → Menu 카드 모드 → Loading → 다음 밤 (5일차면 엔딩)
//   ③ 죽음: 점프스케어 잠깐 → "GAME OVER" 화면 → 자동으로 타이틀 (원작처럼)
//   ④ 엔딩(5일차 생존): 임시로 사진 한 장 (`endingImage` — 아무 사진이나 끌어다 넣기, 비우면 글자만) → 타이틀
//   ESC = 게임 종료 (원작처럼, 일시정지 메뉴 없음)
// 화면은 전부 코드로 만든 임시 UI(MenuUI) — 시간은 멈춘 동안에도 흐르는 unscaled 시간 사용.
public class NightFlow : MonoBehaviour
{
    [Header("① 밤 시작")]
    public float fadeInTime = 0.5f;     // 검은 화면 → 관리실 (게임은 멈추지 않음)

    [Header("② 6시 생존")]
    public float clearFadeIn = 0.6f;
    public float rollDelay = 0.8f;      // 5 AM이 보이고 나서 넘어가기 시작
    public float rollTime = 1.4f;       // 5 → 6 넘어가는 시간
    public float clearHoldTime = 5.5f;  // 화면 전체 시간 (그 뒤 다음 밤)

    [Header("③ 게임오버")]
    public float gameOverDelay = 2f;    // 점프스케어를 보여주는 최소 시간 (3D 즉사 점프스케어면 끝까지 나올 때까지 더 기다림)
    [Tooltip("3D 점프스케어를 기다려도 이 시간(초)이 지나면 무조건 GAME OVER (안전장치)")]
    public float gameOverMaxWait = 8f;
    public float gameOverTime = 4f;     // GAME OVER 화면 시간 (그 뒤 타이틀)

    [Header("④ 엔딩 (5일차 생존) — 임시")]
    public Texture endingImage;         // 아무 사진 (비우면 검은 화면 + 글자)
    public float endingTime = 8f;

    [Header("글자 (임시 — 한글 폰트 생기면 바꾸기)")]
    public TMP_FontAsset font;          // 비우면 TMP 기본 폰트. OCRAStd SDF 넣으면 원작 느낌

    [Header("상태 (확인용)")]
    public string phaseText = "";

    enum Phase { FadeIn, Playing, Clear, GameOverWait, GameOverScreen, Ending, Leaving }
    private Phase phase = Phase.FadeIn;
    private float t = 0f;
    private int night = 1;

    private CanvasGroup fadeGroup;
    private CanvasGroup clearGroup;
    private RectTransform rollFrom, rollTo;
    private float rollStep = 170f;

    void Start()
    {
        night = GameManager.Night;
        // 밤 시작: 검은 덮개가 짧게 걷힘 (클릭 안 막음, 게임은 바로 진행)
        var c = MenuUI.CreateCanvas("NightFadeIn", 200);
        MenuUI.FullImage(c.transform, Color.black, false);
        fadeGroup = c.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;
        fadeGroup.blocksRaycasts = false;
        SetPhase(Phase.FadeIn);
    }

    void Update()
    {
        // ESC = 게임 종료 (원작처럼)
        if (Input.GetKeyDown(KeyCode.Escape)) { GameSession.Quit(); return; }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // 씬 첫 프레임 시간 튐 방지 (시작 밝아짐이 순식간에 끝나지 않게)
        t += dt;
        var gm = GameManager.Instance;

        switch (phase)
        {
            case Phase.FadeIn:
                {
                    float a = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, fadeInTime));
                    if (fadeGroup != null) fadeGroup.alpha = a;
                    if (a <= 0f) { if (fadeGroup != null) Destroy(fadeGroup.gameObject); SetPhase(Phase.Playing); }
                    // 밝아지는 중에도 6시·죽음은 확인 (거의 없지만)
                    if (gm != null && (gm.isNightOver || gm.isGameOver)) { if (fadeGroup != null) Destroy(fadeGroup.gameObject); SetPhase(Phase.Playing); }
                }
                break;

            case Phase.Playing:
                if (gm == null) break;
                if (gm.isNightOver) StartClear();
                else if (gm.isGameOver) SetPhase(Phase.GameOverWait);
                break;

            case Phase.Clear:
                if (clearGroup != null) clearGroup.alpha = Mathf.Clamp01(t / Mathf.Max(0.01f, clearFadeIn));
                float k = Mathf.Clamp01((t - rollDelay) / Mathf.Max(0.01f, rollTime));
                k = k * k * (3f - 2f * k);   // 부드럽게
                if (rollFrom != null) rollFrom.anchoredPosition = new Vector2(0f, k * rollStep);
                if (rollTo != null) rollTo.anchoredPosition = new Vector2(0f, (k - 1f) * rollStep);
                if (t >= clearHoldTime) AfterClear();
                break;

            case Phase.GameOverWait:
                {
                    // 3D 즉사 점프스케어가 끝까지(덮침 → 멈춤 → 지직) 나온 뒤에 GAME OVER (12-04 — 예전엔 2초 고정이라 애니가 길면 잘림)
                    //   즉사 스태틱 영상이 있으면 영상이 끝날 때까지 (안전장치 시간이 지나도 영상은 끝까지 — 12-05)
                    var jd = JumpscareDirector.Instance;
                    bool jumpscareDone = jd == null || jd.ReadyForGameOver;
                    bool videoPlaying = jd != null && jd.PlayingLethalVideo;
                    if ((t >= gameOverDelay && jumpscareDone) || (t >= gameOverMaxWait && !videoPlaying)) ShowGameOver();
                }
                break;

            case Phase.GameOverScreen:
                if (t >= gameOverTime) { SetPhase(Phase.Leaving); GameSession.GoToTitle(night); }
                break;

            case Phase.Ending:
                if (t >= endingTime) { SetPhase(Phase.Leaving); GameSession.GoToTitle(night); }
                break;
        }
    }

    void SetPhase(Phase p)
    {
        phase = p;
        t = 0f;
        phaseText = p.ToString();
    }

    // ② 6시 생존
    void StartClear()
    {
        Time.timeScale = 0f;   // 귀신·시스템 전부 멈춤
        StopGameSounds();
        if (night < GameSession.LastNight) GameSession.SaveNextNight(night + 1);
        else GameSession.MarkCleared();

        var c = MenuUI.CreateCanvas("NightClear", 200);
        MenuUI.FullImage(c.transform, Color.black);
        // 숫자 넘어가는 칸 (5 위로 사라지고 6이 아래에서 올라옴)
        var mask = new GameObject("Roll", typeof(RectTransform));
        mask.transform.SetParent(c.transform, false);
        var mrt = mask.GetComponent<RectTransform>();
        mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
        mrt.sizeDelta = new Vector2(120, 150);
        mrt.anchoredPosition = new Vector2(-95, 0);
        mask.AddComponent<RectMask2D>();
        rollFrom = MenuUI.Label(mask.transform, "5", 130, Vector2.zero, font, new Vector2(120, 170)).rectTransform;
        rollTo = MenuUI.Label(mask.transform, "6", 130, new Vector2(0, -rollStep), font, new Vector2(120, 170)).rectTransform;
        MenuUI.Label(c.transform, "AM", 130, new Vector2(95, 0), font, new Vector2(240, 170), TextAlignmentOptions.Left);
        clearGroup = c.gameObject.AddComponent<CanvasGroup>();
        clearGroup.alpha = 0f;
        SetPhase(Phase.Clear);
        Debug.Log($"=== {night}일차 생존 화면 (저장: 다음 = {(night < GameSession.LastNight ? night + 1 : night)}일차) ===");
    }

    void AfterClear()
    {
        if (night < GameSession.LastNight)
        {
            SetPhase(Phase.Leaving);
            GameSession.NextNight(night + 1);   // Menu 카드 모드(노이즈 → 다음 밤 카드) → Loading → MainGame
        }
        else ShowEnding();
    }

    // ③ 게임오버
    void ShowGameOver()
    {
        Time.timeScale = 0f;
        StopGameSounds();
        if (JumpscareDirector.Instance != null) JumpscareDirector.Instance.StopMedia();   // 즉사 스태틱 영상·소리 멈춤 (12-05)
        var c = MenuUI.CreateCanvas("GameOver", 200);
        MenuUI.FullImage(c.transform, Color.black);
        MenuUI.Label(c.transform, "GAME OVER", 110, Vector2.zero, font);
        SetPhase(Phase.GameOverScreen);
    }

    // 6시·GAME OVER 화면 = 게임 소리 전부 멈춤 (12-03 유저 — 환기 사이렌이 6 AM 화면에서도 계속 울림)
    //   Time.timeScale = 0은 소리를 못 멈춤(반복 재생 소리는 그대로) → 소리 전체를 일시정지
    //   다음 씬이 열릴 때 GameSession이 다시 풂. 6 AM 종소리처럼 이 화면에서 낼 소리는 AudioSource.ignoreListenerPause = true
    static void StopGameSounds()
    {
        AudioListener.pause = true;
    }

    // ④ 엔딩 (임시)
    void ShowEnding()
    {
        var c = MenuUI.CreateCanvas("Ending", 210);
        MenuUI.FullImage(c.transform, Color.black);
        if (endingImage != null) MenuUI.FullPicture(c.transform, endingImage);
        else MenuUI.Label(c.transform, "THE END", 110, Vector2.zero, font);
        SetPhase(Phase.Ending);
        Debug.Log("=== 엔딩 (임시) ===");
    }
}
