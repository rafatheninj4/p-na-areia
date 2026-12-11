Shader "PeNaAreia/Mar"
{
    // Mar barato para vídeo integrado: ondas só na normal (no pixel), reflexo do mesmo céu do skybox,
    // brilho do sol, cor rasa perto da praia e espuma na arrebentação.
    Properties
    {
        _CorFunda ("Cor funda", Color) = (0.02, 0.2, 0.3, 1)
        _CorRasa ("Cor rasa", Color) = (0.07, 0.52, 0.56, 1)
        _CorEspuma ("Espuma", Color) = (0.95, 0.96, 0.95, 1)
        _LinhaPraia ("Z da linha da praia", Float) = 43
        _LarguraRasa ("Largura da água rasa", Float) = 25
        _Escala ("Escala das ondas", Float) = 0.35
        _Velocidade ("Velocidade", Float) = 1
        _Suavidade ("Suavidade", Range(0, 1)) = 0.93
        _CorZenite ("Céu: zênite", Color) = (0.28, 0.36, 0.62, 1)
        _CorHorizonte ("Céu: horizonte", Color) = (1.0, 0.62, 0.38, 1)
        _CorSol ("Céu: sol", Color) = (1.0, 0.55, 0.25, 1)
        _NuvemClara ("Céu: nuvem iluminada", Color) = (1.0, 0.78, 0.62, 1)
        _NuvemEscura ("Céu: nuvem na sombra", Color) = (0.48, 0.42, 0.55, 1)
        _Cobertura ("Céu: nuvens", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CeuPraia.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CorFunda, _CorRasa, _CorEspuma, _CorZenite, _CorHorizonte, _CorSol, _NuvemClara, _NuvemEscura;
                float _LinhaPraia, _LarguraRasa, _Escala, _Velocidade, _Suavidade, _Cobertura;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // Inclinação de uma onda senoidal (derivada da altura) na direção d.
            float2 Onda(float2 p, float2 d, float freq, float amp, float vel, float t)
            {
                float f = dot(p, d) * freq + t * vel;
                return d * cos(f) * freq * amp;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Velocidade;
                float2 p = i.posWS.xz * _Escala;
                float distancia = distance(i.posWS, _WorldSpaceCameraPos);

                // Ondas que chegam do mar (+z) para a praia, mais as de vento em várias direções.
                float2 g = 0;
                g += Onda(p, normalize(float2(0.1, -1.0)), 0.55, 0.30, 1.1, t);
                g += Onda(p, normalize(float2(0.6, -0.8)), 1.30, 0.10, 1.7, t);
                g += Onda(p, normalize(float2(-0.7, -0.7)), 2.10, 0.06, 2.3, t);
                g += Onda(p, normalize(float2(0.9, 0.3)), 3.70, 0.03, 3.1, t);
                float2 rp = p * 2.7 + float2(t * 0.21, -t * 0.17);
                g += (float2(PNA_Ruido(rp + float2(0.1, 0)), PNA_Ruido(rp + float2(0, 0.1))) - 0.5) * 0.25;
                // Longe, as ondas viram um espelho calmo (evita serrilhado).
                g *= lerp(1.0, 0.25, saturate(distancia / 250.0));
                float3 n = normalize(float3(-g.x, 1.0, -g.y));

                float3 v = normalize(_WorldSpaceCameraPos - i.posWS);
                float3 r = reflect(-v, n);
                r.y = abs(r.y);

                Light luz = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                float3 sol = luz.direction;

                float3 reflexo = PNA_Ceu(normalize(r), sol, _CorZenite.rgb, _CorHorizonte.rgb, _CorSol.rgb,
                                         _NuvemClara.rgb, _NuvemEscura.rgb, 1.0, _Cobertura * 0.6, _Time.y, false);

                // Cor da água: rasa e esverdeada perto da areia, funda longe.
                float dPraia = i.posWS.z - _LinhaPraia;
                float raso = saturate(1.0 - dPraia / _LarguraRasa);
                float3 agua = lerp(_CorFunda.rgb, _CorRasa.rgb, raso * raso);
                float difusa = saturate(dot(n, sol)) * 0.5 + 0.5;
                agua *= difusa * (luz.color * 0.35 + 0.65 * _CorHorizonte.rgb) * lerp(0.6, 1.0, luz.shadowAttenuation);

                // Fresnel (Schlick) com F0 da água.
                float fres = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float3 c = lerp(agua, reflexo, fres);

                // Brilho do sol (Blinn-Phong bem fechado vira as faíscas no bloom).
                float3 h = normalize(sol + v);
                float pot = exp2(10.0 * _Suavidade + 1.0);
                c += luz.color * pow(saturate(dot(n, h)), pot) * 6.0 * luz.shadowAttenuation;

                // Espuma: faixa da arrebentação que vai e volta, recortada por ruído.
                float vaiVolta = sin(t * 0.6) * 0.8 + sin(t * 1.3 + 1.7) * 0.4;
                float faixa = 1.0 - saturate(abs(dPraia - 1.0 - vaiVolta) / 2.2);
                float faixa2 = 1.0 - saturate(abs(dPraia - 6.0 - vaiVolta * 1.6) / 1.2);
                float corte = PNA_Fbm(i.posWS.xz * float2(0.35, 0.9) + float2(t * 0.15, t * 0.05));
                float espuma = saturate(faixa * 1.4 - (1.0 - corte) * 0.9) + saturate(faixa2 - (1.0 - corte) * 1.2) * 0.6;
                espuma = saturate(espuma + saturate(1.0 - dPraia / 0.6));
                float3 corEspuma = _CorEspuma.rgb * (luz.color * 0.6 * luz.shadowAttenuation + _CorHorizonte.rgb * 0.45);
                c = lerp(c, corEspuma, espuma * 0.9);

                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; };
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; };
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 frag() : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
