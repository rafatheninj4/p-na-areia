using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PeNaAreia.UI
{
    /// <summary>
    /// Entrada dos menus (teclado e gamepad ao mesmo tempo). Funciona com o tempo parado (Time.timeScale = 0).
    /// Chame Poll uma vez por quadro; depois leia as propriedades daquele quadro.
    /// </summary>
    public sealed class MenuInput : IDisposable
    {
        const float Threshold = 0.6f;
        const float FirstRepeat = 0.4f;
        const float NextRepeat = 0.12f;

        readonly InputAction navigate, submit, cancel, tabPrev, tabNext, pause;
        int lastX, lastY;
        float repeatTimer;

        /// <summary>-1 esquerda, +1 direita (com repetição ao segurar).</summary>
        public int MoveX { get; private set; }
        /// <summary>+1 para cima, -1 para baixo (com repetição ao segurar).</summary>
        public int MoveY { get; private set; }
        public bool SubmitPressed { get; private set; }
        public bool CancelPressed { get; private set; }
        public bool TabPrevPressed { get; private set; }
        public bool TabNextPressed { get; private set; }
        public bool PausePressed { get; private set; }
        /// <summary>O último botão apertado foi de um gamepad (para mostrar as dicas certas).</summary>
        public bool UsingGamepad { get; private set; }

        public MenuInput()
        {
            navigate = new InputAction("MenuNavegar", InputActionType.Value);
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            navigate.AddBinding("<Gamepad>/dpad");
            navigate.AddBinding("<Gamepad>/leftStick");

            submit = Button("MenuConfirmar", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            cancel = Button("MenuVoltar", "<Keyboard>/escape", "<Keyboard>/backspace", "<Gamepad>/buttonEast");
            tabPrev = Button("MenuAbaAnterior", "<Keyboard>/q", "<Gamepad>/leftShoulder");
            tabNext = Button("MenuProximaAba", "<Keyboard>/e", "<Gamepad>/rightShoulder");
            pause = Button("MenuPausa", "<Keyboard>/escape", "<Gamepad>/start");

            foreach (InputAction action in All())
            {
                action.performed += ctx => UsingGamepad = ctx.control.device is Gamepad;
                action.Enable();
            }
        }

        public void Poll(float unscaledDeltaTime)
        {
            Vector2 v = navigate.ReadValue<Vector2>();
            int dx = 0, dy = 0;
            if (Mathf.Abs(v.y) >= Mathf.Abs(v.x))
            {
                if (v.y > Threshold) dy = 1;
                else if (v.y < -Threshold) dy = -1;
            }
            else if (v.x > Threshold) dx = 1;
            else if (v.x < -Threshold) dx = -1;

            MoveX = MoveY = 0;
            if (dx == 0 && dy == 0)
            {
                lastX = lastY = 0;
            }
            else if (dx != lastX || dy != lastY)
            {
                MoveX = dx; MoveY = dy;
                lastX = dx; lastY = dy;
                repeatTimer = FirstRepeat;
            }
            else
            {
                repeatTimer -= unscaledDeltaTime;
                if (repeatTimer <= 0f)
                {
                    MoveX = dx; MoveY = dy;
                    repeatTimer = NextRepeat;
                }
            }

            SubmitPressed = submit.WasPressedThisFrame();
            CancelPressed = cancel.WasPressedThisFrame();
            TabPrevPressed = tabPrev.WasPressedThisFrame();
            TabNextPressed = tabNext.WasPressedThisFrame();
            PausePressed = pause.WasPressedThisFrame();
        }

        public void Dispose()
        {
            foreach (InputAction action in All()) action.Dispose();
        }

        InputAction[] All() => new[] { navigate, submit, cancel, tabPrev, tabNext, pause };

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (string path in bindings) action.AddBinding(path);
            return action;
        }
    }
}
