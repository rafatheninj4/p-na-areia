using PeNaAreia.Core;

namespace PeNaAreia.UI
{
    /// <summary>
    /// Regras escolhidas na tela "Jogar". O MatchMode lê isto ao abrir a cena da partida.
    /// Se ninguém escolheu nada (cena aberta direto no editor), valem os valores do Inspector.
    /// </summary>
    public static class MatchSetup
    {
        public static readonly int[] PointsOptions = { 15, 18, 21 };
        public static readonly string[] SetsOptions = { "1 set", "Melhor de 3" };
        public static readonly string[] DifficultyNames = { "Fácil", "Normal", "Difícil" };
        static readonly float[] DifficultyAccuracy = { 0.55f, 0.8f, 0.95f };

        /// <summary>Verdadeiro depois que o jogador passou pela tela "Jogar".</summary>
        public static bool HasChosen;

        public static int PointsIndex = 1; // 18 pontos, como no plano
        public static int SetsIndex = 0;
        public static int DifficultyIndex = 1;
        public static bool PartnerSetsAlone;

        public static MatchConfig ToConfig()
        {
            MatchConfig config = MatchConfig.Default;
            config.pointsPerSet = PointsOptions[PointsIndex];
            config.setsToWin = SetsIndex == 0 ? 1 : 2;
            config.decidingSetPoints = 15;
            return config;
        }

        public static float BotAccuracy() => DifficultyAccuracy[DifficultyIndex];
    }
}
