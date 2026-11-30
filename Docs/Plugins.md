# Installed Plugins and Tools

Last updated: 2026-11-30
Unity: 6000.3.27f2 (URP 17.3.0)

This file is the project record for editor plugins and third-party packages.
Update it whenever a package is added or removed.

## Scatter / level authoring

| Plugin | Package | Version | Source | License | Type |
|---|---|---|---|---|---|
| Prefab Scatter Tool | `com.aelstraz.prefabscattertool` | 0.1.1 (`efdb322`) | [GitHub](https://github.com/Aelstraz/PrefabScatterTool) | MIT (Jake Gwizdak) | Editor-only |

Installed: 2026-11-30 via `unity command package add --name https://github.com/Aelstraz/PrefabScatterTool.git`.
The dependency is recorded in `Packages/manifest.json` and pinned in `Packages/packages-lock.json`.

How to use:

1. Select a GameObject that has a Collider (the terrain collider works).
2. In the Scene view toolbar, open the **Prefab Scatter Tool** overlay.
3. Add prefabs to the palette, then set brush radius, mode (Standard/Noise),
   spawn count, density, scale range, rotation range, height offset and overlap spacing.
4. Left-click to paint, Ctrl+click to erase. Undo works per stroke.

Notes:

- Prefabs are spawned as children of the selected object, and the selected
  object must have a Collider (the Terrain's TerrainCollider works). If the
  scatter must live under a phase root, select a collider-bearing child of that
  root, or move the generated children into the phase root afterwards.
- It scatters real prefab instances, so the prefabs keep their colliders.
- The tool temporarily changes the selected object's layer while the brush is
  active and restores it afterwards.
- The package asmdef has a stale reference to a non-existent
  `Jakegwizdak.Prefabscattertool` assembly. Unity ignores it; compile is clean.
- Editor-only: no runtime cost and nothing is included in builds.

## Project packages worth knowing

- `com.unity.render-pipelines.universal` 17.3.0
- `com.unity.cinemachine` 3.1.7
- `com.unity.inputsystem` 1.20.1
- `com.unity.splines` 2.9.1
- `com.unity.test-framework` 1.6.0
- `com.unity.burst` 1.8.31
- `com.unity.collections` 2.7.1
- `com.unity.ai.assistant` 2.22.0-pre.1 (logs `NoSubscription` noise; harmless)
- `com.unity.pipeline` 1.0.0-pre.1 (Editor automation bridge)

## Vendor and Asset Store content

- `Assets/ThirdParty/FantasticUI` - Asset Store UI kit, gitignored. Regenerate
  the theme with `RIMBARA/UI/Build Fantastic theme` after a fresh clone.
- `Assets/EmaceArt/Slavic World Free` - environment kit.
- `Assets/Starter Assets` - vendor content preserved byte-for-byte
  (`-text !eol` in `.gitattributes`); do not reformat.

## Considered but not installed

- **Polybrush** - deprecated and unsupported in Unity 6.3+; its Scatter mode
  also does not work on Terrains.
- **Quick Scatter Pro** (Asset Store, paid) - Poisson-disc spacing and reports;
  requires purchase through the Unity account.
- **Seedbed** (Asset Store, paid) - non-destructive rule-based scatter.
- **PCG4U** (Asset Store, paid) - node-graph procedural generation.

## Adding a new plugin

1. Check the license and Unity version compatibility.
2. Prefer editor-only packages; avoid runtime dependencies unless required.
3. Back up `Packages/manifest.json` and `Packages/packages-lock.json`.
4. Install and verify the compile is clean (`unity recompile`).
5. Add a row above with source, version, license, install method and why.

Backups from the Prefab Scatter Tool install:
`Backups/Packages-manifest-pre-scatter-20261130.json` and
`Backups/Packages-lock-pre-scatter-20261130.json`.
