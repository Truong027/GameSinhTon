Shader "EmberIsle/PBRTerrain"
{
    Properties
    {
        _AlbedoArray ("Terrain Albedo Array (10 Layers)", 2DArray) = "white" {}
        _NormalArray ("Terrain Normal Array (10 Layers)", 2DArray) = "bump" {}
        _MaskArray ("Terrain Mask Array (R=Met G=AO B=H A=Smooth)", 2DArray) = "white" {}
        _Tiling ("Near Detail World Tiling", Range(0.05, 1.0)) = 0.34
        _MidTiling ("Mid Rotated World Tiling", Range(0.02, 0.5)) = 0.13
        _MacroTiling ("Macro Anti-Tile Scale", Range(0.005, 0.2)) = 0.036
        _NormalStrength ("Normal Strength", Range(0.0, 2.5)) = 1.38
        _WetShoreHeight ("Wet Shore Height", Float) = 1.25
        _DrySmoothnessCap ("Dry Terrain Smoothness Cap", Range(0.02, 0.35)) = 0.26
        _SandTint ("Sand Biome Tint", Color) = (1.04, 1.01, 0.94, 1)
        _GrassTint ("Grass Biome Tint", Color) = (1.02, 1.10, 0.92, 1)
        _ForestTint ("Forest Floor Tint", Color) = (1.14, 1.08, 0.98, 1)
        _RockTint ("Rock Cliff Tint", Color) = (1.04, 1.06, 1.10, 1)
        _LoamTint ("Loam Soil Tint", Color) = (1.08, 1.02, 0.95, 1)
        _MudTint ("Swamp Mud Tint", Color) = (0.94, 0.96, 0.88, 1)
        _CaveTint ("Cave Stone Tint", Color) = (0.96, 0.98, 1.04, 1)
        _TempleTint ("Ancient Temple Stone Tint", Color) = (1.06, 0.98, 0.86, 1)
        _DarkObsidianTint ("Dark Cursed Obsidian Tint", Color) = (0.94, 0.84, 1.06, 1)
        _SacredMarbleTint ("Sacred Heaven Marble Tint", Color) = (1.08, 1.05, 0.96, 1)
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
            #pragma multi_compile_instancing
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

            // Global Floating Origin, Seed, FreeProceduralWorld & exact 128x128 BiomeMap (outside UnityPerMaterial for SRP Batcher)
            float3 _WorldOriginOffset;
            float _WorldSeedOffset;
            float _FreeProceduralWorld;
            float _HasBiomeMap;
            TEXTURE2D(_BiomeMapTex); SAMPLER(sampler_BiomeMapTex);

            TEXTURE2D_ARRAY(_AlbedoArray); SAMPLER(sampler_AlbedoArray);
            TEXTURE2D_ARRAY(_NormalArray); SAMPLER(sampler_NormalArray);
            TEXTURE2D_ARRAY(_MaskArray);   SAMPLER(sampler_MaskArray);

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MidTiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
                half4 _LoamTint;
                half4 _MudTint;
                half4 _CaveTint;
                half4 _TempleTint;
                half4 _DarkObsidianTint;
                half4 _SacredMarbleTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float2 Rotate37(float2 uv)
            {
                return float2(uv.x * 0.7986355 - uv.y * 0.6018150, uv.x * 0.6018150 + uv.y * 0.7986355);
            }

            float2 Rotate71(float2 uv)
            {
                return float2(uv.x * 0.3255682 - uv.y * 0.9455186, uv.x * 0.9455186 + uv.y * 0.3255682);
            }

            half HashNoise(float2 p)
            {
                return (half)(sin(p.x * 0.083 + 0.7 + sin(p.y * 0.061) * 0.8) * cos(p.y * 0.077 - 0.4) * 0.5 + 0.5);
            }

            half3 SampleTriplanarAlbedo(float3 wPos, float3 triW, float slice, half macroBlend)
            {
                float2 uvNearX = wPos.zy * _Tiling;
                float2 uvNearY = wPos.xz * _Tiling;
                float2 uvNearZ = wPos.xy * _Tiling;
                half3 nearC = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvNearX, slice).rgb * triW.x
                            + SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvNearY, slice).rgb * triW.y
                            + SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvNearZ, slice).rgb * triW.z;

                float2 uvMidX = Rotate37(wPos.zy * _MidTiling);
                float2 uvMidY = Rotate37(wPos.xz * _MidTiling);
                float2 uvMidZ = Rotate37(wPos.xy * _MidTiling);
                half3 midC = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvMidX, slice).rgb * triW.x
                           + SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvMidY, slice).rgb * triW.y
                           + SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvMidZ, slice).rgb * triW.z;

                float2 uvMacX = Rotate71(wPos.zy * _MacroTiling);
                float2 uvMacY = Rotate71(wPos.xz * _MacroTiling);
                float2 uvMacZ = Rotate71(wPos.xy * _MacroTiling);
                half3 macC = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvMacX, slice).rgb * triW.x
                           + SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvMacY, slice).rgb * triW.y
                           + SAMPLE_TEXTURE2D_ARRAY(_AlbedoArray, sampler_AlbedoArray, uvMacZ, slice).rgb * triW.z;

                half3 nearMid = lerp(nearC, midC, 0.34h);
                return lerp(nearMid, macC, macroBlend);
            }

            half4 SampleTriplanarMask(float3 wPos, float3 triW, float slice)
            {
                half4 dX = SAMPLE_TEXTURE2D_ARRAY(_MaskArray, sampler_MaskArray, wPos.zy * _Tiling, slice);
                half4 dY = SAMPLE_TEXTURE2D_ARRAY(_MaskArray, sampler_MaskArray, wPos.xz * _Tiling, slice);
                half4 dZ = SAMPLE_TEXTURE2D_ARRAY(_MaskArray, sampler_MaskArray, wPos.xy * _Tiling, slice);
                return dX * triW.x + dY * triW.y + dZ * triW.z;
            }

            // CRITICAL: Texture2DArray built from raw RGBA32 PNGs -> use UnpackNormalRGB (not DXT5nm UnpackNormalScale)!
            half3 SampleTriplanarNormalWS(float3 wPos, float3 nWS, float3 triW, float slice, half scale)
            {
                half3 tnx = UnpackNormalRGB(SAMPLE_TEXTURE2D_ARRAY(_NormalArray, sampler_NormalArray, wPos.zy * _Tiling, slice), scale);
                half3 tny = UnpackNormalRGB(SAMPLE_TEXTURE2D_ARRAY(_NormalArray, sampler_NormalArray, wPos.xz * _Tiling, slice), scale);
                half3 tnz = UnpackNormalRGB(SAMPLE_TEXTURE2D_ARRAY(_NormalArray, sampler_NormalArray, wPos.xy * _Tiling, slice), scale);

                float3 nx = float3(0.0, tnx.y, tnx.x) + float3(nWS.x, 0.0, 0.0);
                float3 ny = float3(tny.x, 0.0, tny.y) + float3(0.0, nWS.y, 0.0);
                float3 nz = float3(tnz.x, tnz.y, 0.0) + float3(0.0, 0.0, nWS.z);
                return normalize(nx * triW.x + ny * triW.y + nz * triW.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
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
                UNITY_SETUP_INSTANCE_ID(input);
                float3 wPos = input.positionWS + _WorldOriginOffset;
                float3 geomN = normalize(input.normalWS);
                float3 triW = pow(abs(geomN), 4.0);
                triW /= (triW.x + triW.y + triW.z + 1e-5);

                half camDist = (half)distance(_WorldSpaceCameraPos, input.positionWS);
                half macroBlend = lerp(0.16h, 0.52h, smoothstep(18.0h, 140.0h, camDist));
                half y = (half)wPos.y;
                half upness = (half)geomN.y;
                half slope = 1.0h - upness;

                // Regional & organic 10-layer biome masks across 8km x 8km (0=Sand,1=Grass,2=Forest,3=Rock,4=Loam,5=Mud,6=Cave,7=Temple,8=DarkObsidian,9=SacredMarble)
                float starterR = length(wPos.xz);
                half starterBlend = (1.0h - smoothstep(160.0h, 240.0h, (half)starterR)) * (1.0h - (half)_FreeProceduralWorld);

                float lagDist = length(wPos.xz - float2(-102.0, -8.0));
                half lagoonMask = (1.0h - smoothstep(16.0h, 42.0h, (half)lagDist)) * starterBlend;
                half patchA = HashNoise(wPos.xz);
                half patchB = HashNoise(wPos.xz * 1.65 + float2(47.0, -31.0));
                half patchC = HashNoise(wPos.xz * 0.55 + float2(-29.0, 63.0));

                // Exact 8km Biome lookup from _BiomeMapTex (R=Desert, G=AncientTemple, B=DarkCursedLand, A=SacredHeavenLand)
                float2 biomeUV = saturate((wPos.xz + 4000.0) / 8000.0);
                half4 exactBiome = (_HasBiomeMap > 0.5) ? SAMPLE_TEXTURE2D(_BiomeMapTex, sampler_BiomeMapTex, biomeUV) : half4(0.0h, 0.0h, 0.0h, 0.0h);

                half macroMoist = saturate((half)(0.5 + 0.32 * sin(wPos.x * 0.0022 + _WorldSeedOffset) * cos(wPos.z * 0.0019 - _WorldSeedOffset * 0.6) + 0.18 * sin((wPos.x + wPos.z) * 0.0041)));
                half macroVolc = saturate((half)(0.5 + 0.35 * cos(wPos.x * 0.0018 - 1.3 + _WorldSeedOffset * 0.5) * sin(wPos.z * 0.0021 + 0.9)));

                half rawDark = (_HasBiomeMap > 0.5) ? smoothstep(0.18h, 0.58h, exactBiome.b) : 0.0h;
                half rawSacred = (_HasBiomeMap > 0.5) ? smoothstep(0.18h, 0.58h, exactBiome.a) : 0.0h;
                half rawTemple = (_HasBiomeMap > 0.5) ? smoothstep(0.18h, 0.58h, exactBiome.g) * (1.0h - rawDark) * (1.0h - rawSacred) : 0.0h;
                half desertMask = (_HasBiomeMap > 0.5) ? smoothstep(0.18h, 0.58h, exactBiome.r) * (1.0h - rawDark) * (1.0h - rawSacred) : 0.0h;

                half vegCeilingLow = lerp(70.0h, 4.8h, starterBlend);
                half vegCeilingHigh = lerp(128.0h, 7.4h, starterBlend);

                half rawCave = saturate(max(1.0h - smoothstep(-3.5h, -1.0h, y), smoothstep(0.05h, -0.25h, upness)));

                half mudFlat = smoothstep(0.62h, 0.88h, upness);
                half mudBandStarter = smoothstep(-0.5h, 0.15h, y) * (1.0h - smoothstep(1.35h, 2.25h, y));
                half mudBandOuter = smoothstep(-0.4h, 0.25h, y) * (1.0h - smoothstep(2.4h, 4.0h, y));
                half outerSwampMud = mudBandOuter * smoothstep(0.44h, 0.66h, macroMoist) * (1.0h - starterBlend) * 1.15h;
                half starterSwampMud = max(lagoonMask * mudBandStarter * 1.15h, mudBandStarter * smoothstep(0.62h, 0.86h, patchC) * 0.85h * starterBlend);
                half rawMud = saturate(max(starterSwampMud, outerSwampMud)) * mudFlat * (1.0h - rawCave) * (1.0h - rawDark) * (1.0h - rawSacred) * (1.0h - desertMask);

                half rawRock = saturate(max(smoothstep(vegCeilingLow, vegCeilingHigh, y), smoothstep(0.24h, 0.54h, slope))) * (1.0h - rawCave * 0.85h) * (1.0h - rawSacred * 0.65h) * (1.0h - desertMask * 0.60h);
                half rawSand = saturate(max(1.0h - smoothstep(0.85h, 2.25h, y), desertMask * 1.35h)) * (1.0h - rawRock * 0.68h) * (1.0h - rawMud * 0.85h) * (1.0h - rawCave) * (1.0h - rawDark) * (1.0h - rawSacred) * (1.0h - rawTemple * 0.7h);

                half midVeg = smoothstep(0.95h, 2.35h, y) * (1.0h - smoothstep(vegCeilingLow + 0.2h, vegCeilingHigh, y)) * (1.0h - rawCave) * (1.0h - desertMask * 0.92h) * (1.0h - rawDark * 0.92h) * (1.0h - rawSacred * 0.82h) * (1.0h - rawTemple * 0.78h);
                half slopeSoil = smoothstep(0.09h, 0.24h, slope) * (1.0h - smoothstep(0.28h, 0.44h, slope));
                half loamPatch = smoothstep(0.52h, 0.82h, patchB * 0.65h + patchA * 0.35h);
                half rawLoam = saturate(midVeg * max(loamPatch * 0.72h, slopeSoil * 0.90h)) * (1.0h - rawMud * 0.7h) * (1.0h - rawRock * 0.45h);

                half forestMask = saturate(lerp(macroMoist * 0.72h + patchA * 0.28h, patchA * 0.75h + patchC * 0.25h, starterBlend));
                half rawForest = midVeg * smoothstep(0.38h, 0.74h, forestMask) * (1.0h - rawLoam * 0.45h) * (1.0h - rawRock * 0.5h);
                half rawGrass = midVeg * (1.0h - forestMask * 0.65h) * (1.0h - rawLoam * 0.42h) * (1.0h - rawRock * 0.5h);

                rawTemple = saturate(rawTemple * 1.35h) * (1.0h - rawCave);

                half rawW[10];
                rawW[0] = rawSand;
                rawW[1] = rawGrass;
                rawW[2] = rawForest;
                rawW[3] = rawRock;
                rawW[4] = rawLoam;
                rawW[5] = rawMud;
                rawW[6] = rawCave;
                rawW[7] = rawTemple;
                rawW[8] = saturate(rawDark * 1.45h) * (1.0h - rawCave * 0.5h);
                rawW[9] = saturate(rawSacred * 1.45h) * (1.0h - rawCave);

                half4 tint[10];
                tint[0] = _SandTint;
                tint[1] = _GrassTint;
                tint[2] = _ForestTint;
                tint[3] = _RockTint;
                tint[4] = _LoamTint;
                tint[5] = _MudTint;
                tint[6] = _CaveTint;
                tint[7] = _TempleTint;
                tint[8] = _DarkObsidianTint;
                tint[9] = _SacredMarbleTint;

                half4 masks[10];
                half d[10];
                half maxD = -1.0h;
                [unroll]
                for (int i = 0; i < 10; i++)
                {
                    if (rawW[i] > 0.01h)
                    {
                        masks[i] = SampleTriplanarMask(wPos, triW, (float)i);
                        d[i] = rawW[i] + masks[i].b * 0.44h;
                        maxD = max(maxD, d[i]);
                    }
                    else
                    {
                        masks[i] = half4(0.0h, 0.9h, 0.0h, 0.2h);
                        d[i] = -2.0h;
                    }
                }

                // Height-based splat sharpening so pebbles, roots & stone ledges protrude crisply
                half threshold = maxD - 0.14h;
                half w[10];
                half wSum = 1e-4h;
                [unroll]
                for (int j = 0; j < 10; j++)
                {
                    w[j] = (rawW[j] > 0.01h) ? max(d[j] - threshold, 0.0h) * saturate(rawW[j] * 4.5h) : 0.0h;
                    wSum += w[j];
                }
                [unroll]
                for (int k = 0; k < 10; k++) w[k] /= wSum;

                // Wetness & slope-gated shore moisture physics
                half tide = sin(_Time.y * 0.85h) * 0.14h;
                half shoreFlat = smoothstep(0.55h, 0.90h, upness);
                half shoreWet = (1.0h - smoothstep(0.05h, _WetShoreHeight + tide, y)) * shoreFlat * (1.0h - rawCave);
                half nScaleBase = _NormalStrength * lerp(1.0h, 0.68h, shoreWet);

                half3 albedo = 0.0h;
                float3 accumN = float3(0.0, 0.0, 0.0);
                half occlusion = 0.0h;
                half smoothness = 0.0h;

                [unroll]
                for (int s = 0; s < 10; s++)
                {
                    if (w[s] > 0.004h)
                    {
                        half scaleTile = (s == 7) ? 0.55h : 1.0h;
                        half3 layerAlb = SampleTriplanarAlbedo(wPos * scaleTile, triW, (float)s, macroBlend) * tint[s].rgb;
                        half3 layerN = SampleTriplanarNormalWS(wPos * scaleTile, geomN, triW, (float)s, nScaleBase);
                        half layerSmooth = masks[s].a;
                        if (s == 5)
                        {
                            layerSmooth = clamp(layerSmooth, 0.46h, 0.64h);
                        }
                        else if (s == 6)
                        {
                            layerSmooth = clamp(layerSmooth, 0.38h, 0.58h);
                        }
                        else if (s == 8)
                        {
                            layerSmooth = clamp(layerSmooth, 0.18h, 0.44h);
                        }
                        else
                        {
                            layerSmooth = min(layerSmooth * 0.85h, _DrySmoothnessCap);
                        }
                        albedo += layerAlb * w[s];
                        accumN += layerN * w[s];
                        occlusion += masks[s].g * w[s];
                        smoothness += layerSmooth * w[s];
                    }
                }

                // Harmonize upward rock ledges slightly with mossy grass/forest tones
                half rockMoss = w[3] * smoothstep(0.65h, 0.90h, upness) * 0.30h;
                albedo = lerp(albedo, albedo * half3(0.84h, 1.06h, 0.82h), rockMoss);

                // Lift deep dark earth values subtly into realistic ACES outdoor reflectance
                albedo = pow(max(albedo, 1e-4h), 0.88h);
                half macroVar = 0.90h + 0.16h * HashNoise(wPos.xz * 0.65 + float2(11.0, 23.0));
                albedo *= macroVar;

                // Regional volcanic caldera, emerald lagoon & outer alpine/basalt color grading
                float calDist = length(wPos.xz - float2(-88.0, 92.0));
                half starterCaldera = (1.0h - smoothstep(26.0h, 64.0h, (half)calDist)) * starterBlend;
                half outerVolcZone = smoothstep(0.72h, 0.90h, macroVolc) * smoothstep(4.0h, 16.0h, y) * (1.0h - starterBlend) * 0.65h;
                half calderaMask = max(starterCaldera, outerVolcZone);
                albedo = lerp(albedo, albedo * half3(0.56h, 0.53h, 0.56h), calderaMask * 0.72h);
                albedo = lerp(albedo, albedo * half3(0.82h, 1.08h, 0.88h), lagoonMask * (w[1] + w[2] + w[5]) * 0.40h);

                // Natural alpine granite ridges & subtle high-ledge snow dusting above +215m (keeps rock normal detail & matte <= _DrySmoothnessCap)
                half graniteAlt = smoothstep(145.0h, 240.0h, y) * (1.0h - rawCave);
                albedo = lerp(albedo, albedo * half3(0.84h, 0.88h, 0.94h), graniteAlt * 0.55h);
                half snowPatchNoise = smoothstep(0.36h, 0.72h, patchA * 0.65h + patchB * 0.35h);
                half snowDust = smoothstep(225.0h, 305.0h, y) * smoothstep(0.70h, 0.90h, upness) * snowPatchNoise * (1.0h - rawCave);
                albedo = lerp(albedo, albedo * 0.45h + half3(0.46h, 0.50h, 0.55h), snowDust * 0.72h);
                smoothness = lerp(smoothness, min(smoothness, _DrySmoothnessCap), max(graniteAlt, snowDust));

                half magmaCrack = 0.0h;
                if (starterBlend > 0.1h && calDist < 22.0 && wPos.y < 9.5)
                {
                    half craterFloor = (1.0h - smoothstep(8.0h, 22.0h, (half)calDist)) * (1.0h - smoothstep(8.2h, 9.5h, y));
                    half crackNoise = saturate(1.0h - abs((half)(sin(wPos.x * 0.85 + sin(wPos.z * 0.7)) * cos(wPos.z * 0.92))) * 5.0h);
                    magmaCrack = craterFloor * crackNoise * (0.75h + 0.25h * (half)sin(_Time.y * 2.4));
                }

                // Tidal shoreline darkening & wet sheen
                albedo *= lerp(1.0h, 0.68h, shoreWet);
                smoothness = lerp(smoothness, 0.62h, shoreWet * 0.85h);

                float3 n = normalize(accumN);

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
                surfaceData.occlusion = lerp(0.64h, 1.0h, saturate(occlusion));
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
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MidTiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
                half4 _LoamTint;
                half4 _MudTint;
                half4 _CaveTint;
                half4 _TempleTint;
                half4 _DarkObsidianTint;
                half4 _SacredMarbleTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MidTiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
                half4 _LoamTint;
                half4 _MudTint;
                half4 _CaveTint;
                half4 _TempleTint;
                half4 _DarkObsidianTint;
                half4 _SacredMarbleTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Tiling;
                half _MidTiling;
                half _MacroTiling;
                half _NormalStrength;
                half _WetShoreHeight;
                half _DrySmoothnessCap;
                half4 _SandTint;
                half4 _GrassTint;
                half4 _ForestTint;
                half4 _RockTint;
                half4 _LoamTint;
                half4 _MudTint;
                half4 _CaveTint;
                half4 _TempleTint;
                half4 _DarkObsidianTint;
                half4 _SacredMarbleTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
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
