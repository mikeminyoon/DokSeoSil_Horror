using UnityEngine;

// 점프스케어용 귀신 (12-01 유저 — 구현노트 §15.39) — 게임 속 귀신과 별개인 "점프스케어 전용 복사본"에 붙임
//   구조: [이 스크립트가 붙은 빈 오브젝트] → 자식 = 모델(애니메이터 + 점프스케어 애니메이션이 기본 상태) (+ 조명 등)
//   평소엔 자식이 전부 꺼져 있음 → 점프스케어 때만 켜짐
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
    [Tooltip("켜면 날아오는 시간 = 애니메이션 길이 (애니를 늘리면 같이 늘어남)")]
    public bool matchClipLength = true;
    public float lungeTime = 0.6f;          // 애니메이션이 없거나 Match Clip Length를 끄면 이 값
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

    [Header("즉사 (끝나도 잔상이 안 사라짐 — GAME OVER로)")]
    public bool lethal = false;

    const float TooCloseToCamera = 0.6f;    // Look Target이 카메라에서 이보다 가까우면 얼굴이 아니라고 보고 무시

    private Vector3 homePos;
    private Quaternion homeRot;
    private Transform head;
    private Animator anim;
    private AnimationClip clip;
    private int stateHash;
    private GameObject[] parts;
    private bool warnedLook = false;

    Transform Body => model != null ? model : transform;

    void Awake()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
        parts = new GameObject[transform.childCount];
        for (int i = 0; i < parts.Length; i++) parts[i] = transform.GetChild(i).gameObject;
        anim = model != null ? model.GetComponentInChildren<Animator>(true) : GetComponentInChildren<Animator>(true);
        if (model == null && anim != null) model = anim.transform;
        if (anim != null && anim.runtimeAnimatorController != null && anim.runtimeAnimatorController.animationClips.Length > 0)
            clip = anim.runtimeAnimatorController.animationClips[0];
        head = FindHead(model != null ? model : transform);
        if (head == null) Debug.LogWarning($"JumpscareActor({ghostId}): Head 뼈를 못 찾음 — Look Target에 얼굴 위치를 넣어줘");
        Hide();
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

    // 날아오는 시간 (애니메이션 길이에 맞추거나 Lunge Time)
    public float LungeDuration => (matchClipLength && clip != null && clip.length > 0.01f) ? clip.length : lungeTime;

    // ① 보이기 — 애니메이션 첫 프레임에 멈춘 채 서 있음
    public void ShowFrozen()
    {
        foreach (var p in parts) if (p != null) p.SetActive(true);
        if (anim != null && anim.isActiveAndEnabled)
        {
            anim.Rebind();
            anim.speed = 0f;             // 시간은 감독이 SetAnimTime으로 직접 몲
            anim.Update(0f);
            stateHash = anim.GetCurrentAnimatorStateInfo(0).fullPathHash;
            var info = anim.GetCurrentAnimatorClipInfo(0);
            if (info.Length > 0 && info[0].clip != null) clip = info[0].clip;
        }
    }

    // 애니메이션을 정확히 이 시각의 자세로 (초) — 끝을 넘으면 마지막 자세 (Loop Time 켜져 있어도 처음으로 안 돌아감)
    public void SetAnimTime(float time)
    {
        if (anim == null || !anim.isActiveAndEnabled || clip == null) return;
        float n = Mathf.Clamp(time / Mathf.Max(0.0001f, clip.length), 0f, 0.9999f);
        anim.Play(stateHash, 0, n);
        anim.Update(0f);
    }

    public void Hide()
    {
        if (parts != null) foreach (var p in parts) if (p != null) p.SetActive(false);
        transform.SetPositionAndRotation(homePos, homeRot);
    }

    // 테스트: 플레이 중 컴포넌트 ⋮ 메뉴에서
    [ContextMenu("테스트: 점프스케어 재생")]
    void TestPlay()
    {
        if (!Application.isPlaying) { Debug.Log("플레이 중에 눌러야 함"); return; }
        JumpscareDirector.GetOrCreate().Play(this);
    }
}
