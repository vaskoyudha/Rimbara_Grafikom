using UnityEngine;

namespace Rimbara.UI
{
    /// <summary>
    /// Binds the authored <see cref="UiTextCatalog"/> into
    /// <see cref="IndonesianText"/> before any HUD label is applied.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class TextCatalogBinding : MonoBehaviour
    {
        [SerializeField] private UiTextCatalog catalog;

        public UiTextCatalog Catalog => catalog;

        private void Awake()
        {
            if (catalog != null) IndonesianText.Bind(catalog);
        }
    }
}
