using System;
using System.Collections.Generic;

namespace PeNaAreia.Core
{
    public enum SlotCosmetico : byte { Cabelo, Barba, Tatuagem, UniformeCima, UniformeBaixo, Acessorio, Comemoracao, Bola }
    public enum Raridade : byte { Comum, Incomum, Raro, Lendario }
    public enum TipoDesbloqueio : byte { Inicial, Nivel, Conquista }

    /// <summary>Regras de um item cosmético. Só visual: nenhum item muda atributo do atleta.</summary>
    [Serializable]
    public struct RegraCosmetico
    {
        public ushort id;
        public SlotCosmetico slot;
        public Raridade raridade;
        public TipoDesbloqueio desbloqueio;
        [UnityEngine.Tooltip("Nível necessário quando o desbloqueio é por nível")] public int nivel;
        [UnityEngine.Tooltip("ID da conquista quando o desbloqueio é por conquista (ex.: 50_sharks)")] public string conquista;
    }

    /// <summary>Progresso do jogador que libera cosméticos.</summary>
    [Serializable]
    public class ProgressoJogador
    {
        public int xp;
        public List<string> conquistas = new List<string>();

        public int Nivel => Desbloqueios.NivelPorXp(xp);
    }

    /// <summary>Desbloqueio de cosméticos jogando (XP e conquistas). Sem loja paga no lançamento.</summary>
    public static class Desbloqueios
    {
        /// <summary>XP total para chegar ao nível n (nível 1 = 0 XP). Cresce devagar: 100, 250, 450, 700...</summary>
        public static int XpParaNivel(int nivel)
        {
            if (nivel <= 1) return 0;
            int n = nivel - 1;
            return 100 * n + 25 * n * (n - 1);
        }

        public static int NivelPorXp(int xp)
        {
            int nivel = 1;
            while (XpParaNivel(nivel + 1) <= xp) nivel++;
            return nivel;
        }

        /// <summary>XP ganho numa partida: participação, pontos feitos e bônus de vitória.</summary>
        public static int XpDaPartida(bool venceu, int pontosFeitos, bool online)
        {
            int xp = 30 + 2 * Math.Max(0, pontosFeitos) + (venceu ? 40 : 0);
            return online ? xp * 3 / 2 : xp;
        }

        public static bool EstaLiberado(RegraCosmetico item, ProgressoJogador progresso)
        {
            switch (item.desbloqueio)
            {
                case TipoDesbloqueio.Inicial: return true;
                case TipoDesbloqueio.Nivel: return progresso != null && progresso.Nivel >= item.nivel;
                case TipoDesbloqueio.Conquista:
                    return progresso != null && !string.IsNullOrEmpty(item.conquista) && progresso.conquistas.Contains(item.conquista);
                default: return false;
            }
        }

        /// <summary>Itens liberados ao passar de um XP para outro (para mostrar "Novo item!" no fim da partida).</summary>
        public static List<RegraCosmetico> NovosPorNivel(IEnumerable<RegraCosmetico> catalogo, int xpAntes, int xpDepois)
        {
            int antes = NivelPorXp(xpAntes), depois = NivelPorXp(xpDepois);
            var novos = new List<RegraCosmetico>();
            foreach (RegraCosmetico item in catalogo)
                if (item.desbloqueio == TipoDesbloqueio.Nivel && item.nivel > antes && item.nivel <= depois)
                    novos.Add(item);
            return novos;
        }
    }
}
