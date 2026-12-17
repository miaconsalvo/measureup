using System;
using System.Collections;
using MeasureUp.Core;
using Mystie.Dressup;
using Mystie.UI;
using Mystie.UI.Transition;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace Mystie.Core
{
    public class GameManager : MonoBehaviour
    {
        public static event Action<GameState> onGameStateChanged;
        public static event Action onPause;
        public static event Action onUnpause;

        public GameSettings gameSettings { get; private set; }
        public SystemDataScriptable systemData { get; private set; }
        public SceneTransitioner sceneTransitioner { get; private set; }
        public InputManager inputManager { get; private set; }
        public CursorManager cursor { get; private set; }     // null if no cursor prefab is assigned
        public ScreenDimManager dim { get; private set; }     // null if no dim prefab is assigned

        public InputActionAsset actions { get; private set; }
        public Controls controls => inputManager.actions;

        public static bool isPaused { get; private set; } = false;
        public static GameState gameState { get; private set; }

        public const string systemDataPath = "System Data";

        public static string playerName = "Cindy";
        [YarnFunction("playername")]
        public static string Playername() { return playerName; }

        #region Singleton

        protected static GameManager instance;
        private static bool isQuitting;

        public static GameManager Instance
        {
            get
            {
                if (instance == null && !isQuitting) Create();
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            isQuitting = false;
        }

        private static void Create()
        {
            GameObject gmObj = new GameObject("Game Manager");
            instance = gmObj.AddComponent<GameManager>();   // assigned BEFORE Initialize so re-entrant Instance calls are safe
            instance.Initialize();
        }

        #endregion

        private void Initialize()
        {
            DontDestroyOnLoad(gameObject);

            isPaused = false;

            systemData = Resources.Load<SystemDataScriptable>(systemDataPath);
            if (systemData == null)
            {
                Debug.LogError("GameManager: System Data not found.");
                return;
            }

            gameSettings = new GameSettings(systemData);

            inputManager = InputManager.Instance;
            actions = systemData.actions;

            if (systemData.cursorPrefab != null)
            {
                Cursor.visible = false;
                cursor = Instantiate(systemData.cursorPrefab);
            }

            if (systemData.dimPrefab != null)
            {
                dim = Instantiate(systemData.dimPrefab);
                dim.Initialize(systemData.defaultDimProfile);
            }

            sceneTransitioner = SceneTransitioner.Instance;

            InventoryManager.LoadClothingData();
            SaveDataManager.LoadGameData(GameData.NewGameData());
            SaveManager.LoadSaveFiles();

            // Keep errors in release builds, drop the (many) Debug.Log calls - big win on WebGL.
            Debug.unityLogger.filterLogType = Debug.isDebugBuild ? LogType.Log : LogType.Error;

            Debug.Log("Game Manager: Instantiated");
        }

        private IEnumerator Start()
        {
            // Wait for the localization system to initialize, loading Locales, preloading etc.
            yield return LocalizationSettings.InitializationOperation;
            gameSettings.LoadLocale();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        public static void SetGameState(GameState state)
        {
            if (gameState == state) return;

            gameState = state;
            onGameStateChanged?.Invoke(gameState);
        }

        public static void Pause()
        {
            if (isPaused) return;

            gameState = GameState.Pause;

            isPaused = true;
            TimeScaleManager.SetPaused(true);
            onPause?.Invoke();
        }

        public static void Unpause()
        {
            if (!isPaused) return;

            gameState = GameState.Play;

            isPaused = false;
            TimeScaleManager.SetPaused(false);
            onUnpause?.Invoke();
        }

        public void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Unpause();
        }

        public void LoadMainMenu()
        {
            Unpause();
            Debug.Log("Loading main menu...");
            gameState = GameState.MainMenu;
            LoadScene(systemData.mainMenuScene, systemData.mainMenuTransition);
        }

        private void LoadScene(string scene, AbstractSceneTransitionScriptable transition)
        {
            if (transition != null) sceneTransitioner.LoadScene(scene, transition);
            else sceneTransitioner.LoadScene(scene, SceneTransitionMode.Fade);
        }

        public static void Quit()
        {
            Debug.Log("Quitting the game...");

#if UNITY_EDITOR

            if (UnityEditor.EditorApplication.isPlaying == true)
                UnityEditor.EditorApplication.isPlaying = false;

#endif

            Application.Quit();
        }
    }

    public enum GameState
    {
        StartScreen,
        MainMenu,
        Play,
        Pause,
        Gameover
    }
}
