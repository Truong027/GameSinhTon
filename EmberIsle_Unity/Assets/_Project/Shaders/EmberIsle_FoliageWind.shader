Shader "EmberIsle/FoliageWind"
{
    Properties
    {
        _BaseMap ("Albedo (RGBA)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _TipColor ("Sunlit Tip Tint", Color) = (1.12, 1.08, 0.86, 1)
        _SubsurfaceColor ("Subsurface Glow", Color) = (0.42, 0.64, 0.14, 1)
        _Cutoff ("Alpha Cutoff", Range(0.05, 0.95)) = 0.36
        _WindSpeed ("Wind Speed", Range(0.1, 6.0)) = 2.2
        _WindStrength ("Wind Strength", Range(0.0, 0.5)) = 0.12
        _VariationStrength ("World Color Variation", Range(0.0, 0.4)) = 0.18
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _WorldOriginOffset;

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
                half _VariationStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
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
                float3 phasePos = worldPos + _WorldOriginOffset;
                float sway = uv.y * uv.y;
                float t = _Time.y * _WindSpeed;
                float gust = sin(t * 0.52 + phasePos.x * 0.14 + phasePos.z * 0.11) * 0.5 + 0.5;
                float w1 = sin(t + phasePos.x * 0.72 + phasePos.z * 0.54);
                float w2 = cos(t * 1.48 - phasePos.x * 0.42 + phasePos.z * 0.85);
                float amp = _WindStrength * (0.65 + gust * 0.75) * sway;
                worldPos.x += (w1 * 0.72 + w2 * 0.28) * amp;
                worldPos.z += (w2 * 0.65 - w1 * 0.35) * amp;
                worldPos.y -= abs(w1) * amp * 0.15;
                return worldPos;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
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

                // Subtle world-space botanical variation + root-to-tip warmth & AO (origin-invariant!)
                float3 varPos = input.positionWS + _WorldOriginOffset;
                half patchNoise = (half)(sin(varPos.x * 0.23 + varPos.z * 0.17) * cos(varPos.z * 0.29 - varPos.x * 0.13) * 0.5 + 0.5);
                half3 varTint = lerp(half3(0.86h, 0.94h, 0.82h), _TipColor.rgb, patchNoise * _VariationStrength * 4.0h);
                half rootAO = lerp(0.45h, 1.0h, saturate((half)input.uv.y * 1.45h));
                half3 albedo = tex.rgb * lerp(half3(1, 1, 1), varTint, saturate((half)input.uv.y)) * rootAO;

                half3 tsNormal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv));
                float3x3 tbn = float3x3(normalize(input.tangentWS), normalize(input.bitangentWS), normalize(input.normalWS));
                float3 normalWS = normalize(mul(tsNormal, tbn)) * (facing < 0 ? -1.0 : 1.0);
                normalWS = normalize(lerp(normalWS, float3(0, 1, 0), 0.22));

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ao = 1.0h;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                    ao = aoFactor.directAmbientOcclusion;
                #endif

                half ndotl = saturate(dot(normalWS, mainLight.direction) * 0.62h + 0.38h);
                half backLit = pow(saturate(dot(viewDir, -mainLight.direction)), 2.6h) * 0.62h;
                half3 hVec = normalize(mainLight.direction + viewDir);
                half cuticleSpec = pow(saturate(dot(normalWS, hVec)), 28.0h) * 0.10h;
                half3 mainContrib = (albedo * ndotl + _SubsurfaceColor.rgb * backLit + cuticleSpec) * mainLight.color * (mainLight.shadowAttenuation * ao);

                half3 addContrib = half3(0.0h, 0.0h, 0.0h);
                #ifdef _ADDITIONAL_LIGHTS
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, input.positionWS);
                    half addN = saturate(dot(normalWS, l.direction) * 0.68h + 0.32h);
                    addContrib += albedo * l.color * (addN * l.distanceAttenuation * l.shadowAttenuation);
                LIGHT_LOOP_END
                #endif

                half3 ambient = SampleSH(normalWS) * albedo * (0.78h * ao);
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
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;
            float3 _WorldOriginOffset;

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
                half _VariationStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float3 ApplyWindShadowWS(float3 worldPos, float2 uv)
            {
                float3 phasePos = worldPos + _WorldOriginOffset;
                float sway = uv.y * uv.y;
                float t = _Time.y * _WindSpeed;
                float gust = sin(t * 0.52 + phasePos.x * 0.14 + phasePos.z * 0.11) * 0.5 + 0.5;
                float w1 = sin(t + phasePos.x * 0.72 + phasePos.z * 0.54);
                float w2 = cos(t * 1.48 - phasePos.x * 0.42 + phasePos.z * 0.85);
                float amp = _WindStrength * (0.65 + gust * 0.75) * sway;
                worldPos.x += (w1 * 0.72 + w2 * 0.28) * amp;
                worldPos.z += (w2 * 0.65 - w1 * 0.35) * amp;
                worldPos.y -= abs(w1) * amp * 0.15;
                return worldPos;
            }

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 worldPos = ApplyWindShadowWS(TransformObjectToWorld(input.positionOS.xyz), input.uv);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - worldPos);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(worldPos, normWS, lightDir));
                output.positionCS = ApplyShadowClamping(posCS);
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 _WorldOriginOffset;
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
                half _VariationStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float3 phasePos = worldPos + _WorldOriginOffset;
                float sway = input.uv.y * input.uv.y;
                float t = _Time.y * _WindSpeed;
                float gust = sin(t * 0.52 + phasePos.x * 0.14 + phasePos.z * 0.11) * 0.5 + 0.5;
                float w1 = sin(t + phasePos.x * 0.72 + phasePos.z * 0.54);
                float w2 = cos(t * 1.48 - phasePos.x * 0.42 + phasePos.z * 0.85);
                float amp = _WindStrength * (0.65 + gust * 0.75) * sway;
                worldPos.x += (w1 * 0.72 + w2 * 0.28) * amp;
                worldPos.z += (w2 * 0.65 - w1 * 0.35) * amp;
                worldPos.y -= abs(w1) * amp * 0.15;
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

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float3 _WorldOriginOffset;
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _SubsurfaceColor;
                half _Cutoff;
                half _WindSpeed;
                half _WindStrength;
                half _VariationStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float3 phasePos = worldPos + _WorldOriginOffset;
                float sway = input.uv.y * input.uv.y;
                float t = _Time.y * _WindSpeed;
                float gust = sin(t * 0.52 + phasePos.x * 0.14 + phasePos.z * 0.11) * 0.5 + 0.5;
                float w1 = sin(t + phasePos.x * 0.72 + phasePos.z * 0.54);
                float w2 = cos(t * 1.48 - phasePos.x * 0.42 + phasePos.z * 0.85);
                float amp = _WindStrength * (0.65 + gust * 0.75) * sway;
                worldPos.x += (w1 * 0.72 + w2 * 0.28) * amp;
                worldPos.z += (w2 * 0.65 - w1 * 0.35) * amp;
                worldPos.y -= abs(w1) * amp * 0.15;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            void DepthNormalsFrag(Varyings input, half facing : VFACE, out half4 outNormalWS : SV_Target0)
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                float3 n = NormalizeNormalPerPixel(input.normalWS) * (facing < 0 ? -1.0 : 1.0);
                outNormalWS = half4(n, 0.0h);
            }
            ENDHLSL
        }
    }
}
