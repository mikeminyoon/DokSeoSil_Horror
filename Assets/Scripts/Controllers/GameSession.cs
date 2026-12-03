using UnityEngine;
using UnityEngine.SceneManagement;

// 밤 진행 + 저장 + 씬 이동 (구현노트 §15.30) — 오브젝트에 붙이지 않는 static 도구
//   흐름: Menu(버튼 → 노이즈 → 밤 카드) → Loading(뒤에서 MainGame 불러옴) → MainGame
//         6시 생존 → Menu를 "카드 모드"로 (버튼 없이 바로 노이즈 → 다음 밤 카드) → Loading → MainGame
//         죽음 → Menu (평소 메뉴)
//   저장 = PlayerPrefs "다음에 할 밤 번호" 하나 (+ 5일차 클리어 여부)
//   밤마다 MainGame을 새로 불러옴 → 모든 스크립트가 Start에서 그 밤 기준으로 다시 세팅됨
//   MainGame을 바로 플레이(테스트)하면 PendingNight = 0 → GameManager Inspector 값 그대로
public static class GameSession
{
    // 씬 이름 — 유저가 정한 이름. 빌드 목록에도 이 이름으로 있어야 함 (Menu 0 / Loading / MainGame)
    public const string TitleSceneName = "Menu";
    public const string LoadingSceneName = "Loading";
    public const string GameSceneName = "MainGame";
    public const int LastNight = 5;

    const string KeyNextNight = "DSS_NextNight";
    const string KeyCleared = "DSS_GameCleared";

    // 다음에 불러올 밤 번호 (0 = 없음 → MainGame은 Inspector 값 사용)
    public static int PendingNight { get; private set; }
    // Menu를 열자마자 카드부터 보여줄지 (6시 생존 → 다음 밤)
    public static bool ShowCardOnMenu { get; private set; }

    // 플레이 누를 때마다 초기화 (에디터 설정에 따라 static 값이 남는 경우 대비)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        PendingNight = 0;
        ShowCardOnMenu = false;
        AudioListener.pause = false;                 // 이전 플레이의 6시·GAME OVER 화면에서 멈춘 소리가 남지 않게
        SceneManager.sceneLoaded -= OnSceneLoaded;   // 두 번 등록 방지
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Loading 씬에 LoadingScreen을 안 붙였어도 멈추지 않게 자동으로 붙임 (11-30 — 붙이는 걸 빠뜨려서 로딩이 안 됐음)
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 6시·GAME OVER 화면에서 멈춘 소리(NightFlow) 다시 풀기 — AudioListener.pause는 씬이 바뀌어도 남음 (12-03)
        AudioListener.pause = false;

        if (scene.name != LoadingSceneName) return;
        if (Object.FindAnyObjectByType<LoadingScreen>() != null) return;
        new GameObject("LoadingScreen (자동)").AddComponent<LoadingScreen>();
        Debug.LogWarning("Loading 씬에 LoadingScreen이 없어서 자동으로 붙임 — 진행 막대·글자를 연결하려면 씬에 직접 붙이기");
    }

    // === 저장 ===
    public static bool HasSave => PlayerPrefs.HasKey(KeyNextNight);
    public static int SavedNight => Mathf.Clamp(PlayerPrefs.GetInt(KeyNextNight, 1), 1, LastNight);
    public static bool GameCleared => PlayerPrefs.GetInt(KeyCleared, 0) == 1;

    public static void SaveNextNight(int night)
    {
        PlayerPrefs.SetInt(KeyNextNight, Mathf.Clamp(night, 1, LastNight));
        PlayerPrefs.Save();
    }

    public static void MarkCleared()
    {
        PlayerPrefs.SetInt(KeyCleared, 1);
        PlayerPrefs.Save();
    }

    // Menu가 카드 모드를 썼으면 끔 (한 번만)
    public static void ConsumeCardMode() { ShowCardOnMenu = false; }

    // === 씬 이동 ===

    // 밤 시작 — Loading 씬을 거쳐 MainGame (Loading이 빌드 목록에 없으면 바로 MainGame)
    public static void LoadNight(int night)
    {
        PendingNight = Mathf.Clamp(night, 1, LastNight);
        Time.timeScale = 1f;
        if (CanLoad(LoadingSceneName)) { SceneManager.LoadScene(LoadingSceneName); return; }
        LoadGameSceneNow();
    }

    // Loading 씬이 없을 때 / 테스트용 — MainGame 바로
    public static void LoadGameSceneNow()
    {
        Time.timeScale = 1f;
        if (!CanLoad(GameSceneName))
        {
            Debug.LogError($"'{GameSceneName}' 씬이 빌드 목록에 없음 — File > Build Profiles > Scene List에 추가해야 함");
            return;
        }
        SceneManager.LoadScene(GameSceneName);
    }

    // 6시 생존 → 다음 밤: Menu를 카드 모드로 (Menu가 없으면 바로 Loading/MainGame)
    public static void NextNight(int night)
    {
        PendingNight = Mathf.Clamp(night, 1, LastNight);
        Time.timeScale = 1f;
        if (CanLoad(TitleSceneName))
        {
            ShowCardOnMenu = true;
            SceneManager.LoadScene(TitleSceneName);
            return;
        }
        LoadNight(night);
    }

    // 타이틀(Menu)로 — Menu가 빌드 목록에 없으면 같은 밤 다시 (테스트 편의)
    public static void GoToTitle(int fallbackNight)
    {
        Time.timeScale = 1f;
        ShowCardOnMenu = false;
        if (CanLoad(TitleSceneName)) { SceneManager.LoadScene(TitleSceneName); return; }
        Debug.LogWarning($"'{TitleSceneName}' 씬이 빌드 목록에 없음 → 같은 밤({fallbackNight}일차) 다시 시작");
        LoadNight(fallbackNight);
    }

    static bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);

    // "1st Night" 같은 서수 (원작 FNAF 카드 글자)
    public static string Ordinal(int n)
    {
        int m100 = n % 100;
        if (m100 >= 11 && m100 <= 13) return n + "th";
        switch (n % 10) { case 1: return n + "st"; case 2: return n + "nd"; case 3: return n + "rd"; default: return n + "th"; }
    }

    // ESC = 게임 종료 (원작처럼 — 유저 결정, 일시정지 메뉴 없음). 에디터에선 플레이 멈춤
    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
