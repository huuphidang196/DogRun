// Bóng mây trôi nhẹ trên cả làng: một tấm phủ nhân màu, chỉ làm tối chỗ có mây.
Shader "Village/Cloud Shadow"
{
    Properties
    {
        [NoScaleOffset] _Wave ("Van (kenh G)", 2D) = "black" {}
        _Shade ("Mau bong", Color) = (.88,.94,.98,1)
        _Scale ("Co dam may", Range(.002,.05)) = .011
        _Wind ("Huong troi", Vector) = (.006,.0025,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend DstColor Zero
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Wave); SAMPLER(sampler_Wave);
            CBUFFER_START(UnityPerMaterial)
            half4 _Shade; float _Scale; float4 _Wind;
            CBUFFER_END
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; };
            V vert(float4 v : POSITION)
            {
                V o; float3 w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(w);
                o.uv = float4(w.xy * _Scale - _Time.y * _Wind.xy, w.yx * _Scale * 1.7 + _Time.y * _Wind.yx * .6); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half n = SAMPLE_TEXTURE2D(_Wave, sampler_Wave, i.uv.xy).g * .65 + SAMPLE_TEXTURE2D(_Wave, sampler_Wave, i.uv.zw).g * .35;
                return half4(lerp(half3(1,1,1), _Shade.rgb, smoothstep(.52, .70, n)), 1);
            }
            ENDHLSL
        }
    }
}
