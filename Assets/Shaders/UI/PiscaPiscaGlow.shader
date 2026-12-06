Shader "UI/PiscaPiscaGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Speed ("Velocidade do Brilho", Range(0.2, 8.0)) = 2.4
        _Intensity ("Intensidade do Brilho", Range(0.0, 3.0)) = 1.35
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Speed;
            float _Intensity;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, IN.texcoord) * IN.color;

                // Atua apenas na faixa superior onde ficam os pisca-piscas
                float topMask = smoothstep(0.75, 0.85, IN.texcoord.y);

                // Isola apenas os pontos luminosos das lâmpadas
                float lum = dot(col.rgb, float3(0.299, 0.587, 0.114));
                float bulbMask = smoothstep(0.66, 0.94, lum);

                // Pisca suave e orgânico ao longo do fio
                float waveA = 0.5 + 0.5 * sin(_Time.y * _Speed + IN.texcoord.x * 29.0);
                float waveB = 0.5 + 0.5 * sin(_Time.y * (_Speed * 0.71) - IN.texcoord.x * 17.0 + 1.4);
                float twinkle = lerp(0.12, 1.0, waveA * waveB);

                fixed3 glow = col.rgb * bulbMask * topMask * twinkle * _Intensity;
                return fixed4(glow, 1.0);
            }
            ENDCG
        }
    }
}
