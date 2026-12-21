// ILHA FINAL - agua do mar realista (built-in RP, Unity 2022.3).
// Cor por "profundidade" aproximada: distancia radial ao centro da ilha
// (perto da costa = turquesa claro e transparente; longe = azul fundo).
// Base de cor/espuma: FOTO REAL aerial_beach_01 (Poly Haven CC0 2K,
// baixada no CI como water_diff/water_nor) rolando devagar em duas
// camadas, misturada com o turquesa por profundidade. Nada de linha
// desenhada: a espuma vem do branco real da foto. Sem a foto
// (_PhotoStrength=0), volta o comportamento anterior (turquesa +
// espuma por ruido). Ondas: normal da foto + procedural, brilho do sol.
Shader "BattleClubs/Water"
{
    Properties
    {
        _ShallowColor ("Cor raso (turquesa)", Color) = (0.18, 0.72, 0.72, 0.55)
        _DeepColor ("Cor fundo (azul)", Color) = (0.02, 0.28, 0.48, 0.92)
        _FoamColor ("Cor da espuma", Color) = (1, 1, 1, 1)
        _ShoreRadius ("Raio da costa (m)", Float) = 188
        _DeepRadius ("Raio do fundo (m)", Float) = 265
        _WaveSpeed ("Velocidade das ondas", Float) = 1.0
        _WaveScale ("Escala das ondas", Float) = 0.35
        _FoamWidth ("Largura da espuma (m)", Float) = 14
        _SpecPower ("Brilho do sol (potencia)", Float) = 220
        _SpecStrength ("Brilho do sol (forca)", Float) = 1.2
        _MainTex ("Foto real da praia (aerial_beach_01)", 2D) = "white" {}
        _BumpMap ("Normal da foto", 2D) = "bump" {}
        _PhotoStrength ("Forca da foto real", Range(0,1)) = 0
        _PhotoScale ("Escala da foto (1/m)", Float) = 0.012
        _ScrollSpeed ("Rolagem da foto", Float) = 0.0025
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _ShallowColor;
            fixed4 _DeepColor;
            fixed4 _FoamColor;
            float _ShoreRadius;
            float _DeepRadius;
            float _WaveSpeed;
            float _WaveScale;
            float _FoamWidth;
            float _SpecPower;
            float _SpecStrength;
            sampler2D _MainTex;
            sampler2D _BumpMap;
            float _PhotoStrength;
            float _PhotoScale;
            float _ScrollSpeed;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityWorldToClipPos(o.worldPos);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // Ruido barato e estavel (hash senoidal) para quebrar a espuma.
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.worldPos.xz;
                float t = _Time.y * _WaveSpeed;
                float dist = length(p); // distancia ao centro da ilha

                // Profundidade aproximada: 0 na costa, 1 no fundo.
                float depth = saturate((dist - _ShoreRadius) /
                                       max(_DeepRadius - _ShoreRadius, 1.0));
                depth = depth * depth * (3.0 - 2.0 * depth);
                fixed4 col = lerp(_ShallowColor, _DeepColor, depth);

                // Foto real rolando devagar: duas camadas em sentidos
                // opostos para nao parecer um desenho deslizando.
                float2 photoUV = p * _PhotoScale;
                float2 scroll = float2(0.8, 0.6) * (t * _ScrollSpeed);
                fixed3 photoA = tex2D(_MainTex, photoUV + scroll).rgb;
                fixed3 photoB = tex2D(_MainTex, photoUV * 1.7 - scroll * 0.7).rgb;
                fixed3 photo = (photoA + photoB) * 0.5;
                float photoLum = dot(photo, float3(0.299, 0.587, 0.114));
                float photoSat = max(photo.r, max(photo.g, photo.b))
                               - min(photo.r, min(photo.g, photo.b));
                // Detalhe real da foto modulando a cor (ondas/escuridao),
                // mais forte no raso, discreto no fundo.
                float detailMix = _PhotoStrength * lerp(0.65, 0.30, depth);
                col.rgb *= lerp(1.0, 0.72 + photoLum * 0.62, detailMix);
                // Tom real da foto (turquesa/areia molhada) no raso.
                col.rgb = lerp(col.rgb, photo * float3(0.55, 0.95, 1.0),
                               _PhotoStrength * (1.0 - depth) * 0.35);

                // Normal das ondas: duas direcoes cruzadas + detalhe fino.
                float2 d1 = float2(0.8, 0.6), d2 = float2(-0.5, 0.85);
                float ph1 = dot(p, d1) * _WaveScale + t * 1.6;
                float ph2 = dot(p, d2) * _WaveScale * 1.7 - t * 1.1;
                float ph3 = dot(p, float2(0.2, -1.0)) * _WaveScale * 4.0 + t * 2.6;
                float2 grad = d1 * cos(ph1) * 0.10
                            + d2 * cos(ph2) * 0.07
                            + float2(0.2, -1.0) * cos(ph3) * 0.035;
                float3 normal = normalize(float3(-grad.x, 1.0, -grad.y));
                // Relevo real da foto (normal map rolando junto).
                float3 photoNormal = UnpackNormal(
                    tex2D(_BumpMap, photoUV + scroll));
                normal = normalize(lerp(normal,
                    normalize(float3(photoNormal.x, 1.6, photoNormal.y)),
                    _PhotoStrength * 0.55));

                // Brilho especular do sol sobre as ondas.
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 halfDir = normalize(lightDir + viewDir);
                float spec = pow(saturate(dot(normal, halfDir)), _SpecPower)
                             * _SpecStrength;
                // Fresnel: mais reflexo olhando de rasante.
                float fresnel = pow(1.0 - saturate(dot(normal, viewDir)), 3.0);
                col.rgb += _LightColor0.rgb * spec;
                col.rgb = lerp(col.rgb, float3(0.55, 0.75, 0.88), fresnel * 0.35);
                col.a = saturate(col.a + fresnel * 0.25);

                // Espuma na beira: faixa que viaja para a praia (seno no
                // raio - tempo) quebrada por ruido animado; forte colada
                // na costa, some para o fundo.
                float shoreBand = saturate(1.0 - (dist - _ShoreRadius) / _FoamWidth);
                float breakUp = noise(p * 0.55 + float2(t * 0.35, -t * 0.22)) * 0.6
                              + noise(p * 1.6 - float2(t * 0.5, t * 0.3)) * 0.4;
                // Espuma = branco real da foto (claro e pouco saturado),
                // rolando com ela; sem foto, so o ruido de antes.
                float photoFoam = smoothstep(0.52, 0.85, photoLum)
                                * saturate(1.0 - photoSat * 2.2)
                                * _PhotoStrength;
                float foam = shoreBand * saturate(
                    breakUp * 0.65 + photoFoam * 0.9 - 0.35 * (1.0 - _PhotoStrength));
                foam = max(foam, photoFoam * lerp(0.55, 0.12, depth)
                                 * (0.5 + breakUp * 0.5));
                // Linha de espuma colada na areia, sempre presente.
                foam = max(foam, saturate(1.0 - abs(dist - _ShoreRadius) / 3.5)
                                  * (0.45 + breakUp * 0.55));
                col.rgb = lerp(col.rgb, _FoamColor.rgb, saturate(foam));
                col.a = saturate(col.a + foam * 0.9);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}
