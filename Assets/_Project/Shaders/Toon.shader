// Stylized lit shader for heroes, monsters and props: wrapped sun light with soft shadows, hemisphere ambient, rim light and fog.
// Per-instance tint / emission flash / dissolve work both for instanced crowds and for MaterialPropertyBlock on single renderers.
Shader "MonsterRush/Toon"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0
        _Rim ("Rim strength", Range(0,1)) = 0.25
        _Wind ("Wind sway", Range(0,1)) = 0
        _Occluder ("Fade when covering the hero", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [HideInInspector] _InstTint ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _InstFlash ("Flash (rgb) / dissolve (a)", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "MonsterRushCommon.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _Cutoff, _Rim, _Wind, _Occluder, _Cull;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(PerInstance)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstTint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstFlash)
        UNITY_INSTANCING_BUFFER_END(PerInstance)

        float3 Sway(float3 positionWS, float height)
        {
            float phase = _Time.y * 1.7 + positionWS.x * 0.6 + positionWS.z * 0.4;
            positionWS.xz += float2(sin(phase), cos(phase * 0.8)) * _Wind * 0.06 * saturate(height);
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
                float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                if (_Wind > 0) ws = Sway(ws, ws.y);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstTint);
                float4 flash = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstFlash);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                if (_Cutoff > 0) clip(tex.a - _Cutoff);
                if (_Occluder > 0) MR_ClipOccluder(i.positionWS, i.positionCS.xy);

                float edge = 0;
                if (flash.a > 0)
                {
                    float n = MR_Noise3(i.positionWS * 7.0);
                    clip(n - flash.a);
                    edge = step(n - flash.a, 0.08);
                }

                float3 albedo = tex.rgb * tint.rgb;
                float3 normal = normalize(i.normalWS) * (IS_FRONT_VFACE(face, 1.0, -1.0));
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float wrap = saturate((dot(normal, light.direction) + 0.35) / 1.35);
                float shade = smoothstep(0.05, 0.75, wrap) * light.shadowAttenuation;
                float3 view = normalize(_WorldSpaceCameraPos - i.positionWS);
                float rim = pow(1.0 - saturate(dot(normal, view)), 3.0) * _Rim;
                float3 color = albedo * (light.color * shade + MR_Ambient(normal)) + rim * light.color * (0.35 + albedo);
                color += flash.rgb + edge * float3(4.0, 1.8, 0.4);
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                if (_Wind > 0) ws = Sway(ws, ws.y);
                float3 normal = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(ws, normal, _LightDirection));
                #if UNITY_REVERSED_Z
                    o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Cutoff > 0) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
