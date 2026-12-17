using UnityEngine;

namespace Mystie
{
    /// <summary>
    /// Wasn't in the upload, so this is a minimal version matching how ScreenDimManager uses it
    /// (color, fadeInTime, fadeOutTime). Swap in your own if you have one.
    /// </summary>
    [CreateAssetMenu(fileName = "Dim Profile", menuName = "Data/UI/Screen Dim Profile")]
    public class ScreenDimProfile : ScriptableObject
    {
        public Color color = new Color(0f, 0f, 0f, 0.6f);
        public float fadeInTime = 0.25f;
        public float fadeOutTime = 0.25f;
    }
}
