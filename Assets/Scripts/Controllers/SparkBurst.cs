using UnityEngine;
using UnityEngine.Rendering;

// 스파크 파티클 (12-01 유저 — 구현노트 §15.37) — 빈 오브젝트에 붙이기만 하면 됨 (파티클 시스템은 코드가 만듦)
//   튀는 불꽃: 빠르게 퍼지며 떨어지는 짧은 선(속도만큼 늘어남), 바닥에 닿으면 튕김
//   빛 무리: 터지는 순간 빛 한 번
//   Burst() = 한 번 지지직 — 전기실(BreakerRoom)이 스파크 조명이 번쩍일 때 부름 (조명마다 자동으로 붙음)
//   autoLoop = 혼자 가끔 지지직 (관리실 덜렁이는 전선 끝 등). flashLight 칸에 조명을 넣으면 같이 번쩍
//   방향 = 이 오브젝트의 파란 화살표(앞, +Z) 쪽 원뿔 — 천장에서 튀면 아래를 보게 돌려 두기
//   ⭐ 색·크기·속도 같은 값은 튈 때마다 다시 적용 → 플레이 중에 Inspector에서 바꿔도 바로 반영
//      (12-01 유저: "주황으로 해도 푸르게 튐" — 예전엔 시작할 때 한 번만 설정해서 플레이 중 변경이 안 먹었음)
// 순수 연출 (게임 로직 없음). 재질 = Resources/Effects/Spark_Additive (없으면 코드가 만듦), 동그란 빛 그림도 코드가 만듦
public class SparkBurst : MonoBehaviour
{
    [Header("불꽃")]
    public int countMin = 14;
    public int countMax = 30;
    public float speedMin = 1.2f;
    public float speedMax = 4.5f;
    public float lifeMin = 0.25f;
    public float lifeMax = 0.75f;
    public float sizeMin = 0.012f;
    public float sizeMax = 0.028f;
    [Range(0f, 90f)] public float spreadAngle = 55f;   // 퍼지는 각도 (원뿔)
    public float gravity = 0.9f;                        // 떨어지는 정도
    [Tooltip("막 튀었을 때 색 — 불꽃이 작고 금방 사라져서 이 색이 제일 많이 보임")]
    public Color hotColor = new Color(1f, 0.82f, 0.42f);   // 노란 주황
    [Tooltip("식으면서 바뀌는 색")]
    public Color coolColor = new Color(1f, 0.38f, 0.05f);  // 진한 주황
    public bool bounceOnFloor = true;                   // 바닥(충돌체)에 튕김

    [Header("빛 무리 (터지는 순간)")]
    public bool glow = true;
    public float glowSize = 0.35f;
    public Color glowColor = new Color(1f, 0.7f, 0.3f, 0.85f);

    [Header("혼자 반복 (전기실 조명용은 끔 — BreakerRoom이 부름)")]
    public bool autoLoop = false;
    public float loopGapMin = 3f;
    public float loopGapMax = 9f;
    [Range(0f, 1f)] public float doubleChance = 0.35f;  // 바로 한 번 더 지지직
    public Light flashLight;                            // 넣으면 터질 때 같이 번쩍 (평소엔 꺼둠)
    public float flashTime = 0.08f;

    [Header("재질 (비우면 Resources/Effects/Spark_Additive → 없으면 코드가 만듦)")]
    public Material sparkMaterial;

    private ParticleSystem sparksPS, glowPS;
    private float loopTimer, flashLeft;
    private bool pendingDouble;
    private static Texture2D dotTex;

    void Awake()
    {
        Build();
        if (flashLight != null) flashLight.enabled = false;
        loopTimer = Random.Range(loopGapMin, loopGapMax);
    }

    // 한 번 지지직 (버튼·이벤트에서도 부를 수 있게 매개변수 없는 판)
    public void Burst() { Burst(1f); }

    // strength: 1 = 보통, 0.5 = 작게 (연달아 두 번째 등)
    public void Burst(float strength)
    {
        Build();
        ApplySettings();   // Inspector에서 바꾼 값 반영 (플레이 중에도)
        int n = Mathf.Max(1, Mathf.RoundToInt(Random.Range(countMin, countMax + 1) * Mathf.Clamp(strength, 0.1f, 3f)));
        sparksPS.Emit(n);
        if (glow && glowPS != null) glowPS.Emit(1);
        if (flashLight != null)
        {
            flashLight.enabled = true;
            flashLeft = flashTime * Random.Range(0.7f, 1.4f);
        }
    }

    void Update()
    {
        if (flashLeft > 0f)
        {
            flashLeft -= Time.deltaTime;
            if (flashLeft <= 0f && flashLight != null) flashLight.enabled = false;
        }
        if (!autoLoop) return;

        loopTimer -= Time.deltaTime;
        if (loopTimer > 0f) return;
        if (pendingDouble)
        {
            Burst(0.5f);
            pendingDouble = false;
            loopTimer = Random.Range(loopGapMin, loopGapMax);
        }
        else
        {
            Burst(1f);
            if (Random.value < doubleChance) { pendingDouble = true; loopTimer = Random.Range(0.08f, 0.2f); }
            else loopTimer = Random.Range(loopGapMin, loopGapMax);
        }
    }

    // === 파티클 시스템 만들기 (한 번) ===
    void Build()
    {
        if (sparksPS != null) return;
        var mat = GetMaterial();
        sparksPS = NewSystem("Sparks", mat, 300);
        var r = sparksPS.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;   // 속도만큼 길게 = 불꽃 선
        r.velocityScale = 0.035f;
        r.lengthScale = 1.2f;
        glowPS = NewSystem("Glow", mat, 10);
        glowPS.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
        ApplySettings();
        sparksPS.Play();
        glowPS.Play();
    }

    ParticleSystem NewSystem(string childName, Material mat, int maxParticles)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // 설정 바꾸기 전에 멈춰야 함
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;                   // 계속 "재생 중" 상태로 두고, 내보내기는 Emit으로만
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // 튄 불꽃은 그 자리에서 날아감
        main.maxParticles = maxParticles;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.material = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    // === Inspector 값 → 파티클 (튈 때마다 다시 적용) ===
    void ApplySettings()
    {
        if (sparksPS != null)
        {
            var main = sparksPS.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, Mathf.Max(lifeMin, lifeMax));
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, Mathf.Max(speedMin, speedMax));
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, Mathf.Max(sizeMin, sizeMax));
            main.startColor = new ParticleSystem.MinMaxGradient(hotColor, Color.Lerp(hotColor, coolColor, 0.3f));
            main.gravityModifier = gravity;

            var shape = sparksPS.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = spreadAngle;
            shape.radius = 0.015f;

            // 수명 동안 색: 시작색은 그대로(흰색 곱) → 식은 색 → 사라짐
            //   ⚠️ 시작색에 곱해지므로 첫 키를 흰색으로 둬야 hotColor가 그대로 보임
            var col = sparksPS.colorOverLifetime;
            col.enabled = true;
            Color coolTint = new Color(coolColor.r / Mathf.Max(0.05f, hotColor.r),
                                       coolColor.g / Mathf.Max(0.05f, hotColor.g),
                                       coolColor.b / Mathf.Max(0.05f, hotColor.b));
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(coolTint, 0.6f), new GradientColorKey(coolTint * 0.7f, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var sol = sparksPS.sizeOverLifetime;   // 점점 작아짐
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var c = sparksPS.collision;
            c.enabled = bounceOnFloor;
            if (bounceOnFloor)
            {
                c.type = ParticleSystemCollisionType.World;
                c.mode = ParticleSystemCollisionMode.Collision3D;
                c.quality = ParticleSystemCollisionQuality.Low;
                c.dampen = 0.5f;
                c.bounce = 0.35f;
                c.lifetimeLoss = 0.25f;
                c.radiusScale = 0.5f;
            }
        }
        if (glowPS != null)
        {
            var main = glowPS.main;
            main.startLifetime = 0.07f;
            main.startSpeed = 0f;
            main.startSize = glowSize;
            main.startColor = glowColor;
            var shape = glowPS.shape;
            shape.enabled = false;
            var col = glowPS.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
        }
    }

    // 더하기(Additive) 반투명 재질 — 어두운 데서 빛나 보이게. 설정은 코드가 강제로 맞춤
    Material GetMaterial()
    {
        Material src = sparkMaterial != null ? sparkMaterial : Resources.Load<Material>("Effects/Spark_Additive");
        Material m;
        if (src != null) m = new Material(src);
        else
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            m = new Material(sh);
        }
        m.SetFloat("_Surface", 1f);                          // 반투명
        m.SetFloat("_Blend", 2f);                            // 더하기
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_ColorMode", 0f);                        // 파티클 색 = 곱하기 (Inspector 색이 그대로)
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", DotTexture());
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", DotTexture());
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        return m;
    }

    // 가운데가 밝고 가장자리로 갈수록 사라지는 동그란 빛 (색·투명도 둘 다 — 더하기 섞기에서 네모 테두리가 안 보이게)
    static Texture2D DotTexture()
    {
        if (dotTex != null) return dotTex;
        const int S = 64;
        dotTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SparkDot (자동)" };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float v = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                v = v * v;
                byte b = (byte)(v * 255f);
                px[y * S + x] = new Color32(b, b, b, b);
            }
        dotTex.SetPixels32(px);
        dotTex.Apply();
        return dotTex;
    }
}
