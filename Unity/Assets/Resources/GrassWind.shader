// ILHA FINAL - grama que balanca com o vento (built-in RP, Unity 2022.3).
// Touceiras cruzadas (cross quads) com alpha cutout; o topo da lamina
// (uv.y perto de 1) balanca com _Time + posicao mundial, a base fica fixa.
// Cor: textura procedural de laminas x gradiente base->topo x cor do
// vertice (variacao por touceira; alpha do vertice = fase do vento).
// Sem luz dinamica por pixel (barato no celular): sombreamento falso pelo
// gradiente + neblina do cenario. Fade por distancia com dither para a
// grama sumir longe sem "piscar" e economizar fill-rate.
Shader "BattleClubs/GrassWind"
{
    Properties
    {
        _MainTex ("Laminas (alpha)", 2D) = "white" {}
        _ColorBottom ("Cor da base", Color) = (0.10, 0.28, 0.08, 1)
        _ColorTop ("Cor do topo", Color) = (0.42, 0.72, 0.24, 1)
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.42
        _WindStrength ("Forca do vento", Float) = 0.45
        _WindSpeed ("Velocidade do vento", Float) = 0.8
        _FadeStart ("Fade comeca (m)", Float) = 62
        _FadeEnd ("Fade termina (m)", Float) = 105
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        LOD 100
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _ColorBottom;
            fixed4 _ColorTop;
            float _Cutoff;
            float _WindStrength;
            float _WindSpeed;
            float _FadeStart;
            float _FadeEnd;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float dist : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                // Posicao mundial antes do balanco: fase varia pelo mapa,
                // entao o vento "viaja" em ondas em vez de tudo junto.
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float bend = v.uv.y * v.uv.y; // base fixa, topo livre
                float wave = sin(_Time.y * _WindSpeed - worldPos.x * 0.18 - worldPos.z * 0.12) * 0.5 + 0.5;
                float gust = sin(_Time.y * 0.25 - worldPos.x * 0.03 - worldPos.z * 0.02) * 0.5 + 0.5;
                // Vento sempre na mesma direcao: so a forca varia, nunca volta.
                float sway = (0.35 + wave * 0.45 + gust * 0.45) * _WindStrength * bend;
                // Direcao dominante do vento: +x com um pouco de +z.
                worldPos.x += sway;
                worldPos.z += sway * 0.35;
                worldPos.y -= abs(sway) * 0.35; // arco: abaixa ao inclinar

                o.pos = UnityWorldToClipPos(worldPos);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                o.dist = distance(_WorldSpaceCameraPos, worldPos);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                // Fade longe: reduz o alpha e o cutoff recorta em dither
                // (a textura tem variacao, entao some aos poucos).
                float fade = saturate((_FadeEnd - i.dist)
                                      / max(1.0, _FadeEnd - _FadeStart));
                clip(tex.a * fade - _Cutoff);

                fixed3 grad = lerp(_ColorBottom.rgb, _ColorTop.rgb, i.uv.y);
                fixed3 col = tex.rgb * grad * i.color.rgb * 1.65;
                fixed4 outCol = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    FallBack "Mobile/VertexLit"
}
