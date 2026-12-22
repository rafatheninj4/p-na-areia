Shader "PeNaAreia/Ceu"
{
    // Skybox do pôr do sol. As cores e a direção do sol são escritas pelo componente IluminacaoPraia.
    Properties
    {
        _CorZenite ("Cor do zênite", Color) = (0.28, 0.36, 0.62, 1)
        _CorMeio ("Cor do meio", Color) = (0.62, 0.74, 0.86, 1)
        _CorHorizonte ("Cor do horizonte", Color) = (1.0, 0.62, 0.38, 1)
        _CorSol ("Cor do sol", Color) = (1.0, 0.55, 0.25, 1)
        _NuvemClara ("Nuvem iluminada", Color) = (1.0, 0.78, 0.62, 1)
        _NuvemEscura ("Nuvem na sombra", Color) = (0.48, 0.42, 0.55, 1)
        _DirecaoSol ("Direção para o sol", Vector) = (0, 0.2, 1, 0)
        _TamanhoSol ("Tamanho do sol", Float) = 1
        _Cobertura ("Cobertura de nuvens", Range(0, 1)) = 0.45
        _Exposicao ("Exposição", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CeuPraia.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CorZenite, _CorMeio, _CorHorizonte, _CorSol, _NuvemClara, _NuvemEscura, _DirecaoSol;
                float _TamanhoSol, _Cobertura, _Exposicao;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float3 c = PNA_Ceu(dir, normalize(_DirecaoSol.xyz), _CorZenite.rgb, _CorMeio.rgb, _CorHorizonte.rgb, _CorSol.rgb,
                                   _NuvemClara.rgb, _NuvemEscura.rgb, _TamanhoSol, _Cobertura, _Time.y, true);
                return half4(c * _Exposicao, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
