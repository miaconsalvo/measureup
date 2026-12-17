using System.Collections;
using Mystie.Core;
using UnityEngine;

namespace Mystie.UI
{
    public class UIStatePause : UIState
    {
        public override IEnumerator DisplayStateRoutine()
        {
            GameManager.Pause();
            yield return StartCoroutine(base.DisplayStateRoutine());
        }

        // Unpause when the state actually closes (also covers ClearStates / immediate closes),
        // instead of in CloseState() which returned early whenever the state wasn't current.
        public override IEnumerator CloseStateRoutine(bool immediate = false)
        {
            GameManager.Unpause();
            yield return StartCoroutine(base.CloseStateRoutine(immediate));
        }

        public override void Pause()
        {
            CloseState();
        }
    }
}
