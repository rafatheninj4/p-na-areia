using PeNaAreia.Core;
using PeNaAreia.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Modo treino da Fase 1. Duas variações:
    ///   Recepção: um lançador joga a bola do outro lado; domine, levante e ataque.
    ///   Saque:    treine o saque com a barra de força.
    /// R / direcional para cima troca de variação. Backspace / Select recomeça a jogada.
    /// </summary>
    public class TrainingMode : MonoBehaviour
    {
        public AthleteController athlete;
        public BallBody ball;

        [Tooltip("No treino solo o mesmo atleta pode tocar várias vezes seguidas")]
        public bool allowConsecutiveTouches = true;
        public float nextBallDelay = 1.6f;
        public float feedApexHeight = 5.5f;
        public int randomSeed = 7;

        int points, errors, streak, bestStreak;
        string message = "";
        bool serveMode;
        bool waiting;
        float waitTimer;

        bool touchedByPlayer;
        bool crossedToOpponent;
        bool lastTouchWasServe;

        RallyRules rules;
        System.Random rng;
        InputAction toggleModeAction, restartAction;
        GUIStyle boxStyle, bigStyle, hintStyle;

        void Awake()
        {
            if (!athlete) athlete = FindAnyObjectByType<AthleteController>();
            if (!ball) ball = FindAnyObjectByType<BallBody>();
            rules = new RallyRules(allowConsecutiveTouches);
            rng = new System.Random(randomSeed);

            toggleModeAction = new InputAction("TrocarModo", InputActionType.Button);
            toggleModeAction.AddBinding("<Keyboard>/r");
            toggleModeAction.AddBinding("<Gamepad>/dpad/up"); // Start é a pausa
            restartAction = new InputAction("Recomecar", InputActionType.Button);
            restartAction.AddBinding("<Keyboard>/backspace");
            restartAction.AddBinding("<Gamepad>/select");
        }

        void OnEnable()
        {
            toggleModeAction.Enable();
            restartAction.Enable();
            if (ball)
            {
                ball.BallEventRaised += HandleBallEvent;
                ball.Touched += HandleTouch;
            }
        }

        void OnDisable()
        {
            toggleModeAction.Disable();
            restartAction.Disable();
            if (ball)
            {
                ball.BallEventRaised -= HandleBallEvent;
                ball.Touched -= HandleTouch;
            }
        }

        void OnDestroy()
        {
            toggleModeAction?.Dispose();
            restartAction?.Dispose();
        }

        void Start() => StartRally();

        void Update()
        {
            if (toggleModeAction.WasPressedThisFrame())
            {
                serveMode = !serveMode;
                StartRally();
                return;
            }

            if (restartAction.WasPressedThisFrame())
            {
                StartRally();
                return;
            }

            if (waiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f) StartRally();
            }
        }

        void StartRally()
        {
            waiting = false;
            touchedByPlayer = false;
            crossedToOpponent = false;
            lastTouchWasServe = false;
            rules.AllowConsecutiveTouches = allowConsecutiveTouches;
            rules.Reset();

            if (serveMode)
            {
                athlete.BeginServe();
                message = "Saque: segure Espaço/B para carregar e solte. Força demais erra mais.";
            }
            else
            {
                FeedBall();
                message = "Domine (J/A), levante (K/X) e ataque (Espaço/B) perto da rede.";
            }
        }

        void FeedBall()
        {
            int side = athlete.Side;
            var from = new Vector3(-side * 6f, 1.6f, 0f);
            var target = new Vector3(side * Range(2.5f, 6f), 1.0f, Range(-3f, 3f));
            Vector3 velocity = TouchSolver.Solve(from, target, feedApexHeight, Vector3.zero, ball.Parameters);
            ball.Launch(from, velocity, Vector3.zero);
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        void HandleTouch(int playerId, TouchKind type, float quality)
        {
            if (waiting) return;
            touchedByPlayer = true;
            lastTouchWasServe = type == TouchKind.Saque;

            if (type == TouchKind.Saque)
            {
                rules.Serve(athlete.Side, playerId);
                return;
            }

            RallyFault fault = rules.RegisterTouch(athlete.Side, playerId);
            if (fault == RallyFault.MaisDeTresToques) Error("Mais de 3 toques!");
            else if (fault == RallyFault.DoisToquesSeguidos) Error("Dois toques seguidos!");
        }

        void HandleBallEvent(BallEvent events, Vector3 position)
        {
            if (waiting) return;

            if ((events & BallEvent.CrossedNet) != 0)
            {
                rules.BallCrossedNet();
                if (touchedByPlayer) crossedToOpponent = Court.SideOf(position.x) != athlete.Side;
            }

            if ((events & BallEvent.HitNet) != 0) message = "Bateu na rede!";

            if ((events & BallEvent.HitGround) == 0) return;

            bool inside = Court.IsInside(position, ball.Parameters.radius);
            bool onOpponentSide = Court.SideOf(position.x) != athlete.Side;

            if (!touchedByPlayer)
            {
                if (inside && !onOpponentSide) Error("Deixou a bola cair!");
                else EndRally("Lançamento fora, vem outra.");
            }
            else if (crossedToOpponent && onOpponentSide)
            {
                if (inside) Point(lastTouchWasServe ? "Ace!" : "Ponto!");
                else Error("Fora!");
            }
            else
            {
                Error("A bola não passou para o outro lado.");
            }
        }

        void Point(string text)
        {
            points++;
            streak++;
            bestStreak = Mathf.Max(bestStreak, streak);
            EndRally(text);
        }

        void Error(string text)
        {
            errors++;
            streak = 0;
            EndRally(text);
        }

        void EndRally(string text)
        {
            message = text;
            waiting = true;
            waitTimer = nextBallDelay;
            ball.Kill();
        }

        void OnGUI()
        {
            if (UiState.HudHidden) return;
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 18, padding = new RectOffset(12, 12, 10, 10) };
                bigStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 30, fontStyle = FontStyle.Bold };
                hintStyle = HudDraw.HintStyle();
            }

            string mode = serveMode ? "Saque" : "Recepção";
            GUI.Box(new Rect(16, 16, 340, 170),
                $"Pé na Areia · Treino ({mode})\n" +
                $"Pontos: {points}   Erros: {errors}\n" +
                $"Sequência: {streak}   Melhor: {bestStreak}\n" +
                $"Toques nesta jogada: {Mathf.Max(0, rules.Count)}/{RallyRules.MaxTouches}\n" +
                $"Último toque: {athlete.LastTouchLabel}",
                boxStyle);

            DrawBar(new Rect(16, 196, 340, 14), athlete.Stamina01, "Stamina");
            if (athlete.IsServing) DrawBar(new Rect(16, 220, 340, 14), athlete.ServeCharge01, "Força do saque");

            HudDraw.Label(new Rect(0, 40, Screen.width, 50), message, bigStyle);

            if (GameSettings.ShowControlHints)
                HudDraw.Hints(
                "Mover: WASD/analógico · Correr: Shift/RT · Dominar: J/A · Levantar: K/X · Cabecear: L/Y · Atacar/Sacar: Espaço/B · Modo: R/direcional cima · Recomeçar: Backspace", hintStyle);
        }

        static void DrawBar(Rect rect, float value, string label)
        {
            GUI.Box(rect, GUIContent.none);
            var fill = new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(value), rect.height - 2);
            Color old = GUI.color;
            GUI.color = new Color(1f, 0.75f, 0.2f);
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = old;
            HudDraw.Label(new Rect(rect.xMax + 8, rect.y - 4, 160, 22), label, GUI.skin.label);
        }
    }
}
