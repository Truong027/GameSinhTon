Shader "EmberIsle/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.12, 0.62, 0.72, 0.82)
        _DeepColor ("Deep Color", Color) = (0.04, 0.24, 0.42, 0.94)
        _FoamColor ("Foam Crest Color", Color) = (0.85, 0.95, 1.0, 0.95)
        _WaveSpeed ("Wave Speed", Range(0.1, 4.0)) = 1.2
        _WaveHeight ("Wave Height", Range(0.0, 0.5)) = 0.14
        _WaveScale ("Wave Scale", Range(0.05, 1.0)) = 0.22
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

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float wave = sin(worldPos.x * _WaveScale + t) * cos(worldPos.z * _WaveScale * 0.8 + t * 1.15);
                worldPos.y += wave * _WaveHeight;

                output.positionWS = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.crest = saturate(wave * 0.5 + 0.5);
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(1.0h - saturate(viewDir.y), 2.5h);

                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + viewDir);
                half spec = pow(saturate(halfVec.y), 48.0h);

                half4 baseCol = lerp(_DeepColor, _ShallowColor, fresnel * 0.65h + input.crest * 0.35h);
                half3 color = baseCol.rgb * (0.45h + mainLight.color * 0.65h);
                color = lerp(color, _FoamColor.rgb, smoothstep(0.84h, 0.98h, input.crest) * 0.45h);
                color += mainLight.color * spec * 0.55h;
                color = MixFog(color, input.fogCoord);

                return half4(color, baseCol.a);
            }
            ENDHLSL
        }
    }
}
