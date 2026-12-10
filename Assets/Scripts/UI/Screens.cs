using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.UI
{
    /// <summary>Menu principal: Jogar, Treino, Meu Atleta (em breve), Configurações, Sair.</summary>
    public sealed class MainScreen : MenuScreen
    {
        public override string Title => "PÉ NA AREIA";
        public override string Subtitle => "Futevôlei 3D";
        public override bool AlignLeft => true;
        public override bool DimBackground => false;
        public override float PanelWidth => 680f;

        protected override void Build()
        {
            MenuPage p = SinglePage();
            p.Rows.Add(MenuRow.Button("Jogar", () => Router.Push(new PlayScreen()), "Partida 2x2 com você e um parceiro bot contra dois bots."));
            p.Rows.Add(MenuRow.Button("Treino", () => GameFlow.LoadScene(GameFlow.TrainingScene), "Recepção e saque sem pressão de placar."));
            p.Rows.Add(MenuRow.Disabled("Meu Atleta", "Cabelo, barba, roupa e visual do atleta chegam quando a arte estiver pronta."));
            p.Rows.Add(MenuRow.Button("Configurações", () => Router.Push(new SettingsScreen())));
            p.Rows.Add(MenuRow.Button("Sair", () => Router.Push(new ConfirmScreen("Sair do jogo?", "Você volta para o desktop.", "Sair", GameFlow.QuitGame))));
        }

        // No menu principal, voltar não faz nada: só "Sair" fecha o jogo.
        public override void OnCancel() { }
    }

    /// <summary>Escolha das regras e início da partida local.</summary>
    public sealed class PlayScreen : MenuScreen
    {
        public override string Title => "Jogar";
        public override string Subtitle => "Partida local 2x2";

        protected override void Build()
        {
            MenuPage p = SinglePage();
            p.Rows.Add(MenuRow.Button("Começar partida", () =>
            {
                MatchSetup.HasChosen = true;
                GameFlow.LoadScene(GameFlow.MatchScene);
            }));
            p.Rows.Add(MenuRow.Choice("Pontos por set", new[] { "15", "18", "21" },
                () => MatchSetup.PointsIndex, i => MatchSetup.PointsIndex = i, "O set termina com 2 pontos de diferença."));
            p.Rows.Add(MenuRow.Choice("Sets", MatchSetup.SetsOptions,
                () => MatchSetup.SetsIndex, i => MatchSetup.SetsIndex = i, "Na melhor de 3, o set decisivo vai até 15."));
            p.Rows.Add(MenuRow.Choice("Bots", MatchSetup.DifficultyNames,
                () => MatchSetup.DifficultyIndex, i => MatchSetup.DifficultyIndex = i, "Só muda a precisão dos adversários."));
            p.Rows.Add(MenuRow.Toggle("Parceiro levanta sozinho",
                () => MatchSetup.PartnerSetsAlone, v => MatchSetup.PartnerSetsAlone = v, "Ligado: você só domina e ataca. Na partida, T liga e desliga."));
            p.Rows.Add(MenuRow.Disabled("Sala privada com código", "Online chega na próxima fase."));
            p.Rows.Add(MenuRow.Disabled("Ranqueado", "Depois do lançamento."));
        }
    }

    /// <summary>Configurações em abas: Jogo, Vídeo, Áudio e Controles.</summary>
    public sealed class SettingsScreen : MenuScreen
    {
        public override string Title => "Configurações";

        static void Changed()
        {
            GameSettings.Apply();
            GameSettings.Save();
        }

        protected override void Build()
        {
            MenuPage game = AddPage("Jogo");
            game.Rows.Add(MenuRow.Toggle("Dicas de controle na tela", () => GameSettings.ShowControlHints,
                v => { GameSettings.ShowControlHints = v; Changed(); }, "Mostra a linha de botões no rodapé do jogo."));
            game.Rows.Add(MenuRow.Button("Restaurar padrões", () =>
            {
                GameSettings.ResetToDefaults();
                Changed();
            }, "Volta jogo, vídeo e áudio ao padrão."));

            MenuPage video = AddPage("Vídeo");
            video.Rows.Add(MenuRow.Choice("Qualidade", QualitySettings.names,
                () => GameSettings.QualityLevel, i => { GameSettings.QualityLevel = i; Changed(); }));
            video.Rows.Add(MenuRow.Toggle("Tela cheia", () => GameSettings.Fullscreen,
                v => { GameSettings.Fullscreen = v; Changed(); }, "No editor da Unity isto só vale no jogo compilado."));
            video.Rows.Add(MenuRow.Toggle("V-Sync", () => GameSettings.VSync,
                v => { GameSettings.VSync = v; Changed(); }, "Com V-Sync ligado o limite de FPS é ignorado."));
            video.Rows.Add(MenuRow.Choice("Limite de FPS",
                new[] { GameSettings.FpsLabel(0), GameSettings.FpsLabel(1), GameSettings.FpsLabel(2), GameSettings.FpsLabel(3) },
                () => GameSettings.FpsIndex, i => { GameSettings.FpsIndex = i; Changed(); }));

            MenuPage audio = AddPage("Áudio");
            audio.Rows.Add(MenuRow.Slider("Volume geral", () => GameSettings.MasterVolume, v => { GameSettings.MasterVolume = v; Changed(); }));
            audio.Rows.Add(MenuRow.Slider("Música", () => GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; Changed(); },
                0.1f, "Guardado para quando o jogo tiver música."));
            audio.Rows.Add(MenuRow.Slider("Efeitos", () => GameSettings.EffectsVolume, v => { GameSettings.EffectsVolume = v; Changed(); },
                0.1f, "Guardado para quando o jogo tiver efeitos sonoros."));

            MenuPage controls = AddPage("Controles");
            controls.Rows.Add(MenuRow.Info("Mover / mirar", "WASD, setas ou analógico"));
            controls.Rows.Add(MenuRow.Info("Correr", "Shift ou RT"));
            controls.Rows.Add(MenuRow.Info("Dominar", "J ou A"));
            controls.Rows.Add(MenuRow.Info("Levantar", "K ou X"));
            controls.Rows.Add(MenuRow.Info("Cabecear", "L ou Y"));
            controls.Rows.Add(MenuRow.Info("Atacar / Sacar", "Espaço ou B"));
            controls.Rows.Add(MenuRow.Info("Pausar", "Esc ou Start"));
            controls.Rows.Add(MenuRow.Info("Remapear botões", "em breve"));
        }

        public override void OnCancel()
        {
            GameSettings.Save();
            base.OnCancel();
        }
    }

    /// <summary>Pergunta de confirmação. O foco começa em "Cancelar", o botão seguro.</summary>
    public sealed class ConfirmScreen : MenuScreen
    {
        readonly string title, message, confirmLabel;
        readonly System.Action onConfirm;

        public ConfirmScreen(string title, string message, string confirmLabel, System.Action onConfirm)
        {
            this.title = title;
            this.message = message;
            this.confirmLabel = confirmLabel;
            this.onConfirm = onConfirm;
        }

        public override string Title => title;
        public override string Subtitle => message;
        public override float PanelWidth => 640f;

        protected override void Build()
        {
            MenuPage p = SinglePage();
            p.Rows.Add(MenuRow.Button("Cancelar", () => Router.Pop()));
            p.Rows.Add(MenuRow.Button(confirmLabel, () => onConfirm?.Invoke()));
        }
    }

    /// <summary>Pausa (Esc / Start) durante o treino e a partida.</summary>
    public sealed class PauseScreen : MenuScreen
    {
        public override string Title => "Pausa";

        protected override void Build()
        {
            MenuPage p = SinglePage();
            p.Rows.Add(MenuRow.Button("Continuar", GameFlow.Instance.Resume));
            p.Rows.Add(MenuRow.Button("Configurações", () => Router.Push(new SettingsScreen())));
            p.Rows.Add(MenuRow.Button("Reiniciar", () => Router.Push(new ConfirmScreen(
                "Reiniciar?", "O placar atual se perde.", "Reiniciar", GameFlow.ReloadScene))));
            p.Rows.Add(MenuRow.Button("Voltar ao menu", () => Router.Push(new ConfirmScreen(
                "Voltar ao menu?", "A partida em andamento se perde.", "Voltar ao menu", () => GameFlow.LoadScene(GameFlow.MenuScene)))));
        }

        public override void OnCancel() => GameFlow.Instance.Resume();
        public override void OnPause() => GameFlow.Instance.Resume();
    }

    /// <summary>Fim de partida: resultado, revanche ou volta ao menu.</summary>
    public sealed class MatchEndScreen : MenuScreen
    {
        readonly string title, subtitle;

        public MatchEndScreen(MatchScore score)
        {
            bool blueWon = score.Winner == 0;
            title = blueWon ? "Vitória do time Azul!" : "O time Vermelho venceu";
            subtitle = score.Config.setsToWin > 1
                ? $"Sets {score.Sets(0)} x {score.Sets(1)}"
                : $"Placar final {score.Points(0)} x {score.Points(1)}";
        }

        public override string Title => title;
        public override string Subtitle => subtitle;
        public override float PanelWidth => 700f;

        protected override void Build()
        {
            MenuPage p = SinglePage();
            p.Rows.Add(MenuRow.Button("Revanche", GameFlow.ReloadScene, "Mesmas regras, novo placar."));
            p.Rows.Add(MenuRow.Button("Voltar ao menu", () => GameFlow.LoadScene(GameFlow.MenuScene)));
        }

        public override void OnCancel() { }
    }
}
