using PeNaAreia.Core;
using PeNaAreia.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Partida 2x2 local: você + parceiro bot (time azul) contra dois bots (time vermelho).
    /// O controle passa sozinho para o atleta do seu time que deve tocar na bola
    /// (como no FIFA), porque o mesmo atleta não pode tocar duas vezes seguidas.
    ///
    /// Placar com sets (padrão: 1 set de 18 pontos, 2 de diferença, troca de lado a cada 6 pontos).
    /// Enter / Start: nova partida quando acabar.   T / Select: liga/desliga o levantamento automático do parceiro.
    /// </summary>
    public class MatchMode : MonoBehaviour
    {
        [Tooltip("0 e 1: time azul (você). 2 e 3: time vermelho (bots).")]
        public AthleteController[] athletes = new AthleteController[4];
        public BallBody ball;
        public BroadcastCamera broadcastCamera;
        [Tooltip("Marca em cima do atleta que você controla (opcional)")] public Transform controlIndicator;

        public MatchConfig config = MatchConfig.Default;
        [Tooltip("Ligado: o parceiro bot faz o levantamento sozinho e você só domina e ataca")]
        public bool autoSet;
        [Tooltip("Precisão dos bots (1 = perfeito)")] [Range(0.3f, 1f)] public float botAccuracy = 0.8f;
        public float nextRallyDelay = 2.2f;

        public bool RallyActive => referee != null && referee.InPlay && !waiting;

        /// <summary>Disparado quando um time marca ponto (argumento: 0 = azul, 1 = vermelho). Usado pela animação de comemoração.</summary>
        public event System.Action<int> PontoMarcado;
        public MatchScore Score => score;

        MatchScore score;
        RallyReferee referee;
        AthleteController controlled;
        readonly AthleteController[] cachedDesignated = new AthleteController[2];

        bool waiting;
        float waitTimer;
        string message = "";
        string subMessage = "";

        InputAction newMatchAction, autoSetAction;
        GUIStyle boxStyle, leftStyle, bigStyle, smallStyle, hintStyle;

        static readonly string[] TeamNames = { "Azul", "Vermelho" };

        void Awake()
        {
            // Regras escolhidas no menu "Jogar" (se a cena foi aberta direto no editor, valem as do Inspector)
            if (MatchSetup.HasChosen)
            {
                config = MatchSetup.ToConfig();
                botAccuracy = MatchSetup.BotAccuracy();
                autoSet = MatchSetup.PartnerSetsAlone;
            }

            if (!ball) ball = FindAnyObjectByType<BallBody>();
            if (!broadcastCamera) broadcastCamera = FindAnyObjectByType<BroadcastCamera>();

            for (int i = 0; i < athletes.Length; i++)
            {
                AthleteController a = athletes[i];
                a.playerId = i;
                a.team = i / 2;
                a.partner = athletes[i ^ 1];
                a.ball = ball;
                a.accuracy = a.team == 0 ? 1f : botAccuracy;
                a.humanControlled = false;

                BotBrain brain = a.GetComponent<BotBrain>();
                if (!brain) brain = a.gameObject.AddComponent<BotBrain>();
                brain.match = this;
            }

            newMatchAction = new InputAction("NovaPartida", InputActionType.Button);
            newMatchAction.AddBinding("<Keyboard>/enter");
            newMatchAction.AddBinding("<Gamepad>/start");
            autoSetAction = new InputAction("LevantamentoAutomatico", InputActionType.Button);
            autoSetAction.AddBinding("<Keyboard>/t");
            autoSetAction.AddBinding("<Gamepad>/select");
        }

        void OnEnable()
        {
            newMatchAction.Enable();
            autoSetAction.Enable();
            if (ball)
            {
                ball.BallEventRaised += HandleBallEvent;
                ball.Touched += HandleTouch;
            }
        }

        void OnDisable()
        {
            newMatchAction.Disable();
            autoSetAction.Disable();
            if (ball)
            {
                ball.BallEventRaised -= HandleBallEvent;
                ball.Touched -= HandleTouch;
            }
        }

        void OnDestroy()
        {
            newMatchAction?.Dispose();
            autoSetAction?.Dispose();
        }

        void Start() => NewMatch();

        void NewMatch()
        {
            score = new MatchScore(config);
            referee = new RallyReferee();
            SetControlled(athletes[0]);
            StartRally();
        }

        // ---------- Perguntas que os bots fazem ----------

        public int TouchCount(int team) => referee.TouchCount(team);

        /// <summary>
        /// O bot pode ir na bola? No time vermelho sempre. No seu time, só quando o
        /// levantamento automático está ligado e é a vez do parceiro levantar.
        /// </summary>
        public bool BotMayPlay(AthleteController a) =>
            a.team != 0 || (autoSet && referee.TouchCount(0) == 1 && Designated(0) == a);

        /// <summary>A bola está no lado do time ou vindo para ele.</summary>
        public bool TeamHasBall(int team)
        {
            if (!RallyActive || !ball.IsLive || ball.IsHeld) return false;
            int side = score.SideOf(team);
            Vector3 pos = ball.State.position;
            if (Court.SideOf(pos.x) == side) return referee.TouchCount(team) < RallyRules.MaxTouches;
            bool comingOver = ball.State.velocity.x * side > 0f;
            return comingOver && ball.HasPrediction && Court.SideOf(ball.PredictedLanding.x) == side;
        }

        /// <summary>Quem do time deve ir na bola agora (ou null).</summary>
        public AthleteController Designated(int team)
        {
            if (!TeamHasBall(team)) return null;

            int count = referee.TouchCount(team);
            if (count == 0)
            {
                if (!cachedDesignated[team]) cachedDesignated[team] = ClosestToBall(team);
                return cachedDesignated[team];
            }

            int last = referee.LastPlayerOf(team);
            AthleteController a = athletes[team * 2];
            AthleteController b = athletes[team * 2 + 1];
            return a.playerId == last ? b : a;
        }

        AthleteController ClosestToBall(int team)
        {
            Vector3 target = ball.HasPrediction ? ball.PredictedLanding : ball.State.position;
            AthleteController a = athletes[team * 2];
            AthleteController b = athletes[team * 2 + 1];
            return FlatDistance(a.transform.position, target) <= FlatDistance(b.transform.position, target) ? a : b;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ---------- Loop ----------

        void Update()
        {
            if (autoSetAction.WasPressedThisFrame()) autoSet = !autoSet;

            if (score.IsOver)
            {
                if (newMatchAction.WasPressedThisFrame()) NewMatch();
                UpdateIndicator();
                return;
            }

            if (waiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f) StartRally();
            }
            else
            {
                UpdateControl();
            }

            UpdateIndicator();
        }

        void UpdateControl()
        {
            AthleteController server = athletes[score.Server];
            if (server.IsServing)
            {
                if (server.team == 0) SetControlled(server);
                return;
            }

            AthleteController d = Designated(0);
            if (!d) return;

            bool partnerSets = autoSet && referee.TouchCount(0) == 1;
            SetControlled(partnerSets ? d.partner : d);
        }

        void SetControlled(AthleteController target)
        {
            if (controlled == target) return;
            controlled = target;
            target.CancelPending(); // nada que o bot tenha pedido passa para você
            for (int i = 0; i < 2; i++) athletes[i].humanControlled = athletes[i] == target;
            if (broadcastCamera) broadcastCamera.athlete = target.transform;
        }

        void UpdateIndicator()
        {
            if (!controlIndicator || !controlled) return;
            controlIndicator.position = controlled.transform.position + Vector3.up * 2.25f;
        }

        void StartRally()
        {
            waiting = false;
            cachedDesignated[0] = cachedDesignated[1] = null;
            referee.StartRally(score.SideOfTeam0);

            int serverId = score.Server;
            int servingTeam = score.ServingTeam;

            for (int i = 0; i < athletes.Length; i++)
            {
                AthleteController a = athletes[i];
                int side = score.SideOf(a.team);
                float lane = i % 2 == 0 ? -1f : 1f;
                Vector3 pos;
                if (i == serverId) pos = new Vector3(side * 8.5f, 0.05f, lane * 1.5f);
                else if (a.team == servingTeam) pos = new Vector3(side * 3.5f, 0.05f, lane * 2.2f);
                else pos = new Vector3(side * 5.5f, 0.05f, lane * 2.2f);
                a.PlaceAt(pos);
            }

            athletes[serverId].BeginServe();

            if (servingTeam == 0)
            {
                SetControlled(athletes[serverId]);
                message = "Seu saque";
                subMessage = "Segure Espaço/B para carregar e solte. Força demais erra mais.";
            }
            else
            {
                message = "Saque do adversário";
                subMessage = "Aperte Dominar (J/A) quando a bola vier: o atleta vai sozinho até ela.";
            }
        }

        // ---------- Eventos da bola ----------

        void HandleTouch(int playerId, TouchKind kind, float quality)
        {
            cachedDesignated[0] = cachedDesignated[1] = null;
            if (waiting) return;
            if (kind == TouchKind.Saque) message = subMessage = "";
            RallyOutcome outcome = referee.Touch(playerId / 2, playerId, kind);
            if (outcome.Ended) EndRally(outcome);
        }

        void HandleBallEvent(BallEvent events, Vector3 position)
        {
            if (waiting) return;

            if ((events & BallEvent.CrossedNet) != 0)
            {
                referee.BallCrossedNet();
                cachedDesignated[0] = cachedDesignated[1] = null;
            }

            if ((events & BallEvent.HitNet) != 0) referee.BallHitNet();

            if ((events & BallEvent.HitGround) != 0)
                EndRally(referee.BallLanded(position, ball.Parameters.radius));
        }

        void EndRally(RallyOutcome outcome)
        {
            if (!outcome.Ended) return;

            ball.Kill();
            foreach (AthleteController a in athletes) a.CancelPending();

            ScoreEvent ev = score.AwardPoint(outcome.WinnerTeam);
            PontoMarcado?.Invoke(outcome.WinnerTeam);
            string who = TeamNames[outcome.WinnerTeam];
            message = $"{outcome.Reason}  Ponto do {who}";
            subMessage = "";

            if ((ev & ScoreEvent.MatchWon) != 0)
            {
                message = outcome.WinnerTeam == 0 ? "Vitória do time Azul!" : "O time Vermelho venceu.";
                subMessage = $"{FinalScoreText()}   ·   Enter / Start para jogar de novo";
            }
            else if ((ev & ScoreEvent.SetWon) != 0)
            {
                subMessage = $"Set do time {who}! Trocam de lado.";
            }
            else if ((ev & ScoreEvent.SwitchSides) != 0)
            {
                subMessage = "Troca de lado";
            }
            else if (score.IsMatchPoint(0) || score.IsMatchPoint(1))
            {
                subMessage = "Match point!";
            }
            else if (score.IsSetPoint(0) || score.IsSetPoint(1))
            {
                subMessage = "Set point!";
            }

            waiting = true;
            waitTimer = nextRallyDelay;
        }

        string FinalScoreText() =>
            config.setsToWin > 1 ? $"Sets {score.Sets(0)} x {score.Sets(1)}" : $"{score.Points(0)} x {score.Points(1)}";

        // ---------- Tela ----------

        void OnGUI()
        {
            if (score == null || UiState.HudHidden) return;
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperCenter, fontSize = 20, richText = true, padding = new RectOffset(12, 12, 8, 8) };
                leftStyle = new GUIStyle(boxStyle) { alignment = TextAnchor.UpperLeft, fontSize = 16 };
                bigStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 30, fontStyle = FontStyle.Bold };
                smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold };
                hintStyle = HudDraw.HintStyle();
            }

            string serve0 = score.ServingTeam == 0 && !score.IsOver ? "● " : "";
            string serve1 = score.ServingTeam == 1 && !score.IsOver ? " ●" : "";
            string sets = config.setsToWin > 1 ? $"\nSets {score.Sets(0)} x {score.Sets(1)}" : "";
            float w = 460f;
            GUI.Box(new Rect((Screen.width - w) / 2f, 12, w, config.setsToWin > 1 ? 84 : 60),
                $"{serve0}AZUL (você)  {score.Points(0)}  x  {score.Points(1)}  VERMELHO{serve1}\n" +
                $"<size=14>Set {score.SetIndex + 1} · até {score.TargetPoints} (2 de diferença)</size>{sets}",
                boxStyle);

            HudDraw.Label(new Rect(0, 110, Screen.width, 44), message, bigStyle);
            HudDraw.Label(new Rect(0, 150, Screen.width, 30), subMessage, smallStyle);

            if (controlled)
            {
                int count = referee.TouchCount(0);
                string pending = controlled.PendingTouch.HasValue ? $"   ·   Indo para: {TouchProfiles.BodyPartName(controlled.PendingTouch.Value, 1f)}" : "";
                GUI.Box(new Rect(16, 16, 300, 96),
                    $"Toques do seu time: {count}/{RallyRules.MaxTouches}\n" +
                    $"Último toque: {controlled.LastTouchLabel}\n" +
                    $"Parceiro levanta sozinho: {(autoSet ? "SIM" : "NÃO")} (T)",
                    leftStyle);
                DrawBar(new Rect(16, 120, 300, 14), controlled.Stamina01, "Stamina");
                if (controlled.IsServing) DrawBar(new Rect(16, 144, 300, 14), controlled.ServeCharge01, "Força do saque");
                if (pending.Length > 0) HudDraw.Label(new Rect(16, 164, 400, 24), pending.Trim(' ', '·'), GUI.skin.label);
            }

            if (GameSettings.ShowControlHints)
                HudDraw.Hints(
                "Mover/mirar: WASD/analógico · Correr: Shift/RT · Dominar: J/A · Levantar: K/X · Cabecear: L/Y · Atacar/Sacar: Espaço/B · Levantamento automático: T/Select", hintStyle);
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
