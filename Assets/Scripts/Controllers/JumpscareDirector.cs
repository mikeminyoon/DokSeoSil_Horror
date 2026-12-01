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
//   즉사(lethal)면 잔상이 안 사라지고 멈춘 채 → GAME OVER 흐름(NightFlow)
//   이미 재생 중일 때 또 오면: 버리지 않고 지금 것이 끝난 뒤 이어서 (즉사가 우선) — 연쇄 갑툭튀
public class JumpscareDirector : MonoBehaviour
{
    public static JumpscareDirector Instance { get; private set; }

    public static JumpscareDirector GetOrCreate()
    {
        if (Instance != null) return Instance;
        return new GameObject("JumpscareDirector (자동)").AddComponent<JumpscareDirector>();
    }

    public bool IsPlaying => phase != Phase.Idle;

    enum Phase { Idle, Turn, Hold, Lunge, Impact, AfterHold, AfterFade, Frozen }
    private Phase phase = Phase.Idle;
    private float t = 0f;
    private JumpscareActor cur, queued;   // queued = 지금 것 끝나고 이어서 할 것 (연쇄)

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
        if (snap != null) { snap.Release(); Destroy(snap); }
        if (flashMat != null) Destroy(flashMat);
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
        if (a == null) return false;
        FindRefs();
        if (cam == null || player == null) return false;
        if (phase != Phase.Idle)
        {
            // 연쇄: 지금 것이 끝난 뒤 이어서 (하나만 기억 — 즉사가 비즉사보다 우선, 같은 귀신이 또 온 건 무시)
            if (a != cur && (queued == null || (a.lethal && !queued.lethal)))
            {
                queued = a;
                Debug.Log($"점프스케어 대기 — {a.ghostId} ({cur.ghostId} 끝나면 이어서)");
            }
            return true;
        }

        cur = a;
        worstFrame = 0f;
        if (overlay != null) overlay.BeginExternal();   // 조작 잠금 + 재생 중
        GetCamHome();
        camFromPos = cam.transform.localPosition;       // 패널·CCTV 앞에 나가 있었으면 여기서부터 집으로
        camFromRot = cam.transform.localRotation;
        baseFov = cam.fieldOfView;

        Vector3 approxCam = player.position + player.rotation * camHomePos;
        a.ShowFrozen();                       // 처음부터 그 자리에 보임 (애니 첫 프레임에 멈춤)
        a.PlaceAt(approxCam);                 // 씬에 놓은 자리·방향 그대로
        Vector3 headStart = a.FacePoint(approxCam);
        turnFrom = player.rotation;
        turnTo = BodyRotToLookAt(headStart, a);
        Vector3 camPos = player.position + turnTo * camHomePos;   // 다 돌았을 때 카메라 자리
        Vector3 camFwd = turnTo * camHomeRot * Vector3.forward;   // 다 돌았을 때 카메라가 보는 방향 (화면 가운데)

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

        Debug.Log($"★ 점프스케어 — {a.ghostId}{(a.lethal ? " (즉사)" : "")}");
        if (!a.turnCamera) SetCamLocal(1f);   // 안 돌리더라도 카메라는 의자 자리로
        phase = a.turnCamera ? Phase.Turn : Phase.Hold;
        t = 0f;
        return true;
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
        if (phase == Phase.Idle || cur == null) return;
        worstFrame = Mathf.Max(worstFrame, Time.deltaTime);
        float dt = Mathf.Min(Time.deltaTime, MaxStep);   // 렉 프레임이 와도 연출은 건너뛰지 않음
        t += dt;

        switch (phase)
        {
            case Phase.Turn:
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, cur.turnTime));
                    k = k * k * (3f - 2f * k);
                    player.rotation = Quaternion.Slerp(turnFrom, turnTo, k);
                    SetCamLocal(k);   // 패널·CCTV 앞에 나가 있던 카메라도 같이 돌아옴
                    if (t >= cur.turnTime) { player.rotation = turnTo; SetCamLocal(1f); phase = Phase.Hold; t = 0f; }
                }
                break;

            case Phase.Hold:
                if (t >= cur.holdBeforeLunge) StartLunge();
                break;

            case Phase.Lunge:
                {
                    float k = Mathf.Clamp01(t / lungeDur);
                    float e = k * k;                                   // 점점 빨라지며 확
                    if (cur.codeLunge) cur.transform.position = Vector3.Lerp(lungeFrom, lungeTo, e);
                    cur.SetAnimTime(t);                                // 애니메이션도 같은 시계로
                    // 시야각 확 당김 (끝에 몰아서)
                    if (cur.zoomFov > 0.1f) cam.fieldOfView = Mathf.Lerp(baseFov, cur.zoomFov, Mathf.Pow(k, cur.zoomSharpness));
                    // 카메라는 고정 — 떨림만
                    cam.transform.localPosition = camHomePos + Random.insideUnitSphere * cur.shakeAmount * (0.3f + 0.7f * k);
                    // 끝 자세(얼굴이 정확히 끝 자리)를 한 프레임 그려 놓고 다음 프레임에 캡처
                    //   (12-01 유저: "얼굴이 가끔 너무 위" — 예전엔 끝나기 직전 프레임을 캡처해서, 프레임 타이밍에 따라
                    //    덜 날아온(점점 빨라지는 끝이라 6~13% 모자란) 자세가 찍혔고, 시야각을 당겨 놓아서 그 차이가 크게 보였음)
                    if (k >= 1f) { phase = Phase.Impact; t = 0f; }
                }
                break;

            case Phase.Impact:
                BeginAfterimage();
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

            case Phase.Frozen:
                ShowAfter(1f);   // 즉사 — 멈춘 채 (GAME OVER 흐름이 이어받음)
                break;
        }
    }

    // ③ 덮친 순간 화면을 복사해서 덮어둠 → 귀신은 치움 (원작 팬텀 잔상)
    void BeginAfterimage()
    {
        cam.transform.localPosition = camHomePos;
        cam.transform.localRotation = camHomeRot;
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
        phase = cur.lethal ? Phase.Frozen : Phase.AfterHold;
        t = 0f;
        ShowAfter(1f);
        if (!cur.lethal) FireTransition();   // 반전되는 순간 = 하드컷 = 화면 전환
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
            flashMat.SetFloat("_Invert", cur != null ? cur.invertAmount : 1f);
            flashMat.SetFloat("_Flash", 0f);
        }
        afterImg.color = new Color(1f, 1f, 1f, alpha);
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
        if (cam != null && baseFov > 1f) cam.fieldOfView = baseFov;   // 혹시 몰라 한 번 더
        if (afterCanvas != null) afterCanvas.enabled = false;
        if (view != null)
        {
            view.currentZone = cur.stayZone >= 0 ? Mathf.Clamp(cur.stayZone, 0, view.zoneAngles.Length - 1) : NearestZone(player.eulerAngles.y);
            view.SuppressEdgeUntilRelease();   // 마우스가 가장자리에 있어도 바로 옆 구역으로 안 넘어가게
        }
        if (overlay != null) overlay.EndExternal();
        Debug.Log($"점프스케어 끝 — {cur.ghostId} (시야 구역 {(view != null ? view.currentZone : -1)}, 가장 긴 프레임 {worstFrame:F2}초{(worstFrame > 0.1f ? " ← 렉 있었음" : "")})");
        cur = null;
        phase = Phase.Idle;
        if (queued != null) { var q = queued; queued = null; Play(q); }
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
