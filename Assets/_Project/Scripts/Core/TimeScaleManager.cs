using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mystie.Core
{
    public static class TimeScaleManager
    {
        private static readonly List<TimeScaleRequest> requests = new();
        private static bool paused;

        public static bool IsPaused => paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStatics()
        {
            requests.Clear();
            paused = false;
        }

        public static TimeScaleRequest Request(float scale)
        {
            TimeScaleRequest request = new TimeScaleRequest(scale);
            requests.Add(request);
            Apply();
            return request;
        }

        public static void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            Apply();
        }

        internal static void Release(TimeScaleRequest request)
        {
            if (requests.Remove(request)) Apply();
        }

        internal static void Apply()
        {
            float scale = paused ? 0f : 1f;
            if (!paused)
                foreach (TimeScaleRequest r in requests)
                    scale *= r.scale;

            Time.timeScale = Mathf.Max(0f, scale);
        }
    }

    public class TimeScaleRequest : IDisposable
    {
        public float scale { get; private set; }
        private bool disposed;

        internal TimeScaleRequest(float scale)
        {
            this.scale = scale;
        }

        public void Set(float newScale)
        {
            if (disposed) return;
            scale = newScale;
            TimeScaleManager.Apply();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            TimeScaleManager.Release(this);
        }
    }
}
