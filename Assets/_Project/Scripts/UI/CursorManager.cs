using UnityEngine;
using UnityEngine.InputSystem;
using VInspector;

namespace Mystie.Core
{
    /// <summary>
    /// Optional software cursor. Spawned by GameManager only if SystemData.cursorPrefab is set;
    /// otherwise UIManager falls back to the OS cursor.
    /// Differences from the other project: polls Mouse.current instead of a "Point" action
    /// (so it works with Measure Up's Controls asset), and never locks the cursor (WebGL-safe).
    /// </summary>
    public class CursorManager : MonoBehaviour
    {
        [field: SerializeField] public RectTransform cursor { get; private set; }
        public bool isVisible { get; private set; }
        [SerializeField] private Animator anim;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            UnityEngine.Cursor.visible = false;
        }

        protected void OnEnable()
        {
            SetVisible(true);
        }

        protected void OnDisable()
        {
            SetVisible(false);
        }

        void Update()
        {
            if (!isVisible || cursor == null) return;
            if (Mouse.current != null) SetPosition(Mouse.current.position.ReadValue());
        }

        [Button]
        public void SetVisible(bool visible = true)
        {
            if (cursor != null) cursor.gameObject.SetActive(visible);
            isVisible = visible;
        }

        public void SetPosition(Vector2 rawScreenPos)
        {
            if (cursor != null) cursor.transform.position = rawScreenPos;
        }
    }
}
