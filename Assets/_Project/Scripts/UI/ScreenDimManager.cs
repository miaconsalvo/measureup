using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Mystie.UI
{
    public class ScreenDimManager : MonoBehaviour
    {
        [SerializeField] private Image dimImage;

        private ScreenDimProfile defaultProfile;

        private struct DimRequest
        {
            public Component requester;
            public ScreenDimProfile profile;
        }

        private readonly List<DimRequest> requests = new List<DimRequest>();
        private Tween colorTween;

        public bool showDebug;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            dimImage.color = new Color(0f, 0f, 0f, 0f);
            dimImage.raycastTarget = false;
        }

        public void Initialize(ScreenDimProfile fallbackProfile)
        {
            defaultProfile = fallbackProfile;
        }

        public void ReturnToRoot()
        {
            colorTween?.Kill();
            requests.Clear();

            dimImage.transform.SetParent(transform, false);
            dimImage.color = new Color(0f, 0f, 0f, 0f);
            dimImage.raycastTarget = false;

            if (showDebug)
                Debug.Log($"[ScreenDim] ReturnToRoot called. Requests count before: {requests.Count}");
        }

        /// <summary>
        /// Ask for a dim. Safe to call every time a window opens, from any
        /// script - if the screen is already at least this dark, nothing
        /// visibly changes.
        /// </summary>
        public void RequestDim(Component requester, ScreenDimProfile profile)
        {
            ScreenDimProfile resolved = profile != null ? profile : defaultProfile;
            if (resolved == null)
            {
                Debug.LogWarning($"ScreenDimManager: no profile given by {requester.name} and no default dim profile is set on SystemData.");
                return;
            }

            if (showDebug)
                Debug.Log($"[ScreenDim] REQUEST from {requester.name} (parent: {requester.transform.parent?.name ?? "null"})", this);

            requests.RemoveAll(r => r.requester == requester);
            requests.Add(new DimRequest { requester = requester, profile = resolved });

            // Keep the screen sitting directly behind whoever most recently asked for it,
            // so it renders above everything older but below the newest window.
            RepositionBehind(requester);
            Apply(resolved.fadeOutTime);
        }

        /// <summary>
        /// Release a previously made dim request. If other requesters are
        /// still active, the scrim settles back to the darkest of those
        /// instead of clearing.
        /// </summary>
        public void ReleaseDim(Component requester)
        {
            int index = requests.FindIndex(r => r.requester == requester);
            if (index < 0)
            {
                if (showDebug)
                    Debug.Log($"[ScreenDim] RELEASE called for {requester.name} but no matching request found (safe no-op)");
                return; // nothing to release - safe no-op
            }

            ScreenDimProfile released = requests[index].profile;
            requests.RemoveAt(index);

            if (showDebug)
                Debug.Log($"[ScreenDim] RELEASE from {requester.name} (remaining requests: {requests.Count})");

            if (requests.Count > 0)
            {
                Component lastRequester = requests[requests.Count - 1].requester;
                if (showDebug)
                    Debug.Log($"[ScreenDim] Repositioning behind remaining requester: {lastRequester.name}");
                RepositionBehind(requests[requests.Count - 1].requester);
            }
            else
            {
                if (showDebug)
                    Debug.Log($"[ScreenDim] No requests remaining - dim will fade out");
            }

            Apply(released.fadeOutTime);
        }

        private void RepositionBehind(Component requester)
        {
            Transform dimTransform = dimImage.transform;
            Transform targetParent = requester.transform.parent;

            if (showDebug)
                Debug.Log($"[ScreenDim] Repositioning behind {requester.name} (requester parent: {targetParent?.name ?? "null"})");

            if (dimTransform.parent != targetParent)
            {
                if (showDebug)
                    Debug.Log($"[ScreenDim]   Moving dim from parent '{dimTransform.parent?.name ?? "null"}' to '{targetParent?.name ?? "null"}'");
                dimTransform.SetParent(targetParent, false);
            }

            int targetIndex = requester.transform.GetSiblingIndex();

            if (dimTransform.GetSiblingIndex() < targetIndex)
                targetIndex--;

            if (showDebug)
            {
                Debug.Log($"[ScreenDim]   Setting sibling index to {targetIndex} (requester index: {requester.transform.GetSiblingIndex()})");
            }

            dimTransform.SetSiblingIndex(targetIndex);

            if (showDebug)
                Debug.Log($"[ScreenDim]   Final parent: '{dimTransform.parent?.name ?? "null"}', sibling index: {dimTransform.GetSiblingIndex()}");
        }

        public void RepositionToTop(Component top)
        {
            if (top == null || requests.Count == 0)
            {
                if (showDebug && top == null)
                    Debug.Log($"[ScreenDim] RepositionToTop called with null top");
                return;
            }

            if (showDebug)
                Debug.Log($"[ScreenDim] RepositionToTop: repositioning behind {top.name}");
            RepositionBehind(top);
        }

        private void Apply(float fallbackFadeOutTime)
        {
            requests.RemoveAll(r => r.requester == null);

            if (showDebug && requests.Count > 0)
            {
                string requesters = string.Join(", ", requests.Select(r => r.requester.name));
                Debug.Log($"[ScreenDim] Apply: {requests.Count} active request(s): {requesters}");
            }

            colorTween?.Kill();

            if (requests.Count == 0)
            {
                if (showDebug)
                    Debug.Log($"[ScreenDim] Apply: No requests → fading out to transparent, raycastTarget = false");

                dimImage.raycastTarget = false;
                colorTween = dimImage.DOColor(new Color(0f, 0f, 0f, 0f), fallbackFadeOutTime).SetUpdate(true);
                return;
            }

            ScreenDimProfile darkest = requests.OrderByDescending(r => r.profile.color.a).First().profile;
            if (showDebug)
                Debug.Log($"[ScreenDim] Apply: darkest alpha = {darkest.color.a}, fading in over {darkest.fadeInTime}s");
            //dimImage.raycastTarget = true;
            colorTween = dimImage.DOColor(darkest.color, darkest.fadeInTime).SetUpdate(true);
        }
    }
}
