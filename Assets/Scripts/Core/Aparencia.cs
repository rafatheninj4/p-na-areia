using System;

namespace PeNaAreia.Core
{
    public enum CorpoBase : byte { Masculino = 0, Feminino = 1 }

    /// <summary>
    /// Aparência de um atleta como dado puro: é isso que vai para o save e trafega no online,
    /// nunca a malha. Cabe em 8 bytes.
    /// </summary>
    [Serializable]
    public struct AparenciaAtleta : IEquatable<AparenciaAtleta>
    {
        public const int TamanhoEmBytes = 8;
        const byte Versao = 1;

        public CorpoBase corpo;
        /// <summary>ID do cabelo no catálogo de cosméticos (0 = careca).</summary>
        public ushort cabelo;
        /// <summary>Índice do tom de pele (0 a TonsDePele.Quantidade - 1).</summary>
        public byte tomPele;
        /// <summary>Cor do cabelo em RGB 0xRRGGBB. 0 = cor original da textura.</summary>
        public uint corCabelo;

        public AparenciaAtleta(CorpoBase corpo, ushort cabelo, byte tomPele = 0, uint corCabelo = 0)
        {
            this.corpo = corpo;
            this.cabelo = cabelo;
            this.tomPele = tomPele;
            this.corCabelo = corCabelo & 0xFFFFFF;
        }

        public byte[] ParaBytes()
        {
            var b = new byte[TamanhoEmBytes];
            b[0] = Versao;
            b[1] = (byte)corpo;
            b[2] = (byte)(cabelo & 0xFF);
            b[3] = (byte)(cabelo >> 8);
            b[4] = tomPele;
            b[5] = (byte)(corCabelo >> 16);
            b[6] = (byte)(corCabelo >> 8);
            b[7] = (byte)corCabelo;
            return b;
        }

        /// <summary>Lê de bytes. Devolve false se o pacote for inválido (tamanho, versão ou valores fora da faixa).</summary>
        public static bool TentarLer(byte[] b, out AparenciaAtleta aparencia)
        {
            aparencia = default;
            if (b == null || b.Length != TamanhoEmBytes || b[0] != Versao) return false;
            if (b[1] > (byte)CorpoBase.Feminino || b[4] >= TonsDePele.Quantidade) return false;
            aparencia = new AparenciaAtleta(
                (CorpoBase)b[1],
                (ushort)(b[2] | (b[3] << 8)),
                b[4],
                ((uint)b[5] << 16) | ((uint)b[6] << 8) | b[7]);
            return true;
        }

        public bool Equals(AparenciaAtleta o) =>
            corpo == o.corpo && cabelo == o.cabelo && tomPele == o.tomPele && corCabelo == o.corCabelo;

        public override bool Equals(object obj) => obj is AparenciaAtleta o && Equals(o);
        public override int GetHashCode() => ((int)corpo * 397) ^ (cabelo * 31) ^ (tomPele << 20) ^ (int)corCabelo;
    }

    /// <summary>
    /// Tons de pele como multiplicadores sobre a textura do corpo (0xRRGGBB).
    /// O índice 0 mantém a textura original.
    /// </summary>
    public static class TonsDePele
    {
        public static readonly uint[] Multiplicadores =
        {
            0xFFFFFF, 0xF2D9C4, 0xE0BC9A, 0xC99A72, 0xA87650, 0x8A5A3A, 0x6E4429, 0x55331F,
        };

        public static int Quantidade => Multiplicadores.Length;
    }
}
