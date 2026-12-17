using System.Collections;
using Mystie.Dialogue;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using Yarn.Unity;

namespace Mystie.UI
{
    public class UIDialogueState : UIState
    {
        public DialogueRunner dialogueRunner;
        public string startNode;
        public bool skippable;
        [SerializeField] protected Button skipButton;
        [SerializeField] protected LocalizedString skipPopupText;

        protected override void OnDisable()
        {
            base.OnDisable();
            dialogueRunner.onDialogueComplete.RemoveListener(CloseState);
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipDialogue);
            }
        }

        public override IEnumerator DisplayStateRoutine()
        {
            yield return StartCoroutine(base.DisplayStateRoutine());

            Debug.Log("Started convo: " + startNode);

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(skippable);
                skipButton.onClick.AddListener(SkipDialogue);
            }

            dialogueRunner.onDialogueComplete.AddListener(CloseState);
            dialogueRunner.StartDialogue(startNode);
        }

        public void StopDialogue()
        {
            startNode = string.Empty;

            dialogueRunner.onDialogueComplete.RemoveListener(CloseState);

            if (dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.Stop();
            }

            DialogueManagerCommands.ResetScene();

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(false);
                skipButton.onClick.RemoveListener(SkipDialogue);
            }
        }

        // Replaces the old HideState() / HideStateRoutine() pair.
        public override IEnumerator CloseStateRoutine(bool immediate = false)
        {
            StopDialogue();
            yield return StartCoroutine(base.CloseStateRoutine(immediate));
        }

        public void SetDialogue(string startNode, bool skippable = true)
        {
            this.startNode = startNode;
            this.skippable = skippable;
        }

        public void SetState(string startNode, bool skippable = true)
        {
            if (startNode == string.Empty) return;
            SetDialogue(startNode, skippable);
            SetState();
        }

        protected void SkipDialogue()
        {
            if (!skipPopupText.IsEmpty)
                PopupEvents.RequestConfirmation(skipPopupText, CloseState);
            else CloseState();
        }
    }
}
