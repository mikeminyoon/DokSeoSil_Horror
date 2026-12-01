using UnityEngine;

// 게임 매니저: 밤 타이머(12→6시), currentNight 관리, 클리어/게임오버.
// 빈 오브젝트에 붙인다.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;   // 다른 스크립트가 쉽게 접근

    // ⭐ 밤 숫자는 여기 한 곳에만 있다. 다른 스크립트는 자기 필드를 두지 말고 GameManager.Night를 읽을 것.
    // Instance는 Awake에서 세팅 → 모든 스크립트의 Start보다 먼저라 실행 순서 문제 없음.
    // GameManager가 없는 테스트 씬이면 1일차로 취급.
    public static int Night => (Instance != null) ? Instance.currentNight : 1;

    // ⭐ 밤별 배열에서 이번 밤 값 꺼내기 — 모든 귀신·시스템이 이것만 씀 (각자 계산하지 말 것)
    // 배열 규칙: 인덱스 = 밤 숫자 그대로, [0]은 안 쓰는 칸, [1]~[5] = 1~5일. 배열이 짧으면 마지막 칸 값.
    public static int ByNight(int[] arr)
    {
        if (arr == null || arr.Length == 0) return 0;
        return arr[Mathf.Clamp(Night, 0, arr.Length - 1)];
    }
    public static float ByNight(float[] arr)
    {
        if (arr == null || arr.Length == 0) return 0f;
        return arr[Mathf.Clamp(Night, 0, arr.Length - 1)];
    }

    // ⭐ 시간대 규칙 (구현노트 §15.31) — 귀신이 "몇 시부터" 나오고 "밤이 깊을수록" 세지는 것
    //   startHourByNight: 밤별 시작 시각 (인덱스 = 밤, 값 = 시, 12시 = 0) → 그 시 전엔 쉼
    //   aiAddByHour: 시간대별 AI 가산 (인덱스 = 시 0~6, 12시 = 0) → 원작 FNAF1처럼 2·3·4시에 +
    public static bool HasStarted(int[] startHourByNight) => Hour >= ByNight(startHourByNight);
    public static int ByHour(int[] arr)
    {
        if (arr == null || arr.Length == 0) return 0;
        return arr[Mathf.Clamp(Hour, 0, arr.Length - 1)];
    }

    // 게임 시각을 0~6으로 (12시 = 0, 1~5시 그대로, 밤 끝 = 6). 시간대 판정은 이걸 쓸 것.
    public static int Hour
    {
        get
        {
            if (Instance == null) return 0;
            if (Instance.isNightOver) return 6;
            return (Instance.gameHour == 12) ? 0 : Instance.gameHour;
        }
    }

    [Header("밤 설정")]
    public int currentNight = 1;           // 지금 몇 밤 — Main을 바로 플레이(테스트)할 땐 여기 값. Title에서 들어오면 저장된 밤으로 덮어씀(GameSession)
    public float nightDuration = 390f;     // 밤 길이 (6분 30초)
    public float firstNightDuration = 240f; // 1일차는 짧게 (~4분)

    [Header("게임 시간 (읽기용 — 시계가 참조)")]
    public int gameHour = 12;   // 현재 게임상 시 (12→1→...→6)
    public int gameMinute = 0;  // 현재 게임상 분

    [Header("상태")]
    public bool isNightOver = false;
    public bool isGameOver = false;

    [Header("테스트 (에디터에서만)")]
    public KeyCode debugSkipHourKey = KeyCode.F5;   // 누르면 1시간 건너뜀 — 밸런스 볼 때 4·5시 상황 빨리 보기

    private float elapsed = 0f;
    private float duration;   // 이번 밤 실제 길이
    private int lastHour = -1;

    void Awake()
    {
        Instance = this;

        // 밤 진행 (구현노트 §15.30): Title·이전 밤에서 넘어왔으면 그 밤 번호 사용
        //   Main을 바로 플레이(테스트)하면 PendingNight = 0 → Inspector의 currentNight 그대로
        //   Awake에서 하는 이유: 다른 스크립트 Start가 GameManager.Night를 읽기 전에 정해져 있어야 함
        if (GameSession.PendingNight > 0) currentNight = GameSession.PendingNight;
        Time.timeScale = 1f;   // 멈춘 채(6시·게임오버 화면) 씬이 바뀌었을 수 있음 — timeScale은 씬이 바뀌어도 남음
        if (GetComponent<NightFlow>() == null && FindAnyObjectByType<NightFlow>() == null)
            gameObject.AddComponent<NightFlow>();   // 밤 시작 카드·6시·게임오버 화면 (없으면 자동)

        // 상태 표시는 밤 시작 때 항상 초기화 — Inspector에서 체크된 채 씬에 저장돼도 시작하자마자 "6시"가 되지 않게
        // (2026-11-26: isNightOver가 체크된 채 저장돼 있었음 → Hour가 처음부터 6 → 현우 즉시 퇴장·연호 흉포 고정 위험)
        // Awake에서 하는 이유: 다른 스크립트 Start가 GameManager.Hour를 읽기 전에 풀려 있어야 함
        isNightOver = false;
        isGameOver = false;
    }

    void Start()
    {
        // 1일차만 짧게
        duration = (currentNight == 1) ? firstNightDuration : nightDuration;

        Debug.Log($"=== 밤 {currentNight} 시작 (길이 {duration}초) ===");
    }

    void Update()
    {
        if (isNightOver || isGameOver) return;

        // 테스트: 1시간 건너뛰기 (빌드된 게임에선 안 눌림)
        if (Application.isEditor && debugSkipHourKey != KeyCode.None && Input.GetKeyDown(debugSkipHourKey))
            SkipTime(duration / 6f, "테스트 키");

        elapsed += Time.deltaTime;

        // 게임 시간 계산 (12시 → 6시)
        float progress = elapsed / duration;         // 0~1
        float totalMinutes = progress * 6f * 60f;    // 6시간 = 360분
        int hoursPassed = (int)(totalMinutes / 60f); // 몇 시간 지났나 (0~6)
        gameMinute = (int)(totalMinutes % 60f);


        // 12시 시작 → 1,2,3,4,5,6시
        gameHour = (12 + hoursPassed);
        if (gameHour >= 13) gameHour -= 12;   // 12 다음은 1시

        // 시가 바뀔 때만 로그 (시간대별 귀신 시작·가산 확인용)
        if (Hour != lastHour)
        {
            lastHour = Hour;
            if (Hour < 6) Debug.Log($"=== {gameHour}시 ({currentNight}일차) ===");
        }

        // 임시 확인용 (1초마다 게임 시각 출력)
        //if (Mathf.FloorToInt(elapsed) != Mathf.FloorToInt(elapsed - Time.deltaTime))
            //Debug.Log($"게임 시각: {gameHour}시 {gameMinute}분 (경과 {elapsed:F0}s)");

        // 6시 도달 → 생존
        if (elapsed >= duration)
            NightClear();
    }

    // 밤 생존 클리어
    void NightClear()
    {
        isNightOver = true;
        gameHour = 6;
        gameMinute = 0;
        Debug.Log($"=== 밤 {currentNight} 생존! 6 AM ===");
        // 6시 화면·저장·다음 밤은 NightFlow가 isNightOver를 보고 처리
    }

    // 시계 건너뛰기 — 창고런 복귀 때 (기획서: 창고런 동안 밤 시계 정지 → 복귀 시 30초 점프, 구현노트 §15.26)
    //   창고런 동안엔 StorageRun이 이 컴포넌트를 꺼서 시계를 멈춤 (Update가 안 돎)
    public void SkipTime(float seconds, string reason = "창고런 복귀")
    {
        if (isNightOver || isGameOver || seconds <= 0f) return;
        elapsed += seconds;   // 시·분은 다음 Update에서 다시 계산 (6시를 넘기면 그때 생존 처리)
        Debug.Log($"밤 시계 {seconds:F0}초 건너뜀 ({reason})");
    }

    // 게임오버 (즉사 귀신이 호출 — 나중에 연결)
    public void GameOver(string cause)
    {
        if (isGameOver) return;
        if (isNightOver) { Debug.Log($"게임오버({cause}) 무시 — 이미 6시 생존"); return; }   // 6시가 먼저 = 생존
        isGameOver = true;
        Debug.Log($"=== 게임오버: {cause} (밤 {currentNight}) ===");
        // 게임오버 화면 → 타이틀은 NightFlow가 isGameOver를 보고 처리
    }
}