Shader "Custom/FumacaPocaoRuim"
{
    Properties
    {
        [Header(Cores da Fumaca)]
        _ColorClaro ("Cor Clara da Fumaca", Color) = (0.34, 0.30, 0.42, 1)
        _ColorEscuro ("Cor Escura da Fumaca", Color) = (0.035, 0.03, 0.05, 1)

        [Header(Forma Procedural)]
        _NoiseScale ("Escala do Ruido", Range(0.5, 8)) = 2.5
        _NoiseSpeed ("Velocidade do Ruido", Range(0, 2)) = 0.35
        _DissolveSoftness ("Suavidade das Bordas", Range(0.05, 1)) = 0.45
        _Density ("Densidade", Range(0, 2)) = 0.9
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorClaro;
                float4 _ColorEscuro;
                float _NoiseScale;
                float _NoiseSpeed;
                float _DissolveSoftness;
                float _Density;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                return ValueNoise(p) * 0.55
                     + ValueNoise(p * 2.03 + 13.1) * 0.30
                     + ValueNoise(p * 4.01 + 7.7) * 0.15;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv * 2.0 - 1.0;
                float radial = saturate(1.0 - dot(centered, centered));

                float2 noiseUV = IN.uv * _NoiseScale
                    + float2(_Time.y * _NoiseSpeed * 0.31, -_Time.y * _NoiseSpeed);
                float n1 = Fbm(noiseUV);
                float n2 = Fbm(noiseUV * 1.7 - _Time.y * _NoiseSpeed * 0.5);

                float wisps = smoothstep(0.18, 0.82, n1 * 0.7 + n2 * 0.3);
                float edge = smoothstep(0.0, _DissolveSoftness, radial);
                float bottomFade = smoothstep(0.02, 0.22, IN.uv.y);

                float alpha = edge * bottomFade * (0.22 + wisps * 0.78)
                    * IN.color.a * _Density;

                float3 col = lerp(_ColorEscuro.rgb, _ColorClaro.rgb,
                    saturate(wisps * 0.85 + (1.0 - radial) * 0.15));
                col *= IN.color.rgb;

                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
