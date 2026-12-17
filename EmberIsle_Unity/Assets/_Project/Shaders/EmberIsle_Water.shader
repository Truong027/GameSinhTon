Shader "EmberIsle/StylizedWater"
{
    Properties
    {
        _WaterNormal ("Water Normal Map", 2D) = "bump" {}
        _ShallowColor ("Shallow Turquoise", Color) = (0.07, 0.44, 0.46, 1.0)
        _DeepColor ("Deep Ocean", Color) = (0.015, 0.085, 0.16, 1.0)
        _ScatterColor ("Wave Crest Subsurface", Color) = (0.08, 0.56, 0.48, 1.0)
        _FoamColor ("Surf Foam Color", Color) = (0.90, 0.95, 0.98, 1.0)
        _AbsorptionDepth ("Optical Absorption Depth", Range(0.2, 10.0)) = 2.6
        _RefractionStrength ("Refraction Distortion", Range(0.0, 0.12)) = 0.032
        _FoamDepth ("Shoreline Foam Depth", Range(0.05, 2.5)) = 0.72
        _WaveSpeed ("Wave Speed", Range(0.1, 4.0)) = 1.05
        _WaveHeight ("Wave Height", Range(0.0, 0.5)) = 0.14
        _WaveScale ("Wave Scale", Range(0.05, 1.0)) = 0.22
        _NormalTiling ("Ripple Normal Tiling", Range(0.05, 1.0)) = 0.18
        _NormalStrength ("Ripple Normal Strength", Range(0.1, 2.5)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_WaterNormal); SAMPLER(sampler_WaterNormal);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _ScatterColor;
                half4 _FoamColor;
                half _AbsorptionDepth;
                half _RefractionStrength;
                half _FoamDepth;
                half _WaveSpeed;
                half _WaveHeight;
                half _WaveScale;
                half _NormalTiling;
                half _NormalStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 waveNormalWS : TEXCOORD1;
                half crest : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            void EvaluateGerstner(float2 xz, float t, out float3 disp, out float3 norm)
            {
                float4 dirsX = float4(0.84, 0.42, -0.68, 0.25);
                float4 dirsZ = float4(0.54, -0.91, 0.73, 0.97);
                float4 freqs = float4(1.0, 1.55, 2.35, 3.4) * _WaveScale;
                float4 amps  = float4(0.52, 0.28, 0.14, 0.08) * _WaveHeight;
                float4 spds  = float4(1.0, 1.32, 1.65, 2.15) * t;

                disp = float3(0.0, 0.0, 0.0);
                float3 tangent = float3(1.0, 0.0, 0.0);
                float3 binormal = float3(0.0, 0.0, 1.0);

                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float2 d = float2(dirsX[i], dirsZ[i]);
                    float f = freqs[i];
                    float a = amps[i];
                    float phase = dot(d, xz) * f + spds[i];
                    float c = cos(phase);
                    float s = sin(phase);
                    float steep = 0.35;

                    disp.x += d.x * (steep * a * c);
                    disp.z += d.y * (steep * a * c);
                    disp.y += a * s;

                    float wa = f * a;
                    tangent += float3(-d.x * d.x * steep * wa * s, d.x * wa * c, -d.x * d.y * steep * wa * s);
                    binormal += float3(-d.x * d.y * steep * wa * s, d.y * wa * c, -d.y * d.y * steep * wa * s);
                }

                norm = normalize(cross(binormal, tangent));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                float distShoreFade = saturate(length(worldPos.xz) * 0.015);
                float3 disp, waveN;
                EvaluateGerstner(worldPos.xz, t, disp, waveN);
                worldPos += disp * lerp(0.45, 1.0, distShoreFade);

                output.positionWS = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.waveNormalWS = normalize(lerp(float3(0, 1, 0), waveN, lerp(0.45, 1.0, distShoreFade)));
                output.crest = saturate(disp.y / max(0.01, _WaveHeight) * 0.5 + 0.5);
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float3 BlendNormalsWhiteout(float3 n1, float3 n2)
            {
                return normalize(float3(n1.xy + n2.xy, n1.z * n2.z));
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = input.positionWS.xz;
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

                // Dual scrolling water ripple normal maps + Gerstner wave normal
                float2 uv1 = p * _NormalTiling + float2(t * 0.038, t * 0.024);
                float2 uv2 = p * (_NormalTiling * 1.85) + float2(-t * 0.029, t * 0.044);
                half3 rn1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaterNormal, sampler_WaterNormal, uv1), _NormalStrength);
                half3 rn2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaterNormal, sampler_WaterNormal, uv2), _NormalStrength * 0.8h);
                float3 rippleTS = BlendNormalsWhiteout(rn1, rn2);
                float3 n = normalize(float3(
                    input.waveNormalWS.x + rippleTS.x * 0.65,
                    max(0.25, input.waveNormalWS.y),
                    input.waveNormalWS.z + rippleTS.y * 0.65));

                // Linear eye depth calculation & safe refraction
                float fragEyeDepth = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(sceneRawDepth, _ZBufferParams);
                float waterDepth = max(0.0, sceneEyeDepth - fragEyeDepth);

                float2 refractOffset = n.xz * (_RefractionStrength * saturate(waterDepth * 0.65));
                float2 refractUV = saturate(screenUV + refractOffset);
                float refractSceneDepth = LinearEyeDepth(SampleSceneDepth(refractUV), _ZBufferParams);
                float refractWaterDepth = refractSceneDepth - fragEyeDepth;
                if (refractWaterDepth < 0.0)
                {
                    refractUV = screenUV;
                    refractWaterDepth = waterDepth;
                }
                refractWaterDepth = max(0.0, refractWaterDepth);

                half3 seabed = SampleSceneColor(refractUV);

                // Beer-Lambert optical absorption (red attenuates fastest, turquoise/blue linger)
                half3 transmittance = exp(-refractWaterDepth * half3(0.55h, 0.22h, 0.12h) / max(0.2h, _AbsorptionDepth * 0.45h));
                half depthFactor = 1.0h - exp(-refractWaterDepth / max(0.25h, _AbsorptionDepth));
                half3 waterBody = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);

                Light mainLight = GetMainLight();
                half sunLum = saturate(dot(mainLight.color, half3(0.3h, 0.59h, 0.11h)));

                // Shallow underwater caustics
                float2 cUV1 = p * 0.55 + n.xz * 0.65 + float2(t * 0.08, -t * 0.06);
                float2 cUV2 = p * 0.72 - n.xz * 0.50 + float2(-t * 0.05, t * 0.09);
                half c1 = pow(abs(sin(cUV1.x * 3.1) * cos(cUV1.y * 3.1)), 3.0h);
                half c2 = pow(abs(cos(cUV2.x * 2.7) * sin(cUV2.y * 2.7)), 3.0h);
                half caustics = saturate((c1 + c2) * 0.5h) * exp(-refractWaterDepth * 0.55h) * sunLum;
                seabed += mainLight.color * caustics * 0.45h;

                half3 refractedColor = lerp(waterBody * (0.28h + mainLight.color * 0.68h), seabed * transmittance + waterBody * (1.0h - transmittance) * 0.45h, transmittance.b);

                // Wave crest subsurface emerald scatter
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half backLit = pow(saturate(dot(viewDir, -mainLight.direction)), 3.0h);
                refractedColor += _ScatterColor.rgb * mainLight.color * (backLit * input.crest * 0.55h);

                // Schlick Fresnel & Real Environment Reflection Probe
                half ndotv = saturate(dot(n, viewDir));
                half fresnel = 0.02h + 0.98h * pow(1.0h - ndotv, 5.0h);
                half3 reflDir = reflect(-viewDir, n);
                half3 envRefl = GlossyEnvironmentReflection(reflDir, input.positionWS, 0.06h, 1.0h, screenUV);

                half3 color = lerp(refractedColor, envRefl, saturate(fresnel * 0.88h));

                // Sharp sun/moon specular lobe + broad sheen
                float3 halfVec = normalize(mainLight.direction + viewDir);
                half ndoth = saturate(dot(n, halfVec));
                half specSharp = pow(ndoth, 420.0h) * 3.2h;
                half specBroad = pow(ndoth, 48.0h) * 0.22h;
                color += mainLight.color * (specSharp + specBroad);

                // Forward+ additional lights (campfire & torch reflections shimmering across night waves)
                #ifdef _ADDITIONAL_LIGHTS
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 addHalf = normalize(addLight.direction + viewDir);
                    half addSpec = pow(saturate(dot(n, addHalf)), 140.0h) * 1.4h;
                    half addDiff = saturate(dot(n, addLight.direction)) * 0.25h;
                    color += addLight.color * ((addSpec + addDiff) * addLight.distanceAttenuation);
                LIGHT_LOOP_END
                #endif

                // Shoreline lapping surf foam + wave crest whitecaps
                half shoreMask = 1.0h - smoothstep(0.02h, _FoamDepth, (half)refractWaterDepth);
                half foamRipple = sin(refractWaterDepth * 14.0h - t * 2.8h + rippleTS.x * 4.0h) * 0.5h + 0.5h;
                half edgeFoam = saturate(shoreMask * (0.45h + 0.75h * foamRipple) * smoothstep(0.0h, 0.07h, (half)refractWaterDepth));
                half crestFoam = smoothstep(0.86h, 0.99h, input.crest) * 0.28h;
                half totalFoam = saturate(edgeFoam + crestFoam);
                half3 litFoam = _FoamColor.rgb * (0.35h + mainLight.color * 0.75h);
                color = lerp(color, litFoam, totalFoam * 0.82h);

                color = MixFog(color, input.fogCoord);
                half edgeAlpha = saturate((half)waterDepth * 6.5h);
                return half4(color, max(edgeAlpha, totalFoam));
            }
            ENDHLSL
        }
    }
}
