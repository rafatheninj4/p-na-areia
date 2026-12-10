using UnityEngine;

namespace PeNaAreia.Core
{
    /// <summary>
    /// Medidas da quadra de futevôlei. A rede fica no plano x = 0,
    /// cada lado vai de 0 a ±9 m em x e de -4,5 a +4,5 m em z.
    /// </summary>
    public static class Court
    {
        public const float Length = 18f;
        public const float Width = 9f;
        public const float HalfLength = Length / 2f;
        public const float HalfWidth = Width / 2f;

        /// <summary>Altura da rede (masculino). Confirmar com a regra oficial.</summary>
        public const float NetHeight = 2.2f;

        /// <summary>Faixa extra em z (além das linhas laterais) onde a rede ainda existe.</summary>
        public const float NetOverhang = 0.5f;

        /// <summary>-1 para o lado com x negativo, +1 para o lado com x positivo.</summary>
        public static int SideOf(float x) => x < 0f ? -1 : 1;

        /// <summary>Bola na linha é dentro: use o raio da bola como tolerância.</summary>
        public static bool IsInside(Vector3 p, float tolerance = 0f) =>
            Mathf.Abs(p.x) <= HalfLength + tolerance && Mathf.Abs(p.z) <= HalfWidth + tolerance;
    }
}
