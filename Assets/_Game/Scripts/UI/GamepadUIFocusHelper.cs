using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    /// <summary>
    /// Ensures EventSystem always maintains a valid focused UI Button whenever an interactive menu
    /// (such as 01_MainMenu, Chapter Select, Settings, or Pause) is active, so Gamepad players
    /// immediately see the 4-corner UICornerSelectIndicator brackets without getting stuck with null focus.
    /// </summary>
    [DisallowMultipleComponent]
    public class GamepadUIFocusHelper : MonoBehaviour
    {
        [Tooltip("Preferred default buttons checked in priority order when selection is empty or becomes inactive.")]
        [SerializeField] private Button[] preferredButtons;

        private EventSystem _eventSystem;

        private void Awake()
        {
            _eventSystem = GetComponent<EventSystem>();
        }

        private void Start()
        {
            EnsureValidSelection();
        }

        private void LateUpdate()
        {
            if (_eventSystem == null) _eventSystem = EventSystem.current;
            if (_eventSystem == null) return;

            var cur = _eventSystem.currentSelectedGameObject;
            if (cur != null && cur.activeInHierarchy)
            {
                var sel = cur.GetComponent<Selectable>();
                if (sel != null && sel.IsInteractable())
                    return;
            }

            EnsureValidSelection();
        }

        public void EnsureValidSelection()
        {
            if (_eventSystem == null) _eventSystem = EventSystem.current;
            if (_eventSystem == null) return;

            if (preferredButtons != null)
            {
                for (int i = 0; i < preferredButtons.Length; i++)
                {
                    var btn = preferredButtons[i];
                    if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable())
                    {
                        _eventSystem.SetSelectedGameObject(btn.gameObject);
                        return;
                    }
                }
            }

            // Fallback: pick first active interactable Button in the active scene that has a UICornerSelectIndicator
            var allButtons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Button fallback = null;
            for (int i = 0; i < allButtons.Length; i++)
            {
                var b = allButtons[i];
                if (b == null || !b.gameObject.activeInHierarchy || !b.IsInteractable()) continue;
                if (b.GetComponent<UICornerSelectIndicator>() != null)
                {
                    _eventSystem.SetSelectedGameObject(b.gameObject);
                    return;
                }
                if (fallback == null) fallback = b;
            }

            if (fallback != null)
            {
                _eventSystem.SetSelectedGameObject(fallback.gameObject);
            }
        }
    }
}
