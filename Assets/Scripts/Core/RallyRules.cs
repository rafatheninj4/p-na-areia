namespace PeNaAreia.Core
{
    public enum RallyFault
    {
        None,
        MaisDeTresToques,
        DoisToquesSeguidos,
    }

    /// <summary>
    /// Regras de toque de uma jogada: até 3 toques por lado e o mesmo atleta
    /// não pode tocar duas vezes seguidas.
    /// </summary>
    public class RallyRules
    {
        public const int MaxTouches = 3;

        /// <summary>No treino solo o atleta precisa tocar várias vezes seguidas.</summary>
        public bool AllowConsecutiveTouches { get; set; }

        public int Side { get; private set; }
        public int Count { get; private set; }
        public int LastPlayer { get; private set; } = -1;

        public RallyRules(bool allowConsecutiveTouches = false)
        {
            AllowConsecutiveTouches = allowConsecutiveTouches;
        }

        public void Reset()
        {
            Side = 0;
            Count = 0;
            LastPlayer = -1;
        }

        /// <summary>Quando a bola passa para o outro lado a contagem recomeça.</summary>
        public void BallCrossedNet() => Reset();

        /// <summary>O saque é o único toque permitido do lado de quem saca.</summary>
        public void Serve(int side, int playerId)
        {
            Side = side;
            Count = MaxTouches;
            LastPlayer = playerId;
        }

        public RallyFault RegisterTouch(int side, int playerId)
        {
            if (side != Side)
            {
                Side = side;
                Count = 0;
                LastPlayer = -1;
            }

            if (!AllowConsecutiveTouches && playerId == LastPlayer)
                return RallyFault.DoisToquesSeguidos;

            Count++;
            LastPlayer = playerId;
            return Count > MaxTouches ? RallyFault.MaisDeTresToques : RallyFault.None;
        }
    }
}
