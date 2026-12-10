using System.Collections;
using PeNaAreia.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PeNaAreia.UI
{
    /// <summary>
    /// Dono dos menus. Nasce sozinho ao apertar Play em qualquer cena e passa de uma cena para outra.
    ///   Cena Menu:            abre o menu principal.
    ///   Treino / Partida 2x2: Esc ou Start pausa; no fim da partida abre a tela de resultado.
    /// Os menus usam UI Toolkit, criada por código (não precisa montar nada no editor).
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        public const string MenuScene = "Menu";
        public const string TrainingScene = "Treino";
        public const string MatchScene = "Partida2x2";

        const float EndScreenDelay = 2f;

        public static GameFlow Instance { get; private set; }

        MenuInput input;
        MenuRouter router;
        UIDocument document;

        MatchMode match;
        TrainingMode training;
        AthleteController[] athletes = new AthleteController[0];
        bool paused;
        bool endShown;
        float endTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("GameFlow");
            DontDestroyOnLoad(go);
            go.AddComponent<GameFlow>();
        }

        public static void LoadScene(string name)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(name);
        }

        public static void ReloadScene() => LoadScene(SceneManager.GetActiveScene().name);

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GameSettings.Load();
            GameSettings.Apply();

            // UI Toolkit por código: painel que escala com a tela (referência 1920x1080).
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = 1000;

            var uiGo = new GameObject("MenuUI");
            uiGo.transform.SetParent(transform, false);
            uiGo.SetActive(false);
            document = uiGo.AddComponent<UIDocument>();
            document.panelSettings = settings;
            uiGo.SetActive(true);

            input = new MenuInput();
            router = new MenuRouter(document.rootVisualElement);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start() => SetupScene(SceneManager.GetActiveScene());

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            input?.Dispose();
            Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SetupScene(scene);

        void SetupScene(Scene scene)
        {
            router.Clear();
            Time.timeScale = 1f;
            UiState.HudHidden = false;
            paused = false;
            endShown = false;
            endTimer = 0f;

            match = FindAnyObjectByType<MatchMode>();
            training = FindAnyObjectByType<TrainingMode>();
            athletes = FindObjectsByType<AthleteController>(FindObjectsSortMode.None);

            if (scene.name == MenuScene) router.Push(new MainScreen());
        }

        bool InGame => match != null || training != null;

        void Update()
        {
            input.Poll(Time.unscaledDeltaTime);

            if (router.HasScreens)
            {
                router.Tick(input);
                return;
            }

            if (InGame && input.PausePressed && !(match != null && match.Score != null && match.Score.IsOver))
            {
                SetPaused(true);
                router.Push(new PauseScreen());
                router.Draw(input); // só desenha: o Esc que abriu a pausa não pode fechá-la no mesmo quadro
                return;
            }

            if (match != null && match.Score != null && match.Score.IsOver && !endShown)
            {
                endTimer += Time.unscaledDeltaTime;
                if (endTimer >= EndScreenDelay)
                {
                    endShown = true;
                    SetPaused(true);
                    router.Push(new MatchEndScreen(match.Score));
                }
            }
        }

        public void Resume()
        {
            if (!paused) return;
            router.Clear();
            SetPaused(false);
        }

        /// <summary>Para o jogo (tempo zero) e desliga o controle dos atletas, para os botões do menu não virarem toques.</summary>
        void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
            UiState.HudHidden = value;

            if (value)
            {
                foreach (AthleteController a in athletes) if (a) a.enabled = false;
            }
            else
            {
                StartCoroutine(ReenableAthletes());
            }
        }

        IEnumerator ReenableAthletes()
        {
            // Espera 2 quadros: o botão que fechou o menu ainda está apertado e não pode virar um toque.
            yield return null;
            yield return null;
            foreach (AthleteController a in athletes) if (a) a.enabled = true;
        }
    }
}
