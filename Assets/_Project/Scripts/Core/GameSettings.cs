using System.Collections.Generic;
using FMODUnity;
using Mystie.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mystie.Core
{
    /// <summary>
    /// Thin facade over the static settings classes (AudioSettings, LanguageSettings,
    /// AccessibilitySettings). The old public API is kept so VolumeSlider, LocaleUI etc.
    /// keep working untouched. Rebinding still lives here because Measure Up has it.
    /// </summary>
    public class GameSettings
    {
        public const string REBIND_KEY = "rebinds";

        private readonly SystemDataScriptable systemData;
        private readonly InputActionAsset inputActions;

        public Dictionary<AudioBusType, RuntimeAudioBus> audioBuses => Audio.AudioSettings.audioBuses;

        public GameSettings(SystemDataScriptable data)
        {
            systemData = data;

            // FMOD buses are invalid until banks are loaded. If we're created early
            // (e.g. a UIState's Awake in the boot scene), BootScreen calls LoadAudioBuses() later.
            if (RuntimeManager.HaveAllBanksLoaded) LoadAudioBuses();

            AccessibilitySettings.LoadSettings(data);

            inputActions = data.actions;
            string rebinds = PlayerPrefs.GetString(REBIND_KEY);
            if (inputActions != null && !string.IsNullOrEmpty(rebinds))
                inputActions.LoadBindingOverridesFromJson(rebinds);
        }

        #region Audio

        public void LoadAudioBuses()
        {
            Audio.AudioSettings.LoadAudioBuses(systemData);
        }

        public float GetVolume(AudioBusType busType) => Audio.AudioSettings.GetVolume(busType);

        public void SetVolume(AudioBusType busType, float volume) => Audio.AudioSettings.SetVolume(busType, volume);

        /// <summary>
        /// Call when a volume slider is released (not on every drag tick). RuntimeAudioBus.Volume
        /// writes PlayerPrefs but cannot flush them on WebGL by itself.
        /// </summary>
        public void SavePreferences()
        {
            PlayerPrefs.Save();
        }

        #endregion

        #region Language

        public int LoadLocale() => LanguageSettings.LoadLocale();

        public void LocaleSelected(int index) => LanguageSettings.LocaleSelected(index);

        #endregion

        #region Bindings

        public void SaveBindings()
        {
            if (inputActions == null) return;
            PlayerPrefs.SetString(REBIND_KEY, inputActions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public void ResetAllBindings()
        {
            if (inputActions != null)
                foreach (InputActionMap map in inputActions.actionMaps)
                    map.RemoveAllBindingOverrides();

            PlayerPrefs.DeleteKey(REBIND_KEY);
            PlayerPrefs.Save();
        }

        #endregion
    }
}
