// Dải cỏ viền mép đường. Lưới có độ mờ giảm dần ra ngoài nên ngọn cỏ bị pha với màu đất, trông xám.
// _Solid kéo ngọn cỏ đặc lại (1 = giữ nguyên độ mờ của lưới); hình lá vẫn do kênh alpha của ảnh quyết định.
Shader "Village/Edge Strip"
{
    Properties
    {
        [MainTexture] _MainTex ("Dai co", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Solid ("Do dac cua ngon co", Range(1,6)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _Solid;
            CBUFFER_END
            struct A { float3 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p); o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
                c.rgb *= i.c.rgb; c.a *= saturate(i.c.a * _Solid); return c;
            }
            ENDHLSL
        }
    }
}
