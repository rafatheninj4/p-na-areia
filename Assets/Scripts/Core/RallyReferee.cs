using UnityEngine;

namespace PeNaAreia.Core
{
    public struct RallyOutcome
    {
        public bool Ended;
        public int WinnerTeam;
        public string Reason;

        public static RallyOutcome None => new RallyOutcome { Ended = false, WinnerTeam = -1, Reason = "" };

        public static RallyOutcome Point(int winnerTeam, string reason) =>
            new RallyOutcome { Ended = true, WinnerTeam = winnerTeam, Reason = reason };
    }

    /// <summary>
    /// Árbitro de uma jogada entre dois times: aplica as regras de toque
    /// e decide quem ganha o ponto quando a bola cai. Sem MonoBehaviour,
    /// para o servidor online usar o mesmo código.
    /// </summary>
    public class RallyReferee
    {
        readonly RallyRules rules = new RallyRules();
        int sideOfTeam0 = -1;
        bool lastTouchWasServe;
        bool hitNetSinceLastTouch;

        public RallyRules Rules => rules;
        public bool InPlay { get; private set; }
        public int LastTouchTeam { get; private set; } = -1;

        public int SideOf(int team) => team == 0 ? sideOfTeam0 : -sideOfTeam0;
        public int TeamOnSide(int side) => side == sideOfTeam0 ? 0 : 1;

        /// <summary>Toques que o time já deu nesta passagem da bola pelo seu lado (0 a 3).</summary>
        public int TouchCount(int team) => rules.Side == SideOf(team) ? rules.Count : 0;

        /// <summary>Quem do time tocou por último nesta passagem, ou -1.</summary>
        public int LastPlayerOf(int team) => rules.Side == SideOf(team) ? rules.LastPlayer : -1;

        public void StartRally(int sideOfTeam0)
        {
            this.sideOfTeam0 = sideOfTeam0 < 0 ? -1 : 1;
            rules.AllowConsecutiveTouches = false;
            rules.Reset();
            InPlay = true;
            LastTouchTeam = -1;
            lastTouchWasServe = false;
            hitNetSinceLastTouch = false;
        }

        public RallyOutcome Touch(int team, int playerId, TouchKind kind)
        {
            if (!InPlay) return RallyOutcome.None;

            LastTouchTeam = team;
            lastTouchWasServe = kind == TouchKind.Saque;
            hitNetSinceLastTouch = false;

            if (kind == TouchKind.Saque)
            {
                rules.Serve(SideOf(team), playerId);
                return RallyOutcome.None;
            }

            switch (rules.RegisterTouch(SideOf(team), playerId))
            {
                case RallyFault.MaisDeTresToques: return End(1 - team, "Mais de 3 toques!");
                case RallyFault.DoisToquesSeguidos: return End(1 - team, "Dois toques seguidos!");
                default: return RallyOutcome.None;
            }
        }

        public void BallCrossedNet()
        {
            if (InPlay) rules.BallCrossedNet();
        }

        public void BallHitNet()
        {
            if (InPlay) hitNetSinceLastTouch = true;
        }

        /// <summary>A bola tocou a areia. tolerance: o raio da bola (bola na linha é dentro).</summary>
        public RallyOutcome BallLanded(Vector3 position, float tolerance)
        {
            if (!InPlay) return RallyOutcome.None;

            int landedTeam = TeamOnSide(Court.SideOf(position.x));

            if (!Court.IsInside(position, tolerance))
            {
                // Fora: perde quem tocou por último.
                int loser = LastTouchTeam >= 0 ? LastTouchTeam : landedTeam;
                return End(1 - loser, lastTouchWasServe ? "Saque fora!" : "Bola fora!");
            }

            int winner = 1 - landedTeam;
            string reason;
            if (LastTouchTeam == landedTeam)
                reason = hitNetSinceLastTouch ? "Bola na rede!" : "Não passou a rede!";
            else
                reason = lastTouchWasServe ? "Ace!" : "Ponto!";
            return End(winner, reason);
        }

        /// <summary>Encerra a jogada por algo que o árbitro não vê sozinho (ex.: demora no saque).</summary>
        public RallyOutcome Fault(int losingTeam, string reason) => End(1 - losingTeam, reason);

        RallyOutcome End(int winner, string reason)
        {
            InPlay = false;
            return RallyOutcome.Point(winner, reason);
        }
    }
}
