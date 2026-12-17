using MeasureUp.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mystie
{
    /// <summary>
    /// Owns the generated Controls wrapper (previously GameManager.controls + UIManager's static copy).
    /// Plain class, created once by GameManager. The UI map is enabled for the lifetime of the game.
    /// </summary>
    public class InputManager
    {
        private static InputManager instance;
        public static InputManager Instance
        {
            get
            {
                if (instance == null) instance = new InputManager();
                return instance;
            }
        }

        public Controls actions { get; private set; }

        /// <summary>Pointer position in screen pixels.</summary>
        public Vector2 point => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public InputManager()
        {
            actions = new Controls();
            EnableUI();
        }

        public void EnableUI() => actions.UI.Enable();

        public void DisableUI() => actions.UI.Disable();
    }
}
