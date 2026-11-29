# Hand-authored burnt forest — design

Date: 2026-11-28
Status: approved design, ready for implementation plan
Area: `Assets/Editor`, `Assets/RIMBARA/Editor`, `Assets/Settings/DisasterMap`, `Assets/Tests/EditMode`

## Context

The burnt forest is currently produced by two editor scripts:

- `DisasterMapBuilder.BuildForest` (`Assets/Editor/DisasterMapBuilder.cs:264-307`) places
  62 standing trees, 14 fallen trees, 18 brushwood props, 24 edge trees and 10 rocks with
  `new System.Random(167010)`, overlap checks and hardcoded offsets.
- `BurnedForestDresser.Dress` (`Assets/RIMBARA/Editor/BurnedForestDresser.cs:41-305`)
  reshapes the terrain with `Mathf.PerlinNoise`, repaints terrain alphamaps with
  `Mathf.PerlinNoise`, and places 2 houses, 35 standing trees, 4 fallen trees and
  6 debris props using `System.Random(20261117)` for yaw.

Both are deterministic (fixed seeds), but the layout is chosen by an algorithm, not a
person. That is the "AI look": positions, yaw and ground come from RNG/noise. The tree
*positions* are already explicit arrays, but yaw, terrain height and alphamaps are not.

## Goals

- Every placed forest object is an explicit entry in a data asset: prefab, position,
  rotation, scale, material variant, group. No `Random`, no `Perlin`, no seed.
- The ground is hand-authored `TerrainData` (heightmap + alphamaps) edited with Unity's
  Terrain tools. Code never generates or reshapes it again.
- An editor window lets a designer author in the Scene view (normal Move/Rotate/Scale),
  then capture/apply/save the layout.
- Rebuilds are deterministic by construction: same asset = same forest.
- The current scene keeps its layout: capture it once before switching mechanisms.

## Non-goals

- No runtime generation. The scene stays a normal saved scene.
- No new gameplay or mission logic.
- No changes to the vendor `Assets/EmaceArt` or `Assets/Starter Assets` content.
- No conversion of non-forest objects (terrain layers, mission objectives, UI).

## Design

### 1. Data asset

`Assets/Settings/DisasterMap/BurntForestLayout.asset` — a `ScriptableObject`
(`Rimbara.Editor.BurntForestLayout`, `Assets/Editor/BurntForestLayout.cs`).

```csharp
public sealed class BurntForestLayout : ScriptableObject
{
    public List<BurntForestEntry> entries = new();
}

[Serializable]
public sealed class BurntForestEntry
{
    public GameObject prefab;        // one of Assets/Prefabs/Burnt/* or a kit prefab
    public Vector3 position;
    public Vector3 rotationEuler;
    public Vector3 scale;
    public ForestVariant variant;    // Tree | Smoke | Bark | Timber | None
    public ForestGroup group;        // Standing | Fallen | Brushwood | Edge | Rock | House | Debris
}

public enum ForestVariant { None, Tree, Smoke, Bark, Timber }
public enum ForestGroup { Standing, Fallen, Brushwood, Edge, Rock, House, Debris }
```

- No seed field. Every transform is a stored number.
- `variant` selects the material (`CharredTree`, `CharredTreeSmoke`, `CharredBark`,
  `CharredTimber`) via `CharredMaterialBuilder`'s material paths.
- `group` is used for scene organization and for the applier's managed root names.
- The asset is YAML text, so layout edits are reviewable diffs.

### 2. Ground

- The ground is `Assets/Settings/DisasterMap/DisasterTerrain.asset` (the saved
  `TerrainData`: heightmap + alphamaps + layers).
- Delete the dresser's terrain height/alphamap generation and the
  `BaseHeightPath` snapshot mechanism (`BurnedForestDresser.cs:149-195`, `:342-...`).
- `DisasterMapBuilder.CreateTerrain` no longer writes Perlin heights
  (`:95-104`). If `DisasterTerrain.asset` already exists, keep it untouched; if it does
  not exist, create a flat base terrain (all-zero heights) and let the designer paint.
- Authoring: Unity Terrain paint tools (Raise/Lower/Smooth) and terrain layer painting.
- No code writes `TerrainData` heights or alphamaps after the initial flat creation.

### 3. Editor window

`Assets/Editor/BurntForestLayoutWindow.cs` — `EditorWindow`, menu
`RIMBARA/Environment/Burnt Forest Layout`.

- **Layout asset** field (defaults to `BurntForestLayout.asset`).
- **Capture from scene** — scans the managed roots and known object prefixes
  (`Burned standing tree `, `Burned fallen tree `, `Burnt branches `, `Scorched standing tree `,
  `Fallen charred tree `, `Damaged forest edge `, `Distant horizon tree `, house/debris
  names), reads each prefab source + transform + material variant, and fills `entries`.
- **Apply layout** — clears the managed groups, then instantiates every entry as a
  prefab instance with the exact transform and material variant.
- **Add selected / Remove selected** — adds or removes the selected scene objects.
- Entry list: index, prefab name, group, position; click to select the object in the
  Scene view; transform fields edit the entry.
- **Save** — `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets`.
- Authoring itself uses Unity's normal Scene tools; the window only syncs scene ↔ asset.
  No custom `OnSceneGUI` handles are required.

### 4. Code rewrite

- New `Assets/Editor/BurntForestLayoutApplier.cs`:
  - `Apply(BurntForestLayout layout, Transform parent)` — clears the managed groups and
    instantiates entries (prefab instances, exact transforms, variant material).
  - `Capture(...)` — scene → entries (used by the window).
  - `MaterialFor(ForestVariant)` — resolves the charred materials.
- `BurnedForestDresser` (`Assets/RIMBARA/Editor/BurnedForestDresser.cs`):
  - Remove `Seed`, `System.Random`, `Mathf.PerlinNoise`, `features`, `BaseHeightPath`,
    `LayerPaths` repainting and all terrain writes.
  - `Dress()` becomes: load `BurntForestLayout.asset`, call `BurntForestLayoutApplier.Apply`,
    save the scene. If the asset is missing, throw a clear error.
  - Keep the menu item `RIMBARA/Environment/Dress abandoned burned forest`.
- `DisasterMapBuilder` (`Assets/Editor/DisasterMapBuilder.cs`):
  - `BuildForest` no longer runs procedural loops; it calls the applier with the same
    layout (so re-running the map builder cannot reintroduce random trees).
  - `CreateTerrain` stops writing Perlin heights (see §2).
  - `CharredMaterialBuilder.EnsureAssets()` stays (materials are still needed).
- `CharredMaterialBuilder` unchanged except it remains the material source.

### 5. Migration

1. Capture the current scene once (`Capture from scene`) so the 283 existing forest
   objects become the initial `BurntForestLayout.asset`.
2. Keep the current `DisasterTerrain.asset` heightmap/alphamaps as the authored ground.
3. Remove the procedural code paths only after the capture is verified (same count and
   transforms).
4. The current scene is backed up by the existing `Backups/` convention before applying.

### 6. Verification

- **Round-trip**: capture → apply produces the same count and transforms (compare
  positions/rotations/scales within a small epsilon).
- **No procedural code**: `grep -R "Random(\\|PerlinNoise\\|Seed ="` over the forest and
  terrain path returns nothing.
- **EditMode test** (`Assets/Tests/EditMode`): a `BurntForestLayout` with N entries
  applies to N prefab instances with exact transforms; variant material resolution is
  correct.
- **Scene check**: after capture + apply, renderer slot counts for `CharredTree`,
  `CharredTreeSmoke`, `CharredBark`, `CharredTimber` match the pre-change counts
  (tree=686, smoke=174, bark=18, timber=6 at time of writing), and `null` material
  slots stay 0.

## Risks and mitigations

- **Losing the current layout** — capture first, verify counts, keep `Backups/` and the
  terrain asset untouched.
- **Prefab source ambiguity** — capture stores the prefab asset reference; entries with
  no prefab source are flagged in the window and skipped on apply with a warning.
- **Terrain drift** — the applier never touches `TerrainData`; only the designer's paint
  tools do.
- **Large asset diff** — entries are plain numbers; acceptable and reviewable. Optional
  JSON export can be added later if needed.

## Files

- New: `Assets/Editor/BurntForestLayout.cs`
- New: `Assets/Editor/BurntForestLayoutApplier.cs`
- New: `Assets/Editor/BurntForestLayoutWindow.cs`
- New: `Assets/Settings/DisasterMap/BurntForestLayout.asset`
- Edit: `Assets/RIMBARA/Editor/BurnedForestDresser.cs`
- Edit: `Assets/Editor/DisasterMapBuilder.cs`
- Edit: `Assets/Tests/EditMode/` (new test file)
