Shader "Hidden/PeNaAreia/Carimbo"
{
    // Carimba uma altura (metros) no mapa de marcas da areia. A nova marca cobre a antiga conforme a máscara.
    Properties { _MainTex ("Marca", 2D) = "gray" {} _Altura ("Altura", Float) = 0.05 _Forca ("Força", Float) = 1 }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Altura, _Forca;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(appdata_img v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float4 frag(V i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                return float4(((t.r - 0.5) * _Altura).xxx, t.a * _Forca);
            }
            ENDHLSL
        }
    }
}
