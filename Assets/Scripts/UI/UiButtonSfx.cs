using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rimbara.UI
{
    /// <summary>Click and hover feedback for one uGUI button.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UiButtonSfx : MonoBehaviour, IPointerEnterHandler
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Click);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Click);
        }

        private void Click()
        {
            if (UiAudio.Instance != null) UiAudio.Instance.PlayClick();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (UiAudio.Instance != null) UiAudio.Instance.PlayHover();
        }
    }
}
