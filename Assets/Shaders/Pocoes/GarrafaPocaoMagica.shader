Shader "Custom/GarrafaPocaoMagica"
{
    Properties
    {
        [Header(Cores do Liquido)]
        _ColorLight ("Cor Clara do Liquido", Color) = (0.95, 0.25, 0.12, 1)
        _ColorDark  ("Cor Escura do Liquido", Color) = (0.45, 0.05, 0.02, 1)
        [HDR] _SparkleColor ("Cor dos Brilhos (HDR)", Color) = (1.6, 1.3, 0.7, 1)

        [Header(Nivel e Ondulacao do Liquido)]
        _LiquidLevel ("Nivel do Liquido (Y local)", Float) = 0.32
        _EdgeSoftness ("Suavidade da Borda", Range(0.002, 0.08)) = 0.015
        _WaveAmp ("Amplitude da Onda", Range(0, 0.08)) = 0.018
        _WaveSpeed ("Velocidade da Onda", Range(0, 8)) = 2.6

        [Header(Efeito Magico Interno)]
        _SwirlSpeed ("Velocidade do Redemoinho", Range(0, 5)) = 1.4
        _SwirlScale ("Escala do Redemoinho", Range(2, 30)) = 11.0
        _SparkleDensity ("Densidade de Brilhos", Range(0, 1)) = 0.35
        _GlowIntensity ("Brilho Interno", Range(0.5, 3)) = 1.35

        [Header(Vidro da Garrafa)]
        _GlassColor ("Cor do Vidro Vazio", Color) = (0.72, 0.78, 0.88, 1)
        _RimColor ("Cor do Reflexo de Vidro", Color) = (0.92, 0.96, 1.0, 1)
        _RimPower ("Nitidez do Reflexo", Range(1, 8)) = 3.2
        _RimStrength ("Forca do Reflexo", Range(0, 2)) = 0.85

        [Header(Outline de Selecao)]
        [HDR] _OutlineColor ("Cor do Outline", Color) = (1.6, 1.35, 0.35, 1)
        _OutlineStrength ("Intensidade do Outline", Range(0, 1)) = 0.0
        _OutlineWidth ("Espessura do Outline", Range(0.005, 0.08)) = 0.035
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 viewDirWS   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorLight;
                float4 _ColorDark;
                float4 _SparkleColor;
                float _LiquidLevel;
                float _EdgeSoftness;
                float _WaveAmp;
                float _WaveSpeed;
                float _SwirlSpeed;
                float _SwirlScale;
                float _SparkleDensity;
                float _GlowIntensity;
                float4 _GlassColor;
                float4 _RimColor;
                float _RimPower;
                float _RimStrength;
                float4 _OutlineColor;
                float _OutlineStrength;
                float _OutlineWidth;
            CBUFFER_END

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.posOS = IN.positionOS.xyz;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                float t = _Time.y;

                // Superfície ondulada do líquido dentro da garrafa
                float wave = sin(IN.posOS.x * 14.0 + t * _WaveSpeed) * _WaveAmp
                           + cos(IN.posOS.z * 11.0 - t * (_WaveSpeed * 0.8)) * (_WaveAmp * 0.7);
                float surfaceY = _LiquidLevel + wave;
                float distToSurface = surfaceY - IN.posOS.y;
                float liquidMask = smoothstep(-_EdgeSoftness, _EdgeSoftness, distToSurface);

                // Redemoinho mágico procedural no líquido
                float ang = atan2(IN.posOS.z, IN.posOS.x);
                float swirl = sin(ang * 2.0 + IN.posOS.y * _SwirlScale - t * _SwirlSpeed)
                            * cos(IN.posOS.y * (_SwirlScale * 0.65) + t * (_SwirlSpeed * 0.7));
                float swirl01 = saturate(swirl * 0.5 + 0.5);

                float3 liquidCol = lerp(_ColorDark.rgb, _ColorLight.rgb, swirl01) * _GlowIntensity;

                // Brilhos/bolhas mágicas subindo dentro do líquido
                float3 cellPos = float3(IN.posOS.x * 18.0, IN.posOS.y * 18.0 - t * 1.4, IN.posOS.z * 18.0);
                float3 cellId = floor(cellPos);
                float3 cellUv = frac(cellPos) - 0.5;
                float rnd = Hash31(cellId);
                float sparkle = step(1.0 - _SparkleDensity, rnd) * smoothstep(0.32, 0.05, length(cellUv));
                float twinkle = 0.55 + 0.45 * sin(t * 4.0 + rnd * 25.0);
                liquidCol += _SparkleColor.rgb * sparkle * twinkle;

                // Linha luminosa (menisco) no topo do líquido
                float meniscus = exp(-abs(distToSurface) * 55.0);
                liquidCol += _ColorLight.rgb * meniscus * 0.85;

                // Parte vazia da garrafa (vidro com leve reflexo da poção)
                float3 emptyGlass = lerp(_GlassColor.rgb * 0.45, _ColorLight.rgb * 0.28, 0.35);

                // Mistura líquido + vidro
                float3 finalCol = lerp(emptyGlass, liquidCol, liquidMask);

                // Reflexo Fresnel + brilho especular de vidro em toda a garrafa
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _RimPower);
                float3 lightDir = normalize(float3(-0.4, 0.85, 0.4));
                float3 H = normalize(lightDir + V);
                float spec = pow(saturate(dot(N, H)), 32.0) * 0.65;

                finalCol += _RimColor.rgb * (fresnel * _RimStrength + spec);

                // Outline de seleção na borda frontal
                float outlineMask = smoothstep(0.60, 0.32, ndotv) * _OutlineStrength;
                finalCol = lerp(finalCol, _OutlineColor.rgb, outlineMask * 0.75);

                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        // 2º Pass: Contorno grosso (Inverted Hull) ativado apenas quando _OutlineStrength > 0
        Pass
        {
            Name "SelectionOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorLight;
                float4 _ColorDark;
                float4 _SparkleColor;
                float _LiquidLevel;
                float _EdgeSoftness;
                float _WaveAmp;
                float _WaveSpeed;
                float _SwirlSpeed;
                float _SwirlScale;
                float _SparkleDensity;
                float _GlowIntensity;
                float4 _GlassColor;
                float4 _RimColor;
                float _RimPower;
                float _RimStrength;
                float4 _OutlineColor;
                float _OutlineStrength;
                float _OutlineWidth;
            CBUFFER_END

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posOS = IN.positionOS.xyz + normalize(IN.normalOS) * (_OutlineWidth * _OutlineStrength);
                OUT.positionHCS = TransformObjectToHClip(posOS);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                clip(_OutlineStrength - 0.01);
                return half4(_OutlineColor.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
