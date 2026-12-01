using Rimbara.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rimbara.UI
{
    /// <summary>
    /// Opens and closes the [M] tactical map. The map itself is the same live
    /// RenderTexture as the minimap, so this only handles input and visibility.
    /// </summary>
    public sealed class MapController : MonoBehaviour
    {
        [SerializeField] private GameObject fullMapOverlay;

        private GameFlow flow;
        private HudBencana hud;

        public bool IsExpanded => fullMapOverlay != null && fullMapOverlay.activeSelf;

        public void Configure(GameObject overlay)
        {
            fullMapOverlay = overlay;
        }

        private void Awake()
        {
            if (fullMapOverlay != null) fullMapOverlay.SetActive(false);
            var clickToggle = GetComponent<Button>();
            if (clickToggle != null) clickToggle.onClick.AddListener(ToggleExpanded);
        }

        private void Update()
        {
            ResolveRuntimeRefs();
            if (flow == null) return;

            bool blocked = flow.Mode != ScreenMode.Playing || (hud != null && hud.DialogueOpen);
            if (blocked)
            {
                if (IsExpanded) SetExpanded(false);
                return;
            }

            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
                ToggleExpanded();
        }

        public void ToggleExpanded()
        {
            if (fullMapOverlay == null) return;
            if (flow != null && flow.Mode != ScreenMode.Playing) return;
            if (hud != null && hud.DialogueOpen) return;
            fullMapOverlay.SetActive(!fullMapOverlay.activeSelf);
        }

        public void SetExpanded(bool open)
        {
            if (fullMapOverlay != null) fullMapOverlay.SetActive(open);
        }

        private void ResolveRuntimeRefs()
        {
            if (flow == null) flow = FindFirstObjectByType<GameFlow>();
            if (hud == null) hud = FindFirstObjectByType<HudBencana>();
        }
    }
}
