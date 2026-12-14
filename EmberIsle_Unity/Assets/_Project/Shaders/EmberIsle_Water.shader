Shader "EmberIsle/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.09, 0.42, 0.48, 0.80)
        _DeepColor ("Deep Color", Color) = (0.02, 0.12, 0.22, 0.96)
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.52, 0.70, 0.86, 1.0)
        _FoamColor ("Foam Crest Color", Color) = (0.86, 0.94, 0.98, 0.92)
        _WaveSpeed ("Wave Speed", Range(0.1, 4.0)) = 1.15
        _WaveHeight ("Wave Height", Range(0.0, 0.5)) = 0.16
        _WaveScale ("Wave Scale", Range(0.05, 1.0)) = 0.24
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
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _SkyReflectColor;
                half4 _FoamColor;
                half _WaveSpeed;
                half _WaveHeight;
                half _WaveScale;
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
                half crest : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            float WaveElevation(float2 xz, float t)
            {
                float w1 = sin(xz.x * _WaveScale + t) * cos(xz.y * _WaveScale * 0.85 + t * 1.15);
                float w2 = sin((xz.x * 0.7 - xz.y * 0.9) * _WaveScale * 2.1 - t * 1.45) * 0.45;
                return (w1 + w2) * _WaveHeight;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float h = WaveElevation(worldPos.xz, t);
                worldPos.y += h;

                output.positionWS = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.crest = saturate(h / max(0.01, _WaveHeight) * 0.5 + 0.5);
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = input.positionWS.xz;

                // Fine analytical micro-ripple normal for realistic sparkling sun glints
                float r1 = cos(p.x * 1.9 + t * 1.7) * sin(p.y * 1.6 - t * 1.3);
                float r2 = sin(p.x * 3.4 - t * 2.2) * cos(p.y * 3.8 + t * 1.9);
                float dx = (r1 * 0.08 + r2 * 0.05);
                float dz = (r2 * 0.08 - r1 * 0.05);
                float3 n = normalize(float3(-dx, 1.0, -dz));

                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(1.0h - saturate(dot(n, viewDir)), 4.0h);

                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + viewDir);
                half spec = pow(saturate(dot(n, halfVec)), 190.0h) * 1.6h;

                half4 waterBase = lerp(_DeepColor, _ShallowColor, saturate(input.crest * 0.55h + fresnel * 0.45h));
                half3 litWater = waterBase.rgb * (0.38h + mainLight.color * saturate(dot(n, mainLight.direction)) * 0.75h);
                half3 skyRefl = _SkyReflectColor.rgb * (0.25h + mainLight.color * 0.75h);

                half3 color = lerp(litWater, skyRefl, fresnel * 0.72h);
                color = lerp(color, _FoamColor.rgb, smoothstep(0.82h, 0.97h, input.crest) * 0.38h);
                color += mainLight.color * spec;
                color = MixFog(color, input.fogCoord);

                return half4(color, lerp(waterBase.a, 0.96h, fresnel));
            }
            ENDHLSL
        }
    }
}
