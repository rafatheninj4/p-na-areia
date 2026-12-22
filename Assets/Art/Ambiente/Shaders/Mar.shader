Shader "PeNaAreia/Mar"
{
    // Mar barato para vídeo integrado: ondas só na normal (no pixel), reflexo do mesmo céu do skybox, brilho do sol,
    // cor rasa perto da praia e espuma na arrebentação. A onda que ficaria menor que um pixel some e vira aspereza:
    // sem isso, o mar de longe fica listrado.
    Properties
    {
        _CorFunda ("Cor funda", Color) = (0.03, 0.24, 0.34, 1)
        _CorRasa ("Cor rasa", Color) = (0.16, 0.55, 0.55, 1)
        _CorEspuma ("Espuma", Color) = (0.95, 0.96, 0.95, 1)
        _LarguraRasa ("Largura da água rasa", Float) = 30
        _Velocidade ("Velocidade", Float) = 1
        _Suavidade ("Suavidade", Range(0, 1)) = 0.93
        _CorZenite ("Céu: zênite", Color) = (0.28, 0.36, 0.62, 1)
        _CorMeio ("Céu: meio", Color) = (0.62, 0.74, 0.86, 1)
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
                float4 _CorFunda, _CorRasa, _CorEspuma, _CorZenite, _CorMeio, _CorHorizonte, _CorSol, _NuvemClara, _NuvemEscura;
                float _LarguraRasa, _Velocidade, _Suavidade, _Cobertura;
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

            // Soma a g a inclinação de uma onda (direção, comprimento em metros, inclinação, velocidade) e a perdido o que não coube no pixel.
            void Onda(float2 p, float torto, float2 d, float comprimento, float incl, float vel, float t, inout float2 g, inout float perdido)
            {
                float k = 6.2832 / comprimento;
                d = normalize(d);
                float f = dot(p, d) * k + t * vel + torto * (1.0 + comprimento * 0.06) + PNA_Ruido(p * k * 0.13 + comprimento) * 4.0;
                float cabe = 1.0 - smoothstep(0.7, 2.6, max(abs(ddx(f)), abs(ddy(f))));
                g += d * cos(f) * incl * cabe;
                perdido += incl * (1.0 - cabe);
            }

            // Uma linha de arrebentação a c metros da beira, com trechos sem onda.
            float Arrebentacao(float x, float dPraia, float vaiVem, float corte, float c, float largura, float forca)
            {
                float centro = c + vaiVem + (PNA_Ruido(float2(x * 0.05 + c, c)) - 0.5) * 7.0 + (PNA_Ruido(float2(x * 0.21 + c, 7.0)) - 0.5) * 2.0;
                largura *= 0.5 + PNA_Ruido(float2(x * 0.13, c * 1.7));
                float faixa = saturate(1.0 - abs(dPraia - centro) / largura);
                return saturate(faixa * forca * 2.3 - (1.0 - corte) * 1.15) * smoothstep(0.42, 0.66, PNA_Ruido(float2(x * 0.045 + c * 3.1, c)));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Velocidade;
                float2 p = i.posWS.xz;

                // Ondulação que chega na praia e ondas de vento, com as cristas entortadas por ruído.
                float2 g = 0;
                float perdido = 0, torto = PNA_Ruido(p * 0.05) * 5.0;
                Onda(p, torto, float2(0.08, -1.0), 21.0, 0.050, 0.9, t, g, perdido);
                Onda(p, torto, float2(0.35, -1.0), 11.0, 0.055, 1.3, t, g, perdido);
                Onda(p, torto, float2(-0.5, -1.0), 6.3, 0.060, 1.8, t, g, perdido);
                Onda(p, torto, float2(0.8, -0.7), 3.7, 0.060, 2.4, t, g, perdido);
                Onda(p, torto, float2(-0.9, -0.5), 2.1, 0.050, 3.1, t, g, perdido);
                Onda(p, torto, float2(0.2, -1.0), 1.2, 0.045, 4.0, t, g, perdido);
                float3 n = normalize(float3(-g.x, 1.0, -g.y));

                float3 v = normalize(_WorldSpaceCameraPos - i.posWS);
                float nv = saturate(dot(n, v));
                // Água mexida reflete, na média, um céu mais alto do que um espelho refletiria.
                float3 r = reflect(-v, n);
                r.y = abs(r.y) + 0.10 + perdido * 0.35;

                Light luz = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                float3 sol = luz.direction;
                float3 reflexo = PNA_Ceu(normalize(r), sol, _CorZenite.rgb, _CorMeio.rgb, _CorHorizonte.rgb, _CorSol.rgb,
                                         _NuvemClara.rgb, _NuvemEscura.rgb, 1.0, _Cobertura * 0.6, _Time.y, false);

                // Cor da água: esverdeada perto da areia, funda longe.
                float dPraia = p.y - PNA_LinhaDaAgua(p.x);
                float raso = saturate(1.0 - dPraia / _LarguraRasa);
                float3 agua = lerp(_CorFunda.rgb, _CorRasa.rgb, raso * raso);
                agua *= (saturate(dot(n, sol)) * 0.5 + 0.6) * (luz.color * 0.30 + 0.5 * _CorHorizonte.rgb) * lerp(0.6, 1.0, luz.shadowAttenuation);

                // Fresnel (Schlick) com F0 da água, mais fraco onde a superfície é áspera.
                float fres = (0.02 + 0.98 * pow(1.0 - nv, 5.0)) / (1.0 + perdido * 2.2);
                float3 c = lerp(agua, reflexo, min(fres, 0.75));

                // Brilho do sol (as faíscas ganham o bloom).
                float3 h = normalize(sol + v);
                c += luz.color * pow(saturate(dot(n, h)), exp2(8.0 * _Suavidade)) * 1.6 * luz.shadowAttenuation;

                // Espuma: a língua d'água na beira, que vai e volta, e duas linhas de arrebentação.
                float vaiVem = sin(t * 0.6) * 0.8;
                float corte = PNA_Fbm(float2(p.x * 0.35 + t * 0.15, p.y * 0.9));
                float espuma = saturate(saturate(1.0 - abs(dPraia - 0.2 - vaiVem) / 1.6) * 2.9 - (1.0 - corte) * 1.15);
                espuma += Arrebentacao(p.x, dPraia, vaiVem, corte, 7.5, 2.4, 1.0);
                espuma += Arrebentacao(p.x, dPraia, vaiVem, corte, 18.0, 2.8, 0.9);
                espuma = saturate(espuma * lerp(0.55, 1.25, PNA_Ruido(p * float2(1.7, 2.6))));
                float3 corEspuma = _CorEspuma.rgb * (luz.color * 0.38 * luz.shadowAttenuation + _CorHorizonte.rgb * 0.30);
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
