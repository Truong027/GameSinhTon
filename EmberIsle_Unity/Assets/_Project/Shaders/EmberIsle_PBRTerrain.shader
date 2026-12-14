Shader "EmberIsle/PBRTerrain"
{
    Properties
    {
        _SandMap ("Sand Albedo", 2D) = "white" {}
        _SandNormal ("Sand Normal", 2D) = "bump" {}
        _GrassMap ("Grass Albedo", 2D) = "white" {}
        _GrassNormal ("Grass Normal", 2D) = "bump" {}
        _RockMap ("Rock Albedo", 2D) = "white" {}
        _RockNormal ("Rock Normal", 2D) = "bump" {}
        _Tiling ("World Tiling", Range(0.05, 1.0)) = 0.24
        _NormalStrength ("Normal Strength", Range(0.0, 2.0)) = 1.0
        _WetShoreHeight ("Wet Shore Height", Float) = 1.15
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SandMap); SAMPLER(sampler_SandMap);
            TEXTURE2D(_SandNormal); SAMPLER(sampler_SandNormal);
            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            TEXTURE2D(_GrassNormal); SAMPLER(sampler_GrassNormal);
            TEXTURE2D(_RockMap); SAMPLER(sampler_RockMap);
            TEXTURE2D(_RockNormal); SAMPLER(sampler_RockNormal);

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _NormalStrength;
                half _WetShoreHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            half3 SampleTriplanarAlbedo(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 weights)
            {
                half3 cx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _Tiling).rgb;
                half3 cy = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _Tiling).rgb;
                half3 cz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _Tiling).rgb;
                return cx * weights.x + cy * weights.y + cz * weights.z;
            }

            half3 SampleTriplanarNormalWS(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 nWS, float3 weights)
            {
                half3 tnx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _Tiling), _NormalStrength);
                half3 tny = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _Tiling), _NormalStrength);
                half3 tnz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _Tiling), _NormalStrength);

                float3 nx = float3(0.0, tnx.y, tnx.x) + float3(nWS.x, 0.0, 0.0);
                float3 ny = float3(tny.x, 0.0, tny.y) + float3(0.0, nWS.y, 0.0);
                float3 nz = float3(tnz.x, tnz.y, 0.0) + float3(0.0, 0.0, nWS.z);
                return normalize(nx * weights.x + ny * weights.y + nz * weights.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half3 EvaluateLightPBR(Light l, half3 albedo, float3 n, float3 v, half smoothness)
            {
                half ndotl = saturate(dot(n, l.direction));
                float3 h = normalize(l.direction + v);
                half ndoth = saturate(dot(n, h));
                half specPower = exp2(10.0h * smoothness + 1.0h);
                half spec = pow(ndoth, specPower) * (0.04h + smoothness * 0.16h);
                half3 radiance = l.color * (l.distanceAttenuation * l.shadowAttenuation);
                return (albedo * ndotl + spec) * radiance;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 geomN = normalize(input.normalWS);
                float3 triW = abs(geomN);
                triW = pow(triW, 4.0);
                triW /= (triW.x + triW.y + triW.z + 1e-5);

                half3 sandAlb = SampleTriplanarAlbedo(TEXTURE2D_ARGS(_SandMap, sampler_SandMap), input.positionWS, triW);
                half3 grassAlb = SampleTriplanarAlbedo(TEXTURE2D_ARGS(_GrassMap, sampler_GrassMap), input.positionWS, triW);
                half3 rockAlb = SampleTriplanarAlbedo(TEXTURE2D_ARGS(_RockMap, sampler_RockMap), input.positionWS, triW);

                half3 sandN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_SandNormal, sampler_SandNormal), input.positionWS, geomN, triW);
                half3 grassN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_GrassNormal, sampler_GrassNormal), input.positionWS, geomN, triW);
                half3 rockN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_RockNormal, sampler_RockNormal), input.positionWS, geomN, triW);

                // Height & slope blend weights
                half grassWeight = smoothstep(0.95h, 2.35h, (half)input.positionWS.y) * (1.0h - smoothstep(4.6h, 6.8h, (half)input.positionWS.y));
                half highRock = smoothstep(4.6h, 6.8h, (half)input.positionWS.y);
                half slopeRock = smoothstep(0.68h, 0.88h, 1.0h - (half)geomN.y);
                half rockWeight = saturate(max(highRock, slopeRock));
                half sandWeight = saturate(1.0h - max(grassWeight, rockWeight));
                half totalW = sandWeight + grassWeight + rockWeight + 1e-4h;
                sandWeight /= totalW;
                grassWeight /= totalW;
                rockWeight /= totalW;

                half3 albedo = sandAlb * sandWeight + grassAlb * grassWeight + rockAlb * rockWeight;
                float3 n = normalize(sandN * sandWeight + grassN * grassWeight + rockN * rockWeight);

                // Wet shoreline darkening + smoothness boost near water level
                half wetness = 1.0h - smoothstep(0.05h, _WetShoreHeight, (half)input.positionWS.y);
                albedo *= lerp(1.0h, 0.62h, wetness);
                half smoothness = saturate(lerp(0.20h, 0.78h, wetness) + rockWeight * 0.08h);

                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 color = SampleSH(n) * albedo * 0.75h;
                color += EvaluateLightPBR(mainLight, albedo, n, viewDir, smoothness);

                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addLight = GetAdditionalLight(i, input.positionWS);
                    color += EvaluateLightPBR(addLight, albedo, n, viewDir, smoothness);
                }
                #endif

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
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _NormalStrength;
                half _WetShoreHeight;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _NormalStrength;
                half _WetShoreHeight;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 DepthFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
