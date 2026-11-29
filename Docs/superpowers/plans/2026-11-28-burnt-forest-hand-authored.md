# Hand-authored Burnt Forest Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the procedural burnt-forest placement (RNG + Perlin) with an explicit, editor-authored layout asset and a data applier, keeping the current scene visually intact.

**Architecture:** A `BurntForestLayout` ScriptableObject stores every forest object as an explicit entry (prefab, position, rotation, scale, material variant, group). An editor window captures the scene into the asset and re-applies it. `BurnedForestDresser` and `DisasterMapBuilder.BuildForest` stop generating and simply apply the asset. Terrain is authored `TerrainData`; code never writes Perlin heights again.

**Tech Stack:** Unity 6.3 (6000.3.27f2), C# editor scripts, `Rimbara.Editor` asmdef, NUnit EditMode tests (`Rimbara.Tests` asmdef), ScriptableObject, `PrefabUtility`.

**Spec:** `Docs/superpowers/specs/2026-11-28-burnt-forest-hand-authored-design.md`

## Global Constraints

- Unity version is **6000.3.27f2**; trust `ProjectSettings/ProjectVersion.txt`.
- **Do not commit** unless the user explicitly asks (AGENTS.md). The commit steps below are conditional.
- Never regenerate `FromAshes.unity` with the destructive generator; patch the open scene.
- Do not touch `Assets/EmaceArt`, `Assets/Starter Assets`, or `Assets/ThirdParty` bytes.
- Stop Play mode before compiling or applying scene changes.
- Menu/commands: `unity recompile`, `unity command editor invoke_menu --path "<path>"`, `unity test --mode EditMode`.
- Materials: `CharredTree.mat`, `CharredTreeSmoke.mat` (`Assets/Settings/DisasterMap`), `CharredBark.mat` (`Assets/Art/Materials`), `CharredTimber.mat` (`Assets/Settings/DisasterMap`).
- Forest name prefixes: `Burned standing tree `, `Scorched standing tree `, `Burned fallen tree `, `Fallen charred tree `, `Burnt branches `, `Damaged forest edge `, `Distant horizon tree `, `Burned forest debris `.

---

### Task 1: Data model

**Files:**
- Create: `Assets/Editor/BurntForestLayout.cs`
- Modify: `Assets/Tests/EditMode/Rimbara.Tests.asmdef`
- Test: `Assets/Tests/EditMode/BurntForestLayoutTests.cs`

**Interfaces:**
- Produces: `Rimbara.Editor.BurntForestLayout` with `List<BurntForestEntry> entries`; `BurntForestEntry` with `GameObject prefab`, `Vector3 position`, `Vector3 rotationEuler`, `Vector3 scale`, `ForestVariant variant`, `ForestGroup group`; enums `ForestVariant { None, Tree, Smoke, Bark, Timber }`, `ForestGroup { Standing, Fallen, Brushwood, Edge, Rock, House, Debris }`.

- [ ] **Step 1: Add the test assembly reference**

Edit `Assets/Tests/EditMode/Rimbara.Tests.asmdef` and add `"Rimbara.Editor"` to `references`:

```json
{
  "name": "Rimbara.Tests",
  "rootNamespace": "Rimbara.Tests",
  "references": ["Rimbara", "Rimbara.Editor", "Unity.Cinemachine", "Unity.InputSystem", "Unity.TextMeshPro", "UnityEngine.UI"],
  "includePlatforms": ["Editor"],
  "optionalUnityReferences": ["TestAssemblies"],
  "autoReferenced": false
}
```

- [ ] **Step 2: Write the failing test**

Create `Assets/Tests/EditMode/BurntForestLayoutTests.cs`:

```csharp
using NUnit.Framework;
using Rimbara.Editor;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class BurntForestLayoutTests
    {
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
    }
}
```

- [ ] **Step 3: Run the test to verify it fails**

Run: `unity test --mode EditMode`
Expected: compile error `The type or namespace name 'BurntForestLayout' could not be found`.

- [ ] **Step 4: Implement the data model**

Create `Assets/Editor/BurntForestLayout.cs`:

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimbara.Editor
{
    public enum ForestVariant { None, Tree, Smoke, Bark, Timber }

    public enum ForestGroup { Standing, Fallen, Brushwood, Edge, Rock, House, Debris }

    [Serializable]
    public sealed class BurntForestEntry
    {
        public GameObject prefab;
        public Vector3 position;
        public Vector3 rotationEuler;
        public Vector3 scale = Vector3.one;
        public ForestVariant variant = ForestVariant.Tree;
        public ForestGroup group = ForestGroup.Standing;
    }

    [CreateAssetMenu(menuName = "RIMBARA/Burnt Forest Layout", fileName = "BurntForestLayout")]
    public sealed class BurntForestLayout : ScriptableObject
    {
        public List<BurntForestEntry> entries = new List<BurntForestEntry>();
    }
}
```

- [ ] **Step 5: Run the test to verify it passes**

Run: `unity test --mode EditMode`
Expected: PASS (`Layout_StartsEmpty_AndStoresEntries`).

- [ ] **Step 6: Commit (only if the user asked)**

```bash
git add Assets/Editor/BurntForestLayout.cs Assets/Tests/EditMode/BurntForestLayoutTests.cs Assets/Tests/EditMode/Rimbara.Tests.asmdef
git commit -m "feat: add burnt forest layout data model"
```

---

### Task 2: Layout applier (capture + apply)

**Files:**
- Create: `Assets/Editor/BurntForestLayoutApplier.cs`
- Test: `Assets/Tests/EditMode/BurntForestLayoutTests.cs` (extend)

**Interfaces:**
- Consumes: `BurntForestLayout`, `BurntForestEntry`, `ForestVariant`, `ForestGroup` (Task 1).
- Produces:
  - `BurntForestLayoutApplier.Apply(BurntForestLayout layout, Transform parent)` — clears managed objects, instantiates entries.
  - `BurntForestLayoutApplier.Capture(BurntForestLayout layout)` — fills entries from the open scene.
  - `BurntForestLayoutApplier.VariantFor(Material material)` — maps a material asset to `ForestVariant`.
  - `BurntForestLayoutApplier.GroupFor(string objectName)` — maps a name prefix to `ForestGroup` (or `null`).

- [ ] **Step 1: Write the failing tests**

Append to `Assets/Tests/EditMode/BurntForestLayoutTests.cs`:

```csharp
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// inside the class:
        [Test]
        public void Apply_InstantiatesEntries_WithExactTransform()
        {
            string folder = "Assets/Tests/TempBurntForest";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Tests", "TempBurntForest");
            var source = new GameObject("TempTree");
            source.AddComponent<MeshRenderer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, folder + "/TempTree.prefab");
            Object.DestroyImmediate(source);

            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            layout.entries.Add(new BurntForestEntry
            {
                prefab = prefab,
                position = new Vector3(4f, 0f, -7f),
                rotationEuler = new Vector3(0f, 123f, 0f),
                scale = new Vector3(1.5f, 1.5f, 1.5f),
                variant = ForestVariant.Tree,
                group = ForestGroup.Standing
            });

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var parent = new GameObject("Parent").transform;
            BurntForestLayoutApplier.Apply(layout, parent);

            Assert.That(parent.childCount, Is.EqualTo(1));
            Transform child = parent.GetChild(0);
            Assert.That(child.position, Is.EqualTo(new Vector3(4f, 0f, -7f)));
            Assert.That(Quaternion.Angle(child.rotation, Quaternion.Euler(0f, 123f, 0f)), Is.LessThan(0.01f));
            Assert.That(child.localScale, Is.EqualTo(new Vector3(1.5f, 1.5f, 1.5f)));

            AssetDatabase.DeleteAsset(folder);
            Object.DestroyImmediate(layout);
        }

        [Test]
        public void Capture_ReadsPrefabInstances_ByPrefix()
        {
            string folder = "Assets/Tests/TempBurntForest";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Tests", "TempBurntForest");
            var source = new GameObject("TempTree");
            source.AddComponent<MeshRenderer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, folder + "/TempTree.prefab");
            Object.DestroyImmediate(source);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "Burned standing tree 1";
            instance.transform.position = new Vector3(-2f, 0f, 5f);

            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            BurntForestLayoutApplier.Capture(layout);

            Assert.That(layout.entries.Count, Is.EqualTo(1));
            Assert.That(layout.entries[0].prefab, Is.EqualTo(prefab));
            Assert.That(layout.entries[0].position, Is.EqualTo(new Vector3(-2f, 0f, 5f)));
            Assert.That(layout.entries[0].group, Is.EqualTo(ForestGroup.Standing));

            AssetDatabase.DeleteAsset(folder);
            Object.DestroyImmediate(layout);
        }
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `unity test --mode EditMode`
Expected: compile error `The type or namespace name 'BurntForestLayoutApplier' could not be found`.

- [ ] **Step 3: Implement the applier**

Create `Assets/Editor/BurntForestLayoutApplier.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    public static class BurntForestLayoutApplier
    {
        private const string TreePath = "Assets/Settings/DisasterMap/CharredTree.mat";
        private const string SmokePath = "Assets/Settings/DisasterMap/CharredTreeSmoke.mat";
        private const string BarkPath = "Assets/Art/Materials/CharredBark.mat";
        private const string TimberPath = "Assets/Settings/DisasterMap/CharredTimber.mat";

        private static readonly string[] Prefixes =
        {
            "Burned standing tree ", "Scorched standing tree ",
            "Burned fallen tree ", "Fallen charred tree ",
            "Burnt branches ", "Damaged forest edge ", "Distant horizon tree ",
            "Burned forest debris ", "Abandoned farmhouse ", "Abandoned longhouse "
        };

        private static readonly string[] ManagedRoots =
        {
            "BurnedTrees_Generated", "Houses_Generated", "Debris_Generated", "BurntForest_Generated"
        };

        public static void Apply(BurntForestLayout layout, Transform parent)
        {
            if (layout == null) throw new InvalidOperationException("Missing BurntForestLayout asset.");
            ClearManaged(parent);
            var root = new GameObject("BurntForest_Generated").transform;
            root.SetParent(parent, false);
            int created = 0;
            foreach (BurntForestEntry entry in layout.entries)
            {
                if (entry == null || entry.prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, root);
                go.name = entry.prefab.name + " " + (++created);
                go.transform.position = entry.position;
                go.transform.rotation = Quaternion.Euler(entry.rotationEuler);
                go.transform.localScale = entry.scale;
                Material material = MaterialFor(entry.variant);
                if (material == null) continue;
                foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    int count = Mathf.Max(1, renderer.sharedMaterials.Length);
                    renderer.sharedMaterials = Enumerable.Repeat(material, count).ToArray();
                }
            }
        }

        public static void Capture(BurntForestLayout layout)
        {
            if (layout == null) throw new InvalidOperationException("Missing BurntForestLayout asset.");
            layout.entries.Clear();
            foreach (Transform transform in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                ForestGroup? group = GroupFor(transform.name);
                if (group == null) continue;
                if (transform.parent != null && GroupFor(transform.parent.name) != null) continue;
                var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject) as GameObject;
                if (source == null) continue;
                Material material = FirstMaterial(transform.gameObject);
                layout.entries.Add(new BurntForestEntry
                {
                    prefab = source,
                    position = transform.position,
                    rotationEuler = transform.rotation.eulerAngles,
                    scale = transform.lossyScale,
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

        private static void ClearManaged(Transform parent)
        {
            var doomed = new HashSet<GameObject>();
            foreach (Transform child in parent)
                if (ManagedRoots.Contains(child.name)) doomed.Add(child.gameObject);
            foreach (Transform transform in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (GroupFor(transform.name) == null) continue;
                if (transform.parent != null &&
                    (GroupFor(transform.parent.name) != null || ManagedRoots.Contains(transform.parent.name)))
                    continue;
                doomed.Add(transform.gameObject);
            }
            foreach (GameObject go in doomed) UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
```

- [ ] **Step 4: Run the tests to verify they pass**

Run: `unity test --mode EditMode`
Expected: PASS (all three tests).

- [ ] **Step 5: Commit (only if the user asked)**

```bash
git add Assets/Editor/BurntForestLayoutApplier.cs Assets/Tests/EditMode/BurntForestLayoutTests.cs
git commit -m "feat: add burnt forest layout capture and apply"
```

---

### Task 3: Editor window

**Files:**
- Create: `Assets/Editor/BurntForestLayoutWindow.cs`

**Interfaces:**
- Consumes: `BurntForestLayout`, `BurntForestLayoutApplier` (Tasks 1-2).
- Produces: menu `RIMBARA/Environment/Burnt Forest Layout`.

- [ ] **Step 1: Implement the window**

Create `Assets/Editor/BurntForestLayoutWindow.cs`:

```csharp
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    public sealed class BurntForestLayoutWindow : EditorWindow
    {
        private const string DefaultPath = "Assets/Settings/DisasterMap/BurntForestLayout.asset";
        private BurntForestLayout layout;
        private Vector2 scroll;

        [MenuItem("RIMBARA/Environment/Burnt Forest Layout")]
        public static void Open()
        {
            GetWindow<BurntForestLayoutWindow>("Burnt Forest Layout");
        }

        private void OnEnable()
        {
            if (layout == null) layout = AssetDatabase.LoadAssetAtPath<BurntForestLayout>(DefaultPath);
        }

        private void OnGUI()
        {
            layout = (BurntForestLayout)EditorGUILayout.ObjectField("Layout asset", layout, typeof(BurntForestLayout), false);
            if (layout == null)
            {
                EditorGUILayout.HelpBox("Assign or create " + DefaultPath + ".", MessageType.Info);
                if (GUILayout.Button("Create layout asset"))
                {
                    AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<BurntForestLayout>(), DefaultPath);
                    AssetDatabase.SaveAssets();
                    layout = AssetDatabase.LoadAssetAtPath<BurntForestLayout>(DefaultPath);
                }
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Capture from scene")) { BurntForestLayoutApplier.Capture(layout); Save(); }
                if (GUILayout.Button("Apply layout")) Apply();
                if (GUILayout.Button("Add selected")) AddSelected();
                if (GUILayout.Button("Remove selected")) RemoveSelected();
            }

            EditorGUILayout.LabelField("Entries", layout.entries.Count.ToString());
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < layout.entries.Count; i++)
            {
                BurntForestEntry entry = layout.entries[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(i.ToString(), GUILayout.Width(28));
                    entry.prefab = (GameObject)EditorGUILayout.ObjectField(entry.prefab, typeof(GameObject), false);
                    entry.group = (ForestGroup)EditorGUILayout.EnumPopup(entry.group);
                    if (GUILayout.Button("Select", GUILayout.Width(56))) Select(entry);
                    if (GUILayout.Button("X", GUILayout.Width(24))) { layout.entries.RemoveAt(i); Save(); break; }
                }
                entry.position = EditorGUILayout.Vector3Field("Position", entry.position);
                entry.rotationEuler = EditorGUILayout.Vector3Field("Rotation", entry.rotationEuler);
                entry.scale = EditorGUILayout.Vector3Field("Scale", entry.scale);
                entry.variant = (ForestVariant)EditorGUILayout.EnumPopup("Variant", entry.variant);
            }
            EditorGUILayout.EndScrollView();
        }

        private void Apply()
        {
            var environment = GameObject.Find("Environment - RIMBARA") ?? GameObject.Find("Environment - RIMBARA Disaster Zone (EmaceArt resources)");
            if (environment == null) { Debug.LogError("Open FromAshes and make sure the RIMBARA environment exists."); return; }
            BurntForestLayoutApplier.Apply(layout, environment.transform);
            Save();
        }

        private void AddSelected()
        {
            foreach (GameObject go in Selection.gameObjects)
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(go) as GameObject;
                if (source == null) continue;
                Renderer renderer = go.GetComponentInChildren<Renderer>(true);
                layout.entries.Add(new BurntForestEntry
                {
                    prefab = source,
                    position = go.transform.position,
                    rotationEuler = go.transform.rotation.eulerAngles,
                    scale = go.transform.lossyScale,
                    variant = BurntForestLayoutApplier.VariantFor(renderer != null && renderer.sharedMaterials.Length > 0 ? renderer.sharedMaterials[0] : null),
                    group = BurntForestLayoutApplier.GroupFor(go.name) ?? ForestGroup.Standing
                });
            }
            Save();
        }

        private void RemoveSelected()
        {
            foreach (GameObject go in Selection.gameObjects)
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(go) as GameObject;
                layout.entries.RemoveAll(e => e.prefab == source && Vector3.Distance(e.position, go.transform.position) < 0.01f);
            }
            Save();
        }

        private void Select(BurntForestEntry entry)
        {
            foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(go) as GameObject;
                if (source == entry.prefab && Vector3.Distance(go.transform.position, entry.position) < 0.05f)
                {
                    Selection.activeGameObject = go;
                    SceneView.lastActiveSceneView?.FrameSelected();
                    return;
                }
            }
        }

        private void Save()
        {
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssets();
        }
    }
}
```

- [ ] **Step 2: Verify it compiles**

Run: `unity recompile`
Expected: no compile errors.

- [ ] **Step 3: Verify the menu opens**

Run: `unity command editor invoke_menu --path "RIMBARA/Environment/Burnt Forest Layout"`
Expected: no error; window opens.

- [ ] **Step 4: Commit (only if the user asked)**

```bash
git add Assets/Editor/BurntForestLayoutWindow.cs
git commit -m "feat: add burnt forest layout editor window"
```

---

### Task 4: Rewrite `BurnedForestDresser` (no RNG, no Perlin)

**Files:**
- Modify: `Assets/RIMBARA/Editor/BurnedForestDresser.cs`

**Interfaces:**
- Consumes: `BurntForestLayout` asset at `Assets/Settings/DisasterMap/BurntForestLayout.asset`, `BurntForestLayoutApplier.Apply` (Task 2).
- Produces: menu `RIMBARA/Environment/Dress abandoned burned forest` that applies the layout only.

- [ ] **Step 1: Replace the file**

Overwrite `Assets/RIMBARA/Editor/BurnedForestDresser.cs` with:

```csharp
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rimbara.Editor
{
    // Applies the hand-authored burnt forest layout. No random placement and no
    // terrain sculpting: every object and every ground change is authored data.
    public static class BurnedForestDresser
    {
        private const string LayoutPath = "Assets/Settings/DisasterMap/BurntForestLayout.asset";

        [MenuItem("RIMBARA/Environment/Dress abandoned burned forest")]
        public static void Dress()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(StorylineBuilder.ScenePath, OpenSceneMode.Single);
            var layout = AssetDatabase.LoadAssetAtPath<BurntForestLayout>(LayoutPath);
            if (layout == null)
                throw new InvalidOperationException("Missing " + LayoutPath + ". Capture the layout first (RIMBARA/Environment/Burnt Forest Layout).");

            GameObject environment = scene.GetRootGameObjects().FirstOrDefault(r =>
                r.name == DisasterMapBuilder.EnvironmentName || r.name == DisasterMapBuilder.LocalizedEnvironmentName);
            if (environment == null)
                throw new InvalidOperationException("The authored RIMBARA environment is missing.");

            BurntForestLayoutApplier.Apply(layout, environment.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Applied hand-authored burnt forest: " + layout.entries.Count + " entries.");
        }
    }
}
```

- [ ] **Step 2: Verify no procedural code remains**

Run:
```sh
grep -nE 'Random\(|PerlinNoise|Seed =|BaseHeightPath' Assets/RIMBARA/Editor/BurnedForestDresser.cs
```
Expected: no output.

- [ ] **Step 3: Verify it compiles**

Run: `unity recompile`
Expected: no compile errors.

- [ ] **Step 4: Commit (only if the user asked)**

```bash
git add Assets/RIMBARA/Editor/BurnedForestDresser.cs
git commit -m "refactor: apply hand-authored burnt forest layout instead of procedural dressing"
```

---

### Task 5: Update `DisasterMapBuilder`

**Files:**
- Modify: `Assets/Editor/DisasterMapBuilder.cs` (CreateTerrain `:91-138`, BuildForest `:264-307`)

**Interfaces:**
- Consumes: `BurntForestLayout` asset, `BurntForestLayoutApplier.Apply` (Task 2).
- Produces: `CreateTerrain` keeps an existing `DisasterTerrain.asset` and never writes Perlin heights; `BuildForest` applies the layout.

- [ ] **Step 1: Stop generating terrain heights**

In `CreateTerrain`, replace the heightmap loop (`:94-104`) with a reuse-or-flat base:

```csharp
            const string path = MapFolder + "/DisasterTerrain.asset";
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (data == null)
            {
                data = new TerrainData { heightmapResolution = 129, size = new Vector3(120f, 8f, 120f) };
                data.SetHeights(0, 0, new float[129, 129]);
                AssetDatabase.CreateAsset(data, path);
            }
```

Delete the now-unused `wx`/`wz`/`edge`/Perlin lines. Keep the rest of `CreateTerrain` (textures, layers, alphamap) as the base for a brand-new terrain.

- [ ] **Step 2: Replace procedural forest placement**

Replace the body of `BuildForest` (`:264-307`) with:

```csharp
        private static void BuildForest(Transform forest, Transform border)
        {
            var layout = AssetDatabase.LoadAssetAtPath<BurntForestLayout>(MapFolder + "/BurntForestLayout.asset");
            if (layout == null)
                throw new InvalidOperationException("Missing hand-authored layout at " + MapFolder + "/BurntForestLayout.asset.");
            BurntForestLayoutApplier.Apply(layout, forest);
        }
```

Keep the `BuildForest(forest, border)` signature so `BuildMap` still compiles.

- [ ] **Step 3: Remove the now-unused charred fields**

In `BuildMap` (`:67-70`) keep the `CreateMaterial` call for its side effect (it creates `CharredTimber.mat` for other builders) and the material builder call, but drop the assignments:

```csharp
            CreateMaterial("CharredTimber", new Color(0.075f, 0.065f, 0.055f));
            CharredMaterialBuilder.EnsureAssets();
```

Delete the fields `private static Material charcoal;`, `private static Material charredTree;`, `private static Material charredTreeSmoke;` (`:32-34`). Remove any remaining references to them.

- [ ] **Step 4: Verify no procedural placement remains**

Run:
```sh
grep -nE 'Random\(|PerlinNoise|charredTree|charredTreeSmoke|charcoal' Assets/Editor/DisasterMapBuilder.cs
```
Expected: no output.

- [ ] **Step 5: Verify it compiles**

Run: `unity recompile`
Expected: no compile errors.

- [ ] **Step 6: Commit (only if the user asked)**

```bash
git add Assets/Editor/DisasterMapBuilder.cs
git commit -m "refactor: build forest from hand-authored layout and keep authored terrain"
```

---

### Task 6: Capture the current scene into the layout

**Files:**
- Create: `Assets/Settings/DisasterMap/BurntForestLayout.asset` (via the window)

**Interfaces:**
- Consumes: the window (Task 3), the applier (Task 2).
- Produces: the initial layout asset matching the current scene.

- [ ] **Step 1: Open the scene and stop Play mode**

Run:
```sh
unity command scene open --path Assets/Scenes/FromAshes.unity
unity command editor playmode stop
```
Expected: scene open, not playing.

- [ ] **Step 2: Create the asset and capture**

In the editor window `RIMBARA/Environment/Burnt Forest Layout`: click **Create layout asset**, then **Capture from scene**.

If running headless, create `AgentScripts/CaptureBurntForest.cs` and run it:

```csharp
using UnityEditor;
using UnityEngine;

public static class CaptureBurntForest
{
    public static string Run()
    {
        const string path = "Assets/Settings/DisasterMap/BurntForestLayout.asset";
        var layout = AssetDatabase.LoadAssetAtPath<Rimbara.Editor.BurntForestLayout>(path);
        if (layout == null)
        {
            layout = ScriptableObject.CreateInstance<Rimbara.Editor.BurntForestLayout>();
            AssetDatabase.CreateAsset(layout, path);
        }
        Rimbara.Editor.BurntForestLayoutApplier.Capture(layout);
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        return "captured " + layout.entries.Count + " entries";
    }
}
```

Run: `unity command script run --file AgentScripts/CaptureBurntForest.cs --entry CaptureBurntForest.Run`

- [ ] **Step 3: Verify the capture**

Run a script eval that prints `layout.entries.Count` and the group breakdown. Expected: count equals the current forest object count (283 at time of writing) and every entry has a non-null `prefab`.

- [ ] **Step 4: Commit the asset (only if the user asked)**

```bash
git add Assets/Settings/DisasterMap/BurntForestLayout.asset
git commit -m "chore: capture hand-authored burnt forest layout"
```

---

### Task 7: Apply, verify, and test

**Files:**
- Modify: `Assets/Tests/EditMode/BurntForestLayoutTests.cs` (add round-trip test)

**Interfaces:**
- Consumes: everything above.
- Produces: verified scene parity and a regression test.

- [ ] **Step 1: Add the round-trip regression test**

Append:

```csharp
        [Test]
        public void CaptureThenApply_PreservesCountAndTransforms()
        {
            string folder = "Assets/Tests/TempBurntForest";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Tests", "TempBurntForest");
            var source = new GameObject("TempTree");
            source.AddComponent<MeshRenderer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, folder + "/TempTree.prefab");
            Object.DestroyImmediate(source);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var parent = new GameObject("Parent").transform;
            var original = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            original.name = "Burned standing tree 1";
            original.transform.position = new Vector3(3f, 0f, -4f);
            original.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

            var layout = ScriptableObject.CreateInstance<BurntForestLayout>();
            BurntForestLayoutApplier.Capture(layout);
            Assert.That(layout.entries.Count, Is.EqualTo(1));

            BurntForestLayoutApplier.Apply(layout, parent);
            Transform rebuilt = parent.Find("BurntForest_Generated").GetChild(0);
            Assert.That(rebuilt.position, Is.EqualTo(new Vector3(3f, 0f, -4f)));
            Assert.That(Quaternion.Angle(rebuilt.rotation, Quaternion.Euler(0f, 45f, 0f)), Is.LessThan(0.01f));

            AssetDatabase.DeleteAsset(folder);
            Object.DestroyImmediate(layout);
        }
```

- [ ] **Step 2: Run the full EditMode suite**

Run: `unity test --mode EditMode`
Expected: PASS, including the existing `RestorationTests` (keep the suite green).

- [ ] **Step 3: Apply the layout to `FromAshes` and verify parity**

Run the menu `RIMBARA/Environment/Dress abandoned burned forest`, then a script eval that counts renderer slots:

```csharp
// expected before/after parity (time of writing): tree=686, smoke=174, bark=18, timber=6, null=0
```

Expected: counts match the pre-change scene; `null` slots stay 0.

- [ ] **Step 4: Verify no procedural forest/terrain code remains**

Run:
```sh
grep -rnE 'Random\(|PerlinNoise|Seed =|BaseHeightPath' Assets/Editor/DisasterMapBuilder.cs Assets/RIMBARA/Editor/BurnedForestDresser.cs Assets/Editor/BurntForestLayoutApplier.cs
```
Expected: no output.

- [ ] **Step 5: Commit (only if the user asked)**

```bash
git add Assets/Tests/EditMode/BurntForestLayoutTests.cs Assets/Scenes/FromAshes.unity
git commit -m "test: verify hand-authored burnt forest round-trip"
```
