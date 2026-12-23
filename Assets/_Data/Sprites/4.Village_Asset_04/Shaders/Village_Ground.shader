// Nền làng: trộn vài chất liệu nhỏ lặp lại (cỏ, đất, gạch, luống, ruộng) theo hai mặt nạ độ phân giải thấp.
// Vì ranh giới tính bằng khoảng cách nên phóng to vẫn sắc nét, mà chỉ tốn vài trăm KB thay cho ảnh nền hàng chục MB.
Shader "Village/Ground"
{
    Properties
    {
        [NoScaleOffset] _Mats ("Chat lieu (Texture2DArray)", 2DArray) = "" {}
        [NoScaleOffset] _MaskA ("Mat na A: dat, gach, luong, bo ruong", 2D) = "black" {}
        [NoScaleOffset] _MaskB ("Mat na B: loai ruong, sac do, vet xe, nuoc", 2D) = "black" {}
        _MapRect ("Khung ban do (x, y, rong, cao)", Vector) = (0,0,1,1)
        _Bright ("Do sang", Range(.6,1.4)) = 1
        _Sat ("Do tuoi mau", Range(.5,1.5)) = 1
        _Macro ("Loang sang toi tren co", Range(0,1)) = .5
        _EdgeTint ("Doi mau bong mep duong (0 = nhu cu)", Vector) = (0,0,0,0)
        _TrackTint ("Doi mau vet xe (0 = nhu cu)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D_ARRAY(_Mats); SAMPLER(sampler_Mats);
            TEXTURE2D(_MaskA); SAMPLER(sampler_MaskA);
            TEXTURE2D(_MaskB); SAMPLER(sampler_MaskB);
            CBUFFER_START(UnityPerMaterial)
            float4 _MapRect, _EdgeTint, _TrackTint; float _Bright, _Sat, _Macro;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 p : SV_POSITION; float2 w : TEXCOORD0; };
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.p.xyz); o.w = w.xy; o.p = TransformWorldToHClip(w); return o; }

            half3 S(float idx, float2 uv, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_Mats, sampler_Mats, uv, idx, dx, dy).rgb; }
            half Lum(half3 c) { return dot(c, half3(.3, .59, .11)); }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.w, dx = ddx(p), dy = ddy(p);
                float2 m = (p - _MapRect.xy) / _MapRect.zw;
                half4 a = SAMPLE_TEXTURE2D(_MaskA, sampler_MaskA, m), b = SAMPLE_TEXTURE2D(_MaskB, sampler_MaskB, m);
                float dirt = (a.r - .5) * 4, brick = (a.g - .5) * 4, soil = (a.b - .5) * 4, dyke = a.a * 2, water = b.a * 4 - 1;
                float tone = b.g * 2 - 1, aa = max(length(dx), .012);

                // cỏ: hai lớp lệch hướng để không lộ ô lặp
                half3 g1 = S(0, p * .105, dx * .105, dy * .105);
                float2 q = float2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8) * .083 + .37;
                float2 qx = float2(dx.x * .8 - dx.y * .6, dx.x * .6 + dx.y * .8) * .083, qy = float2(dy.x * .8 - dy.y * .6, dy.x * .6 + dy.y * .8) * .083;
                half3 g2 = S(0, q, qx, qy);
                half3 grass = lerp(g1, g2, smoothstep(-.15, .15, sin(p.x * .11 + sin(p.y * .07) * 2) + tone));
                half gl = Lum(grass);
                grass *= 1 + half3(.34, .16, .05) * tone * _Macro;
                half3 c = grass;

                // ruộng, luống, gạch: mỗi điểm chỉ lấy thêm một mẫu
                float type = round(b.r * 3);
                bool isSoil = soil < .4, isBrick = !isSoil && brick < 1.2;
                float idx = isSoil ? 3 : isBrick ? 2 : 4 + type;
                float k = isSoil ? .17 : isBrick ? .156 : .15;
                half3 e = S(idx, p * k, dx * k, dy * k); half el = Lum(e);

                if (!isSoil && !isBrick)
                {
                    float f = dyke + (gl - .35) * .5;
                    half cov = smoothstep(.62 - aa, .62 + aa, f);
                    half edge = smoothstep(.62, 1.35, f);
                    half3 pad = e * lerp(.70, 1.04, edge) * (1 + .22 * tone);
                    c = lerp(c * (1 - .22 * smoothstep(.25, .62, f)), pad, cov);
                }

                // đường đất: mép lượn theo bụi cỏ, có bóng đổ nhẹ của cỏ xuống đất
                half3 d1 = S(1, p * .125, dx * .125, dy * .125);
                float dd = dirt + (gl - .38) * .55;
                half3 soilc = d1 * (1 + .10 * tone) * lerp(.80 + _EdgeTint.rgb, half3(1, 1, 1), smoothstep(.0, .65, -dd)) * lerp(half3(1, 1, 1), .93 + _TrackTint.rgb, b.b);
                c *= 1 + .10 * smoothstep(1.0, .1, dd) * step(0, dd);
                c = lerp(c, soilc, smoothstep(aa, -aa, dd));

                if (isSoil)
                {
                    float s = soil + (gl - .38) * .35;
                    c *= lerp(.78, 1, smoothstep(.0, .35, s));
                    c = lerp(c, e * lerp(.82, 1.05, smoothstep(.0, .5, -s)), smoothstep(aa, -aa, s));
                }
                else if (isBrick)
                {
                    // đất cát và cỏ phủ từ khe gạch ra: khe tối bị phủ trước
                    float s = brick + (.5 - el) * 1.3;
                    c = lerp(c, e * (1 + .12 * tone), smoothstep(.28, -.10, s) * .97);
                }

                c = lerp(Lum(c).xxx, c, _Sat) * _Bright;
                return half4(c, smoothstep(-.22, -.02, water));
            }
            ENDHLSL
        }
    }
}
