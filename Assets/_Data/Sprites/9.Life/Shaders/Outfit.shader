// Đổi màu quần áo của Tí ngay trên bộ hình sẵn có: vùng áo đỏ, quần xanh lá, nón lá được nhận ra theo sắc màu
// rồi thay màu, giữ nguyên độ sáng tối nên nếp vải và viền vẫn như cũ. Da, tóc, khăn rằn, dép không đổi.
// Dùng được cho SpriteRenderer trong làng và Image trong cửa hàng (có cắt khung cuộn).
Shader "DogRun/Outfit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Hinh", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ShirtColor ("Ao (alpha 0 = giu nguyen)", Color) = (0.85,0.14,0.16,1)
        _ShortsColor ("Quan (alpha 0 = giu nguyen)", Color) = (0.3,0.5,0.16,1)
        _HatColor ("Non (alpha 0 = giu nguyen)", Color) = (0.95,0.8,0.5,0)
        _Dots ("Hoa van", Range(0,1)) = 0
        _DotColor ("Mau hoa van", Color) = (1,0.85,0.2,1)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" "RenderPipeline"="UniversalPipeline" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };

            sampler2D _MainTex; float4 _MainTex_TexelSize; fixed4 _Color, _ShirtColor, _ShortsColor, _HatColor, _DotColor; half _Dots; float4 _ClipRect;

            v2f vert (appdata v) { v2f o; o.world = v.vertex; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }

            // Dự án chạy không gian màu Linear: đổi về Gamma rồi mới dò sắc, tô xong thì đổi lại
            #ifdef UNITY_COLORSPACE_GAMMA
            half3 toGamma (half3 c) { return c; } half3 toLinear (half3 c) { return c; }
            #else
            half3 toGamma (half3 c) { return LinearToGammaSpace(c); } half3 toLinear (half3 c) { return GammaToLinearSpace(c); }
            #endif

            half3 toHsv (half3 c)
            {
                half4 K = half4(0, -1.0/3.0, 2.0/3.0, -1); half4 p = lerp(half4(c.bg, K.wz), half4(c.gb, K.xy), step(c.b, c.g)); half4 q = lerp(half4(p.xyw, c.r), half4(c.r, p.yzx), step(p.x, c.r));
                half d = q.x - min(q.w, q.y); return half3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-4)), d / (q.x + 1e-4), q.x);
            }

            // Vùng màu: sắc nằm quanh hue (0..1), đủ đậm và đủ sáng. Mép mềm để không răng cưa
            half zone (half3 hsv, half hue, half width, half minSat, half minVal)
            {
                half d = abs(hsv.x - hue); d = min(d, 1 - d);
                return saturate((width - d) * 40) * saturate((hsv.y - minSat) * 12) * saturate((hsv.z - minVal) * 12);
            }

            half3 paint (half3 c, half v, half4 to, half refValue) { half k = v / refValue; return lerp(to.rgb * k, saturate(to.rgb + (k - 1) * 0.55), step(1, k)); }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv); half4 c = half4(toGamma(tex.rgb), tex.a); half3 hsv = toHsv(c.rgb);
                half shirt = zone(hsv, 0.985, 0.045, 0.62, 0.30) * _ShirtColor.a, shorts = zone(hsv, 0.19, 0.055, 0.38, 0.12) * _ShortsColor.a, hat = zone(hsv, 0.112, 0.034, 0.24, 0.50) * _HatColor.a;
                half2 cell = frac(i.uv * _MainTex_TexelSize.zw / 15.0) - 0.5; half dots = _Dots * saturate((0.17 - length(cell)) * 22);
                half4 to = half4(toGamma(_ShirtColor.rgb), 1), under = half4(toGamma(_ShortsColor.rgb), 1), top = half4(toGamma(_HatColor.rgb), 1); to.rgb = lerp(to.rgb, toGamma(_DotColor.rgb), dots);
                c.rgb = lerp(c.rgb, paint(c.rgb, hsv.z, to, 0.86), shirt); c.rgb = lerp(c.rgb, paint(c.rgb, hsv.z, under, 0.46), shorts); c.rgb = lerp(c.rgb, paint(c.rgb, hsv.z, top, 0.97), hat); c.rgb = toLinear(c.rgb);
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
