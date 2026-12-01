using UnityEngine;
using UnityEngine.UI;

// 점프스케어 연출 (임시: 빨간 화면).
// 나중에 Image의 sprite만 현승 얼굴로 바꾸면 완성.
public class JumpscareOverlay : MonoBehaviour
{
    [Header("설정")]
    public float duration = 1.5f;

    [Header("조작 잠금 대상")]
    public ViewController viewController;
    public CCTVController cctv;
    public PanelController panel;
    public ShutterController shutter;   // ← 추가

    [Header("게임오버")]
    public Color strikeColor = Color.red;
    public Color gameOverColor = new Color(0.3f, 0f, 0.4f);

    private bool isGameOver = false;
    private Image image;
    private float timer = 0f;
    private bool playing = false;
    private bool external = false;   // 3D 점프스케어(JumpscareDirector)가 잠금만 빌려 씀 — 빨간 화면 없음, 끝나는 시점도 그쪽이 정함
    private bool queuedPlay = false; // 3D 점프스케어 도중에 온 빨간 화면 점프스케어 — 끝나면 이어서 (연쇄)

    // 잔상(비즉사 점프스케어) 재생 중인가 — 연호가 읽음: 잔상 시작 = 시야 상실(빼꼼이면 즉사),
    // 연호 즉사는 잔상이 끝난 뒤에 이어서 (연속으로 당하기, 구현노트 §15.24). 게임오버 화면은 여기 안 들어감
    public bool IsPlaying => playing;

    void Start()
    {
        image = GetComponent<Image>();
        if (viewController == null) viewController = FindAnyObjectByType<ViewController>();
        if (cctv == null) cctv = FindAnyObjectByType<CCTVController>();
        if (panel == null) panel = FindAnyObjectByType<PanelController>();
        if (shutter == null) shutter = FindAnyObjectByType<ShutterController>();   // ← 추가

        if (image != null) image.enabled = false;
    }

    void Update()
    {
        if (isGameOver) return;
        if (!playing) return;
        if (external) return;   // 3D 점프스케어가 끝낼 때까지 기다림 (EndExternal)

        timer += Time.deltaTime;
        if (timer >= duration)
            Stop();
    }

    public void Play()
    {
        if (external)
        {
            // 3D 점프스케어 도중 (예: 어두워지는 순간 화면 전환 → 현승 STRIKE1) — 끝나면 이어서
            queuedPlay = true;
            Debug.Log("빨간 화면 점프스케어 대기 — 3D 점프스케어 끝나면 이어서");
            return;
        }
        playing = true;
        timer = 0f;

        if (image != null) { image.color = strikeColor; image.enabled = true; }

        if (cctv != null) cctv.ForceCancel();
        if (panel != null) panel.ForceCancel();

        // 조작 전부 잠금
        if (viewController != null) viewController.enabled = false;
        if (cctv != null) cctv.enabled = false;
        if (panel != null) panel.enabled = false;
        if (shutter != null) { shutter.ForceLock(); shutter.enabled = false; }   // ← 추가
        // TODO: 점프스케어 스팅
    }

    // 3D 점프스케어용 (JumpscareDirector, 구현노트 §15.39): 조작 잠금 + "재생 중"(IsPlaying)만 켬 — 빨간 화면 없음
    //   연호(잔상 = 시야 상실 → 끝난 뒤 연속 즉사)·창고런(재생 중엔 못 들어감)이 IsPlaying을 그대로 읽게
    public void BeginExternal()
    {
        Play();
        external = true;
        if (image != null) image.enabled = false;
    }

    public void EndExternal()
    {
        if (!external) return;
        external = false;
        if (isGameOver) return;                              // 도중에 즉사(퍼펫 등) — 잠금 그대로
        if (queuedPlay) { queuedPlay = false; Play(); return; }   // 연쇄 — 잠금 유지한 채 이어서
        Stop();
    }

    public void PlayGameOver()
    {
        isGameOver = true;
        if (image != null) { image.color = gameOverColor; image.enabled = true; }

        if (cctv != null) cctv.ForceCancel();
        if (panel != null) panel.ForceCancel();
        if (viewController != null) viewController.enabled = false;
        if (cctv != null) cctv.enabled = false;
        if (panel != null) panel.enabled = false;
        if (shutter != null) { shutter.ForceLock(); shutter.enabled = false; }   // ← 추가
    }

    void Stop()
    {
        playing = false;
        if (image != null) image.enabled = false;
        if (viewController != null) viewController.enabled = true;
        if (cctv != null) cctv.enabled = true;
        if (panel != null) panel.enabled = true;
        if (shutter != null) shutter.enabled = true;   // ← 추가 (Update가 버튼 복구)
    }
}