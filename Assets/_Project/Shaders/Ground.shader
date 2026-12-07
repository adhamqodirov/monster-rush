// Endless meadow: colours are picked by world-space noise (two grass tones, flower speckles, dirt paths), so a single quad
// that follows the hero never shows a seam or an obvious repeat.
Shader "MonsterRush/Ground"
{
    Properties
    {
        _Noise ("Tiling noise (R macro, G detail, B paths)", 2D) = "gray" {}
        _GrassA ("Grass dark", Color) = (0.18,0.36,0.10,1)
        _GrassB ("Grass light", Color) = (0.42,0.60,0.16,1)
        _GrassC ("Grass warm", Color) = (0.62,0.62,0.18,1)
        _Dirt ("Dirt", Color) = (0.46,0.32,0.18,1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "MonsterRushCommon.hlsl"

            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _GrassA, _GrassB, _GrassC, _Dirt;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 w = i.positionWS.xz;
                float macro = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w * 0.021).r;
                float detail = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w * 0.23).g;
                float blades = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w * float2(0.71, 0.63) + 0.37).g;
                float paths = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w * 0.017 + (detail - 0.5) * 0.012).b;

                float3 grass = lerp(_GrassA.rgb, _GrassB.rgb, smoothstep(0.36, 0.64, macro + (detail - 0.5) * 0.35));
                grass = lerp(grass, _GrassC.rgb, smoothstep(0.62, 0.8, macro) * 0.6);
                grass *= 0.86 + blades * 0.28;

                float dirtMask = smoothstep(0.055, 0.02, abs(paths - 0.5)) * 0.9;
                dirtMask = max(dirtMask, smoothstep(0.3, 0.2, macro + (detail - 0.5) * 0.25));
                float3 albedo = lerp(grass, _Dirt.rgb * (0.85 + detail * 0.3), saturate(dirtMask + (detail - 0.5) * 0.25 * step(0.01, dirtMask)));

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float ndl = saturate(light.direction.y * 0.75 + 0.25);
                float3 color = albedo * (light.color * ndl * light.shadowAttenuation + MR_Ambient(float3(0,1,0)));
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
