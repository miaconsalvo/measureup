using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace Mystie.UI
{
    public class ChatUI : AppUI
    {
        public DialogueRunner dialogueRunner;

        public Transform anchor;

        [SerializeField] private PhoneChatDialogueHelper dialogueHelper;

        private string convoNodeStart;

        [SerializeField] protected Button completeStageButton;

        public override void OnOpen()
        {
            if (open == true) return;
            base.OnOpen();

            if (string.IsNullOrEmpty(convoNodeStart))
            {
                OnDisplayDone();
                return;
            }

            if (completeStageButton != null)
                completeStageButton.gameObject.SetActive(false);

            StartConvo(convoNodeStart);
        }

        public override void OnClose()
        {
            base.OnClose();
            dialogueHelper?.SetFastForward(false);
        }

        public void QueueConvo(string nodeStart)
        {
            convoNodeStart = nodeStart;
        }

        public void StartConvo(string nodeStart)
        {
            dialogueRunner.onDialogueComplete.RemoveListener(OnConvoEnd);
            dialogueRunner.onDialogueComplete.AddListener(OnConvoEnd);
            dialogueRunner.StartDialogue(nodeStart);
        }

        private void OnConvoEnd()
        {
            dialogueRunner.onDialogueComplete.RemoveListener(OnConvoEnd);

            // Flush to not replay conversation
            convoNodeStart = string.Empty;

            if (completeStageButton != null)
                completeStageButton.gameObject.SetActive(true);
            OnDisplayDone();
        }

        public override void Clear()
        {
            base.Clear();
        }

        protected override void OnFastForward()
        {
            base.OnFastForward();
            dialogueHelper?.SetFastForward(fastForward);
        }
    }
}
