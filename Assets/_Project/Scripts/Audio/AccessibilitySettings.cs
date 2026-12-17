using System;
using UnityEngine;

namespace Mystie
{
    public static class AccessibilitySettings
    {
        public const string READING_SPEED_KEY = "reading_speed";
        public const string DIALOGUE_SCALE_KEY = "dialogue_scale";

        public static Action<float> onReadingSpeedSet;
        public static Action<float> onDialogueScaleSet;

        /// <summary>
        /// Multiplier applied to the per-character portion of auto-advance delay.
        /// Higher values = slower auto-advance (more time to read).
        /// </summary>
        public static float ReadingSpeedMult = 1f;
        public static float DialogueScale = 1f;

        public static void LoadSettings(SystemDataScriptable data)
        {
            if (PlayerPrefs.HasKey(READING_SPEED_KEY))
                ReadingSpeedMult = PlayerPrefs.GetFloat(READING_SPEED_KEY);
            if (PlayerPrefs.HasKey(DIALOGUE_SCALE_KEY))
                DialogueScale = PlayerPrefs.GetFloat(DIALOGUE_SCALE_KEY);
        }

        public static void SetReadingSpeed(float speed)
        {
            ReadingSpeedMult = speed;
            PlayerPrefs.SetFloat(READING_SPEED_KEY, ReadingSpeedMult);
            onReadingSpeedSet?.Invoke(speed);
        }

        public static void SetDialogueScale(float scale)
        {
            DialogueScale = scale;
            PlayerPrefs.SetFloat(DIALOGUE_SCALE_KEY, DialogueScale);
            onDialogueScaleSet?.Invoke(scale);
        }
    }
}
