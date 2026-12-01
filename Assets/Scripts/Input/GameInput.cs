using UnityEngine;
using UnityEngine.InputSystem;

namespace Faisca
{
    /// <summary>
    /// Controles do jogo usando o Input System (padrão da Unity 6).
    /// As ações são criadas aqui no código, então não precisa de arquivo .inputactions.
    /// Funciona com teclado e com controle (gamepad).
    ///
    /// Uso: GameInput.Move, GameInput.JumpPressed, GameInput.RunHeld, ...
    /// </summary>
    public static class GameInput
    {
        private const float StickDeadZone = 0.3f;

        private static InputAction move;
        private static InputAction jump;
        private static InputAction run;
        private static InputAction pause;

        /// <summary>Direção com valores -1, 0 ou 1 em cada eixo (sensação "digital" de plataforma).</summary>
        public static Vector2 Move
        {
            get
            {
                EnsureCreated();
                Vector2 v = move.ReadValue<Vector2>();
                return new Vector2(Digital(v.x), Digital(v.y));
            }
        }

        public static bool JumpPressed { get { EnsureCreated(); return jump.WasPressedThisFrame(); } }
        public static bool JumpReleased { get { EnsureCreated(); return jump.WasReleasedThisFrame(); } }
        public static bool RunHeld { get { EnsureCreated(); return run.IsPressed(); } }
        public static bool PausePressed { get { EnsureCreated(); return pause.WasPressedThisFrame(); } }

        private static float Digital(float value)
        {
            if (Mathf.Abs(value) < StickDeadZone) return 0f;
            return Mathf.Sign(value);
        }

        private static void EnsureCreated()
        {
            if (move != null) return;

            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.AddBinding("<Gamepad>/dpad");

            jump = new InputAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth"); // A (Xbox) / X (PlayStation)

            run = new InputAction("Run", InputActionType.Button);
            run.AddBinding("<Keyboard>/leftShift");
            run.AddBinding("<Keyboard>/rightShift");
            run.AddBinding("<Gamepad>/buttonWest");   // X (Xbox) / Quadrado (PlayStation)
            run.AddBinding("<Gamepad>/rightTrigger");

            pause = new InputAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Keyboard>/p");
            pause.AddBinding("<Gamepad>/start");

            move.Enable();
            jump.Enable();
            run.Enable();
            pause.Enable();
        }

        // Limpa as ações ao entrar em Play. Necessário porque a Unity 6 pode
        // pular o "Domain Reload" e manter valores estáticos da sessão anterior.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            move?.Dispose();
            jump?.Dispose();
            run?.Dispose();
            pause?.Dispose();
            move = jump = run = pause = null;
        }
    }
}
