Shader "EmberIsle/FoliageWind"
{
    Properties
    {
        _BaseMap ("Albedo (RGBA)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _SubsurfaceColor ("Subsurface Glow", Color) = (0.45, 0.62, 0.16, 1)
        _Cutoff ("Alpha Cutoff", Range(0.05, 0.95)) = 0.42
        _WindSpeed ("Wind Speed", Range(0.1, 6.0)) = 2.2
        _WindStrength ("Wind Strength", Range(0.0, 0.5)) = 0.11
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                float fogCoord : TEXCOORD5;
            };

            float3 ApplyWindWS(float3 worldPos, float2 uv)
            {
                float sway = uv.y * uv.y;
                float t = _Time.y * _WindSpeed;
                float w1 = sin(t + worldPos.x * 0.75 + worldPos.z * 0.55);
                float w2 = cos(t * 1.45 - worldPos.x * 0.4 + worldPos.z * 0.85);
                worldPos.x += (w1 * 0.7 + w2 * 0.3) * _WindStrength * sway;
                worldPos.z += (w2 * 0.65 - w1 * 0.35) * _WindStrength * sway;
                return worldPos;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                worldPos = ApplyWindWS(worldPos, input.uv);

                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionWS = worldPos;
                output.positionHCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                output.normalWS = normInputs.normalWS;
                output.tangentWS = normInputs.tangentWS;
                output.bitangentWS = normInputs.bitangentWS;
                output.fogCoord = ComputeFogFactor(output.positionHCS.z);
                return output;
            }

            half4 frag(Varyings input, half facing : VFACE) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(tex.a - _Cutoff);

                half3 tsNormal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv));
                float3x3 tbn = float3x3(normalize(input.tangentWS), normalize(input.bitangentWS), normalize(input.normalWS));
                float3 normalWS = normalize(mul(tsNormal, tbn)) * (facing < 0 ? -1.0 : 1.0);

                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndotl = saturate(dot(normalWS, mainLight.direction) * 0.65h + 0.35h);
                half backLit = pow(saturate(dot(viewDir, -mainLight.direction)), 2.4h) * 0.55h;
                half3 mainContrib = (tex.rgb * ndotl + _SubsurfaceColor.rgb * backLit) * mainLight.color * mainLight.shadowAttenuation;

                half3 addContrib = half3(0.0h, 0.0h, 0.0h);
                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; ++i)
                {
                    Light l = GetAdditionalLight(i, input.positionWS);
                    half addN = saturate(dot(normalWS, l.direction) * 0.7h + 0.3h);
                    addContrib += tex.rgb * l.color * (addN * l.distanceAttenuation * l.shadowAttenuation);
                }
                #endif

                half3 ambient = SampleSH(normalWS) * tex.rgb * 0.75h;
                half3 color = ambient + mainContrib + addContrib;
                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float sway = input.uv.y * input.uv.y;
                float t = _Time.y * _WindSpeed;
                worldPos.x += sin(t + worldPos.x * 0.75 + worldPos.z * 0.55) * _WindStrength * sway;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float sway = input.uv.y * input.uv.y;
                float t = _Time.y * _WindSpeed;
                worldPos.x += sin(t + worldPos.x * 0.75 + worldPos.z * 0.55) * _WindStrength * sway;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
