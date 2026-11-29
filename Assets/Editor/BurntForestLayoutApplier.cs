using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rimbara.Editor
{
    public static class BurntForestLayoutApplier
    {
        private const string TreePath = "Assets/Settings/DisasterMap/CharredTree.mat";
        private const string SmokePath = "Assets/Settings/DisasterMap/CharredTreeSmoke.mat";
        private const string BarkPath = "Assets/Art/Materials/CharredBark.mat";
        private const string TimberPath = "Assets/Settings/DisasterMap/CharredTimber.mat";

        private static readonly string[] ManagedRoots =
        {
            "BurnedTrees_Generated", "Houses_Generated", "Debris_Generated", "BurntForest_Generated"
        };

        public static void Apply(BurntForestLayout layout, Transform parent)
        {
            if (layout == null) throw new InvalidOperationException("Missing BurntForestLayout asset.");
            if (parent == null) throw new InvalidOperationException("Missing forest parent transform.");

            ClearManaged(parent);
            Transform root = new GameObject("BurntForest_Generated").transform;
            root.SetParent(parent, false);

            int created = 0;
            foreach (BurntForestEntry entry in layout.entries)
            {
                if (entry == null || entry.prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, root);
                created++;
                go.name = string.IsNullOrEmpty(entry.name) ? entry.prefab.name + " " + created : entry.name;
                go.transform.position = entry.position;
                go.transform.rotation = Quaternion.Euler(entry.rotationEuler);
                go.transform.localScale = entry.scale;

                Material material = MaterialFor(entry.variant);
                if (material == null) continue;
                foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (!IsCharred(materials[i])) continue;
                        materials[i] = material;
                        changed = true;
                    }
                    if (changed) renderer.sharedMaterials = materials;
                }
            }
        }

        public static void Capture(BurntForestLayout layout, Transform root = null)
        {
            if (layout == null) throw new InvalidOperationException("Missing BurntForestLayout asset.");
            layout.entries.Clear();

            IEnumerable<Transform> candidates = root != null
                ? root.GetComponentsInChildren<Transform>(true)
                : UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (Transform transform in candidates)
            {
                if (transform == root) continue;
                ForestGroup? group = GroupFor(transform.name);
                if (group == null) continue;
                if (IsNestedManaged(transform)) continue;

                var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject) as GameObject;
                if (source == null) continue;

                Material material = FirstMaterial(transform.gameObject);
                layout.entries.Add(new BurntForestEntry
                {
                    name = transform.name,
                    prefab = source,
                    position = transform.position,
                    rotationEuler = transform.rotation.eulerAngles,
                    scale = transform.localScale,
                    variant = VariantFor(material),
                    group = group.Value
                });
            }
        }

        public static ForestGroup? GroupFor(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return null;
            if (objectName.StartsWith("Burned standing tree ") || objectName.StartsWith("Scorched standing tree ")) return ForestGroup.Standing;
            if (objectName.StartsWith("Burned fallen tree ") || objectName.StartsWith("Fallen charred tree ")) return ForestGroup.Fallen;
            if (objectName.StartsWith("Burnt branches ")) return ForestGroup.Brushwood;
            if (objectName.StartsWith("Damaged forest edge ") || objectName.StartsWith("Distant horizon tree ")) return ForestGroup.Edge;
            if (objectName.StartsWith("Burned forest debris ")) return ForestGroup.Debris;
            if (objectName.StartsWith("Forest boundary rock ")) return ForestGroup.Rock;
            if (objectName.StartsWith("Abandoned farmhouse ") || objectName.StartsWith("Abandoned longhouse ")) return ForestGroup.House;
            return null;
        }

        public static ForestVariant VariantFor(Material material)
        {
            if (material == null) return ForestVariant.None;
            string path = AssetDatabase.GetAssetPath(material);
            if (path == TreePath) return ForestVariant.Tree;
            if (path == SmokePath) return ForestVariant.Smoke;
            if (path == BarkPath) return ForestVariant.Bark;
            if (path == TimberPath) return ForestVariant.Timber;
            return ForestVariant.None;
        }

        private static Material MaterialFor(ForestVariant variant)
        {
            switch (variant)
            {
                case ForestVariant.Tree: return AssetDatabase.LoadAssetAtPath<Material>(TreePath);
                case ForestVariant.Smoke: return AssetDatabase.LoadAssetAtPath<Material>(SmokePath);
                case ForestVariant.Bark: return AssetDatabase.LoadAssetAtPath<Material>(BarkPath);
                case ForestVariant.Timber: return AssetDatabase.LoadAssetAtPath<Material>(TimberPath);
                default: return null;
            }
        }

        private static Material FirstMaterial(GameObject go)
        {
            Renderer renderer = go.GetComponentInChildren<Renderer>(true);
            return renderer != null && renderer.sharedMaterials.Length > 0 ? renderer.sharedMaterials[0] : null;
        }

        private static bool IsCharred(Material material)
        {
            if (material == null) return false;
            string path = AssetDatabase.GetAssetPath(material);
            return path == TreePath || path == SmokePath || path == BarkPath || path == TimberPath;
        }

        private static bool IsNestedManaged(Transform transform)
        {
            Transform parent = transform.parent;
            if (parent == null) return false;
            return GroupFor(parent.name) != null || parent.GetComponent<LODGroup>() != null;
        }

        private static void ClearManaged(Transform parent)
        {
            var doomed = new HashSet<GameObject>();
            Scene scene = parent.gameObject.scene;
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (ManagedRoots.Contains(rootObject.name))
                {
                    doomed.Add(rootObject);
                    continue;
                }

                foreach (Transform transform in rootObject.GetComponentsInChildren<Transform>(true))
                {
                    if (transform == parent) continue;
                    if (ManagedRoots.Contains(transform.name))
                    {
                        doomed.Add(transform.gameObject);
                        continue;
                    }
                    if (GroupFor(transform.name) == null) continue;
                    if (IsNestedManaged(transform)) continue;
                    doomed.Add(transform.gameObject);
                }
            }

            foreach (GameObject go in doomed) UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
