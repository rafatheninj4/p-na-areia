using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Atleta: anda na areia, corre com stamina, pula para atacar e executa os toques
    /// (domínio, levantamento, cabeçada, ataque e saque).
    ///
    /// Pode ser controlado pelo jogador (teclado/gamepad) ou por um BotBrain.
    ///
    /// Assistência de toque: apertou o botão do toque com a bola vindo para o seu lado,
    /// o atleta vai sozinho até o ponto certo e toca quando a bola chega na altura boa.
    /// O ataque também: apertou cedo, ele se posiciona e pula na hora certa.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class AthleteController : MonoBehaviour
    {
        [Header("Identidade")]
        public int playerId;
        [Tooltip("0 = time azul, 1 = time vermelho")] public int team;
        [Tooltip("Ligado: teclado/gamepad. Desligado: o BotBrain controla.")] public bool humanControlled = true;
        [Tooltip("Parceiro de dupla. Com parceiro, domínio e levantamento miram nele.")] public AthleteController partner;

        [Header("Movimento na areia")]
        public float walkSpeed = 4.6f;
        public float sprintSpeed = 6.6f;
        public float acceleration = 12f;
        public float deceleration = 16f;
        public float jumpSpeed = 5.4f;
        public float gravity = 20f;

        [Header("Stamina (segundos de corrida)")]
        public float staminaMax = 3f;
        public float staminaRegen = 0.75f;

        [Header("Toques")]
        [Tooltip("Distância horizontal máxima até a bola (m)")] public float reach = 1.15f;
        [Tooltip("Alcance extra no levantamento (m)")] public float setReachBonus = 0.5f;
        [Tooltip("Quanto tempo um botão apertado cedo fica guardado se a bola não está vindo (s)")] public float inputBuffer = 0.35f;
        [Tooltip("Guarda máxima de um toque enquanto o atleta vai até a bola (s)")] public float maxAssistWait = 2.5f;
        public float touchCooldown = 0.3f;
        [Tooltip("Velocidade máxima do ataque (m/s)")] public float attackSpeed = 19f;
        [Tooltip("Multiplica a qualidade dos toques (bots usam menos de 1 para errar às vezes)")]
        [Range(0.3f, 1f)] public float accuracy = 1f;
        public int randomSeed = 1234;

        [Header("Assistência")]
        [Tooltip("Depois de apertar o toque, o atleta vai sozinho até a bola")] public bool assistApproach = true;

        public BallBody ball;

        public float Stamina01 => stamina / staminaMax;
        public float ServeCharge01 => serveCharge;
        public bool IsServing => serving;
        public bool IsGrounded => controller && controller.isGrounded;
        public string LastTouchLabel { get; private set; } = "";
        public int Side => transform.position.x < 0f ? -1 : 1;

        /// <summary>Toque guardado esperando a bola (para mostrar na tela).</summary>
        public TouchKind? PendingTouch => attackArmed || attackPending ? TouchKind.Ataque : bufferedTouch;

        CharacterController controller;
        HumanControls controls;
        Vector3 planarVelocity;
        float verticalVelocity;
        float stamina;
        float groundY;

        // Comandos do bot (o BotBrain preenche a cada frame).
        Vector2 botMove, botAim;
        bool botSprint;

        TouchKind? bufferedTouch;
        float bufferTimer;   // conta só quando a bola não está vindo
        float bufferAge;     // tempo total guardado
        float cooldownTimer;
        bool attackArmed;    // ataque apertado cedo: esperando a hora de pular
        float armTimer, armAge;
        bool attackPending;  // no ar, esperando a bola

        bool serving;
        bool charging;
        float serveCharge;

        System.Random rng;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.minMoveDistance = 0f; // com muitos quadros por segundo o passo para baixo é menor que o mínimo e o chão some
            stamina = staminaMax;
            groundY = transform.position.y;
            rng = new System.Random(randomSeed + playerId * 101);
            if (!ball) ball = FindAnyObjectByType<BallBody>();
            controls = new HumanControls();
        }

        void OnEnable() => controls?.SetEnabled(true);
        void OnDisable() => controls?.SetEnabled(false);
        void OnDestroy() => controls?.Dispose();

        // ---------- Comandos do bot ----------

        public void SetBotCommand(Vector2 move, Vector2 aim, bool sprint)
        {
            botMove = move;
            botAim = aim;
            botSprint = sprint;
        }

        /// <summary>Bot pede um toque. Pode chamar todo frame: o pedido fica guardado enquanto a bola vem.</summary>
        public void RequestTouch(TouchKind type)
        {
            if (serving) return;
            if (type == TouchKind.Ataque)
            {
                if (!attackArmed && !attackPending) PressAttack(allowImmediateJump: false);
                return;
            }
            if (bufferedTouch != type) Buffer(type);
            else bufferTimer = inputBuffer;
        }

        /// <summary>Bot saca direto com uma força (0 a 1) e mira.</summary>
        public void ServeNow(float power, Vector2 aim)
        {
            if (!serving) return;
            serveCharge = Mathf.Clamp01(power);
            Serve(aim);
        }

        /// <summary>Coloca o atleta num ponto, de frente para a rede, parado e sem toques guardados.</summary>
        public void PlaceAt(Vector3 position)
        {
            serving = false;
            charging = false;
            serveCharge = 0f;
            CancelPending();
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            Teleport(position);
            groundY = position.y;
            transform.rotation = Quaternion.LookRotation(new Vector3(-Side, 0f, 0f));
        }

        public void CancelPending()
        {
            bufferedTouch = null;
            attackArmed = false;
            attackPending = false;
        }

        // ---------- Loop ----------

        void Update()
        {
            float dt = Time.deltaTime;

            Vector2 move, aim;
            bool sprint, dominar, levantar, cabecear, atacarPressed, atacarHeld, atacarReleased;
            if (humanControlled)
            {
                move = aim = controls.Move;
                sprint = controls.Sprint;
                dominar = controls.DominarPressed;
                levantar = controls.LevantarPressed;
                cabecear = controls.CabecearPressed;
                atacarPressed = controls.AtacarPressed;
                atacarHeld = controls.AtacarHeld;
                atacarReleased = controls.AtacarReleased;
            }
            else
            {
                move = botMove;
                aim = botAim;
                sprint = botSprint;
                dominar = levantar = cabecear = atacarPressed = atacarHeld = atacarReleased = false;
            }

            if (serving)
            {
                UpdateServe(move, aim, atacarPressed, atacarHeld, atacarReleased, dt);
                return;
            }

            cooldownTimer -= dt;
            if (controller.isGrounded) groundY = transform.position.y;

            if (dominar) Buffer(TouchKind.Dominio);
            if (levantar) Buffer(TouchKind.Levantamento);
            if (cabecear) Buffer(TouchKind.Cabecada);
            if (atacarPressed && controller.isGrounded && !attackPending) PressAttack(allowImmediateJump: true);

            // Assistência: com toque guardado, o atleta vai sozinho até a bola.
            bool approaching = false;
            if (assistApproach && TryGetApproach(out Vector3 spot, out float timeLeft))
            {
                move = ApproachInput(spot, timeLeft, out sprint);
                approaching = true;
            }

            Move(move, sprint, dt);
            UpdateArmedAttack(dt);

            if (bufferedTouch.HasValue)
            {
                bufferAge += dt;
                if (!approaching) bufferTimer -= dt;
                if (TryTouch(bufferedTouch.Value, aim, approaching) || bufferTimer <= 0f || bufferAge > maxAssistWait)
                    bufferedTouch = null;
            }

            if (attackPending && !controller.isGrounded && TryTouch(TouchKind.Ataque, aim, false))
                attackPending = false;

            if (attackPending && controller.isGrounded && verticalVelocity <= 0f)
                attackPending = false; // caiu sem acertar a bola
        }

        void Buffer(TouchKind type)
        {
            attackArmed = false;
            bufferedTouch = type;
            bufferTimer = inputBuffer;
            bufferAge = 0f;
        }

        void PressAttack(bool allowImmediateJump)
        {
            bufferedTouch = null;
            if (assistApproach && TryGetAttackIntercept(out _, out float time) && time > JumpTime * 0.9f)
            {
                attackArmed = true;
                armTimer = inputBuffer;
                armAge = 0f;
                return;
            }

            if (allowImmediateJump && controller.isGrounded) Jump();
        }

        void Jump()
        {
            verticalVelocity = jumpSpeed;
            attackPending = true;
            attackArmed = false;
        }

        float JumpTime => TouchAssist.JumpTimeToApex(jumpSpeed, gravity);

        void UpdateArmedAttack(float dt)
        {
            if (!attackArmed) return;
            armAge += dt;

            if (TryGetAttackIntercept(out _, out float time))
            {
                if (controller.isGrounded && time <= JumpTime + 0.02f) Jump();
            }
            else
            {
                armTimer -= dt;
            }

            if (attackArmed && (armTimer <= 0f || armAge > maxAssistWait)) attackArmed = false;
        }

        bool BallInPlay => ball && !ball.IsHeld && ball.IsLive;

        bool TryGetAttackIntercept(out Vector3 point, out float time)
        {
            point = default;
            time = 0f;
            if (!BallInPlay) return false;
            float contactY = groundY + TouchAssist.AttackContactHeight(jumpSpeed, gravity);
            if (!TouchAssist.PredictIntercept(ball.State, ball.Parameters, contactY, out point, out time)) return false;
            return Court.SideOf(point.x) == Side;
        }

        /// <summary>Para onde ir (e em quanto tempo) quando há um toque guardado.</summary>
        bool TryGetApproach(out Vector3 spot, out float timeLeft)
        {
            spot = default;
            timeLeft = 0f;
            if (!BallInPlay) return false;

            if (attackArmed)
            {
                if (!TryGetAttackIntercept(out spot, out timeLeft)) return false;
                spot = TouchAssist.ClampToOwnSide(spot, Side);
                return true;
            }

            if (!bufferedTouch.HasValue || !controller.isGrounded) return false;

            TouchProfile profile = TouchProfiles.Get(bufferedTouch.Value);
            BallState s = ball.State;
            if (!TouchAssist.PredictIntercept(s, ball.Parameters, groundY + profile.idealHeight, out spot, out timeLeft))
            {
                // Bola baixa: corre para onde ela vai cair.
                if (!BallSim.PredictLanding(s, ball.Parameters, out spot)) return false;
                timeLeft = 0.3f;
            }

            if (Court.SideOf(spot.x) != Side) return false;
            spot = TouchAssist.ClampToOwnSide(spot, Side);
            return true;
        }

        Vector2 ApproachInput(Vector3 spot, float timeLeft, out bool sprint)
        {
            Vector3 delta = spot - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            sprint = false;
            if (distance < 0.12f) return Vector2.zero;

            Vector3 dir = delta / distance;
            float magnitude = Mathf.Clamp01(distance / 0.8f);
            sprint = distance > walkSpeed * Mathf.Max(0.1f, timeLeft) && stamina > 0.05f;
            return new Vector2(dir.x, dir.z) * magnitude;
        }

        void Move(Vector2 input, bool sprintHeld, float dt)
        {
            var wish = new Vector3(input.x, 0f, input.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            bool moving = wish.sqrMagnitude > 0.01f;

            bool sprint = moving && sprintHeld && stamina > 0.05f;
            stamina = sprint
                ? Mathf.Max(0f, stamina - dt)
                : Mathf.Min(staminaMax, stamina + staminaRegen * dt);

            float speed = sprint ? sprintSpeed : walkSpeed;
            float rate = (moving ? acceleration : deceleration) * (controller.isGrounded ? 1f : 0.3f);
            planarVelocity = Vector3.MoveTowards(planarVelocity, wish * speed, rate * dt);

            ApplyGravity(dt);
            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

            if (planarVelocity.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(planarVelocity), 12f * dt);
        }

        void ApplyGravity(float dt)
        {
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            verticalVelocity -= gravity * dt;
        }

        bool TryTouch(TouchKind type, Vector2 aim, bool waitForIdealHeight)
        {
            if (!BallInPlay || cooldownTimer > 0f) return false;

            TouchProfile profile = TouchProfiles.Get(type);
            Vector3 feet = transform.position;
            Vector3 ballPos = ball.State.position;

            Vector3 flat = ballPos - feet;
            flat.y = 0f;
            float distance = flat.magnitude;
            float height = ballPos.y - feet.y;
            float touchReach = reach + (type == TouchKind.Levantamento ? setReachBonus : 0f);

            if (distance > touchReach || height < profile.minHeight || height > profile.maxHeight) return false;

            // Com a assistência, espera a bola descer até perto da altura ideal (toque melhor).
            if (waitForIdealHeight && ball.State.velocity.y < 0f && height > profile.idealHeight + 0.25f) return false;

            float quality = TouchProfiles.Quality(profile, height, distance, touchReach);
            Kick(type, ballPos, aim, quality, 0f);
            LastTouchLabel = $"{TouchProfiles.BodyPartName(type, height)} · {Mathf.RoundToInt(quality * 100f)}%";
            return true;
        }

        void Kick(TouchKind type, Vector3 contact, Vector2 aim, float quality, float power)
        {
            BallParams p = ball.Parameters;
            if (type != TouchKind.Saque) quality *= accuracy;

            Vector3? mate = partner ? partner.transform.position : (Vector3?)null;
            Vector3 target = TouchPlanner.Target(type, Side, transform.position, aim, power, p.radius, mate);
            target = TouchPlanner.ApplyError(target, TouchPlanner.ErrorRadius(type, quality, power), rng);
            Vector3 spin = TouchPlanner.Spin(type, contact, target);

            Vector3 velocity = type == TouchKind.Ataque
                ? TouchSolver.SolveAttack(contact, target, Mathf.Lerp(attackSpeed * 0.7f, attackSpeed, quality), spin, p)
                : TouchSolver.Solve(contact, target, TouchPlanner.ApexY(type, contact, target, power), spin, p);

            ball.ApplyTouch(playerId, type, quality, velocity, spin);
            cooldownTimer = touchCooldown;
        }

        // ---------- Saque ----------

        /// <summary>Leva o atleta para trás da linha de fundo segurando a bola.</summary>
        public void BeginServe()
        {
            int side = Side;
            serving = true;
            charging = false;
            serveCharge = 0f;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            CancelPending();

            Teleport(new Vector3(side * (Court.HalfLength + 0.6f), transform.position.y, Mathf.Clamp(transform.position.z, -Court.HalfWidth, Court.HalfWidth)));
            transform.rotation = Quaternion.LookRotation(new Vector3(-side, 0f, 0f));
            if (ball) ball.Hold(ServeHoldPoint());
        }

        Vector3 ServeHoldPoint() => transform.position + Vector3.up * 1.0f + transform.forward * 0.35f;

        void UpdateServe(Vector2 move, Vector2 aim, bool pressed, bool held, bool released, float dt)
        {
            float z = Mathf.Clamp(transform.position.z + move.y * walkSpeed * 0.6f * dt, -Court.HalfWidth, Court.HalfWidth);
            // Move, e não Teleport: é ele que atualiza o contato com o chão (sem isso a animação fica em pose de pulo).
            ApplyGravity(dt);
            controller.Move(new Vector3(0f, verticalVelocity * dt, z - transform.position.z));
            if (ball) ball.Hold(ServeHoldPoint());

            if (pressed) charging = true;
            if (charging && held) serveCharge = Mathf.Min(1f, serveCharge + dt / 1.1f);
            if (charging && released) Serve(aim);
        }

        void Serve(Vector2 aim)
        {
            serving = false;
            charging = false;
            if (!ball) return;

            Vector3 contact = transform.position + Vector3.up * TouchProfiles.Get(TouchKind.Saque).idealHeight + transform.forward * 0.4f;
            ball.Release(contact);
            Kick(TouchKind.Saque, contact, aim, 1f, serveCharge);
            LastTouchLabel = $"Saque · força {Mathf.RoundToInt(serveCharge * 100f)}%";
        }

        void Teleport(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }
    }
}
