using UnityEngine;

// CCTV 카메라 좌우 회전 (12-02 유저 — CAM4·5·8, 원작 FNAF1 카메라처럼) — 구현노트 §15.41
//   씬에 놓은 방향 = 가운데. 왼쪽 끝까지 천천히 돌고 → 멈춤 → 오른쪽 끝까지 돌고 → 멈춤 → 반복
//   끝에서 천천히 출발하고 천천히 도착함(부드럽게). 플레이어가 보든 안 보든 계속 돎.
//   회전은 수평으로만(세계 위쪽 축) — 카메라가 아래를 내려다보고 있어도 화면이 기울지 않음
//   귀신(김욱 포함)은 같이 안 돎 — 그 자리에 그대로 (유저). 각도가 크면 끝에서 화면 밖으로 나갈 수 있음
// CCTV 카메라 오브젝트(CCTV/CAM4 Bathroom 등 — Camera가 붙은 것)에 붙임. Scene 뷰에서 선택하면 노란 선 = 양 끝 방향
public class CctvPan : MonoBehaviour
{
    [Header("범위 (씬에 놓은 방향 기준, 도)")]
    public float leftAngle = 15f;       // 왼쪽으로 몇 도까지
    public float rightAngle = 15f;      // 오른쪽으로 몇 도까지

    [Header("속도·멈춤")]
    [Tooltip("평균 회전 속도 (도/초) — 끝에서 천천히 출발·도착함")]
    public float turnSpeed = 6f;
    [Tooltip("양 끝에서 멈춰 있는 시간 (초)")]
    public float pauseTime = 3f;

    [Header("시작")]
    [Tooltip("켬 = 카메라마다 시작 위치·방향을 랜덤으로 (여러 대가 똑같이 움직이지 않게)\n끔 = 가운데에서 왼쪽으로 출발")]
    public bool randomStart = true;

    [Header("상태 (확인용)")]
    public float currentYaw;            // 지금 각도 (- = 왼쪽, + = 오른쪽)

    private Quaternion baseRot;         // 씬에 놓은 방향 (가운데)
    private float legFrom, legTo, legTime, legDuration;
    private bool goingLeft = true;
    private bool paused = false;
    private float pauseTimer;

    // 가운데 기준으로 지금 돈 만큼 (수평 회전)
    Quaternion PanDelta => Quaternion.AngleAxis(currentYaw, Vector3.up);

    void Awake()
    {
        baseRot = transform.rotation;
    }

    void Start()
    {
        if (randomStart)
        {
            currentYaw = Random.Range(-leftAngle, rightAngle);
            goingLeft = Random.value < 0.5f;
        }
        else
        {
            currentYaw = 0f;
            goingLeft = true;
        }
        StartLeg();
        Apply();
    }

    void Update()
    {
        if (paused)
        {
            // 끝에서 멈춤 → 시간 다 되면 반대쪽으로 출발
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f)
            {
                paused = false;
                goingLeft = !goingLeft;
                StartLeg();
            }
        }
        else
        {
            // 한쪽 끝으로 도는 중 (SmoothStep = 천천히 출발 → 빨라졌다 → 천천히 도착)
            legTime += Time.deltaTime;
            float t = legDuration > 0f ? Mathf.Clamp01(legTime / legDuration) : 1f;
            currentYaw = Mathf.Lerp(legFrom, legTo, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f)
            {
                paused = true;
                pauseTimer = pauseTime;
            }
        }
        Apply();
    }

    // 지금 각도에서 다음 끝까지 한 번 도는 구간 시작 (걸리는 시간 = 남은 각도 ÷ 속도)
    void StartLeg()
    {
        legFrom = currentYaw;
        legTo = goingLeft ? -leftAngle : rightAngle;
        legDuration = Mathf.Abs(legTo - legFrom) / Mathf.Max(0.01f, turnSpeed);
        legTime = 0f;
    }

    void Apply()
    {
        transform.rotation = PanDelta * baseRot;
    }

    // Scene 뷰에서 선택하면 양 끝 방향(노란 선)과 가운데(흰 선)를 보여줌
    void OnDrawGizmosSelected()
    {
        Quaternion b = Application.isPlaying ? baseRot : transform.rotation;
        Vector3 p = transform.position;
        const float len = 8f;
        Gizmos.color = Color.white;
        Gizmos.DrawLine(p, p + b * Vector3.forward * len);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(p, p + Quaternion.AngleAxis(-leftAngle, Vector3.up) * b * Vector3.forward * len);
        Gizmos.DrawLine(p, p + Quaternion.AngleAxis(rightAngle, Vector3.up) * b * Vector3.forward * len);
    }
}
