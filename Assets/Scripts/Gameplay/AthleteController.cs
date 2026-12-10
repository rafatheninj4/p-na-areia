using PeNaAreia.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Atleta controlado pelo jogador: anda na areia, corre com stamina, pula para atacar
    /// e executa os toques (domínio, levantamento, cabeçada, ataque e saque).
    ///
    /// Controles (teclado / gamepad):
    ///   Mover/mirar: WASD ou setas / analógico esquerdo
    ///   Correr:      Shift / RT
    ///   Dominar:     J / A
    ///   Levantar:    K / X
    ///   Cabecear:    L / Y
    ///   Atacar:      Espaço / B (pula perto da rede; no saque, segure e solte)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class AthleteController : MonoBehaviour
    {
        [Header("Identidade")]
        public int playerId;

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
        [Tooltip("Quanto tempo um botão apertado cedo fica guardado (s)")] public float inputBuffer = 0.25f;
        public float touchCooldown = 0.3f;
        [Tooltip("Velocidade máxima do ataque (m/s)")] public float attackSpeed = 19f;
        public int randomSeed = 1234;

        public BallBody ball;

        public float Stamina01 => stamina / staminaMax;
        public float ServeCharge01 => serveCharge;
        public bool IsServing => serving;
        public string LastTouchLabel { get; private set; } = "";
        public int Side => transform.position.x < 0f ? -1 : 1;

        CharacterController controller;
        Vector3 planarVelocity;
        float verticalVelocity;
        float stamina;

        InputAction moveAction, sprintAction, dominarAction, levantarAction, cabecearAction, atacarAction;

        TouchType? bufferedTouch;
        float bufferTimer;
        float cooldownTimer;
        bool attackPending;

        bool serving;
        bool charging;
        float serveCharge;

        System.Random rng;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            stamina = staminaMax;
            rng = new System.Random(randomSeed);
            if (!ball) ball = FindFirstObjectByType<BallBody>();
            CreateInput();
        }

        void OnEnable() => SetInputEnabled(true);
        void OnDisable() => SetInputEnabled(false);

        void OnDestroy()
        {
            moveAction?.Dispose();
            sprintAction?.Dispose();
            dominarAction?.Dispose();
            levantarAction?.Dispose();
            cabecearAction?.Dispose();
            atacarAction?.Dispose();
        }

        void CreateInput()
        {
            moveAction = new InputAction("Mover", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");

            sprintAction = Button("Correr", "<Keyboard>/leftShift", "<Gamepad>/rightTrigger");
            dominarAction = Button("Dominar", "<Keyboard>/j", "<Gamepad>/buttonSouth");
            levantarAction = Button("Levantar", "<Keyboard>/k", "<Gamepad>/buttonWest");
            cabecearAction = Button("Cabecear", "<Keyboard>/l", "<Gamepad>/buttonNorth");
            atacarAction = Button("Atacar", "<Keyboard>/space", "<Gamepad>/buttonEast");
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (string path in bindings) action.AddBinding(path);
            return action;
        }

        void SetInputEnabled(bool enabled)
        {
            foreach (var action in new[] { moveAction, sprintAction, dominarAction, levantarAction, cabecearAction, atacarAction })
            {
                if (action == null) continue;
                if (enabled) action.Enable();
                else action.Disable();
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 aim = moveAction.ReadValue<Vector2>();

            if (serving)
            {
                UpdateServe(aim, dt);
                return;
            }

            Move(aim, dt);

            if (dominarAction.WasPressedThisFrame()) Buffer(TouchType.Dominio);
            if (levantarAction.WasPressedThisFrame()) Buffer(TouchType.Levantamento);
            if (cabecearAction.WasPressedThisFrame()) Buffer(TouchType.Cabecada);
            if (atacarAction.WasPressedThisFrame() && controller.isGrounded)
            {
                verticalVelocity = jumpSpeed;
                attackPending = true;
            }

            cooldownTimer -= dt;

            if (bufferedTouch.HasValue)
            {
                bufferTimer -= dt;
                if (TryTouch(bufferedTouch.Value, aim) || bufferTimer <= 0f) bufferedTouch = null;
            }

            if (attackPending && !controller.isGrounded && TryTouch(TouchType.Ataque, aim))
                attackPending = false;

            if (controller.isGrounded && verticalVelocity <= 0f)
                attackPending = false; // caiu sem acertar a bola
        }

        void Buffer(TouchType type)
        {
            bufferedTouch = type;
            bufferTimer = inputBuffer;
        }

        void Move(Vector2 input, float dt)
        {
            var wish = new Vector3(input.x, 0f, input.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            bool moving = wish.sqrMagnitude > 0.01f;

            bool sprint = moving && sprintAction.IsPressed() && stamina > 0.05f;
            stamina = sprint
                ? Mathf.Max(0f, stamina - dt)
                : Mathf.Min(staminaMax, stamina + staminaRegen * dt);

            float speed = sprint ? sprintSpeed : walkSpeed;
            float rate = (moving ? acceleration : deceleration) * (controller.isGrounded ? 1f : 0.3f);
            planarVelocity = Vector3.MoveTowards(planarVelocity, wish * speed, rate * dt);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            verticalVelocity -= gravity * dt;

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

            if (planarVelocity.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(planarVelocity), 12f * dt);
        }

        bool TryTouch(TouchType type, Vector2 aim)
        {
            if (!ball || ball.IsHeld || cooldownTimer > 0f) return false;

            TouchProfile profile = TouchProfiles.Get(type);
            Vector3 feet = transform.position;
            Vector3 ballPos = ball.State.position;

            Vector3 flat = ballPos - feet;
            flat.y = 0f;
            float distance = flat.magnitude;
            float height = ballPos.y - feet.y;

            if (distance > reach || height < profile.minHeight || height > profile.maxHeight) return false;

            float quality = TouchProfiles.Quality(profile, height, distance, reach);
            Kick(type, ballPos, aim, quality, 0f);
            LastTouchLabel = $"{TouchProfiles.BodyPartName(type, height)} · {Mathf.RoundToInt(quality * 100f)}%";
            return true;
        }

        void Kick(TouchType type, Vector3 contact, Vector2 aim, float quality, float power)
        {
            BallParams p = ball.Parameters;
            Vector3 target = TouchPlanner.Target(type, Side, transform.position, aim, power, p.radius);
            target = TouchPlanner.ApplyError(target, TouchPlanner.ErrorRadius(type, quality, power), rng);
            Vector3 spin = TouchPlanner.Spin(type, contact, target);

            Vector3 velocity = type == TouchType.Ataque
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
            bufferedTouch = null;
            attackPending = false;

            Teleport(new Vector3(side * (Court.HalfLength + 0.6f), transform.position.y, Mathf.Clamp(transform.position.z, -Court.HalfWidth, Court.HalfWidth)));
            transform.rotation = Quaternion.LookRotation(new Vector3(-side, 0f, 0f));
            if (ball) ball.Hold(ServeHoldPoint());
        }

        Vector3 ServeHoldPoint() => transform.position + Vector3.up * 1.0f + transform.forward * 0.35f;

        void UpdateServe(Vector2 aim, float dt)
        {
            float z = Mathf.Clamp(transform.position.z + aim.y * walkSpeed * 0.6f * dt, -Court.HalfWidth, Court.HalfWidth);
            Teleport(new Vector3(transform.position.x, transform.position.y, z));
            if (ball) ball.Hold(ServeHoldPoint());

            if (atacarAction.WasPressedThisFrame()) charging = true;
            if (charging && atacarAction.IsPressed()) serveCharge = Mathf.Min(1f, serveCharge + dt / 1.1f);
            if (charging && atacarAction.WasReleasedThisFrame()) Serve(aim);
        }

        void Serve(Vector2 aim)
        {
            serving = false;
            charging = false;
            if (!ball) return;

            Vector3 contact = transform.position + Vector3.up * TouchProfiles.Get(TouchType.Saque).idealHeight + transform.forward * 0.4f;
            ball.Release(contact);
            Kick(TouchType.Saque, contact, aim, 1f, serveCharge);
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
