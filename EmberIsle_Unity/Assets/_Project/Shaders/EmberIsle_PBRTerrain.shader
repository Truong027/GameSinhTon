Shader "EmberIsle/PBRTerrain"
{
    Properties
    {
        _SandMap ("Sand Albedo", 2D) = "white" {}
        _SandNormal ("Sand Normal", 2D) = "bump" {}
        _SandMask ("Sand Mask (R=Met G=AO B=H A=Smooth)", 2D) = "white" {}
        _GrassMap ("Grass Albedo", 2D) = "white" {}
        _GrassNormal ("Grass Normal", 2D) = "bump" {}
        _GrassMask ("Grass Mask (R=Met G=AO B=H A=Smooth)", 2D) = "white" {}
        _ForestMap ("Forest Floor Albedo", 2D) = "white" {}
        _ForestNormal ("Forest Floor Normal", 2D) = "bump" {}
        _ForestMask ("Forest Floor Mask (R=Met G=AO B=H A=Smooth)", 2D) = "white" {}
        _RockMap ("Rock Albedo", 2D) = "white" {}
        _RockNormal ("Rock Normal", 2D) = "bump" {}
        _RockMask ("Rock Mask (R=Met G=AO B=H A=Smooth)", 2D) = "white" {}
        _Tiling ("Detail World Tiling", Range(0.05, 1.0)) = 0.26
        _MacroTiling ("Macro Anti-Tile Scale", Range(0.01, 0.3)) = 0.065
        _NormalStrength ("Normal Strength", Range(0.0, 2.0)) = 1.25
        _WetShoreHeight ("Wet Shore Height", Float) = 1.25
        _DrySmoothnessCap ("Dry Terrain Smoothness Cap", Range(0.02, 0.5)) = 0.18
        _SandTint ("Sand Biome Tint", Color) = (0.94, 0.92, 0.88, 1)
        _GrassTint ("Grass Biome Tint", Color) = (0.90, 0.95, 0.86, 1)
        _ForestTint ("Forest Floor Tint", Color) = (0.92, 0.90, 0.86, 1)
        _RockTint ("Rock Cliff Tint", Color) = (0.92, 0.94, 0.96, 1)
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SandMap); SAMPLER(sampler_SandMap);
            TEXTURE2D(_SandNormal); SAMPLER(sampler_SandNormal);
            TEXTURE2D(_SandMask); SAMPLER(sampler_SandMask);

            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            TEXTURE2D(_GrassNormal); SAMPLER(sampler_GrassNormal);
            TEXTURE2D(_GrassMask); SAMPLER(sampler_GrassMask);

            TEXTURE2D(_ForestMap); SAMPLER(sampler_ForestMap);
            TEXTURE2D(_ForestNormal); SAMPLER(sampler_ForestNormal);
            TEXTURE2D(_ForestMask); SAMPLER(sampler_ForestMask);

            TEXTURE2D(_RockMap); SAMPLER(sampler_RockMap);
            TEXTURE2D(_RockNormal); SAMPLER(sampler_RockNormal);
            TEXTURE2D(_RockMask); SAMPLER(sampler_RockMask);

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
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

            float2 RotateUV(float2 uv)
            {
                return float2(uv.x * 0.8 - uv.y * 0.6, uv.x * 0.6 + uv.y * 0.8);
            }

            half4 SampleTriplanarDual(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 weights)
            {
                float2 uvX = posWS.zy * _Tiling;
                float2 uvY = posWS.xz * _Tiling;
                float2 uvZ = posWS.xy * _Tiling;
                half4 dX = SAMPLE_TEXTURE2D(tex, samp, uvX);
                half4 dY = SAMPLE_TEXTURE2D(tex, samp, uvY);
                half4 dZ = SAMPLE_TEXTURE2D(tex, samp, uvZ);
                half4 detail = dX * weights.x + dY * weights.y + dZ * weights.z;

                float2 mX = RotateUV(posWS.zy * _MacroTiling);
                float2 mY = RotateUV(posWS.xz * _MacroTiling);
                float2 mZ = RotateUV(posWS.xy * _MacroTiling);
                half4 macroX = SAMPLE_TEXTURE2D(tex, samp, mX);
                half4 macroY = SAMPLE_TEXTURE2D(tex, samp, mY);
                half4 macroZ = SAMPLE_TEXTURE2D(tex, samp, mZ);
                half4 macro = macroX * weights.x + macroY * weights.y + macroZ * weights.z;
                return lerp(detail, macro, 0.28h);
            }

            half4 SampleTriplanarSingle(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 weights)
            {
                half4 dX = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _Tiling);
                half4 dY = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _Tiling);
                half4 dZ = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _Tiling);
                return dX * weights.x + dY * weights.y + dZ * weights.z;
            }

            half3 SampleTriplanarNormalWS(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 nWS, float3 weights, half scale)
            {
                half3 tnx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _Tiling), scale);
                half3 tny = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _Tiling), scale);
                half3 tnz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _Tiling), scale);

                float3 nx = float3(0.0, tnx.y, tnx.x) + float3(nWS.x, 0.0, 0.0);
                float3 ny = float3(tny.x, 0.0, tny.y) + float3(0.0, nWS.y, 0.0);
                float3 nz = float3(tnz.x, tnz.y, 0.0) + float3(0.0, 0.0, nWS.z);
                return normalize(nx * weights.x + ny * weights.y + nz * weights.z);
            }

            void ComputeBiomeWeights(
                float3 posWS, float3 geomN,
                half hSand, half hGrass, half hForest, half hRock,
                out half wSand, out half wGrass, out half wForest, out half wRock)
            {
                half y = (half)posWS.y;
                half forestPatch = saturate(sin(posWS.x * 0.075 + 0.7) * cos(posWS.z * 0.068 - 0.4) * 0.6h + 0.48h);
                half midVeg = smoothstep(0.95h, 2.35h, y) * (1.0h - smoothstep(4.8h, 7.0h, y));

                half rawGrass = midVeg * (1.0h - forestPatch * 0.65h);
                half rawForest = midVeg * forestPatch * 0.85h;
                half highRock = smoothstep(4.5h, 6.8h, y);
                half slopeRock = smoothstep(0.24h, 0.56h, 1.0h - (half)geomN.y);
                half rawRock = saturate(max(highRock, slopeRock));
                half rawSand = saturate(1.0h - smoothstep(0.85h, 2.25h, y)) * (1.0h - rawRock * 0.75h);

                half dSand = rawSand + hSand * 0.42h;
                half dGrass = rawGrass + hGrass * 0.42h;
                half dForest = rawForest + hForest * 0.42h;
                half dRock = rawRock + hRock * 0.46h;

                half maxD = max(max(dSand, dGrass), max(dForest, dRock)) - 0.16h;
                wSand = max(dSand - maxD, 0.0h) * saturate(rawSand * 4.0h + 0.05h);
                wGrass = max(dGrass - maxD, 0.0h) * saturate(rawGrass * 4.0h);
                wForest = max(dForest - maxD, 0.0h) * saturate(rawForest * 4.0h);
                wRock = max(dRock - maxD, 0.0h) * saturate(rawRock * 4.0h);

                half sum = wSand + wGrass + wForest + wRock + 1e-4h;
                wSand /= sum;
                wGrass /= sum;
                wForest /= sum;
                wRock /= sum;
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

            half4 frag(Varyings input) : SV_Target
            {
                float3 geomN = normalize(input.normalWS);
                float3 triW = pow(abs(geomN), 4.0);
                triW /= (triW.x + triW.y + triW.z + 1e-5);

                half3 sandAlb = SampleTriplanarDual(TEXTURE2D_ARGS(_SandMap, sampler_SandMap), input.positionWS, triW).rgb * _SandTint.rgb;
                half3 grassAlb = SampleTriplanarDual(TEXTURE2D_ARGS(_GrassMap, sampler_GrassMap), input.positionWS, triW).rgb * _GrassTint.rgb;
                half3 forestAlb = SampleTriplanarDual(TEXTURE2D_ARGS(_ForestMap, sampler_ForestMap), input.positionWS, triW).rgb * _ForestTint.rgb;
                half3 rockAlb = SampleTriplanarDual(TEXTURE2D_ARGS(_RockMap, sampler_RockMap), input.positionWS, triW).rgb * _RockTint.rgb;

                half4 sandMsk = SampleTriplanarSingle(TEXTURE2D_ARGS(_SandMask, sampler_SandMask), input.positionWS, triW);
                half4 grassMsk = SampleTriplanarSingle(TEXTURE2D_ARGS(_GrassMask, sampler_GrassMask), input.positionWS, triW);
                half4 forestMsk = SampleTriplanarSingle(TEXTURE2D_ARGS(_ForestMask, sampler_ForestMask), input.positionWS, triW);
                half4 rockMsk = SampleTriplanarSingle(TEXTURE2D_ARGS(_RockMask, sampler_RockMask), input.positionWS, triW);

                half wSand, wGrass, wForest, wRock;
                ComputeBiomeWeights(input.positionWS, geomN, sandMsk.b, grassMsk.b, forestMsk.b, rockMsk.b, wSand, wGrass, wForest, wRock);

                // Harmonize upward-facing rock ledges with mossy pine-forest tones
                half rockMoss = wRock * smoothstep(0.62h, 0.88h, (half)geomN.y) * 0.42h;
                half3 rockBlended = lerp(rockAlb, lerp(grassAlb, forestAlb, 0.5h), rockMoss);

                half3 albedo = sandAlb * wSand + grassAlb * wGrass + forestAlb * wForest + rockBlended * wRock;
                // Lift dark linear soil/forest textures into realistic outdoor reflectance (0.12-0.38)
                albedo = pow(max(albedo, 1e-4h), 0.84h);

                half macroVar = 0.90h + 0.16h * (half)(sin(input.positionWS.x * 0.09) * cos(input.positionWS.z * 0.09) * 0.5 + 0.5);
                albedo *= macroVar;

                // Regional biomes
                float calDist = length(input.positionWS.xz - float2(-88.0, 92.0));
                half calderaMask = 1.0h - smoothstep(26.0h, 64.0h, (half)calDist);
                albedo = lerp(albedo, rockAlb * half3(0.45h, 0.42h, 0.44h), calderaMask * 0.78h);

                float lagDist = length(input.positionWS.xz - float2(-102.0, -8.0));
                half lagoonMask = 1.0h - smoothstep(18.0h, 48.0h, (half)lagDist);
                albedo = lerp(albedo, albedo * half3(0.80h, 1.12h, 0.86h), lagoonMask * (wGrass + wForest) * 0.55h);

                half magmaCrack = 0.0h;
                if (calDist < 22.0 && input.positionWS.y < 9.5)
                {
                    half craterFloor = (1.0h - smoothstep(8.0h, 22.0h, (half)calDist)) * (1.0h - smoothstep(8.2h, 9.5h, (half)input.positionWS.y));
                    half crackNoise = saturate(1.0h - abs((half)(sin(input.positionWS.x * 0.85 + sin(input.positionWS.z * 0.7)) * cos(input.positionWS.z * 0.92))) * 5.0h);
                    magmaCrack = craterFloor * crackNoise * (0.75h + 0.25h * (half)sin(_Time.y * 2.4));
                }

                // Slope-gated wet shoreline physics: cliffs stay matte stone, flat tide sand glistens naturally
                half tide = sin(_Time.y * 0.85h) * 0.14h;
                half shoreFlat = smoothstep(0.55h, 0.90h, (half)geomN.y);
                half wetness = (1.0h - smoothstep(0.05h, _WetShoreHeight + tide, (half)input.positionWS.y)) * shoreFlat;
                half nScale = _NormalStrength * lerp(1.0h, 0.62h, wetness);

                half3 sandN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_SandNormal, sampler_SandNormal), input.positionWS, geomN, triW, nScale);
                half3 grassN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_GrassNormal, sampler_GrassNormal), input.positionWS, geomN, triW, nScale);
                half3 forestN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_ForestNormal, sampler_ForestNormal), input.positionWS, geomN, triW, nScale);
                half3 rockN = SampleTriplanarNormalWS(TEXTURE2D_ARGS(_RockNormal, sampler_RockNormal), input.positionWS, geomN, triW, nScale);
                float3 n = normalize(sandN * wSand + grassN * wGrass + forestN * wForest + rockN * wRock);

                half occlusion = saturate(sandMsk.g * wSand + grassMsk.g * wGrass + forestMsk.g * wForest + rockMsk.g * wRock);
                half rawSmooth = saturate(sandMsk.a * wSand + grassMsk.a * wGrass + forestMsk.a * wForest + rockMsk.a * wRock);
                half smoothness = min(rawSmooth * 0.35h, _DrySmoothnessCap);

                albedo *= lerp(1.0h, 0.68h, wetness);
                smoothness = lerp(smoothness, 0.72h, wetness * 0.88h);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionHCS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogCoord;
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0h;
                surfaceData.smoothness = smoothness;
                surfaceData.occlusion = lerp(0.68h, 1.0h, occlusion);
                surfaceData.emission = half3(1.6h, 0.42h, 0.06h) * magmaCrack;
                surfaceData.alpha = 1.0h;

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, input.fogCoord);
                return color;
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDir));
                output.positionCS = ApplyShadowClamping(posCS);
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
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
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

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            void DepthNormalsFrag(Varyings input, out half4 outNormalWS : SV_Target0)
            {
                outNormalWS = half4(NormalizeNormalPerPixel(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }
}
