using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    /// <summary>Toggle and slider feedback for authored settings controls.</summary>
    public sealed class UiControlSfx : MonoBehaviour
    {
        private Toggle toggle;
        private Slider slider;

        private void Awake()
        {
            toggle = GetComponent<Toggle>();
            if (toggle != null) toggle.onValueChanged.AddListener(OnToggle);
            slider = GetComponent<Slider>();
            if (slider != null) slider.onValueChanged.AddListener(OnSlider);
        }

        private void OnDestroy()
        {
            if (toggle != null) toggle.onValueChanged.RemoveListener(OnToggle);
            if (slider != null) slider.onValueChanged.RemoveListener(OnSlider);
        }

        private void OnToggle(bool _)
        {
            if (UiAudio.Instance != null) UiAudio.Instance.PlayToggle();
        }

        private void OnSlider(float _)
        {
            if (UiAudio.Instance != null) UiAudio.Instance.PlayTick();
        }
    }
}
