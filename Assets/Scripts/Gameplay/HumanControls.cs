using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Controles do jogador (teclado e gamepad ao mesmo tempo):
    ///   Mover/mirar: WASD ou setas / analógico esquerdo
    ///   Correr:      Shift / RT
    ///   Dominar:     J / A
    ///   Levantar:    K / X
    ///   Cabecear:    L / Y
    ///   Atacar:      Espaço / B (no saque: segure e solte)
    /// </summary>
    public sealed class HumanControls : IDisposable
    {
        readonly InputAction move, sprint, dominar, levantar, cabecear, atacar;

        public HumanControls()
        {
            move = new InputAction("Mover", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            sprint = Button("Correr", "<Keyboard>/leftShift", "<Gamepad>/rightTrigger");
            dominar = Button("Dominar", "<Keyboard>/j", "<Gamepad>/buttonSouth");
            levantar = Button("Levantar", "<Keyboard>/k", "<Gamepad>/buttonWest");
            cabecear = Button("Cabecear", "<Keyboard>/l", "<Gamepad>/buttonNorth");
            atacar = Button("Atacar", "<Keyboard>/space", "<Gamepad>/buttonEast");
        }

        public Vector2 Move => move.ReadValue<Vector2>();
        public bool Sprint => sprint.IsPressed();
        public bool DominarPressed => dominar.WasPressedThisFrame();
        public bool LevantarPressed => levantar.WasPressedThisFrame();
        public bool CabecearPressed => cabecear.WasPressedThisFrame();
        public bool AtacarPressed => atacar.WasPressedThisFrame();
        public bool AtacarHeld => atacar.IsPressed();
        public bool AtacarReleased => atacar.WasReleasedThisFrame();

        public void SetEnabled(bool enabled)
        {
            foreach (InputAction action in All())
            {
                if (enabled) action.Enable();
                else action.Disable();
            }
        }

        public void Dispose()
        {
            foreach (InputAction action in All()) action.Dispose();
        }

        InputAction[] All() => new[] { move, sprint, dominar, levantar, cabecear, atacar };

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (string path in bindings) action.AddBinding(path);
            return action;
        }
    }
}
