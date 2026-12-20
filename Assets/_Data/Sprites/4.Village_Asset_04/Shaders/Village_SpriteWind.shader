// Sprite đung đưa theo gió (cây, bụi, lúa) hoặc phấp phới (cờ). Mọi tính toán nằm ở GPU, không cần script.
// Lưu ý: dùng toạ độ v của ảnh để biết đâu là gốc cây, nên các sprite này KHÔNG gộp atlas.
Shader "Village/Sprite Wind"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _Sway ("Bien do nghieng (unit)", Range(0,1)) = .16
        _Freq ("Nhip gio", Range(0,4)) = 1.1
        _Flag ("Song co (0 = tat)", Range(0,.1)) = 0
        _FlagFrom ("Co bat dau tu (u)", Range(0,1)) = .25
        _Hang ("Day treo dua dua (0 = tat)", Range(0,.05)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _Color; half4 _RendererColor; float _Sway, _Freq, _Flag, _FlagFrom, _Hang;
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p);
                float t = _Time.y * _Freq, g = sin(t + w.x * .16 + w.y * .10) * .7 + sin(t * 2.3 + w.x * .31) * .3;
                w.x += (g + .35) * _Sway * i.uv.y * i.uv.y;
                w.y -= abs(g) * _Sway * .12 * i.uv.y;
                o.p = TransformWorldToHClip(w); o.uv = i.uv; o.c = i.c * _Color * _RendererColor; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float k = saturate((i.uv.x - _FlagFrom) / max(.01, 1 - _FlagFrom)), ph = i.uv.x * 9 - _Time.y * 4.2;
                float2 uv = i.uv; uv.y += sin(ph) * _Flag * k; 
                // dây đèn lồng: hai cọc đứng yên, phần dây ở giữa đưa qua đưa lại
                uv.x += (sin(_Time.y * 1.5 + i.uv.y * 2) * .7 + sin(_Time.y * 2.6 + i.uv.x * 7) * .3) * _Hang * smoothstep(.17, .34, i.uv.x) * smoothstep(.17, .34, 1 - i.uv.x) * (1.4 - i.uv.y);
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                c.rgb *= 1 + cos(ph) * k * _Flag * 5;
                return c * i.c;
            }
            ENDHLSL
        }
    }
}
