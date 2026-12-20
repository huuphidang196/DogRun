// Nước chảy theo dòng. Lưới nước được dựng men theo tim kênh / bờ sông nên uv.x chính là quãng đường dọc dòng chảy:
// chỉ cần cuộn uv.x là gợn nước đi đúng hướng ở mọi khúc cong.
// uv.y: ngang dòng. uv2.x: hệ số tốc độ của từng nhánh. màu đỉnh .a: độ mờ ở chỗ giao nhau.
Shader "Village/Water"
{
    Properties
    {
        [NoScaleOffset] _Wave ("Van nuoc (R gon, G loang)", 2D) = "black" {}
        [NoScaleOffset] _MaskB ("Mat na B (kenh A: cach bo)", 2D) = "white" {}
        _MapRect ("Khung ban do", Vector) = (0,0,1,1)
        _Shallow ("Mau nuoc nong", Color) = (.45,.93,.90,1)
        _Deep ("Mau nuoc sau", Color) = (.16,.70,.88,1)
        _Light ("Mau gon sang", Color) = (1,1,1,1)
        _Speed ("Toc do dong chay", Range(0,4)) = 1
        _Ripple ("Do ro cua gon", Range(0,1)) = .5
        _Foam ("Bot ven bo", Range(0,1)) = .6
        _Glint ("Anh lap lanh", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Wave); SAMPLER(sampler_Wave);
            TEXTURE2D(_MaskB); SAMPLER(sampler_MaskB);
            CBUFFER_START(UnityPerMaterial)
            float4 _MapRect; half4 _Shallow, _Deep, _Light; float _Speed, _Ripple, _Foam, _Glint;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; float k : TEXCOORD1; half a : COLOR; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w);
                o.uv = float4(i.uv, (w.xy - _MapRect.xy) / _MapRect.zw); o.k = i.k.x; o.a = i.c.a; return o;
            }
            half2 W(float2 uv) { return SAMPLE_TEXTURE2D(_Wave, sampler_Wave, uv).rg; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed * i.k; float2 u = i.uv.xy;
                float bank = 1 - SAMPLE_TEXTURE2D(_MaskB, sampler_MaskB, i.uv.zw).a * 4;          // > 0: cách bờ bao xa (tối đa 1)
                // uốn nhẹ đường gợn cho mềm
                half2 n = W(float2(u.x * .045 - t * .030, u.y * .06 + _Time.y * .006));
                float2 s = (n - .5) * .10;
                half r1 = W(float2(u.x * .040 - t * .050, u.y * .125) + s).r;
                half r2 = W(float2(u.x * .058 - t * .041, u.y * .17 + .41) - s).r;
                half calm = smoothstep(.34, .68, W(float2(u.x * .018 - t * .012, u.y * .032 + .2)).g);      // mảng lặng xen mảng gợn
                half3 c = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(.1, 1.0, bank) * (.72 + .28 * n.g));
                half ripple = r1 * .65 + r2 * .45;
                c += _Light.rgb * smoothstep(.30, .95, ripple) * _Ripple * (.16 + .44 * calm);
                c *= 1 - .10 * smoothstep(.45, .15, n.g);
                // bọt ven bờ trôi cùng dòng
                half f = W(float2(u.x * .16 - t * .16, u.y * .16)).g;
                half foam = smoothstep(.16, .05, abs(bank - .42 + (f - .5) * .5)) * smoothstep(.35, .6, n.r + f * .5);
                c = lerp(c, half3(1, 1, 1), foam * _Foam);
                c *= lerp(.80, 1, smoothstep(.05, .38, bank));                                      // bóng của bờ đá
                half gl = smoothstep(.62, .80, r1 * r2 * 1.4) * (.5 + .5 * sin(_Time.y * 2.2 + u.x * 1.7 + u.y * 2.3));
                c += gl * _Glint * calm;
                return half4(c, i.a);
            }
            ENDHLSL
        }
    }
}
