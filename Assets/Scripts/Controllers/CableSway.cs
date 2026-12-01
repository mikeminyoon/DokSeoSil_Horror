using UnityEngine;

// 천장에 매달린 전선 흔들기 (아이들 모션, 12-01 유저 — 구현노트 §15.36)
//   모델 원점 = 매달린 점(천장)이라, 그 점을 중심으로 살짝 기울였다 돌아오면 흔들려 보임
//   Pendulum(시계추): 한 점에 매달린 것 — 앞뒤·좌우로   → Office_Wire_Loop / _Dangle / _DanglePair
//   Swing(양끝 고정): 두 점에 걸려 늘어진 것 — 두 고정점을 잇는 선(모델의 X축)을 축으로 앞뒤로만 → Office_Wire_Sag / _SagBundle
//   ⚠️ 흔들리는 전선은 Static 체크하면 안 됨 (Static = 안 움직이는 물체로 묶여서 안 흔들림)
// 순수 연출 — 게임 로직 없음. 시간은 Time.time이라 6시 화면처럼 게임이 멈추면 같이 멈춤.
public class CableSway : MonoBehaviour
{
    public enum Mode { Pendulum, Swing }

    [Header("흔들림")]
    public Mode mode = Mode.Pendulum;
    [Tooltip("최대 기울기(도)")]
    public float amplitude = 2.5f;
    [Tooltip("한 번 왕복하는 시간(초) — 길수록 느릿느릿")]
    public float period = 3.5f;
    [Range(0f, 1f), Tooltip("불규칙함 — 0 = 일정한 시계추, 1 = 바람에 날리듯 들쭉날쭉")]
    public float irregularity = 0.5f;

    private Quaternion baseRot;
    private float seedA, seedB;

    void Start()
    {
        baseRot = transform.localRotation;
        seedA = Random.value * 100f;   // 전선마다 박자가 달라서 다 같이 똑같이 흔들리지 않음
        seedB = Random.value * 100f;
    }

    void Update()
    {
        float t = Time.time;
        float w = 2f * Mathf.PI / Mathf.Max(0.1f, period);
        float x = Wave(t, w, seedA);
        float z = mode == Mode.Pendulum ? Wave(t * 0.83f, w, seedB) * 0.7f : 0f;   // 시계추는 옆으로도 조금
        transform.localRotation = baseRot * Quaternion.Euler(x * amplitude, 0f, z * amplitude);
    }

    // -1~1 근처 값: 사인(일정한 흔들림)과 펄린 노이즈(불규칙)를 섞음
    float Wave(float t, float w, float seed)
    {
        float sine = Mathf.Sin(t * w + seed);
        float noise = (Mathf.PerlinNoise(t / Mathf.Max(0.1f, period) * 0.8f, seed) * 2f - 1f) * 1.4f;
        return Mathf.Lerp(sine, noise, irregularity);
    }
}
