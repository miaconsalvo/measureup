using System.Collections;
using System.Collections.Generic;
using Mystie.Core;
using Mystie.Dressup;
using UnityEngine;

namespace Mystie.UI
{
    /// <summary>
    /// Scene-local hub for the dressup episode UI. No longer a UIManager subclass: the persistent
    /// UIManager owns the state stack, this just wires up the episode's stages and pushes start states.
    /// (startDelay / startStates keep their old serialized names so existing scene values survive.)
    /// </summary>
    public class DressupUIManager : MonoBehaviour
    {
        public LevelManager levelManager { get; private set; }

        #region Singleton

        private static DressupUIManager instance;
        public static DressupUIManager Instance
        {
            get
            {
                if (instance == null)
                    instance = FindFirstObjectByType<DressupUIManager>();
                return instance;
            }
        }

        #endregion

        [SerializeField] public float startDelay;
        [SerializeField] public List<UIState> startStates = new List<UIState>();

        [field: SerializeField] public DossierUI dossierUI { get; private set; }
        [field: SerializeField] public StoreStage storeUI { get; private set; }
        [field: SerializeField] public DressupStage dressupUI { get; private set; }
        [field: SerializeField] public DialogueStage interviewUI { get; private set; }
        [field: SerializeField] public DialogueStage postCatwalkUI { get; private set; }
        [field: SerializeField] public TabletStage preChatUI { get; private set; }
        [field: SerializeField] public TabletStage postChatUI { get; private set; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public IEnumerator Start()
        {
            yield return new WaitForSeconds(startDelay);

            UIManager ui = UIManager.Instance;
            foreach (UIState state in startStates)
                if (state != null) ui.SetState(state);
        }

        public void Initialize(LevelManager levelManager)
        {
            this.levelManager = levelManager;
            EpisodeScriptable episode = levelManager.episode;

            dossierUI.Initialize(episode);
            storeUI.Initialize(episode);
            dressupUI.Initialize(episode);

            interviewUI.nodeStart = episode.interviewNode;
            postCatwalkUI.nodeStart = episode.postCatwalkNode;

            preChatUI.nodeStart = episode.preChatNode;
            postChatUI.nodeStart = episode.postChatNode;
        }

        public void Cleanup()
        {

        }
    }
}
