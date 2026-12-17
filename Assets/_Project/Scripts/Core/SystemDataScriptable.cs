using System.Collections.Generic;
using Mystie.Audio;
using Mystie.Core;
using Mystie.UI;
using Mystie.UI.Transition;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mystie
{
    [CreateAssetMenu(fileName = "System Data", menuName = "Data/System Data", order = 0)]
    public class SystemDataScriptable : ScriptableObject
    {
        public new string name = GameManager.systemDataPath;

        [Header("Scenes")]

        [Scene] public string mainMenuScene = "MainMenu";
        [Scene] public string transitionScene = "Transition";
        [field: SerializeField] public AbstractSceneTransitionScriptable mainMenuTransition { get; private set; } // optional, falls back to Fade

        [Header("Input")]

        public InputActionAsset actions;

        [Header("Audio")]

        public List<AudioBus> audioBuses = new List<AudioBus>();

        [Header("UI (persistent, spawned by GameManager / UIManager)")]

        [field: SerializeField] public UIManager uiManagerPrefab { get; private set; }
        [field: SerializeField] public ScreenDimManager dimPrefab { get; private set; }      // optional
        [field: SerializeField] public ScreenDimProfile defaultDimProfile { get; private set; }
        [field: SerializeField] public CursorManager cursorPrefab { get; private set; }      // optional software cursor
    }
}
