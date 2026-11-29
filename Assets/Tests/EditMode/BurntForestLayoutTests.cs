using NUnit.Framework;
using Rimbara.Editor;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class BurntForestLayoutTests
    {
        private const string Folder = "Assets/Tests/TempBurntForest";

        [Test]
        public void Layout_StartsEmpty_AndStoresEntries()
        {
            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            Assert.That(layout.entries, Is.Not.Null);
            Assert.That(layout.entries.Count, Is.EqualTo(0));

            layout.entries.Add(new BurntForestEntry
            {
                position = new Vector3(1f, 2f, 3f),
                rotationEuler = new Vector3(0f, 90f, 0f),
                scale = Vector3.one * 2f,
                variant = ForestVariant.Smoke,
                group = ForestGroup.Edge
            });

            Assert.That(layout.entries.Count, Is.EqualTo(1));
            Assert.That(layout.entries[0].position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(layout.entries[0].variant, Is.EqualTo(ForestVariant.Smoke));
            Assert.That(layout.entries[0].group, Is.EqualTo(ForestGroup.Edge));
            Object.DestroyImmediate(layout);
        }

        [Test]
        public void Apply_InstantiatesEntries_WithExactTransform()
        {
            GameObject prefab = CreateTempPrefab();
            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            var parent = new GameObject("TempApplyParent").transform;
            try
            {
                layout.entries.Add(new BurntForestEntry
                {
                    prefab = prefab,
                    position = new Vector3(4f, 0f, -7f),
                    rotationEuler = new Vector3(0f, 123f, 0f),
                    scale = new Vector3(1.5f, 1.5f, 1.5f),
                    variant = ForestVariant.Tree,
                    group = ForestGroup.Standing
                });

                BurntForestLayoutApplier.Apply(layout, parent);

                Transform root = parent.Find("BurntForest_Generated");
                Assert.That(root, Is.Not.Null);
                Assert.That(root.childCount, Is.EqualTo(1));
                Transform child = root.GetChild(0);
                Assert.That(child.position, Is.EqualTo(new Vector3(4f, 0f, -7f)));
                Assert.That(Quaternion.Angle(child.rotation, Quaternion.Euler(0f, 123f, 0f)), Is.LessThan(0.01f));
                Assert.That(child.localScale, Is.EqualTo(new Vector3(1.5f, 1.5f, 1.5f)));
            }
            finally
            {
                Cleanup(parent.gameObject, layout);
            }
        }

        [Test]
        public void Capture_ReadsPrefabInstances_ByPrefix()
        {
            GameObject prefab = CreateTempPrefab();
            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            var parent = new GameObject("TempCaptureParent").transform;
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = "Burned standing tree 1";
                instance.transform.position = new Vector3(-2f, 0f, 5f);

                BurntForestLayoutApplier.Capture(layout, parent);

                Assert.That(layout.entries.Count, Is.EqualTo(1));
                Assert.That(layout.entries[0].name, Is.EqualTo("Burned standing tree 1"));
                Assert.That(layout.entries[0].prefab, Is.EqualTo(prefab));
                Assert.That(layout.entries[0].position, Is.EqualTo(new Vector3(-2f, 0f, 5f)));
                Assert.That(layout.entries[0].group, Is.EqualTo(ForestGroup.Standing));
            }
            finally
            {
                Cleanup(parent.gameObject, layout);
            }
        }

        [Test]
        public void CaptureThenApply_PreservesCountAndTransforms()
        {
            GameObject prefab = CreateTempPrefab();
            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            var parent = new GameObject("TempRoundTripParent").transform;
            try
            {
                var original = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                original.name = "Burned standing tree 1";
                original.transform.position = new Vector3(3f, 0f, -4f);
                original.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

                BurntForestLayoutApplier.Capture(layout, parent);
                Assert.That(layout.entries.Count, Is.EqualTo(1));

                BurntForestLayoutApplier.Apply(layout, parent);
                Transform root = parent.Find("BurntForest_Generated");
                Assert.That(root, Is.Not.Null);
                Assert.That(root.childCount, Is.EqualTo(1));
                Transform rebuilt = root.GetChild(0);
                Assert.That(rebuilt.name, Is.EqualTo("Burned standing tree 1"));
                Assert.That(rebuilt.position, Is.EqualTo(new Vector3(3f, 0f, -4f)));
                Assert.That(Quaternion.Angle(rebuilt.rotation, Quaternion.Euler(0f, 45f, 0f)), Is.LessThan(0.01f));
            }
            finally
            {
                Cleanup(parent.gameObject, layout);
            }
        }

        private static GameObject CreateTempPrefab()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Tests", "TempBurntForest");
            var source = new GameObject("TempTree");
            source.AddComponent<MeshRenderer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, Folder + "/TempTree.prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }

        private static void Cleanup(GameObject parent, BurntForestLayout layout)
        {
            if (parent != null) Object.DestroyImmediate(parent);
            if (layout != null) Object.DestroyImmediate(layout);
            AssetDatabase.DeleteAsset(Folder);
        }
    }
}
