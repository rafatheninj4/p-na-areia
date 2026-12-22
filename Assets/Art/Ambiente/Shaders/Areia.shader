Shader "PeNaAreia/Areia"
{
    // Areia da praia inteira num material só: textura misturada em duas escalas (não se vê a repetição),
    // relevo de grão de perto, faixa molhada perto do mar e as pegadas e covas da partida (MarcasAreia.cs).
    Properties
    {
        _BaseMap ("Cor", 2D) = "white" {}
        [Normal] _BumpMap ("Relevo", 2D) = "bump" {}
        [Normal] _GraoMap ("Grão", 2D) = "bump" {}
        _BaseColor ("Tom", Color) = (1, 1, 1, 1)
        _Tamanho ("Tamanho da textura (m)", Float) = 5
        _Relevo ("Força do relevo", Range(0, 2)) = 1
        _Grao ("Força do grão", Range(0, 2)) = 0.6
        _Marcas ("Força das pegadas", Range(0, 3)) = 1
        _ZSeca ("Z onde começa a umidade", Float) = 29
        _ZMolhada ("Z já encharcado", Float) = 41.5
        _CorMolhada ("Tom molhado", Color) = (0.55, 0.50, 0.45, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "CeuPraia.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor, _CorMolhada;
            float _Tamanho, _Relevo, _Grao, _Marcas, _ZSeca, _ZMolhada;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_GraoMap); SAMPLER(sampler_GraoMap);
            TEXTURE2D(_PNA_MarcasTex); SAMPLER(sampler_PNA_MarcasTex);
            float4 _PNA_MarcasArea;   // x mínimo, z mínimo, 1/largura, 1/profundidade (tudo 0 = sem marcas)
            float4 _PNA_MarcasPasso;  // 1/resolução em u e v, metros por texel em x e z

            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Marca(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_PNA_MarcasTex, sampler_PNA_MarcasTex, uv, 0).r; }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.posWS.xz;
                float dist = distance(i.posWS, _WorldSpaceCameraPos);

                // Duas amostras: a segunda girada e em outra escala, misturadas por manchas largas.
                float2 uvA = p / _Tamanho;
                const float c = 0.8290, s = 0.5592; // 34 graus
                float2 uvB = float2(c * p.x - s * p.y, s * p.x + c * p.y) / (_Tamanho * 1.37) + 0.37;
                float m = smoothstep(0.35, 0.65, PNA_Ruido(p * 0.23) * 0.65 + PNA_Ruido(p * 0.71 + 9.2) * 0.35);
                half3 cor = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA).rgb, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvB).rgb, m);
                half2 nA = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvA)).xy;
                half2 nB = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvB)).xy;
                nB = half2(c * nB.x + s * nB.y, -s * nB.x + c * nB.y); // volta para o eixo do mundo
                half2 n = lerp(nA, nB, m) * _Relevo;
                half2 grao = UnpackNormal(SAMPLE_TEXTURE2D(_GraoMap, sampler_GraoMap, p * 2.3)).xy;
                n += grao * _Grao * saturate(1.0 - dist / 14.0);

                // Variação larga de tom, para a praia não ficar chapada de longe.
                cor *= _BaseColor.rgb * lerp(0.90, 1.07, PNA_Ruido(p * 0.055) * 0.6 + PNA_Ruido(p * 0.17 + 3.1) * 0.4);

                // Pegadas e covas da partida.
                half fundo = 0;
                if (_PNA_MarcasArea.z > 0)
                {
                    float2 uvM = (p - _PNA_MarcasArea.xy) * _PNA_MarcasArea.zw;
                    if (all(uvM > 0.002) && all(uvM < 0.998))
                    {
                        float2 e = _PNA_MarcasPasso.xy;
                        half hx = Marca(uvM + float2(e.x, 0)) - Marca(uvM - float2(e.x, 0));
                        half hy = Marca(uvM + float2(0, e.y)) - Marca(uvM - float2(0, e.y));
                        half h = Marca(uvM);
                        half2 g = half2(hx / (2.0 * _PNA_MarcasPasso.z), hy / (2.0 * _PNA_MarcasPasso.w));
                        n = lerp(n, n * 0.45, saturate(abs(h) * 90.0)) - g * _Marcas;
                        fundo = saturate(-h * 45.0);
                        cor *= 1.0 - fundo * 0.20;
                    }
                }

                // Umidade: borda irregular, areia escura, lisa e quase espelhada perto da água.
                float borda = (PNA_Ruido(p * float2(0.12, 0.3)) - 0.5) * 5.0 + (PNA_Ruido(p * float2(0.5, 0.9)) - 0.5) * 1.2;
                half umido = smoothstep(_ZSeca, _ZMolhada, p.y + 43.0 - PNA_LinhaDaAgua(p.x) + borda);
                cor = lerp(cor, cor * _CorMolhada.rgb, smoothstep(0.0, 0.8, umido));
                n *= lerp(1.0, 0.18, umido);

                float3 N = normalize(i.normalWS);
                N = normalize(float3(N.x + n.x, N.y, N.z + n.y));

                InputData d = (InputData)0;
                d.positionWS = i.posWS;
                d.positionCS = i.positionCS;
                d.normalWS = N;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.posWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.posWS);
                d.fogCoord = i.fog;
                d.bakedGI = SampleSH(N);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData sup = (SurfaceData)0;
                sup.albedo = cor;
                sup.smoothness = lerp(0.06, 0.80, umido * umido);
                sup.occlusion = 1.0 - fundo * 0.35;
                sup.normalTS = half3(0, 0, 1);
                sup.alpha = 1;
                half4 r = UniversalFragmentPBR(d, sup);
                // Filme de água: a areia encharcada espelha o horizonte (a cor da neblina) quando vista de raspão.
                r.rgb = lerp(r.rgb, unity_FogColor.rgb, umido * umido * 0.7 * pow(1.0 - saturate(d.viewDirectionWS.y), 5.0));
                r.rgb = MixFog(r.rgb, i.fog);
                return half4(r.rgb, 1);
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
            float4 vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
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
            struct V { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(Attributes v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
