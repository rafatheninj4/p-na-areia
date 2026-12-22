// Pinta os atletas prontos com a cor da dupla e o tom de pele (usado por AtletaVisual em Graphics.Blit).
// A máscara marca o tecido principal (R), o detalhe (G) e a pele (B). A luminosidade original mantém dobras e costuras.
Shader "Hidden/PeNaAreia/PintarUniforme"
{
    Properties
    {
        _MainTex ("Textura do corpo", 2D) = "white" {}
        _Mascara ("Mascara", 2D) = "black" {}
        _CorPrincipal ("Cor principal", Color) = (0.15, 0.4, 0.95, 1)
        _CorDetalhe ("Cor de detalhe", Color) = (1, 0.5, 0.16, 1)
        _TomPele ("Fator da pele", Vector) = (1, 1, 1, 1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Mascara;
            float4 _CorPrincipal, _CorDetalhe, _TomPele;

            // Luminosidade (linear) das cores AZUL e LARANJA de Tools/Gerador3D/piloto/pintar.py
            static const float LuzPrincipal = 0.1365;
            static const float LuzDetalhe = 0.3796;

            float4 frag (v2f_img i) : SV_Target
            {
                float3 cor = tex2D(_MainTex, i.uv).rgb;
                float3 m = tex2D(_Mascara, i.uv).rgb;
                float luz = dot(cor, float3(0.3, 0.59, 0.11));
                float3 principal = _CorPrincipal.rgb * 0.8 * luz / LuzPrincipal;   // 0.8: não estoura no sol
                float3 detalhe = _CorDetalhe.rgb * luz / LuzDetalhe;
                cor = lerp(cor, cor * _TomPele.rgb, m.b);
                float3 final = cor * saturate(1 - m.r - m.g) + principal * m.r + detalhe * m.g;
                return float4(saturate(final), 1);
            }
            ENDHLSL
        }
    }
}
