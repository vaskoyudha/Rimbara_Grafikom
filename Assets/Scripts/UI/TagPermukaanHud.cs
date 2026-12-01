using UnityEngine;

namespace Rimbara.UI
{
    /// <summary>
    /// Marks a UI card as one of the authored card styles. The matching
    /// Card_*.prefab is the visual source of truth for its 9-slice sprite,
    /// colour and padding.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TagPermukaanHud : MonoBehaviour
    {
        public PermukaanHud surface = PermukaanHud.Window;
    }
}
