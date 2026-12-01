// 점프스케어 잔상 (12-01 유저 — 구현노트 §15.39) — JumpscareDirector가 Resources에서 불러 씀
//   원작 FNAF3 팬텀처럼: 덮친 순간 화면을 색 반전(네거티브)으로 보여줬다가 투명해지며 사라짐 (투명도 = RawImage 색 알파)
//   _Invert 0 = 그대로 → 1 = 색 반전 — 눈에 보이는 밝기 기준(감마)으로 뒤집음 (리니어로 뒤집으면 전부 허옇게 날아감)
//   _Flash 0 = 그대로 → 1 = 완전히 하얗게 (과다 노출 — 지금은 안 씀, 남겨둠)
// UI(RawImage)용 — Screen Space Overlay 캔버스에서 씀
Shader "Hidden/DokSeoSil/JumpscareFlash"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Flash ("Flash", Range(0, 1)) = 0
        _Invert ("Invert", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Flash;
            float _Invert;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c = LinearToGammaSpace(c);                           // 보이는 밝기로
            #endif
                c = lerp(c, 1 - c, _Invert);                         // 색 반전
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c = GammaToLinearSpace(c);
            #endif
                c = saturate(c * (1 + _Flash * 6) + _Flash * _Flash); // 과다 노출 → 흰색
                return float4(c, 1) * i.color;                       // RawImage 색(투명도)
            }
            ENDCG
        }
    }
}
