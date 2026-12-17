using System.Collections.Generic;
using UnityEngine;

namespace Mystie.Audio
{
    /// <summary>
    /// Static home for FMOD bus volumes (moved out of GameSettings).
    /// NOTE: buses only resolve once FMOD banks are loaded, so GameSettings
    /// loads them lazily and BootScreen re-runs LoadAudioBuses after the bank wait.
    /// </summary>
    public static class AudioSettings
    {
        public static Dictionary<AudioBusType, RuntimeAudioBus> audioBuses { get; private set; }
        public static bool IsLoaded => audioBuses != null && audioBuses.Count > 0;

        private const float defaultVolume = 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            audioBuses = null;
        }

        public static void LoadAudioBuses(SystemDataScriptable data)
        {
            if (data == null) return;

            audioBuses = new Dictionary<AudioBusType, RuntimeAudioBus>();

            foreach (AudioBus b in data.audioBuses)
            {
                if (!audioBuses.ContainsKey(b.type))
                {
                    RuntimeAudioBus audioBus = new RuntimeAudioBus(b);
                    if (!audioBus.IsValid) continue;

                    audioBuses.Add(b.type, audioBus);
                }
            }
        }

        public static float GetVolume(AudioBusType busType)
        {
            if (audioBuses == null || !audioBuses.ContainsKey(busType))
            {
                Debug.LogWarning("AudioSettings: No audio bus of type " + busType);
                return defaultVolume;
            }

            return audioBuses[busType].Volume;
        }

        public static void SetVolume(AudioBusType busType, float volume)
        {
            if (audioBuses == null || !audioBuses.ContainsKey(busType))
            {
                Debug.LogWarning("AudioSettings: No audio bus of type " + busType);
                return;
            }

            audioBuses[busType].Volume = volume;
        }
    }
}
