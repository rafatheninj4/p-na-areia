using System;
using UnityEngine;

namespace PeNaAreia.Core
{
    /// <summary>Formato da partida. Tudo ajustável no Inspector do MatchMode.</summary>
    [Serializable]
    public struct MatchConfig
    {
        [Tooltip("Pontos para fechar um set")] public int pointsPerSet;
        [Tooltip("Diferença mínima para fechar o set (2 = precisa abrir 2 pontos)")] public int winBy;
        [Tooltip("Teto de pontos: quem chegar nele fecha o set mesmo sem a diferença. 0 = sem teto")] public int maxPoints;
        [Tooltip("Sets para ganhar a partida (1 = set único, 2 = melhor de 3)")] public int setsToWin;
        [Tooltip("Pontos do set de desempate (só quando setsToWin > 1)")] public int decidingSetPoints;
        [Tooltip("Troca de lado a cada X pontos somados no set. 0 = nunca")] public int switchSidesEvery;

        /// <summary>Plano do jogo: 1 set de 18 pontos.</summary>
        public static MatchConfig Default => new MatchConfig
        {
            pointsPerSet = 18,
            winBy = 2,
            maxPoints = 0,
            setsToWin = 1,
            decidingSetPoints = 15,
            switchSidesEvery = 6,
        };
    }

    [Flags]
    public enum ScoreEvent
    {
        None = 0,
        SideOut = 1,      // o saque mudou de time
        SwitchSides = 2,  // os times trocam de lado da quadra
        SetWon = 4,
        MatchWon = 8,
    }

    /// <summary>
    /// Placar de uma partida em duplas: pontos, sets, quem saca e de que lado cada time está.
    /// Times são 0 e 1; o atleta de id (time * 2 + i) é o i-ésimo do time.
    /// Saque: quem faz o ponto saca. Quando o time recupera o saque, saca o outro atleta da dupla.
    /// </summary>
    public class MatchScore
    {
        public MatchConfig Config { get; }

        readonly int[] points = new int[2];
        readonly int[] sets = new int[2];
        readonly int[] nextServer = new int[2];
        readonly int firstServingTeam;

        public int ServingTeam { get; private set; }
        /// <summary>Id do atleta que saca agora.</summary>
        public int Server => ServingTeam * 2 + nextServer[ServingTeam];
        /// <summary>Set atual, começando em 0.</summary>
        public int SetIndex { get; private set; }
        /// <summary>Lado do time 0: -1 (x negativo) ou +1.</summary>
        public int SideOfTeam0 { get; private set; } = -1;
        /// <summary>Time vencedor, ou -1 enquanto a partida não acabou.</summary>
        public int Winner { get; private set; } = -1;
        public bool IsOver => Winner >= 0;

        public MatchScore(MatchConfig config, int firstServingTeam = 0)
        {
            Config = config;
            this.firstServingTeam = firstServingTeam;
            ServingTeam = firstServingTeam;
        }

        public int Points(int team) => points[team];
        public int Sets(int team) => sets[team];
        public int SideOf(int team) => team == 0 ? SideOfTeam0 : -SideOfTeam0;
        public int TeamOnSide(int side) => side == SideOfTeam0 ? 0 : 1;

        public bool IsDecidingSet =>
            Config.setsToWin > 1 && sets[0] == Config.setsToWin - 1 && sets[1] == Config.setsToWin - 1;

        public int TargetPoints => IsDecidingSet ? Config.decidingSetPoints : Config.pointsPerSet;

        /// <summary>Verdadeiro se o próximo ponto deste time fecha o set.</summary>
        public bool IsSetPoint(int team) => !IsOver && WouldWinSet(points[team] + 1, points[1 - team]);

        /// <summary>Verdadeiro se o próximo ponto deste time fecha a partida.</summary>
        public bool IsMatchPoint(int team) => IsSetPoint(team) && sets[team] + 1 >= Config.setsToWin;

        public ScoreEvent AwardPoint(int team)
        {
            if (IsOver) return ScoreEvent.None;
            if (team != 0 && team != 1) throw new ArgumentOutOfRangeException(nameof(team));

            ScoreEvent ev = ScoreEvent.None;
            points[team]++;

            if (team != ServingTeam)
            {
                // Quem perdeu o saque troca o sacador para a próxima vez.
                nextServer[ServingTeam] = 1 - nextServer[ServingTeam];
                ServingTeam = team;
                ev |= ScoreEvent.SideOut;
            }

            if (WouldWinSet(points[team], points[1 - team]))
            {
                sets[team]++;
                ev |= ScoreEvent.SetWon;
                if (sets[team] >= Math.Max(1, Config.setsToWin))
                {
                    Winner = team;
                    return ev | ScoreEvent.MatchWon;
                }

                points[0] = points[1] = 0;
                SetIndex++;
                ServingTeam = SetIndex % 2 == 0 ? firstServingTeam : 1 - firstServingTeam;
                SideOfTeam0 = -SideOfTeam0;
                return ev | ScoreEvent.SwitchSides;
            }

            int every = Config.switchSidesEvery;
            if (every > 0 && (points[0] + points[1]) % every == 0)
            {
                SideOfTeam0 = -SideOfTeam0;
                ev |= ScoreEvent.SwitchSides;
            }

            return ev;
        }

        bool WouldWinSet(int mine, int theirs)
        {
            if (Config.maxPoints > 0 && mine >= Config.maxPoints) return true;
            return mine >= TargetPoints && mine - theirs >= Math.Max(1, Config.winBy);
        }
    }
}
