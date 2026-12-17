using System;
using System.Collections.Generic;
using Mystie.Core;
using Mystie.UI.Transition;
using Mystie.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.InputSystem.InputAction;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Mystie.UI
{
    /// <summary>
    /// Persistent UI state-stack manager. Spawned from SystemData.uiManagerPrefab the first time
    /// anything asks for UIManager.Instance. Scene-specific UI lives in its own scene objects
    /// (e.g. DressupUIManager) and just pushes UIStates onto this stack.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [field: SerializeField] public Canvas canvas { get; private set; }
        private InputManager input;

        #region Singleton

        public static UIManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<UIManager>();

                    if (instance == null)
                    {
                        UIManager prefab = GameManager.Instance?.systemData?.uiManagerPrefab;
                        if (prefab == null)
                        {
                            Debug.LogError("UIManager: no UIManager in the scene and SystemData.uiManagerPrefab is not set.");
                            return null;
                        }
                        instance = Instantiate(prefab);
                    }
                }
                return instance;
            }
        }

        protected static UIManager instance;

        #endregion

        public CursorManager cursor { get; private set; }   // may be null (OS cursor is used instead)
        public ScreenDimManager dim { get; private set; }   // may be null (no shared dimming)

        [SerializeField] private Vector2 refResolution = new Vector2(1920, 1080);

        public static Vector2 RefResolution { get { return Instance.refResolution; } }
        public static float ScreenScale => Screen.width / RefResolution.x;

        [SerializeField] private bool showCursorByDefault = true;
        public Stack<UIState> stateStack { get; protected set; } = new Stack<UIState>();

        /// <summary>Top of the stack. Silently drops entries whose GameObjects were destroyed (scene changes).</summary>
        public UIState CurrentState
        {
            get
            {
                while (stateStack.Count > 0 && stateStack.Peek() == null) stateStack.Pop();
                return stateStack.Count > 0 ? stateStack.Peek() : null;
            }
        }

        private float lastStateChangeTime = 0f;
        private const float INPUT_BUFFER_TIME = 0.1f; // 100ms buffer
        private bool IsInputBuffer { get => Time.unscaledTime - lastStateChangeTime >= INPUT_BUFFER_TIME; }

        [field: SerializeField] public bool showDebug { get; protected set; }

        private bool isDestroyed;

        void Awake()
        {
            // A UIManager already exists (e.g. one was left in a scene): this one is the duplicate.
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            GameManager gm = GameManager.Instance;
            input = gm.inputManager;
            cursor = gm.cursor;
            dim = gm.dim;

            SetCursorVisible(showCursorByDefault);

            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneTransitioner.onBeforeSceneLoad += HandleBeforeSceneLoad;
        }

        protected void OnEnable()
        {
            if (input == null) return;

            input.actions.UI.Submit.started += OnSubmit;
            input.actions.UI.Cancel.started += OnCancel;
            input.actions.UI.Pause.started += OnPause;
        }

        protected void OnDisable()
        {
            if (input == null) return; // destroyed duplicate: don't touch global state

            input.actions.UI.Submit.started -= OnSubmit;
            input.actions.UI.Cancel.started -= OnCancel;
            input.actions.UI.Pause.started -= OnPause;

            GameManager.Unpause();
        }

        protected void OnDestroy()
        {
            if (instance != this) return;

            isDestroyed = true;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneTransitioner.onBeforeSceneLoad -= HandleBeforeSceneLoad;
            instance = null;
        }

        /// <summary>Old scene is still alive here, so the shared dim image can be rescued before it is destroyed with it.</summary>
        private void HandleBeforeSceneLoad()
        {
            stateStack.Clear();
            if (dim != null) dim.ReturnToRoot();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            stateStack.Clear();
            SetCursorVisible(showCursorByDefault);
        }

        #region State Management

        public void OnStateChange()
        {
            lastStateChangeTime = Time.unscaledTime;
        }

        public void SetState(UIState newState)
        {
            if (newState == null) return;

            UIState current = CurrentState;
            if (current != null)
            {
                if (showDebug) Debug.Log("UIManager: Paused state: " + current.name);
                StartCoroutine(current.PauseStateRoutine()); // pause the current state
            }
            if (showDebug) Debug.Log("UIManager: Set state: " + newState.name);

            OnStateChange();
            stateStack.Push(newState); // we push the new state on top of the stack
            RepositionDim(newState);
            StartCoroutine(newState.DisplayStateRoutine());
        }

        public void CloseState(bool immediate = false)
        {
            if (isDestroyed) return;

            UIState current = CurrentState;
            if (current == null)
            {
                SetCursorVisible(showCursorByDefault);
                return;
            }

            if (showDebug) Debug.Log("UIManager: Closing State " + current.name);

            OnStateChange();

            StartCoroutine(stateStack.Pop().CloseStateRoutine(immediate));

            UIState next = CurrentState;
            if (next != null)
            {
                RepositionDim(next);
                StartCoroutine(next.ResumeStateRoutine());
            }
        }

        public void ClearStates()
        {
            if (showDebug) Debug.Log("UIManager: Clear all states");
            while (CurrentState != null) CloseState(true);
        }

        #endregion

        #region Dim (null-safe wrappers so UIState doesn't care whether a dim prefab exists)

        public void RequestDim(Component requester, ScreenDimProfile profile)
        {
            if (dim != null && requester != null) dim.RequestDim(requester, profile);
        }

        public void ReleaseDim(Component requester)
        {
            if (dim != null && requester != null) dim.ReleaseDim(requester);
        }

        public void RepositionDim(Component top)
        {
            if (dim != null && top != null) dim.RepositionToTop(top);
        }

        #endregion

        #region Input Management

        public void OnSubmit(CallbackContext ctx) { if (IsInputBuffer) CurrentState?.Submit(); }

        public void OnCancel(CallbackContext ctx) { if (IsInputBuffer) CurrentState?.Cancel(); }

        public void OnEscape() { if (IsInputBuffer) CurrentState?.Escape(); }

        public void OnPause(CallbackContext ctx) { Pause(); }

        public void Pause() { if (IsInputBuffer) CurrentState?.Pause(); }

        #endregion

        public void SetCursorVisible(bool isVisible)
        {
            if (cursor != null) cursor.SetVisible(isVisible);
            else Cursor.visible = isVisible;
        }

        public string GetStateStackString()
        {
            string s = "UIManager: State Stack\n";

            foreach (UIState state in stateStack)
            {
                s += "\n\tUI State: " + state.gameObject.name;
            }

            return s;
        }

#if UNITY_EDITOR
        protected virtual void OnGUI()
        {
            if (showDebug && Selection.Contains(gameObject))
            {
                GUIStyle style = new GUIStyle();
                float ratio = UIManager.ScreenScale;
                style.fontSize = (int)Math.Ceiling(24 * ratio);
                style.normal.textColor = Color.red;

                Vector2 size = new Vector2(200f, 200f) * ratio;
                Vector2 offset = new Vector2(48f, 48f) * ratio;
                Vector2 gap = new Vector2(0f, 24f) * ratio;

                RectData rect = new RectData(size.x, size.y, offset.x, offset.y, gap.x, gap.y);

                string displayText = GetStateStackString();

                GUI.Label(rect.GetRect(0), displayText, style);
            }
        }
#endif
    }
}
