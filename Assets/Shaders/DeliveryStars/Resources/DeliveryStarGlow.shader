// Shader procedural aditivo para estrelas de entrega (sem textura, 1 draw call, compatível com URP e Built-in).
Shader "Custom/DeliveryStarGlow"
{
    Properties
    {
        _Intensity ("Intensidade (HDR)", Range(0.5, 8)) = 2.4
        _InnerRadius ("Raio Interno da Estrela", Range(0.15, 0.5)) = 0.32
        _OuterRadius ("Raio Externo da Estrela", Range(0.5, 1.0)) = 0.88
        _Softness ("Suavidade da Borda", Range(0.02, 0.3)) = 0.12
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : COLOR;
                float2 uv    : TEXCOORD0;
            };

            float _Intensity;
            float _InnerRadius;
            float _OuterRadius;
            float _Softness;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);

                // Ângulo ajustado para uma ponta apontar para cima (2*PI / 5 = 1.25663706)
                float a = atan2(p.y, p.x) + 1.5707963;
                float starWave = abs(frac(a * 0.7957747) - 0.5) * 2.0; // 1 / 1.25663706 = 0.7957747
                float starRadius = lerp(_InnerRadius, _OuterRadius, pow(starWave, 1.35));

                float starShape = smoothstep(starRadius, starRadius - _Softness, r);
                float core = saturate(1.0 - r * 2.3);
                core *= core;

                float alpha = saturate(starShape + core * 0.45) * i.color.a;
                float3 col = lerp(i.color.rgb, float3(1.0, 1.0, 1.0), core * 0.5);

                return fixed4(col * _Intensity, alpha);
            }
            ENDCG
        }
    }
}
