// Lá cờ bay phất phới: lấy ảnh cờ PHẲNG rồi uốn sóng ngay trên GPU, mép ngoài bay mạnh, mép sát cán đứng yên.
// Ảnh cờ phải chừa lề trong suốt trên/dưới/phải để sóng không bị cắt; _Cloth cho biết phần vải nằm ở đâu trong ảnh.
// Kênh xanh dương của màu SpriteRenderer dùng làm lệch pha, để các lá cờ không bay giống hệt nhau.
Shader "Village/Flag Wave"
{
    Properties
    {
        [MainTexture] _MainTex ("Anh co phang", 2D) = "white" {}
        _Cloth ("Vung vai (u0,v0,u1,v1)", Vector) = (0,0,1,1)
        _Amp ("Do cao song", Range(0,.4)) = .15
        _Waves ("So song tren la co", Range(.3,3)) = 1.15
        _Speed ("Toc do", Range(0,12)) = 6
        _Shade ("Do dam nep vai", Range(0,.8)) = .34
        _Droop ("Do ru xuong", Range(0,.3)) = .07
        _Pull ("Do co ngang", Range(0,.3)) = .10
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
            float4 _Cloth; float _Amp, _Waves, _Speed, _Shade, _Droop, _Pull;
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half2 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p); o.uv = i.uv; o.c = half2(i.c.b, i.c.a); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 size = _Cloth.zw - _Cloth.xy;
                float s = (i.uv.x - _Cloth.x) / size.x, h = (i.uv.y - _Cloth.y) / size.y;      // 0 = sát cán, 1 = mép ngoài
                float seed = i.c.x * 40, t = _Time.y * _Speed + seed, k = saturate(s);
                float gust = .82 + .18 * sin(_Time.y * .9 + seed) + .10 * sin(_Time.y * 2.3 + seed * 1.7);      // gió lúc mạnh lúc nhẹ
                float ph = s * _Waves * 6.2832 - t + h * .55;                                   // sóng hơi chéo theo thân cờ
                float amp = _Amp * gust * k * (1.25 - .25 * k);
                float wave = sin(ph) * .74 + sin(ph * 1.9 + 1.3 - t * .35) * .26;
                // vải gợn lên xuống thì co lại theo bề ngang, mép ngoài đập nhẹ
                float u = s * (1 + _Pull * gust) + k * k * .035 * sin(t * 1.7 + h * 4.5);
                float v = h - (wave * amp - _Droop * k * k) * size.x / size.y;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, _Cloth.xy + float2(u, v) * size);
                float slope = cos(ph) * .74 + cos(ph * 1.9 + 1.3 - t * .35) * .34, l = slope * smoothstep(0, .25, k);
                c.rgb *= 1 + l * _Shade;                                                         // sườn sáng, sườn tối
                c.rgb += saturate(l - .55) * .22;                                                // vệt bóng trên đỉnh nếp
                c.a *= i.c.y; return c;
            }
            ENDHLSL
        }
    }
}
