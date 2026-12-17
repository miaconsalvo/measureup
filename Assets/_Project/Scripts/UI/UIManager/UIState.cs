using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FMODUnity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.UI;
using VInspector;

namespace Mystie.UI
{
    public class UIState : MonoBehaviour
    {
        public event Action onEnter;
        public event Action onDisplay;
        public event Action onExit;
        public event Action onSubmit;
        public event Action onCancel;
        public event Action onConfirm;

        private RectTransform rect;

        protected UIManager manager;

        [field: Tab("Display")]

        [SerializeField] private GameObject firstSelected;
        [SerializeField] protected bool showCursor = true;
        [SerializeField][Min(0)] private float fadeOutTime = 0.05f;
        [SerializeField][Min(0)] private float fadeInTime = 0.25f;
        [SerializeField] private bool hideOnPause = true;

        // Legacy single canvas: migrated into `canvases` automatically (Awake + OnValidate).
        [SerializeField] private CanvasGroup canvas;
        [SerializeField] private List<CanvasGroup> canvases = new List<CanvasGroup>();
        [SerializeField] public UIState pauseState;

        [Foldout("Dimming")]

        // Shared dim (ScreenDimManager). Needs SystemData.dimPrefab, otherwise it's a no-op.
        [SerializeField] private bool dimsScreen;
        [ShowIf("dimsScreen")]
        [SerializeField] private ScreenDimProfile dimProfile;
        [EndIf]

        // Legacy per-state dim panel: still fades with the state exactly like before.
        // To migrate a state: clear this, tick "dimsScreen".
        [SerializeField] private CanvasGroup canvasBackground;

        [SerializeField] private bool autoClose = false;
        [SerializeField][ShowIf("autoClose")][Min(0)] private float autoCloseTime = 1f;
        [EndIf]

        [EndFoldout]

        [Tab("Input")]

        public bool closeStateOnSubmit = false;
        public bool closeStateOnCancel = true;

        [Foldout("Buttons")]

        [SerializeField] protected Button submitBtn;
        [SerializeField] protected Button cancelBtn;
        [SerializeField] protected Button pauseBtn;
        [SerializeField] protected Button closeBtn;

        [EndFoldout]

        [SerializeField] protected List<NavButton> navButtons = new List<NavButton>();

        [EndTab]

        [Space]

        [Foldout("Confirmation")]

        [SerializeField] protected LocalizedString submitPopupText;
        [SerializeField] protected LocalizedString closePopupText;

        [Foldout("Events")]

        [SerializeField] private UnityEvent onDisplayEvent;
        [Foldout("Events"), SerializeField] private UnityEvent onExitEvent;

        [Foldout("Audio")]

        [SerializeField] private EventReference displaySFX;
        [SerializeField] private EventReference closeSFX;

        [EndFoldout]

        private GameObject selectedObject;
        private Coroutine displayCoroutine;
        private Coroutine hideCoroutine;
        private readonly List<Tween> canvasTweens = new List<Tween>();
        private float autoCloseRemaining = -1f;

        public bool IsCurrent => manager != null && manager.CurrentState == this;
        public bool IsInStack => manager != null && manager.stateStack.Contains(this);

        // CanvasGroup used as the "requester" for the shared dim.
        private CanvasGroup PrimaryCanvas => canvases.Count > 0 ? canvases[0] : null;

        protected virtual void Awake()
        {
            rect = GetComponent<RectTransform>();
            manager = UIManager.Instance;

            MigrateLegacyCanvas();
            Hide(); // immediate (the other project fades this out in a coroutine; immediate avoids a flash and works on inactive objects)
        }

        protected virtual void OnEnable()
        {
            if (submitBtn != null) submitBtn.onClick.AddListener(Submit);
            if (cancelBtn != null) cancelBtn.onClick.AddListener(Cancel);
            if (pauseBtn != null) pauseBtn.onClick.AddListener(Pause);
            if (closeBtn != null) closeBtn.onClick.AddListener(CloseState);

            foreach (NavButton navButton in navButtons)
            {
                navButton.Sub(manager);
            }
        }

        protected virtual void OnDisable()
        {
            if (submitBtn != null) submitBtn.onClick.RemoveListener(Submit);
            if (cancelBtn != null) cancelBtn.onClick.RemoveListener(Cancel);
            if (pauseBtn != null) pauseBtn.onClick.RemoveListener(Pause);
            if (closeBtn != null) closeBtn.onClick.RemoveListener(CloseState);

            foreach (NavButton navButton in navButtons)
            {
                navButton.Unsub();
            }
        }

        private void Update()
        {
            if (autoCloseRemaining < 0f || !IsCurrent) return;

            autoCloseRemaining -= Time.unscaledDeltaTime;
            if (autoCloseRemaining <= 0f)
            {
                autoCloseRemaining = -1f;
                CloseState();
            }
        }

        #region Lifecycle (coroutine based; handles are stored so StopCoroutine actually stops something)

        public virtual IEnumerator DisplayStateRoutine()
        {
            onEnter?.Invoke();

            if (hideCoroutine != null) StopCoroutine(hideCoroutine);

            if (rect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            manager.SetCursorVisible(showCursor);

            if (!displaySFX.IsNull) RuntimeManager.PlayOneShot(displaySFX);

            displayCoroutine = StartCoroutine(ShowRoutine(false));
            yield return displayCoroutine;

            SetSelectedGameObject();
            ArmAutoClose();

            onDisplayEvent?.Invoke();
            onDisplay?.Invoke();
        }

        public virtual IEnumerator ResumeStateRoutine()
        {
            if (hideCoroutine != null) StopCoroutine(hideCoroutine);
            KillCanvasTweens();

            if (hideOnPause)
            {
                displayCoroutine = StartCoroutine(ShowRoutine(true));
                yield return displayCoroutine;
            }

            SetSelectedGameObject();
            ArmAutoClose();
        }

        public virtual IEnumerator PauseStateRoutine()
        {
            selectedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            autoCloseRemaining = -1f;

            if (displayCoroutine != null) StopCoroutine(displayCoroutine);
            KillCanvasTweens();

            if (hideOnPause)
            {
                hideCoroutine = StartCoroutine(HideRoutine(true));
                yield return hideCoroutine;
            }
        }

        public virtual IEnumerator CloseStateRoutine(bool immediate = false)
        {
            if (displayCoroutine != null) StopCoroutine(displayCoroutine);
            if (hideCoroutine != null) StopCoroutine(hideCoroutine);

            KillCanvasTweens();
            autoCloseRemaining = -1f;
            selectedObject = null;

            if (immediate) Hide();
            else
            {
                hideCoroutine = StartCoroutine(HideRoutine(false));
                yield return hideCoroutine;

                if (!closeSFX.IsNull) RuntimeManager.PlayOneShot(closeSFX);
            }

            onExitEvent?.Invoke();
            onExit?.Invoke();
        }

        private void ArmAutoClose()
        {
            autoCloseRemaining = autoClose ? autoCloseTime : -1f;
        }

        #endregion

        /// <summary>Set as current UI state.</summary>
        public virtual void SetState()
        {
            if (manager.CurrentState != this)
                manager.SetState(this);
        }

        /// <summary>Close if current UI state (asks for confirmation first if closePopupText is set).</summary>
        public virtual void CloseState()
        {
            if (manager.CurrentState != this) return;

            if (!closePopupText.IsEmpty)
                PopupEvents.RequestConfirmation(closePopupText, OnClose);
            else OnClose();
        }

        public virtual void OnClose()
        {
            manager.CloseState();
        }

        #region Canvas

        private void MigrateLegacyCanvas()
        {
            if (canvas != null && !canvases.Contains(canvas))
                canvases.Add(canvas);
        }

        private void KillCanvasTweens()
        {
            foreach (Tween tween in canvasTweens)
                tween?.Kill();
            canvasTweens.Clear();
        }

        [Button]
        public void Show(bool resume = false)
        {
            foreach (CanvasGroup c in canvases)
            {
                if (c == null) continue;
                c.alpha = 1f;
                c.blocksRaycasts = true;
            }

            if (!resume && canvasBackground != null)
            {
                canvasBackground.alpha = 1f;
                canvasBackground.blocksRaycasts = true;
            }

            if (Application.isPlaying && !resume && dimsScreen && manager != null)
                manager.RequestDim(PrimaryCanvas, dimProfile);
        }

        [Button]
        public void Hide(bool pause = false)
        {
            foreach (CanvasGroup c in canvases)
            {
                if (c == null) continue;
                c.alpha = 0;
                c.blocksRaycasts = false;
            }

            if (!pause && canvasBackground != null)
            {
                canvasBackground.alpha = 0;
                canvasBackground.blocksRaycasts = false;
            }

            // NOTE: the other project checks `pause &&` here, which leaks the dim on immediate closes
            // (ClearStates uses immediate). Release when NOT pausing, same as HideRoutine.
            if (Application.isPlaying && !pause && dimsScreen && manager != null)
                manager.ReleaseDim(PrimaryCanvas);
        }

        public IEnumerator ShowRoutine(bool resume = false)
        {
            canvasTweens.Clear();
            foreach (CanvasGroup c in canvases)
            {
                if (c == null) continue;
                canvasTweens.Add(c.DOFade(1, fadeInTime).SetUpdate(true));
            }

            if (!resume && canvasBackground != null)
                canvasTweens.Add(canvasBackground.DOFade(1, fadeInTime).SetUpdate(true));

            if (!resume && dimsScreen)
                manager.RequestDim(PrimaryCanvas, dimProfile);

            yield return new WaitForSecondsRealtime(fadeInTime);

            foreach (CanvasGroup c in canvases)
            {
                if (c == null) continue;
                c.blocksRaycasts = true;
            }

            if (!resume && canvasBackground != null) canvasBackground.blocksRaycasts = true;
        }

        public IEnumerator HideRoutine(bool pause = false)
        {
            canvasTweens.Clear();
            foreach (CanvasGroup c in canvases)
            {
                if (c == null) continue;
                canvasTweens.Add(c.DOFade(0, fadeOutTime).SetUpdate(true));
                c.blocksRaycasts = false;
            }

            if (!pause && canvasBackground != null)
            {
                canvasTweens.Add(canvasBackground.DOFade(0, fadeOutTime).SetUpdate(true));
                canvasBackground.blocksRaycasts = false;
            }

            if (!pause && dimsScreen)
                manager.ReleaseDim(PrimaryCanvas);

            yield return new WaitForSecondsRealtime(fadeOutTime);
        }

        #endregion

        #region Inputs

        public virtual void Escape()
        {
            if (pauseState != null) Pause();
            else Cancel();
        }

        public virtual void Submit()
        {
            if (manager.CurrentState != this) return;

            if (!submitPopupText.IsEmpty)
                PopupEvents.RequestConfirmation(submitPopupText, OnSubmit);
            else OnSubmit();
        }

        public virtual void OnSubmit()
        {
            onSubmit?.Invoke();
            if (closeStateOnSubmit) manager.CloseState();
        }

        public virtual void Confirm()
        {
            if (manager.CurrentState != this) return;

            onConfirm?.Invoke();
        }

        public virtual void Cancel()
        {
            onCancel?.Invoke();
            if (closeStateOnCancel) manager.CloseState();
        }

        public virtual void Pause()
        {
            if (pauseState != null) manager.SetState(pauseState);
            Debug.Log("Pause (" + gameObject.name + ")");
        }

        #endregion

        public void SetSelectedGameObject()
        {
            if (EventSystem.current == null) return;

            if (selectedObject == null || !selectedObject.activeInHierarchy)
                selectedObject = firstSelected;
            EventSystem.current.SetSelectedGameObject(selectedObject);
        }

        private void OnValidate()
        {
            MigrateLegacyCanvas();
        }
    }
}
