using UnityEngine;

namespace PeNaAreia.UI
{
    /// <summary>
    /// Configurações do jogador (áudio, vídeo, dicas). Ficam salvas no PlayerPrefs e são aplicadas
    /// ao abrir o jogo e a cada mudança nas telas de Configurações.
    /// </summary>
    public static class GameSettings
    {
        public static readonly int[] FpsOptions = { 30, 60, 120, -1 };

        const string Prefix = "penaareia.";

        public static float MasterVolume = 1f;
        public static float MusicVolume = 0.8f;
        public static float EffectsVolume = 1f;
        public static int QualityLevel = -1; // -1 = o padrão do projeto
        public static bool Fullscreen = true;
        public static bool VSync = true;
        public static int FpsIndex = 1;
        public static bool ShowControlHints = true;

        public static string FpsLabel(int index) =>
            index >= 0 && index < FpsOptions.Length && FpsOptions[index] > 0 ? $"{FpsOptions[index]} FPS" : "Sem limite";

        public static void ResetToDefaults()
        {
            MasterVolume = 1f;
            MusicVolume = 0.8f;
            EffectsVolume = 1f;
            QualityLevel = QualitySettings.GetQualityLevel();
            Fullscreen = true;
            VSync = true;
            FpsIndex = 1;
            ShowControlHints = true;
        }

        public static void Load()
        {
            ResetToDefaults();
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "master", MasterVolume));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "music", MusicVolume));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "effects", EffectsVolume));
            QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "quality", QualityLevel), 0, QualitySettings.names.Length - 1);
            Fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0) == 1;
            VSync = PlayerPrefs.GetInt(Prefix + "vsync", VSync ? 1 : 0) == 1;
            FpsIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "fps", FpsIndex), 0, FpsOptions.Length - 1);
            ShowControlHints = PlayerPrefs.GetInt(Prefix + "hints", ShowControlHints ? 1 : 0) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "effects", EffectsVolume);
            PlayerPrefs.SetInt(Prefix + "quality", QualityLevel);
            PlayerPrefs.SetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "fps", FpsIndex);
            PlayerPrefs.SetInt(Prefix + "hints", ShowControlHints ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (QualityLevel >= 0 && QualityLevel < QualitySettings.names.Length) QualitySettings.SetQualityLevel(QualityLevel, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsOptions[Mathf.Clamp(FpsIndex, 0, FpsOptions.Length - 1)];
#if !UNITY_EDITOR
            Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#endif
        }
    }

    /// <summary>Estado de tela compartilhado entre o menu e os modos de jogo.</summary>
    public static class UiState
    {
        /// <summary>Verdadeiro enquanto um menu está aberto: o placar antigo (OnGUI) some para não ficar por cima.</summary>
        public static bool HudHidden;
    }
}
