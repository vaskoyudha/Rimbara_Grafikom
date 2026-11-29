using System;
using System.Collections.Generic;
using Rimbara.UI;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    /// <summary>
    /// Writes the authored UI copy into <c>Assets/UI/UiTextCatalog.asset</c>.
    /// The asset is the designer-editable source; runtime falls back to the
    /// same strings when the asset is missing.
    /// </summary>
    public static class UiTextCatalogBuilder
    {
        public const string CatalogPath = "Assets/UI/UiTextCatalog.asset";

        [MenuItem("RIMBARA/UI/Build text catalog")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");

            var catalog = AssetDatabase.LoadAssetAtPath<UiTextCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<UiTextCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var entries = new List<UiTextCatalog.Entry>(IndonesianText.Labels.Count);
            foreach (KeyValuePair<string, string> pair in IndonesianText.Labels)
                entries.Add(new UiTextCatalog.Entry { Key = pair.Key, Value = pair.Value });

            Undo.RecordObject(catalog, "Build UI text catalog");
            catalog.SetEntries(entries);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("Wrote " + entries.Count + " UI strings to " + CatalogPath + ".");
        }
    }
}
