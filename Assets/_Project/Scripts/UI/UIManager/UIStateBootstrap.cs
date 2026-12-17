using System.Collections;
using UnityEngine;

namespace Mystie.UI
{
    public class UIStateBootstrap : MonoBehaviour
    {
        public UIManager ui => UIManager.Instance;

        [SerializeField] private float startDelay;
        [SerializeField] private UIState startState;

        public IEnumerator Start()
        {
            yield return new WaitForSeconds(startDelay);

            if (startState != null) ui.SetState(startState);
        }
    }
}
