using UnityEngine;

// 점프스케어용 귀신 (12-01 유저 — 구현노트 §15.39) — 게임 속 귀신과 별개인 "점프스케어 전용 복사본"에 붙임
//   구조: [이 스크립트가 붙은 빈 오브젝트] → 자식 = 모델(애니메이터 + 점프스케어 애니메이션이 기본 상태) (+ 조명 등)
//   평소엔 자식이 안 보임(그리기만 끔 — 오브젝트는 켜 둠, 12-08 렉 줄이기) → 점프스케어 때만 보임
//   ⭐ 자리·방향 = 씬에 놓은 그대로 (유저가 직접 맞춘 포즈 — 코드가 몸을 돌리지 않음. 필요하면 Face Camera)
//   흐름(JumpscareDirector): ① 귀신은 처음부터 그 자리에 서 있음(애니 첫 프레임에 멈춤) + 카메라가 그 얼굴로 다 돌아감
//                            ② 잠깐 멈칫 ③ 애니 시작 + 얼굴이 "카메라 ↔ 얼굴" 줄을 따라 일직선으로 날아옴(카메라는 고정, 떨림만)
//                            ④ 그 순간 화면이 잔상으로 남았다 사라짐 → 덮친 쪽 시야 구역에 머묾
//   애니메이션 = 모델의 Animator 기본 상태 하나 (12-01 유저가 HyunwooJumpscare 만듦)
//     ⭐ 애니메이션 시간은 감독(JumpscareDirector)이 직접 몬다 → 날아오는 이동과 딱 맞고, Loop Time·렉과 무관
//     애니가 몸을 올리거나 움직여도 OK — 마지막 자세의 얼굴이 정확히 카메라 앞에 오도록 코드가 날아오는 끝 자리를 계산
//     카메라 쪽으로 다가오는 것까지 애니로 만들었으면 Code Lunge 끄기
public class JumpscareActor : MonoBehaviour
{
    [Header("누구 (귀신 스크립트가 이 이름으로 찾음)")]
    public string ghostId = "Hyunwoo";

    public enum Style { Lunge, PopUp }
    [Header("방식 (12-04)")]
    [Tooltip("Lunge = 날아오기 (현우·준영 — 고개 휙 → 날아와 덮침)\n" +
             "PopUp = 프레디 1식 갑툭튀 (윤석 — 화면이 확 내려진 뒤 정해진 시점에서, 씬에 놓은 자리에 툭 나타나 애니메이션)")]
    public Style style = Style.Lunge;

    [Header("갑툭튀 (Style = PopUp일 때만)")]
    [Tooltip("갑툭튀 때 카메라 자리·방향 (빈 오브젝트 — 이 정해진 각도로 봄)\n비우면 전기실은 방 자리(Room View) 정면, 관리실은 의자 자리")]
    public Transform popView;
    [Tooltip("갑툭튀 시점 = 의자에서 정면 구역(창문 쪽)을 보는 시점 — Pop View를 따로 안 만들어도 됨 (12-11 연호 관리실 안)\n" +
             "켜면 Pop View는 무시. 어느 구역을 보고 있었든 정면으로 확 돌아온 뒤 애니메이션")]
    public bool popToFrontZone = false;
    [Tooltip("정면 구역 번호 (ViewController 구역 — 1 = 가운데/창문)")]
    public int frontZone = 1;
    [Tooltip("화면이 확 내려지는 시간(초) — 보던 데서 Pop View로")]
    public float dropTime = 0.12f;
    [Tooltip("내려진 뒤 나타나기까지(초) — 적막 한 박자")]
    public float popDelay = 0.15f;
    [Tooltip("갑툭튀(발작)가 이어지는 시간(초) — 0 = 애니메이션 한 번\n" +
             "애니보다 길게 주면 애니가 제 속도로 반복됨 (늘려서 느려지지 않음 — 발작이 굼떠지지 않게)")]
    public float popHoldTime = 0f;

    // 갑툭튀가 이어지는 시간 (Pop Hold Time 또는 애니 한 번)
    public float PopDuration => popHoldTime > 0.01f ? popHoldTime : LungeDuration;

    [Header("모델 (비우면 애니메이터가 있는 자식)")]
    public Transform model;

    [Header("점프스케어 자리 (비우면 씬에 놓은 자리 그대로)")]
    public Transform anchor;                // 넣으면 모델 발이 이 점으로 옮겨감
    [Tooltip("카메라가 바라볼 곳 = 귀신 얼굴. 비우면 모델의 Head 뼈를 자동으로 찾음. ⚠️ 카메라 근처 점을 넣으면 무시함")]
    public Transform lookTarget;
    public float lookHeight = 1.4f;         // Head 뼈도 없을 때 — 모델 발에서 이만큼 위

    [Header("나를 보는 방향")]
    [Tooltip("끔 = 씬에 놓은 방향 그대로 (권장) / 켬 = 몸을 수평으로만 돌려 카메라를 보게")]
    public bool faceCamera = false;

    [Header("① 고개 돌리기")]
    public bool turnCamera = true;
    public float turnTime = 0.3f;
    [Tooltip("카메라가 아래로 최대 몇 도까지 볼지 — 현우가 낮게 웅크려 있어도 화면이 바닥을 안 보게 (수평 기준, 0 = 수평)\n" +
             "현우는 화면 아래쪽에서 시작해서 솟아오르며 날아와 마지막엔 화면 가운데에 얼굴")]
    public float maxLookDown = 10f;
    [Tooltip("카메라가 위로 최대 몇 도까지 볼지")]
    public float maxLookUp = 30f;

    [Header("② 멈칫 (눈 마주침)")]
    public float holdBeforeLunge = 0.15f;

    [Header("③ 날아옴")]
    public bool codeLunge = true;           // 코드가 얼굴을 카메라 쪽 일직선으로 날아오게 함
    [Tooltip("켜면 날아오는 시간 = 애니메이션 길이(아래 구간을 정했으면 그 구간 길이)\n끄면 Lunge Time — 애니는 그 시간에 맞춰 빠르게/느리게 끝까지 재생")]
    public bool matchClipLength = true;
    public float lungeTime = 0.6f;          // 애니메이션이 없거나 Match Clip Length를 끄면 이 값

    [Header("③-2 점프로 덮치기 (12-04 — 준영: 솟았다가 떨어지며 덮침)")]
    [Tooltip("날아오는 길에 위로 솟는 높이 (m) — 0 = 일직선 (현우)\n솟았다가 떨어지면서 끝엔 얼굴이 정확히 카메라 앞")]
    public float jumpHeight = 0f;
    [Range(0.1f, 0.9f), Tooltip("가장 높이 뜨는 순간 (날아오는 시간 중 0~1) — 0.4 = 앞쪽에서 솟고, 떨어지면서 덮침")]
    public float jumpPeak = 0.4f;
    [Range(1f, 3f), Tooltip("앞으로 다가오는 속도 느낌 — 1 = 고르게 / 2 = 처음엔 천천히, 끝에 확 (기본, 현우)\n점프면 1~1.5가 자연스러움")]
    public float lungeEase = 2f;

    [Header("③-1 받아 온 애니메이션 (믹사모 등) — 12-04")]
    [Tooltip("켬 = 애니 속 앞으로 가는 이동(엉덩이 뼈 수평 이동)을 빼고 제자리에서 자세만 — 날아오기는 코드가 일직선으로 (현우와 같은 느낌)\n" +
             "끔 = 애니 이동 그대로 + 남은 거리만 코드가 채움 (마지막 얼굴 위치는 어느 쪽이든 카메라 앞)")]
    public bool removeAnimMove = false;
    [Tooltip("애니에서 쓸 구간 시작(초) — 0 = 처음부터")]
    public float animStart = 0f;
    [Tooltip("애니에서 쓸 구간 끝(초) — 0 = 끝까지. 덮친 뒤 동작이 더 있거나 길면 덮치는 순간까지만")]
    public float animEnd = 0f;
    public float endDistance = 0.45f;       // 마지막에 얼굴과 카메라 사이 거리(m)
    [Tooltip("마지막에 얼굴 높이 (m) — 0 = 화면 정가운데 / - = 아래로 / + = 위로\n" +
             "얼굴 기준점 = Look Target(비우면 Head 뼈 — 뼈 뿌리가 목 위쪽이라 눈은 그보다 위에 보임)")]
    public float endHeightOffset = 0f;
    public float shakeAmount = 0.025f;      // 화면 떨림
    [Tooltip("날아오는 동안 카메라 시야각(FOV)을 이 각도까지 좁혀 확 당김 (평소 83°) — 0 = 안 함\n" +
             "덮친 순간 화면을 캡처한 뒤 바로 원래대로 (반전 잔상이 가려줌)")]
    public float zoomFov = 45f;
    [Range(1f, 6f), Tooltip("당기는 느낌 — 1 = 처음부터 고르게 / 클수록 끝에 확 (3 = 마지막에 몰아서)")]
    public float zoomSharpness = 3f;

    [Header("④ 잔상 = 원작 FNAF3 팬텀처럼 (12-01 유저가 원작 화면 7장 — 덮친 화면이 색 반전 → 멈춤 → 투명해지며 사라짐)")]
    [Range(0f, 1f), Tooltip("색 반전 정도 — 1 = 원작처럼 완전히 네거티브 / 0 = 반전 없이 그대로")]
    public float invertAmount = 1f;
    public float afterHold = 0.3f;          // 반전된 화면이 그대로 멈춰 있는 시간 (유저: 원작 약 0.3초)
    public float afterFade = 1.0f;          // 투명해지며 원래 화면이 비쳐 보이다 사라지는 시간 (유저: 원작 약 1초)
    [Tooltip("덮친 순간(반전되는 순간) = 화면 전환 (현승 armed → STRIKE1, 연호 빼꼼·관리실 안 → 시야 상실). 연쇄 갑툭튀용")]
    public bool fireTransition = true;

    [Header("끝난 뒤 시야 구역 (-1 = 덮친 쪽 자동)")]
    public int stayZone = -1;

    [Header("즉사 (12-05 유저 — 원작처럼: 애니 끝나자마자 하얗게 → 아주 빠르게 빠지며 → 그 뒤로 스태틱 영상 → GAME OVER)")]
    public bool lethal = false;
    [Tooltip("즉사: 하얀 화면이 빠지는 시간(초) — 아주 빠르게")]
    public float whiteFade = 0.18f;
    [Tooltip("즉사: 스태틱 영상 (mp4 등을 Unity에 넣고 여기에) — 한 번 재생하고 끝나면 GAME OVER\n비우면 코드로 만든 TV 스태틱")]
    public UnityEngine.Video.VideoClip staticVideo;
    [Tooltip("즉사: 코드 스태틱이 나오는 시간(초) — Static Video가 비어 있을 때만. 영상이 있으면 영상이 끝날 때까지")]
    public float lethalStatic = 0.9f;

    [Header("검은 배경 (12-09 방전 연호 — 프레디 1식)")]
    [Tooltip("점프스케어 동안 배경을 완전 검게 — 이 귀신만 그림 (관리실·벽·조명 다 안 보임). 방전 연호는 코드가 항상 켬")]
    public bool blackBackground = false;
    [Tooltip("검은 배경일 때 이 귀신을 잠깐 옮겨 둘 렌더 레이어 번호 (아무도 안 쓰는 레이어 — 31)")]
    public int soloLayer = 31;
    private (GameObject go, int layer)[] savedLayers;

    const float TooCloseToCamera = 0.6f;    // Look Target이 카메라에서 이보다 가까우면 얼굴이 아니라고 보고 무시

    private Vector3 homePos;
    private Quaternion homeRot;
    private Transform head;
    private Animator anim;
    private AnimationClip clip;
    private int stateHash;
    private GameObject[] parts;
    private bool warnedLook = false;

    // 숨기기 = 끄지 않고 안 보이게만 (12-08 — 렉 줄이기)
    //   예전엔 자식(모델·뼈)을 SetActive로 껐다 켜서, 켤 때마다 애니메이터가 뼈를 다시 묶고(Rebind) 큰 스캔 메시를 다시 준비하느라
    //   점프스케어 시작마다 0.33초 넘게 멈칫했음(로그 "가장 긴 프레임 0.33초"). 퍼펫 달리기 시작할 때도 같은 렉.
    //   → 자식은 늘 켜 두고, 렌더러는 그리기만 끄고(forceRenderingOff), 조명·충돌체·소리·파티클만 켜고 끔
    private Renderer[] rends;
    private Light[] lights;
    private bool[] lightOn;                 // 씬에서 원래 켜져 있던 조명만 다시 켬
    private Collider[] cols;
    private bool[] colOn;
    private AudioSource[] audios;           // Play On Awake 소리 = 나타날 때 재생 (예전 켜질 때처럼)
    private ParticleSystem[] particles;     // Play On Awake 파티클 = 나타날 때 재생
    private int defaultStateHash;           // 애니메이터 기본 상태(점프스케어 애니) — Rebind 대신 이걸로 처음으로 되돌림
    private Transform hips;                 // 엉덩이 뼈 (Remove Anim Move용)
    private Vector3 hipsStart;              // 첫 프레임 엉덩이 자리 (모델 기준)

    Transform Body => model != null ? model : transform;

    void Awake()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
        parts = new GameObject[transform.childCount];
        for (int i = 0; i < parts.Length; i++) parts[i] = transform.GetChild(i).gameObject;
        CollectHideables();
        anim = model != null ? model.GetComponentInChildren<Animator>(true) : GetComponentInChildren<Animator>(true);
        if (model == null && anim != null) model = anim.transform;
        if (anim != null && anim.runtimeAnimatorController != null && anim.runtimeAnimatorController.animationClips.Length > 0)
            clip = anim.runtimeAnimatorController.animationClips[0];
        head = FindHead(model != null ? model : transform);
        if (head == null) Debug.LogWarning($"JumpscareActor({ghostId}): Head 뼈를 못 찾음 — Look Target에 얼굴 위치를 넣어줘");
        hips = FindBone(model != null ? model : transform, "hips");
        if (removeAnimMove && hips == null) Debug.LogWarning($"JumpscareActor({ghostId}): Hips 뼈를 못 찾음 — Remove Anim Move가 안 됨");
        WarnRootCurves();
        Hide();
    }

    // 애니메이터 기본 상태 기억 (게임 시작 때 한 번 — 밤 시작 화면이 밝아지는 동안이라 렉이 있어도 안 보임)
    void Start()
    {
        RememberDefaultState();
    }

    void RememberDefaultState()
    {
        if (defaultStateHash != 0 || anim == null || !anim.isActiveAndEnabled) return;
        anim.Rebind();
        anim.Update(0f);
        defaultStateHash = anim.GetCurrentAnimatorStateInfo(0).fullPathHash;
    }

    // 자식들 중 숨길 때 끌 것 모으기 (씬에 원래 켜져 있던 상태 기억)
    void CollectHideables()
    {
        var rl = new System.Collections.Generic.List<Renderer>();
        var ll = new System.Collections.Generic.List<Light>();
        var cl = new System.Collections.Generic.List<Collider>();
        var al = new System.Collections.Generic.List<AudioSource>();
        var pl = new System.Collections.Generic.List<ParticleSystem>();
        foreach (var p in parts)
        {
            if (p == null) continue;
            rl.AddRange(p.GetComponentsInChildren<Renderer>(true));
            ll.AddRange(p.GetComponentsInChildren<Light>(true));
            cl.AddRange(p.GetComponentsInChildren<Collider>(true));
            al.AddRange(p.GetComponentsInChildren<AudioSource>(true));
            pl.AddRange(p.GetComponentsInChildren<ParticleSystem>(true));
        }
        rends = rl.ToArray();
        lights = ll.ToArray();
        lightOn = new bool[lights.Length];
        for (int i = 0; i < lights.Length; i++) lightOn[i] = lights[i].enabled;
        cols = cl.ToArray();
        colOn = new bool[cols.Length];
        for (int i = 0; i < cols.Length; i++) colOn[i] = cols[i].enabled;
        audios = al.ToArray();
        particles = pl.ToArray();
    }

    // 보이기/숨기기 — 오브젝트는 안 끔 (렉 없음)
    void SetShown(bool on)
    {
        if (rends != null) foreach (var r in rends) if (r != null) r.forceRenderingOff = !on;
        if (lights != null) for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].enabled = on && lightOn[i];
        if (cols != null) for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = on && colOn[i];
        if (audios != null)
            foreach (var a in audios)
            {
                if (a == null) continue;
                if (!on) a.Stop();
                else if (a.playOnAwake) a.Play();
            }
        if (particles != null)
            foreach (var ps in particles)
            {
                if (ps == null) continue;
                if (!on) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else if (ps.main.playOnAwake) ps.Play(true);
            }
    }

    // 애니가 이 오브젝트(모델 루트) 자체의 위치·회전을 움직이면 코드가 옮기는 자리(달리기·날아오기)가 매 프레임 덮어써짐
    //   (12-08 현승 퍼펫: 덮치기 애니에 루트 위치 키가 있어서 복도에서 안 뛰고 경비실 안에서 제자리 달리기 + 높이 오프셋이 안 먹음)
    //   Animation 창 녹화 중에 모델 자체를 옮기면 이 키가 생김 → 뼈(Hips)를 옮겨야 함. 편집기에서만 확인
    void WarnRootCurves()
    {
#if UNITY_EDITOR
        if (anim == null || anim.runtimeAnimatorController == null) return;
        if (anim.transform != transform) return;   // 애니메이터가 자식 모델에 있으면(현우) 코드는 부모를 옮김 → 상관없음
        if (style == Style.PopUp) return;          // 갑툭튀(윤석)는 코드가 안 옮김 → 상관없음
        string rootPath = UnityEditor.AnimationUtility.CalculateTransformPath(anim.transform, anim.transform);
        foreach (var c in anim.runtimeAnimatorController.animationClips)
        {
            if (c == null) continue;
            foreach (var bnd in UnityEditor.AnimationUtility.GetCurveBindings(c))
            {
                if (bnd.path != rootPath || bnd.type != typeof(Transform)) continue;
                if (!bnd.propertyName.StartsWith("m_LocalPosition") && !bnd.propertyName.StartsWith("m_LocalRotation") && !bnd.propertyName.StartsWith("localEulerAngles")) continue;
                Debug.LogWarning($"JumpscareActor({ghostId}): 애니 '{c.name}'이 모델 자체({anim.name})의 위치·회전을 움직임 — 코드가 옮기는 자리(날아오기·달리기)가 덮어써짐. " +
                                 $"Animation 창에서 맨 위 '{anim.name} : Position/Rotation' 줄을 지우고, 높이 등은 Hips 뼈로 움직일 것");
                break;
            }
        }
#endif
    }

    static Transform FindBone(Transform root, string endsWith)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.ToLowerInvariant().EndsWith(endsWith)) return t;
        return null;
    }

    static Transform FindHead(Transform root)
    {
        Transform best = null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (n.EndsWith("head")) return t;                  // mixamorig:Head 등
            if (best == null && n.Contains("head") && !n.Contains("end") && !n.Contains("top")) best = t;
        }
        return best;
    }

    // 카메라가 바라볼 점 = 얼굴 (지금 위치 기준). 카메라 근처 점은 얼굴이 아니라 무시
    public Vector3 FacePoint(Vector3 cameraPos)
    {
        if (lookTarget != null)
        {
            if (Vector3.Distance(lookTarget.position, cameraPos) > TooCloseToCamera) return lookTarget.position;
            if (!warnedLook)
            {
                warnedLook = true;
                Debug.LogWarning($"JumpscareActor({ghostId}): Look Target '{lookTarget.name}'이 카메라 바로 옆이라 무시함 — 얼굴(Head 뼈)을 봄. Look Target 칸은 비우거나 귀신 얼굴을 넣어줘");
            }
        }
        if (head != null) return head.position;
        return Body.position + Vector3.up * lookHeight;
    }

    // 자리 잡기 — 씬에 놓은 자리·방향 그대로 (+ Anchor로 옮기기 / Face Camera로 수평 돌리기)
    public void PlaceAt(Vector3 cameraPos)
    {
        transform.SetPositionAndRotation(homePos, homeRot);
        if (anchor != null) transform.position += anchor.position - Body.position;
        if (faceCamera)
        {
            Vector3 want = cameraPos - FacePoint(cameraPos); want.y = 0f;
            Vector3 fwd = Body.forward; fwd.y = 0f;
            if (want.sqrMagnitude > 1e-6f && fwd.sqrMagnitude > 1e-6f)
                transform.RotateAround(Body.position, Vector3.up, Vector3.SignedAngle(fwd, want, Vector3.up));
        }
    }

    // 애니에서 쓸 구간 (초) — Anim Start ~ Anim End (0 = 끝까지)
    float SegStart => clip != null ? Mathf.Clamp(animStart, 0f, clip.length) : 0f;
    float SegEnd => clip != null ? (animEnd > 0.0001f ? Mathf.Clamp(animEnd, SegStart, clip.length) : clip.length) : 0f;
    float SegLength => SegEnd - SegStart;

    // 점프 높이 (날아오는 진행 k = 0~1) — 처음·끝 0, jumpPeak에서 jumpHeight (양쪽 다 꼭대기에서 부드럽게)
    public float JumpOffset(float k)
    {
        if (jumpHeight <= 0f) return 0f;
        float p = Mathf.Clamp(jumpPeak, 0.05f, 0.95f);
        float u = k < p ? (p - k) / p : (k - p) / (1f - p);
        return jumpHeight * (1f - u * u);
    }

    // 날아오는 시간 (애니메이션 구간 길이에 맞추거나 Lunge Time)
    public float LungeDuration => (matchClipLength && clip != null && SegLength > 0.01f) ? SegLength : lungeTime;

    // ① 보이기 — 애니메이션 첫 프레임에 멈춘 채 서 있음
    public void ShowFrozen()
    {
        SetShown(true);
        if (anim != null && anim.isActiveAndEnabled)
        {
            RememberDefaultState();      // (보통은 Start에서 이미 함)
            anim.speed = 0f;             // 시간은 감독이 SetAnimTime으로 직접 몲
            anim.Play(defaultStateHash, 0, 0f);   // 기본 상태(점프스케어 애니) 처음으로 — 달리기 뒤여도 확실히 (Rebind는 렉이라 안 씀)
            anim.Update(0f);
            stateHash = anim.GetCurrentAnimatorStateInfo(0).fullPathHash;
            var info = anim.GetCurrentAnimatorClipInfo(0);
            if (info.Length > 0 && info[0].clip != null) clip = info[0].clip;
            if (clip != null) SampleAnim(0f);                                        // 구간 첫 자세
            if (hips != null) hipsStart = Body.InverseTransformPoint(hips.position);   // 그때 엉덩이 자리 (모델 기준)
        }
    }

    // 날아오는 동안의 시각(0 ~ 날아오는 시간) → 그 순간 애니메이션 자세
    //   애니 구간(Anim Start~End)을 날아오는 시간에 맞춰 처음부터 끝까지 재생 — 끝을 넘으면 마지막 자세 (Loop Time 무관)
    public void SetAnimTime(float time)
    {
        if (anim == null || !anim.isActiveAndEnabled || clip == null) return;
        SampleAnim(time);
        if (removeAnimMove && hips != null)
        {
            // 엉덩이 뼈 수평 이동만 첫 프레임 자리로 되돌림 (높이·자세는 그대로) — 모델 기준이라 모델을 돌려 놔도 됨
            Vector3 p = Body.InverseTransformPoint(hips.position);
            hips.position = Body.TransformPoint(new Vector3(hipsStart.x, p.y, hipsStart.z));
        }
    }

    // 그 시각의 애니메이션 자세로 (이동 빼기 전 원래 자세)
    void SampleAnim(float time)
    {
        float k = Mathf.Clamp01(time / Mathf.Max(0.0001f, LungeDuration));
        SampleClipTime(SegStart + k * SegLength);
    }

    void SampleClipTime(float clipTime)
    {
        float n = Mathf.Clamp(clipTime / Mathf.Max(0.0001f, clip.length), 0f, 0.9999f);
        anim.Play(stateHash, 0, n);
        anim.Update(0f);
    }

    // 갑툭튀(발작) 동안 — Pop Hold Time이 있으면 애니를 제 속도로 반복, 없으면 한 번 (SetAnimTime과 같음)
    public void SetPopTime(float time)
    {
        if (popHoldTime <= 0.01f) { SetAnimTime(time); return; }
        SetLoopTime(time);
    }

    // 애니를 제 속도로 계속 반복 (즉사 노이즈가 덮는 동안 발작이 끊기지 않게)
    public void SetLoopTime(float time)
    {
        if (anim == null || !anim.isActiveAndEnabled || clip == null) return;
        SampleClipTime(SegStart + Mathf.Repeat(time, Mathf.Max(0.0001f, SegLength)));
        if (removeAnimMove && hips != null)
        {
            Vector3 p = Body.InverseTransformPoint(hips.position);
            hips.position = Body.TransformPoint(new Vector3(hipsStart.x, p.y, hipsStart.z));
        }
    }

    // 덮치기 전에 미리 보여주기 (12-08 현승 퍼펫 — 창문 앞을 달려온 뒤 덮침)
    //   자식을 켜고 애니메이터를 그 상태(예: Run)로 제 속도 재생. 자리 옮기기는 부르는 쪽이 함.
    //   다 달리면 감독의 Play가 원래 자리(씬에 놓은 자리)·기본 상태(점프스케어 애니) 첫 프레임으로 다시 맞춤
    //   상태가 없으면 다시 숨기고 false (부르는 쪽은 달리기 없이 바로 덮침)
    public bool BeginPreRun(string state)
    {
        if (anim == null || string.IsNullOrEmpty(state)) return false;
        int hash = Animator.StringToHash(state);
        RememberDefaultState();
        if (!anim.isActiveAndEnabled || !anim.HasState(0, hash))
        {
            Debug.LogWarning($"JumpscareActor({ghostId}): 애니메이터에 '{state}' 상태가 없음 — 달리기 없이 바로 덮침 (컨트롤러에 상태를 추가하고 이름을 똑같이)");
            return false;
        }
        SetShown(true);
        anim.speed = 1f;
        anim.Play(hash, 0, 0f);
        return true;
    }

    // 지금 애니가 몇 프레임째인지 (로그용 — 달리기 끝 프레임을 점프스케어 첫 자세와 이어 맞출 때, 12-08 유저)
    //   프레임 = Animation 창 기준 (그 애니의 Sample Rate)
    public string CurrentAnimFrameText()
    {
        if (anim == null || !anim.isActiveAndEnabled) return "(애니메이터 없음)";
        var info = anim.GetCurrentAnimatorClipInfo(0);
        if (info.Length == 0 || info[0].clip == null) return "(재생 중인 애니 없음)";
        var c = info[0].clip;
        var st = anim.GetCurrentAnimatorStateInfo(0);
        float t = Mathf.Repeat(st.normalizedTime, 1f) * c.length;
        int total = Mathf.RoundToInt(c.length * c.frameRate);
        return $"{c.name} {t * c.frameRate:F1}프레임 / {total} ({t:F3}초, {c.frameRate:F0}fps, {Mathf.FloorToInt(st.normalizedTime)}바퀴 돈 뒤)";
    }

    // 덮칠 때 쓰는 애니 이름 (로그용)
    public string ClipName => clip != null ? clip.name : "(애니 없음)";

    // 검은 배경용: 이 귀신(자식 전부)을 soloLayer로 잠깐 옮김 / 원래대로 (카메라가 그 레이어만 그리게)
    public void SetSoloLayer(bool on)
    {
        if (on)
        {
            if (savedLayers != null) return;
            var ts = GetComponentsInChildren<Transform>(true);
            savedLayers = new (GameObject, int)[ts.Length];
            for (int i = 0; i < ts.Length; i++) { savedLayers[i] = (ts[i].gameObject, ts[i].gameObject.layer); ts[i].gameObject.layer = soloLayer; }
        }
        else if (savedLayers != null)
        {
            foreach (var (go, layer) in savedLayers) if (go != null) go.layer = layer;
            savedLayers = null;
        }
    }

    // 씬에 놓은 자리·방향 (덮치기 시작하는 곳)
    public Vector3 HomePosition => homePos;
    public Quaternion HomeRotation => homeRot;

    public void Hide()
    {
        SetShown(false);
        transform.SetPositionAndRotation(homePos, homeRot);
    }

    // 테스트: 메뉴를 누른 직후엔 편집기 화면이 다시 그려지며 한 프레임이 길어질 수 있음 → 렉 확인은 2초 뒤 재생으로 (12-08)
    [ContextMenu("테스트: 2초 뒤 점프스케어 재생 (렉 확인용)")]
    void TestPlayDelayed()
    {
        if (!Application.isPlaying) { Debug.Log("플레이 중에 눌러야 함"); return; }
        Debug.Log($"{ghostId}: 2초 뒤 점프스케어 (그 사이 게임 화면을 클릭해 두기)");
        Invoke(nameof(TestPlay), 2f);
    }

    // 테스트: 플레이 중 컴포넌트 ⋮ 메뉴에서
    [ContextMenu("테스트: 점프스케어 재생")]
    void TestPlay()
    {
        if (!Application.isPlaying) { Debug.Log("플레이 중에 눌러야 함"); return; }
        // 전기실 귀신(윤석)이면 전기실 즉사로 (관리실 기준으로 돌리면 카메라가 관리실로 끌려가고, 즉사라 화면이 안 풀림)
        var br = FindAnyObjectByType<BreakerRoom>();
        if (br != null && br.jumpscareActor == this) { br.TestKill(); return; }
        // 즉사(Lethal)면 진짜 죽을 때처럼 GAME OVER도 냄 — 안 그러면 스태틱 영상 뒤에 GAME OVER 화면으로 안 넘어감 (12-11 연호 테스트)
        if (lethal && GameManager.Instance != null) GameManager.Instance.GameOver($"테스트 — {ghostId}");
        JumpscareDirector.GetOrCreate().Play(this);
    }
}
