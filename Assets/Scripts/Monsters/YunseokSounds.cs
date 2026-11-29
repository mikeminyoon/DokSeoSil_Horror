using UnityEngine;

// 윤석 임시 소리 (구현노트 §15.28) — 진짜 소리는 나중에(Phase 8) 각 칸에 AudioClip만 넣으면 됨. 비우면 코드가 임시 소리를 만듦.
//   ① 키득: 윤석이 한 칸 다가올 때마다 — 가까울수록 크게 (패널 올린 중에도 들림 = "내려야 하나?" 단서, 기획서 K1)
//   ② 달래기: 스페이스 (원작 본본 음성 자리 — 기획서 K4)
// 언제 울릴지는 BreakerRoom이 정함. 전기실 오브젝트에 자동으로 붙음.
public class YunseokSounds : MonoBehaviour
{
    [Header("진짜 소리 (비우면 임시 소리 자동 생성)")]
    public AudioClip giggleClip;     // 키득
    public AudioClip sootheClip;     // 달래기

    [Header("볼륨")]
    [Range(0f, 1f)] public float giggleNearVolume = 1f;    // 바로 앞일 때
    [Range(0f, 1f)] public float giggleFarVolume = 0.25f;  // 가장 멀 때
    [Range(0f, 1f)] public float sootheVolume = 0.6f;

    private AudioSource source;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;    // 임시: 2D (Phase 8에서 윤석 위치 소리로)
        if (giggleClip == null) giggleClip = CreateGiggleClip();
        if (sootheClip == null) sootheClip = CreateSootheClip();
    }

    // closeness: 0 = 가장 멂 ~ 1 = 바로 앞
    public void PlayGiggle(float closeness)
    {
        if (source == null || giggleClip == null) return;
        float v = Mathf.Lerp(giggleFarVolume, giggleNearVolume, Mathf.Clamp01(closeness));
        source.pitch = Mathf.Lerp(0.95f, 1.1f, Mathf.Clamp01(closeness));   // 가까울수록 살짝 들뜸
        source.PlayOneShot(giggleClip, v);
    }

    public void PlaySoothe()
    {
        if (source == null || sootheClip == null) return;
        source.pitch = 1f;
        source.PlayOneShot(sootheClip, sootheVolume);
    }

    public void StopAll()
    {
        if (source != null) source.Stop();
    }

    // === 임시 소리 만들기 ===
    const int SampleRate = 44100;

    // 키득: "히히히" — 짧은 목소리 같은 소리 네 번, 점점 낮아짐
    AudioClip CreateGiggleClip()
    {
        var rng = new System.Random(51);
        float[] starts = { 0.00f, 0.13f, 0.25f, 0.38f };
        float[] pitch = { 520f, 480f, 455f, 410f };
        float total = 0.65f;
        var data = new float[(int)(SampleRate * total)];
        for (int k = 0; k < starts.Length; k++)
        {
            int s0 = (int)(starts[k] * SampleRate);
            int len = (int)(0.085f * SampleRate);
            float lp = 0f;
            for (int i = 0; i < len && s0 + i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.PI * i / len);                   // 부드럽게 올라갔다 내려감
                float f = pitch[k] * (1f - 0.15f * i / len);                  // 한 번 안에서도 살짝 내려감
                float voice = Mathf.Sin(2f * Mathf.PI * f * t)
                            + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)
                            + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 3f * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.4f * (noise - lp);                                    // 숨 섞인 소리
                data[s0 + i] += (voice * 0.35f + lp * 0.5f) * env * 0.6f;
            }
        }
        return MakeClip("Yunseok_Giggle_임시", data);
    }

    // 달래기: 부드러운 두 음 (원작 본본 음성 자리)
    AudioClip CreateSootheClip()
    {
        float total = 0.7f;
        var data = new float[(int)(SampleRate * total)];
        float[] f = { 523f, 659f };   // 도 → 미
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            int n = t < 0.3f ? 0 : 1;
            float tt = n == 0 ? t : t - 0.3f;
            float env = Mathf.Exp(-tt * 6f) * Mathf.Clamp01(tt * 40f);
            data[i] = Mathf.Sin(2f * Mathf.PI * f[n] * t) * env * 0.35f;
        }
        return MakeClip("Yunseok_Soothe_임시", data);
    }

    AudioClip MakeClip(string clipName, float[] data)
    {
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
        var clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
