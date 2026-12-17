using System.Collections;
using System.Collections.Generic;
using FMODUnity;
using Mystie.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Mystie.UI
{
    /// <summary>
    /// BootScreen + Intro in one:
    ///   1. wait for FMOD banks (then load the audio buses, which need them)
    ///   2. show "Start" (the click also unlocks audio on WebGL)
    ///   3. play the intro screens (UIStates) one after another
    ///   4. load the main menu
    /// Leave introScreens empty to skip step 3. Leave startButton empty to auto-start.
    /// Put a UIManager (or nothing - it spawns from SystemData) in this scene; its startStates aren't used any more.
    /// </summary>
    public class BootScreen : MonoBehaviour
    {
        [Header("Boot")]

        [SerializeField] private GameObject loadingLabel;
        [SerializeField] private Button startButton;
        [SerializeField] private float bankTimeoutSeconds = 20f;

        [Header("Intro")]

        [SerializeField] private float startDelay = 1f;   // before the first screen
        [SerializeField] private float waitDelay = 1f;    // after each screen
        [SerializeField] private List<UIState> introScreens = new List<UIState>();

        private bool starting;

        private IEnumerator Start()
        {
            if (startButton != null)
            {
                startButton.gameObject.SetActive(false);
                startButton.onClick.AddListener(OnStartClicked);
            }
            if (loadingLabel != null) loadingLabel.SetActive(true);

            float elapsed = 0f;
            while ((!RuntimeManager.HaveAllBanksLoaded || RuntimeManager.AnySampleDataLoading())
                   && elapsed < bankTimeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (elapsed >= bankTimeoutSeconds)
                Debug.LogWarning("BootScreen: FMOD banks did not finish loading in time; continuing anyway.");

            // GameManager may have been created earlier (a UIState's Awake), before banks existed,
            // in which case its buses were invalid. Load them now that banks are ready.
            GameManager.Instance.gameSettings.LoadAudioBuses();

            if (loadingLabel != null) loadingLabel.SetActive(false);
            if (startButton != null) startButton.gameObject.SetActive(true);
            else OnStartClicked();
        }

        private void OnDestroy()
        {
            if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
        }

        private void OnStartClicked()
        {
            if (starting) return;
            starting = true;

            if (startButton != null) startButton.gameObject.SetActive(false);
            StartCoroutine(RunIntro());
        }

        private IEnumerator RunIntro()
        {
            if (introScreens.Count > 0)
            {
                UIManager ui = UIManager.Instance;

                yield return new WaitForSeconds(startDelay);

                foreach (UIState screen in introScreens)
                {
                    if (screen == null) continue;

                    ui.SetState(screen);
                    yield return new WaitUntil(() => screen == null || !screen.IsInStack);
                    yield return new WaitForSeconds(waitDelay);
                }
            }

            GameManager.Instance.LoadMainMenu();
        }
    }
}
