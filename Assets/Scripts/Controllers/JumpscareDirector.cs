using UnityEngine;
using UnityEngine.UI;

// 3D 점프스케어 진행 (12-01 유저 — 구현노트 §15.39) — 씬에 없으면 처음 쓸 때 자동으로 생김
//   ① 고개 돌리기: 귀신은 처음부터 자리에 서서 나를 봄(애니 첫 프레임에 멈춤) + 카메라가 그 얼굴로 다 돌아감 (turnTime)
//      패널·CCTV를 보던 중이면(또는 패널 Exit 직후 돌아오는 중이면) 카메라도 같이 의자 자리로 돌아오며 돌림
//      (12-01 유저: 패널 Exit 순간 당하면 고개가 이상한 데로 감 — 카메라가 패널 앞에 나가 있는 채로 몸만 돌려서)
//   ② 멈칫: 눈 마주침 (holdBeforeLunge)
//   ③ 날아옴: 애니 시작 + 얼굴이 "나 ↔ 귀신" 시선 줄을 따라 일직선으로 날아옴 → 화면 가운데서 커짐 (lungeTime)
//      카메라는 고정 (떨림만) — 12-01 유저: 예전엔 카메라가 얼굴을 따라가서 귀신이 시야를 따라 둥둥 떠다녀 보였음
//      + 시야각(FOV)을 zoomFov까지 확 당김 (12-01 유저: 평소 83°라 가까이 와도 얼굴만 꽉 차지 않음) → 캡처 직후 원래대로
//   ④ 잔상 = 원작 FNAF3 팬텀처럼 (12-01 유저가 원작 화면 7장으로 보여줌 — 노이즈·어두워짐·화이트아웃 다 아님):
//      덮친 순간 화면을 한 장 복사 → 색 반전(네거티브)으로 덮어두고 귀신은 치움 (= 강제 화면 전환 —
//      ScreenTransitionDetector.ForceTransition: 현승 armed는 STRIKE1, 연호 빼꼼·관리실 안은 시야 상실 → 연쇄 갑툭튀)
//      → 그대로 멈춤(afterHold) → 투명해지며 원래 화면이 비쳐 보이다 사라짐(afterFade — 원작 6·7번 회색 화면)
//   ⑤ 끝: 덮친 쪽 시야 구역에 머묾(원래 보던 곳으로 안 돌아감, 유저 결정) → 조작 풀림
//   조작 잠금·"재생 중"은 JumpscareOverlay.BeginExternal/EndExternal을 빌려 씀 (연호·창고런이 IsPlaying을 그대로 읽음)
//   즉사(lethal)면 (12-05 유저 — 원작처럼) 애니가 끝나자마자 화면이 하얘짐 → 아주 빠르게 하얀색이 빠지며(whiteFade)
//     그 뒤로 스태틱 영상(staticVideo, 비우면 코드로 만든 TV 스태틱)이 나옴 → lethalStatic초 → GAME OVER(NightFlow)
//     NightFlow는 ReadyForGameOver까지 기다렸다가 GAME OVER 화면을 띄움
//     (12-04에 해 본 "덮친 화면 멈춤 → 지직 뿅" / "가로 노이즈가 점점 덮기"는 유저가 맛없다고 해서 버림)
//   이미 재생 중일 때 또 오면: 버리지 않고 지금 것이 끝난 뒤 이어서 (즉사가 우선) — 연쇄 갑툭튀
//   전기실 모드(12-04 윤석): Play(액터, 카메라 자리) — 관리실 몸(플레이어)·시야 구역은 안 건드리고
//     카메라만 그 자리에서(패널 앞이었으면 방 자리로 물러나며) 귀신 쪽으로 고개를 돌림
public class JumpscareDirector : MonoBehaviour
{
    public static JumpscareDirector Instance { get; private set; }

    public static JumpscareDirector GetOrCreate()
    {
        if (Instance != null) return Instance;
        return new GameObject("JumpscareDirector (자동)").AddComponent<JumpscareDirector>();
    }

    public bool IsPlaying => phase != Phase.Idle;

    // 즉사 점프스케어 예고 (12-08 현승 퍼펫 — 창문 앞을 달려온 뒤 덮침):
    //   GAME OVER는 이미 났지만 점프스케어가 아직 시작 전 → 그동안 NightFlow가 GAME OVER 화면을 띄우지 않게.
    //   즉사 점프스케어가 실제로 시작되면 풀림 (안 오면 NightFlow의 안전장치 시간 뒤 GAME OVER)
    private bool expectingLethal = false;
    public void ExpectLethal() { expectingLethal = true; }

    // 즉사 끝(하얗게 → 스태틱) 설정 — 보통은 지금 귀신(cur) 값, 영상 갑툭튀면 부른 쪽이 준 값
    private float endWhiteFade = 0.18f, endLethalStatic = 0.9f;
    private UnityEngine.Video.VideoClip endStatic;
    private string endId = "";

    // 영상 갑툭튀 (12-11 방전 연호 — 유저: 따로 녹화한 갑툭튀 영상을 화면 가득 한 번 → 끝나면 하얗게 → 스태틱 → GAME OVER)
    private bool videoMode = false;
    private UnityEngine.Video.VideoPlayer scareVideo;
    private AudioSource scareAudio;
    private RenderTexture scareRT;
    private RawImage scareImg;
    private bool scareDone = false, scareShown = false;

    // GAME OVER 화면을 띄워도 되나 (NightFlow가 읽음) — 점프스케어 없음, 또는 즉사 스태틱이 끝난 뒤
    //   스태틱 영상이 있으면 영상이 끝까지 나온 뒤 (12-05 유저 — 영상 끝나기 전에 GAME OVER로 넘어가 버렸음)
    //   영상이 없으면(코드 스태틱) lethalStatic초 뒤
    public bool ReadyForGameOver
    {
        get
        {
            if (phase == Phase.Idle) return !expectingLethal;   // 즉사 점프스케어가 곧 나올 예정이면 아직 (현승 퍼펫이 달려오는 중)
            if (phase != Phase.WhiteStatic) return false;
            if (usingVideo) return videoDone || t >= endWhiteFade + (float)endStatic.length + 2f;   // 영상이 안 끝나면 안전장치
            return t >= endWhiteFade + endLethalStatic;
        }
    }

    // 즉사 스태틱 영상이 지금 나오는 중 (NightFlow가 안전장치 시간이 지나도 영상은 끝까지 보여주게)
    public bool PlayingLethalVideo => (phase == Phase.WhiteStatic && usingVideo && !videoDone) || phase == Phase.VideoScare;

    enum Phase { Idle, Turn, Hold, Lunge, Impact, AfterHold, AfterFade, Drop, PopWait, Scream, WhiteStatic, VideoScare }
    private bool popUp = false;   // 갑툭튀(프레디 1식) — 카메라는 월드 자리(homeWorldPos/lookWorldRot)로
    private Phase phase = Phase.Idle;
    private float t = 0f;
    private JumpscareActor cur, queued;   // queued = 지금 것 끝나고 이어서 할 것 (연쇄)
    private Transform queuedHome;

    // 전기실 모드 (관리실 밖 — 카메라 자리를 따로 받음)
    private bool inPlace = false;
    private Vector3 homeWorldPos, fromWorldPos;
    private Quaternion lookWorldRot, fromWorldRot;

    // 즉사 끝: 하얀 화면(whiteImg) → 빠르게 빠짐 → 그 뒤 스태틱(staticImg = 영상 또는 코드 스태틱)
    private RawImage staticImg;
    private RawImage whiteImg;
    private Texture2D staticTex;          // 코드로 만든 TV 스태틱 (영상이 없거나 아직 준비 안 됐을 때)
    private Color32[] staticBuf;
    private float staticTimer;
    const int StaticW = 160, StaticH = 120;
    private UnityEngine.Video.VideoPlayer video;   // 스태틱 영상 (JumpscareActor.staticVideo) — 한 번만 재생
    private RenderTexture videoRT;
    private AudioSource videoAudio;       // 영상 소리
    private bool usingVideo = false;      // 이번 즉사에 영상을 씀
    private bool videoDone = false;       // 영상이 끝까지 나옴
    private bool videoShown = false;      // 영상 화면이 한 번이라도 나옴 (끝난 뒤에도 마지막 장면 그대로)

    private ViewController view;
    private JumpscareOverlay overlay;
    private Camera cam;
    private Transform player;
    private PanelController panel;
    private CCTVController cctv;
    private Vector3 camHomePos, camFromPos;       // 카메라 집 자리(플레이어 기준) / 시작할 때 자리
    private Quaternion camHomeRot, camFromRot;
    private Quaternion turnFrom, turnTo;
    private Vector3 lungeFrom, lungeTo;
    private float lungeDur;
    private float baseFov;                        // 평소 시야각 (점프스케어 동안만 당김)

    // 한 프레임에 진행할 최대 시간 — 모델을 처음 켤 때 렉(애니메이터·셰이더 준비)으로 한 프레임이 길어져도
    //   고개 돌리기가 통째로 건너뛰어져 "뚝" 바뀌지 않게 (12-01 유저: 돌아가지 않고 뚝 바뀜)
    const float MaxStep = 1f / 30f;
    private float worstFrame = 0f;

    // 렉 찾기 (12-08 — 숨기기 방식을 바꿔도 매번 0.33초라 원인 추적용): 긴 프레임이 오면 "그 직전 프레임에 무슨 단계였나"를 로그로
    //   (긴 프레임 = 직전 프레임의 일이 오래 걸린 것). 0.1초 넘는 프레임만 찍음 — 평소엔 조용함
    private string lastStepLabel = "";
    private string stepNote = null;         // 이번 프레임에 특별히 한 일 (시작·잔상 시작)
    private float lastRealTime = 0f;
    private readonly System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();

    // 검은 배경 (12-09 방전 연호): 플레이어 카메라가 이 귀신 레이어만 그림 + 배경 검정. 끝나면(또는 GAME OVER) 원래대로
    private bool soloOn = false;
    private JumpscareActor soloActor;
    private int soloMask;
    private CameraClearFlags soloClear;
    private Color soloBg;
    private readonly System.Collections.Generic.List<(Camera c, int mask)> soloOtherCams = new System.Collections.Generic.List<(Camera, int)>();

    private RenderTexture snap;
    private Canvas afterCanvas;
    private RawImage afterImg;
    private Material flashMat;            // 색 반전 셰이더 (Resources/Effects/JumpscareFlash) — 없으면 반전 없이 그대로

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        EndSolo();
        if (snap != null) { snap.Release(); Destroy(snap); }
        if (flashMat != null) Destroy(flashMat);
        if (staticTex != null) Destroy(staticTex);
        if (videoRT != null) { videoRT.Release(); Destroy(videoRT); }
        if (scareRT != null) { scareRT.Release(); Destroy(scareRT); }
    }

    void FindRefs()
    {
        if (view == null) view = FindAnyObjectByType<ViewController>();
        if (overlay == null) overlay = FindAnyObjectByType<JumpscareOverlay>();
        if (view != null && player == null) player = view.transform;
        if (cam == null && view != null) cam = view.GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;
        if (panel == null) panel = FindAnyObjectByType<PanelController>();
        if (cctv == null) cctv = FindAnyObjectByType<CCTVController>();
    }

    // 카메라 집 자리 — 패널·CCTV가 Start에서 저장해 둔 것 (둘 다 없으면 지금 자리)
    void GetCamHome()
    {
        if (panel != null) { camHomePos = panel.HomeLocalPos; camHomeRot = panel.HomeLocalRot; }
        else if (cctv != null) { camHomePos = cctv.HomeLocalPos; camHomeRot = cctv.HomeLocalRot; }
        else { camHomePos = cam.transform.localPosition; camHomeRot = cam.transform.localRotation; }
    }

    // 카메라가 집 자리에 있을 때 얼굴 쪽을 보게 되는 몸 회전 (카메라가 몸 중심에서 떨어져 있어서 몇 번 맞춰 감)
    //   위아래는 maxLookDown/maxLookUp까지만 — 현우가 낮게 웅크려 있어도 화면이 바닥을 안 봄 (12-01 유저)
    Quaternion BodyRotToLookAt(Vector3 face, JumpscareActor a)
    {
        Quaternion r = player.rotation;
        for (int i = 0; i < 3; i++)
        {
            Vector3 cp = player.position + r * camHomePos;
            r = LookRot(ClampPitch(face - cp, a)) * Quaternion.Inverse(camHomeRot);
        }
        return r;
    }

    static Vector3 ClampPitch(Vector3 dir, JumpscareActor a)
    {
        float h = new Vector2(dir.x, dir.z).magnitude;
        if (h < 1e-4f) return dir;
        float pitch = Mathf.Atan2(dir.y, h) * Mathf.Rad2Deg;           // + = 위, - = 아래
        float clamped = Mathf.Clamp(pitch, -Mathf.Max(0f, a.maxLookDown), Mathf.Max(0f, a.maxLookUp));
        if (Mathf.Approximately(pitch, clamped)) return dir;
        dir.y = Mathf.Tan(clamped * Mathf.Deg2Rad) * h;
        return dir;
    }

    // 점프스케어 시작 — 받아들였으면 true (귀신 쪽은 false면 예전 빨간 화면으로)
    public bool Play(JumpscareActor a)
    {
        return Play(a, null);
    }

    // cameraHome을 주면 전기실 모드 — 카메라가 그 자리로 가며 귀신 쪽으로 고개를 돌림 (관리실 몸·시야 구역은 안 건드림)
    public bool Play(JumpscareActor a, Transform cameraHome)
    {
        if (a == null) return false;
        FindRefs();
        if (cam == null || (cameraHome == null && player == null)) return false;
        if (phase != Phase.Idle)
        {
            // 연쇄: 지금 것이 끝난 뒤 이어서 (하나만 기억 — 즉사가 비즉사보다 우선, 같은 귀신이 또 온 건 무시)
            if (a != cur && (queued == null || (a.lethal && !queued.lethal)))
            {
                queued = a;
                queuedHome = cameraHome;
                Debug.Log($"점프스케어 대기 — {a.ghostId} ({cur.ghostId} 끝나면 이어서)");
            }
            return true;
        }

        sw.Restart();
        stepNote = lastStepLabel = "시작(Play — 귀신 보이기·자세 계산)";
        lastRealTime = Time.realtimeSinceStartup;
        cur = a;
        videoMode = false;
        if (a.lethal) expectingLethal = false;   // 예고했던 즉사가 시작됨
        if (a.blackBackground) BeginSolo(a);     // 배경 검게 — 이 귀신만 (방전 연호)
        worstFrame = 0f;
        inPlace = cameraHome != null;
        if (overlay != null) overlay.BeginExternal();   // 조작 잠금 + 재생 중
        baseFov = cam.fieldOfView;
        if (staticImg != null) staticImg.enabled = false;
        if (whiteImg != null) whiteImg.enabled = false;
        if (afterImg != null) afterImg.enabled = true;
        if (a.lethal && a.staticVideo != null) PrepareVideo(a.staticVideo);   // 끝날 때 바로 나오게 미리 준비
        popUp = a.style == JumpscareActor.Style.PopUp;
        if (popUp) { StartPopUp(a, cameraHome); return true; }

        Vector3 approxCam, headStart, camPos, camFwd;
        if (inPlace)
        {
            // 전기실: 카메라 지금 자리 → 방 자리(cameraHome)로 물러나며, 귀신 얼굴 쪽으로 고개
            fromWorldPos = cam.transform.position;
            fromWorldRot = cam.transform.rotation;
            homeWorldPos = cameraHome.position;
            approxCam = homeWorldPos;
            a.ShowFrozen();
            a.PlaceAt(approxCam);
            headStart = a.FacePoint(approxCam);
            lookWorldRot = LookRot(ClampPitch(headStart - homeWorldPos, a));
            camPos = homeWorldPos;
            camFwd = lookWorldRot * Vector3.forward;
        }
        else
        {
            GetCamHome();
            camFromPos = cam.transform.localPosition;       // 패널·CCTV 앞에 나가 있었으면 여기서부터 집으로
            camFromRot = cam.transform.localRotation;
            approxCam = player.position + player.rotation * camHomePos;
            a.ShowFrozen();                       // 처음부터 그 자리에 보임 (애니 첫 프레임에 멈춤)
            a.PlaceAt(approxCam);                 // 씬에 놓은 자리·방향 그대로
            headStart = a.FacePoint(approxCam);
            turnFrom = player.rotation;
            turnTo = BodyRotToLookAt(headStart, a);
            camPos = player.position + turnTo * camHomePos;   // 다 돌았을 때 카메라 자리
            camFwd = turnTo * camHomeRot * Vector3.forward;   // 다 돌았을 때 카메라가 보는 방향 (화면 가운데)
        }

        // 날아오는 끝 자리: 마지막 자세의 얼굴이 화면 가운데, 카메라 앞 endDistance에 오도록
        //   애니메이션이 몸을 올리거나 움직이는 만큼은 빼고 계산 — 애니 마지막 자세를 잠깐 재 보고 다시 첫 프레임으로
        lungeDur = Mathf.Max(0.05f, a.LungeDuration);
        a.SetAnimTime(lungeDur);
        Vector3 headEnd = a.FacePoint(approxCam);
        a.SetAnimTime(0f);
        lungeFrom = a.transform.position;
        lungeTo = lungeFrom;
        Vector3 toHead = headStart - camPos;
        if (a.codeLunge && toHead.magnitude > a.endDistance)
            lungeTo += (camPos + camFwd * a.endDistance + Vector3.up * a.endHeightOffset) - headEnd;

        Debug.Log($"★ 점프스케어 — {a.ghostId}{(a.lethal ? " (즉사)" : "")}{(inPlace ? " [전기실 모드]" : "")} — 애니 {a.ClipName} (준비 {sw.Elapsed.TotalMilliseconds:F0}ms)");
        if (!a.turnCamera)   // 안 돌리더라도 카메라는 제자리(의자 / 방 자리)로
        {
            if (inPlace) cam.transform.SetPositionAndRotation(homeWorldPos, lookWorldRot);
            else SetCamLocal(1f);
        }
        phase = a.turnCamera ? Phase.Turn : Phase.Hold;
        t = 0f;
        return true;
    }

    // 영상 갑툭튀 (12-11 방전 연호 — 유저 A안): 녹화해 둔 갑툭튀 영상을 화면 가득 한 번 재생(영상 소리 포함)
    //   → 끝나면 다른 즉사처럼 하얗게 → 스태틱(staticClip, 비우면 코드 스태틱) → GAME OVER(NightFlow가 기다림)
    //   다른 점프스케어 재생 중이면 false (부르는 쪽이 3D/보라 화면으로)
    public bool PlayVideoJumpscare(UnityEngine.Video.VideoClip clip, UnityEngine.Video.VideoClip staticClip, float whiteFade, float lethalStatic, string id)
    {
        if (clip == null || phase != Phase.Idle) return false;
        FindRefs();
        if (overlay != null) overlay.BeginExternal();   // 조작 잠금 + 재생 중
        expectingLethal = false;
        cur = null;
        videoMode = true;
        endWhiteFade = whiteFade; endLethalStatic = lethalStatic; endStatic = staticClip; endId = id;
        if (cam != null) baseFov = cam.fieldOfView;
        if (staticClip != null) PrepareVideo(staticClip);   // 끝날 때 바로 나오게 미리 준비

        BuildAfterUI();
        afterImg.enabled = false;
        staticImg.enabled = false;
        whiteImg.enabled = false;
        if (scareImg == null)
        {
            scareImg = NewRaw(afterCanvas.transform, "ScareVideo");
            scareImg.transform.SetSiblingIndex(whiteImg.transform.GetSiblingIndex());   // 하얀 화면 밑
        }
        scareImg.texture = null;
        scareImg.color = Color.black;   // 첫 장면이 나올 때까지 검은 화면
        scareImg.enabled = true;
        afterCanvas.enabled = true;

        if (scareVideo == null)
        {
            scareVideo = gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
            scareVideo.playOnAwake = false;
            scareVideo.isLooping = false;
            scareVideo.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
            scareVideo.loopPointReached += _ => scareDone = true;
            scareAudio = gameObject.AddComponent<AudioSource>();
            scareAudio.playOnAwake = false;
        }
        if (scareVideo.clip != clip)
        {
            scareVideo.Stop();
            scareVideo.clip = clip;
            if (scareRT != null) { scareRT.Release(); Destroy(scareRT); }
            scareRT = new RenderTexture(Mathf.Max(16, (int)clip.width), Mathf.Max(16, (int)clip.height), 0) { name = "JumpscareScareVideo (자동)" };
            scareVideo.targetTexture = scareRT;
            scareVideo.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource;
            scareVideo.controlledAudioTrackCount = 1;
            scareVideo.EnableAudioTrack(0, clip.audioTrackCount > 0);
            scareVideo.SetTargetAudioSource(0, scareAudio);
        }
        scareDone = false;
        scareShown = false;
        scareVideo.time = 0;
        scareVideo.Play();
        phase = Phase.VideoScare;
        t = 0f;
        stepNote = lastStepLabel = "영상 갑툭튀 시작";
        lastRealTime = Time.realtimeSinceStartup;
        Debug.Log($"★ 점프스케어(영상) — {id} ({clip.name}, {clip.length:F1}초) → 하얗게 → 스태틱 → GAME OVER");
        return true;
    }

    // 갑툭튀(프레디 1식, 12-04 윤석): ① 화면이 확 내려짐(지금 보던 데 → 정해진 시점, dropTime) ② 적막 한 박자(popDelay)
    //   ③ 씬에 놓은 자리에 툭 나타나 애니메이션(발작 — 길이 = 애니 길이 또는 Lunge Time), 카메라는 그 시점 고정 + 떨림
    //   ④ 덮친 화면 → 잔상 (즉사면 멈춤 → 지직)
    void StartPopUp(JumpscareActor a, Transform cameraHome)
    {
        fromWorldPos = cam.transform.position;
        fromWorldRot = cam.transform.rotation;
        if (a.popToFrontZone && cameraHome == null && view != null && player != null && view.zoneAngles != null && view.zoneAngles.Length > 0)
        {
            // 관리실: 의자 자리에서 정면 구역(창문 쪽)을 보는 시점 (12-11 연호 관리실 안 — "정면으로 시야가 돌아오고 애니")
            GetCamHome();
            Quaternion front = Quaternion.Euler(0f, view.zoneAngles[Mathf.Clamp(a.frontZone, 0, view.zoneAngles.Length - 1)], 0f);
            homeWorldPos = player.position + front * camHomePos;
            lookWorldRot = front * camHomeRot;
        }
        else if (a.popView != null) { homeWorldPos = a.popView.position; lookWorldRot = a.popView.rotation; }
        else if (cameraHome != null) { homeWorldPos = cameraHome.position; lookWorldRot = cameraHome.rotation; }
        else
        {
            // 관리실: 의자 자리 (몸 방향 그대로 — CCTV·패널 보던 중이면 내려지는 것처럼)
            GetCamHome();
            homeWorldPos = player.position + player.rotation * camHomePos;
            lookWorldRot = player.rotation * camHomeRot;
        }
        a.Hide();   // 내려지는 동안은 안 보임 → 다 내려진 뒤 툭
        Debug.Log($"★ 점프스케어(갑툭튀) — {a.ghostId}{(a.lethal ? " (즉사)" : "")}");
        phase = a.dropTime > 0.001f ? Phase.Drop : Phase.PopWait;
        if (phase == Phase.PopWait) cam.transform.SetPositionAndRotation(homeWorldPos, lookWorldRot);
        t = 0f;
    }

    static Quaternion LookRot(Vector3 dir)
    {
        return dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;
    }

    // 카메라를 시작 자리 → 집 자리로 (k = 0~1)
    void SetCamLocal(float k)
    {
        cam.transform.localPosition = Vector3.Lerp(camFromPos, camHomePos, k);
        cam.transform.localRotation = Quaternion.Slerp(camFromRot, camHomeRot, k);
    }

    void StartLunge()
    {
        cur.SetAnimTime(0f);   // 애니메이션 처음부터 (시간은 아래 Lunge에서 직접 몲)
        phase = Phase.Lunge;
        t = 0f;
    }

    void Update()
    {
        if (phase == Phase.Idle || (cur == null && !videoMode)) return;
        worstFrame = Mathf.Max(worstFrame, Time.deltaTime);
        float real = Time.realtimeSinceStartup - lastRealTime;
        if (real > 0.1f) Debug.Log($"렉 프레임 {real:F2}초 — 직전 프레임: {lastStepLabel} (지금 단계 {phase}, 단계 시간 {t:F2}초)");
        float dt = Mathf.Min(Time.deltaTime, MaxStep);   // 렉 프레임이 와도 연출은 건너뛰지 않음
        t += dt;

        switch (phase)
        {
            case Phase.Turn:
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, cur.turnTime));
                    k = k * k * (3f - 2f * k);
                    if (inPlace)
                        cam.transform.SetPositionAndRotation(Vector3.Lerp(fromWorldPos, homeWorldPos, k), Quaternion.Slerp(fromWorldRot, lookWorldRot, k));
                    else
                    {
                        player.rotation = Quaternion.Slerp(turnFrom, turnTo, k);
                        SetCamLocal(k);   // 패널·CCTV 앞에 나가 있던 카메라도 같이 돌아옴
                    }
                    if (t >= cur.turnTime)
                    {
                        if (inPlace) cam.transform.SetPositionAndRotation(homeWorldPos, lookWorldRot);
                        else { player.rotation = turnTo; SetCamLocal(1f); }
                        phase = Phase.Hold; t = 0f;
                    }
                }
                break;

            case Phase.Hold:
                if (t >= cur.holdBeforeLunge) StartLunge();
                break;

            case Phase.Lunge:
                {
                    float k = Mathf.Clamp01(t / lungeDur);
                    float e = Mathf.Pow(k, Mathf.Max(1f, cur.lungeEase));   // 기본 2 = 점점 빨라지며 확 (현우)
                    // 점프(준영): 솟았다가 떨어지며 덮침 — 끝(k = 1)엔 0이라 얼굴은 정확히 카메라 앞
                    if (cur.codeLunge) cur.transform.position = Vector3.Lerp(lungeFrom, lungeTo, e) + Vector3.up * cur.JumpOffset(k);
                    cur.SetAnimTime(t);                                // 애니메이션도 같은 시계로
                    // 시야각 확 당김 (끝에 몰아서)
                    if (cur.zoomFov > 0.1f) cam.fieldOfView = Mathf.Lerp(baseFov, cur.zoomFov, Mathf.Pow(k, cur.zoomSharpness));
                    // 카메라는 고정 — 떨림만
                    Vector3 shake = Random.insideUnitSphere * cur.shakeAmount * (0.3f + 0.7f * k);
                    if (inPlace) cam.transform.position = homeWorldPos + shake;
                    else cam.transform.localPosition = camHomePos + shake;
                    // 끝 자세(얼굴이 정확히 끝 자리)를 한 프레임 그려 놓고 다음 프레임에 캡처
                    //   (12-01 유저: "얼굴이 가끔 너무 위" — 예전엔 끝나기 직전 프레임을 캡처해서, 프레임 타이밍에 따라
                    //    덜 날아온(점점 빨라지는 끝이라 6~13% 모자란) 자세가 찍혔고, 시야각을 당겨 놓아서 그 차이가 크게 보였음)
                    if (k >= 1f) { phase = Phase.Impact; t = 0f; }
                }
                break;

            case Phase.Drop:   // 갑툭튀 ① 화면이 확 내려짐
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, cur.dropTime));
                    k = k * k * (3f - 2f * k);
                    cam.transform.SetPositionAndRotation(Vector3.Lerp(fromWorldPos, homeWorldPos, k), Quaternion.Slerp(fromWorldRot, lookWorldRot, k));
                    if (t >= cur.dropTime) { cam.transform.SetPositionAndRotation(homeWorldPos, lookWorldRot); phase = Phase.PopWait; t = 0f; }
                }
                break;

            case Phase.PopWait:   // 갑툭튀 ② 적막 한 박자 → 툭
                if (t >= cur.popDelay)
                {
                    cur.ShowFrozen();
                    cur.PlaceAt(homeWorldPos);                 // 씬에 놓은 자리·방향 그대로
                    lungeDur = Mathf.Max(0.05f, cur.PopDuration);   // Pop Hold Time(애니 반복) 또는 애니 한 번
                    cur.SetPopTime(0f);
                    phase = Phase.Scream; t = 0f;
                }
                break;

            case Phase.Scream:   // 갑툭튀 ③ 애니메이션 (발작) — 카메라는 그 시점 고정, 떨림만
                {
                    cur.SetPopTime(Mathf.Min(t, lungeDur));
                    cam.transform.SetPositionAndRotation(homeWorldPos + Random.insideUnitSphere * cur.shakeAmount, lookWorldRot);
                    if (t >= lungeDur) { phase = Phase.Impact; t = 0f; }   // 끝 자세를 한 프레임 그린 뒤
                }
                break;

            case Phase.Impact:
                if (cur.lethal) StartWhiteStatic();   // 즉사: 애니 끝나자마자 하얗게 → 빠르게 빠지며 스태틱 영상
                else BeginAfterimage();               // 비즉사: 덮친 화면 캡처 → 색 반전 잔상
                break;

            case Phase.VideoScare:   // 영상 갑툭튀: 첫 장면이 나오기 전엔 검은 화면 → 영상 → 끝나면 하얗게 → 스태틱
                {
                    if (!scareShown && scareVideo.isPlaying && scareVideo.frame > 0)
                    {
                        scareShown = true;
                        scareImg.texture = scareRT;
                        scareImg.color = Color.white;
                    }
                    double len = scareVideo.clip != null ? scareVideo.clip.length : 0.0;
                    if (scareDone || t >= len + 2.0) StartWhiteStatic();   // 영상이 안 끝나도 안전장치
                }
                break;

            case Phase.WhiteStatic:   // 즉사 끝: 하얀색이 아주 빠르게 빠지고 그 뒤로 스태틱 (GAME OVER 흐름이 이어받음)
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, endWhiteFade));
                    whiteImg.color = new Color(1f, 1f, 1f, 1f - k);
                    whiteImg.enabled = k < 1f;
                    UpdateStatic(dt);
                }
                break;

            case Phase.AfterHold:   // 반전된 화면 그대로
                ShowAfter(1f);
                if (t >= cur.afterHold) { phase = Phase.AfterFade; t = 0f; }
                break;

            case Phase.AfterFade:   // 투명해지며 원래 화면이 비쳐 보임 → 사라짐
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, cur.afterFade));
                    ShowAfter(1f - k);
                    if (t >= cur.afterFade) Finish();
                }
                break;
        }
        // 이번 프레임에 한 일 (다음 프레임이 길면 이게 원인) — 잔상 시작은 BeginAfterimage가 직접 적음
        lastStepLabel = stepNote ?? phase.ToString();
        stepNote = null;
        lastRealTime = Time.realtimeSinceStartup;
    }

    // ③ 덮친 순간 화면을 복사해서 덮어둠 → 귀신은 치움 (원작 팬텀 잔상)
    void BeginAfterimage()
    {
        if (inPlace || popUp) cam.transform.SetPositionAndRotation(homeWorldPos, lookWorldRot);
        else
        {
            cam.transform.localPosition = camHomePos;
            cam.transform.localRotation = camHomeRot;
        }
        sw.Restart();
        BuildAfterUI();
        var src = cam.targetTexture;
        if (src != null)
        {
            if (snap == null || snap.width != src.width || snap.height != src.height)
            {
                if (snap != null) { snap.Release(); Destroy(snap); }
                snap = new RenderTexture(src.width, src.height, 0, src.format) { filterMode = src.filterMode, name = "JumpscareSnapshot (자동)" };
            }
            Graphics.Blit(src, snap);
            afterImg.texture = snap;
        }
        cam.fieldOfView = baseFov;   // 캡처했으니 시야각 원래대로 (반전 잔상이 가려줌)
        cur.Hide();
        phase = Phase.AfterHold;
        t = 0f;
        ShowAfter(1f);
        float capMs = (float)sw.Elapsed.TotalMilliseconds;
        FireTransition();   // 반전되는 순간 = 하드컷 = 화면 전환
        float allMs = (float)sw.Elapsed.TotalMilliseconds;
        if (allMs > 30f) Debug.Log($"잔상 시작이 오래 걸림 — 캡처 {capMs:F0}ms / 화면 전환 신호(다른 귀신 반응) {allMs - capMs:F0}ms");
        stepNote = "잔상 시작(화면 캡처 + 화면 전환 신호)";
    }

    // 잔상 보이기 (alpha 0~1) — 색 반전은 셰이더가
    void ShowAfter(float alpha)
    {
        if (afterCanvas == null) return;
        bool on = alpha > 0.001f && afterImg.texture != null;
        afterCanvas.enabled = on;
        if (!on) return;
        if (flashMat != null)
        {
            flashMat.SetFloat("_Invert", cur != null ? cur.invertAmount : 1f);   // 비즉사 잔상 = 색 반전
            flashMat.SetFloat("_Flash", 0f);
        }
        afterImg.color = new Color(1f, 1f, 1f, alpha);
    }

    // 즉사 끝 (12-05 유저 — 원작처럼): 애니가 끝나자마자 화면이 하얘지고 → 아주 빠르게 빠지며 → 그 뒤로 스태틱 영상
    //   애니는 다시 재생하지 않음(마지막 자세 그대로 하얀색·스태틱 뒤로 가려짐)
    void StartWhiteStatic()
    {
        BuildAfterUI();
        if (!videoMode && cur != null) { endWhiteFade = cur.whiteFade; endLethalStatic = cur.lethalStatic; endStatic = cur.staticVideo; endId = cur.ghostId; }
        if (scareImg != null) scareImg.enabled = false;
        if (scareVideo != null) scareVideo.Stop();
        if (cam != null && baseFov > 1f) cam.fieldOfView = baseFov;
        afterImg.enabled = false;
        afterCanvas.enabled = true;
        staticImg.enabled = true;
        whiteImg.enabled = true;
        whiteImg.color = Color.white;
        usingVideo = endStatic != null && video != null && video.clip == endStatic;
        videoDone = false;
        videoShown = false;
        if (usingVideo) { video.time = 0; video.Play(); }   // 처음부터 한 번
        staticImg.texture = staticTex;   // 영상 첫 장면이 나올 때까지는 코드 스태틱
        staticTimer = 0f;
        phase = Phase.WhiteStatic;
        t = 0f;
        Debug.Log($"즉사 — 하얗게 → 스태틱{(usingVideo ? $" (영상 {endStatic.length:F1}초, 끝나면 GAME OVER)" : " (코드 스태틱 — Static Video 비어 있음)")} — {endId}");
    }

    // GAME OVER 화면이 뜰 때 (NightFlow) — 스태틱 영상·소리 멈춤 (영상 재생기는 게임 일시정지와 상관없이 혼자 돌아감)
    void BeginSolo(JumpscareActor a)
    {
        if (soloOn || cam == null) return;
        soloOn = true;
        soloActor = a;
        a.SetSoloLayer(true);
        soloMask = cam.cullingMask; soloClear = cam.clearFlags; soloBg = cam.backgroundColor;
        cam.cullingMask = 1 << a.soloLayer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        soloOtherCams.Clear();
        foreach (var c in cam.GetComponentsInChildren<Camera>(true))   // 패널 글자 카메라 등 — 그 위에 겹쳐 그리지 않게
            if (c != cam) { soloOtherCams.Add((c, c.cullingMask)); c.cullingMask = 0; }
        Debug.Log($"검은 배경 — {a.ghostId}만 그림 (레이어 {a.soloLayer})");
    }

    void EndSolo()
    {
        if (!soloOn) return;
        soloOn = false;
        if (cam != null) { cam.cullingMask = soloMask; cam.clearFlags = soloClear; cam.backgroundColor = soloBg; }
        foreach (var (c, mask) in soloOtherCams) if (c != null) c.cullingMask = mask;
        soloOtherCams.Clear();
        if (soloActor != null) soloActor.SetSoloLayer(false);
        soloActor = null;
    }

    public void StopMedia()
    {
        EndSolo();
        if (scareVideo != null && scareVideo.isPlaying) scareVideo.Stop();
        if (scareAudio != null) scareAudio.Stop();
        if (video != null && video.isPlaying) video.Stop();
        if (videoAudio != null) videoAudio.Stop();
    }

    // 스태틱: 영상이 나오기 시작하면 영상(끝난 뒤엔 마지막 장면 그대로), 아니면 코드로 만든 TV 스태틱 (1/25초마다 새로)
    void UpdateStatic(float dt)
    {
        if (usingVideo && !videoShown && video.isPlaying && video.frame > 0) videoShown = true;
        if (videoShown)
        {
            if (staticImg.texture != videoRT) staticImg.texture = videoRT;
            return;
        }
        staticTimer -= dt;
        if (staticTimer > 0f) return;
        staticTimer = 0.04f;
        for (int y = 0; y < StaticH; y++)
        {
            int band = Random.Range(-45, 45);          // 줄마다 밝기를 살짝 다르게 (가로 줄무늬)
            for (int x = 0; x < StaticW; x++)
            {
                byte v = (byte)Mathf.Clamp(Random.Range(0, 256) + band, 0, 255);
                staticBuf[y * StaticW + x] = new Color32(v, v, v, 255);
            }
        }
        staticTex.SetPixels32(staticBuf);
        staticTex.Apply(false);
    }

    // 스태틱 영상 미리 준비 (점프스케어 시작할 때 — 끝나는 순간 바로 나오게)
    void PrepareVideo(UnityEngine.Video.VideoClip clip)
    {
        if (video == null)
        {
            video = gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = false;                     // 한 번만 — 끝나면 GAME OVER (12-05 유저)
            video.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
            video.loopPointReached += _ => videoDone = true;
            videoAudio = gameObject.AddComponent<AudioSource>();
            videoAudio.playOnAwake = false;
        }
        if (video.clip != clip)
        {
            video.Stop();
            video.clip = clip;
            if (videoRT != null) { videoRT.Release(); Destroy(videoRT); }
            videoRT = new RenderTexture(Mathf.Max(16, (int)clip.width), Mathf.Max(16, (int)clip.height), 0) { name = "JumpscareStaticVideo (자동)" };
            video.targetTexture = videoRT;
            // 영상 소리 → AudioSource (클립을 넣은 뒤에 연결해야 확실히 걸림)
            video.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource;
            video.controlledAudioTrackCount = 1;
            video.EnableAudioTrack(0, clip.audioTrackCount > 0);
            video.SetTargetAudioSource(0, videoAudio);
        }
        video.Prepare();
    }

    // 덮친 순간 = 강제 화면 전환 (환기 흐려짐과 같은 신호) — 현승 armed·연호 빼꼼 등이 반응해서 이어서 덮침
    void FireTransition()
    {
        if (!cur.fireTransition) return;
        var d = FindAnyObjectByType<ScreenTransitionDetector>();
        if (d != null && d.enabled) d.ForceTransition();   // 꺼져 있으면(방전 암전·창고런) 안 함
    }

    // ④ 끝 — 덮친 쪽 시야 구역에 머묾 → 조작 풀림
    void Finish()
    {
        EndSolo();
        if (cam != null && baseFov > 1f) cam.fieldOfView = baseFov;   // 혹시 몰라 한 번 더
        if (afterCanvas != null) afterCanvas.enabled = false;
        if (staticImg != null) staticImg.enabled = false;
        if (whiteImg != null) whiteImg.enabled = false;
        if (view != null && !inPlace)   // 전기실 모드면 관리실 시야 구역은 안 건드림
        {
            view.currentZone = cur.stayZone >= 0 ? Mathf.Clamp(cur.stayZone, 0, view.zoneAngles.Length - 1) : NearestZone(player.eulerAngles.y);
            view.SuppressEdgeUntilRelease();   // 마우스가 가장자리에 있어도 바로 옆 구역으로 안 넘어가게
        }
        if (overlay != null) overlay.EndExternal();
        Debug.Log($"점프스케어 끝 — {cur.ghostId} (시야 구역 {(view != null ? view.currentZone : -1)}, 가장 긴 프레임 {worstFrame:F2}초{(worstFrame > 0.1f ? " ← 렉 있었음" : "")})");
        cur = null;
        phase = Phase.Idle;
        inPlace = false;
        popUp = false;
        if (queued != null) { var q = queued; var qh = queuedHome; queued = null; queuedHome = null; Play(q, qh); }
    }

    int NearestZone(float yaw)
    {
        int best = view.currentZone;
        float bestD = float.MaxValue;
        for (int i = 0; i < view.zoneAngles.Length; i++)
        {
            float dd = Mathf.Abs(Mathf.DeltaAngle(yaw, view.zoneAngles[i]));
            if (dd < bestD) { bestD = dd; best = i; }
        }
        return best;
    }

    // 잔상 화면 (전체화면 사진, 색 반전 셰이더) — 다른 덮개(시작 밝아짐·6시·게임오버 200)보다 아래, 게임 화면·환기 흐려짐(100)보다 위
    void BuildAfterUI()
    {
        if (afterCanvas != null) return;
        afterCanvas = MenuUI.CreateCanvas("JumpscareAfterimage (자동)", 150);
        afterCanvas.transform.SetParent(transform, false);
        afterImg = NewRaw(afterCanvas.transform, "Snapshot");
        var sh = Resources.Load<Shader>("Effects/JumpscareFlash");
        if (sh != null && sh.isSupported) { flashMat = new Material(sh) { name = "JumpscareFlash (자동)" }; afterImg.material = flashMat; }
        else Debug.LogWarning("점프스케어: Resources/Effects/JumpscareFlash 셰이더를 못 씀 — 색 반전 없이 그대로");

        // 즉사 끝: 스태틱(영상 또는 코드 스태틱 — 화면 가득) + 그 위 하얀 화면(빠르게 빠짐)
        staticImg = NewRaw(afterCanvas.transform, "Static");
        staticTex = new Texture2D(StaticW, StaticH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "JumpscareStatic (자동)" };
        staticBuf = new Color32[StaticW * StaticH];
        staticImg.texture = staticTex;
        staticImg.enabled = false;
        whiteImg = NewRaw(afterCanvas.transform, "White");   // 텍스처 없는 RawImage = 그냥 하얀 면
        whiteImg.enabled = false;
        afterCanvas.enabled = false;
    }

    static RawImage NewRaw(Transform parent, string n)
    {
        var go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        MenuUI.Fill(go);
        var r = go.AddComponent<RawImage>();
        r.raycastTarget = false;
        return r;
    }
}
