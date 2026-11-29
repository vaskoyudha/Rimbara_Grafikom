using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimbara.UI
{
    /// <summary>
    /// Authored source of every player-facing string. Runtime code keeps a
    /// built-in fallback so the catalog can be regenerated or edited without
    /// leaving a blank label behind.
    /// </summary>
    [CreateAssetMenu(menuName = "RIMBARA/UI Text Catalog", fileName = "UiTextCatalog")]
    public sealed class UiTextCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string Key;
            [TextArea(1, 6)] public string Value;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public void SetEntries(IEnumerable<Entry> source)
        {
            entries = new List<Entry>(source);
        }
    }
}
