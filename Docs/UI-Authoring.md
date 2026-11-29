# HUD authoring

`Assets/UI/RimbaraHud.prefab` is the authored HUD source. `FromAshes.unity`
holds a connected instance of it, and runtime code reads serialized
`HudReferences` instead of searching the hierarchy by name.

## One-shot setup

Open `Assets/Scenes/FromAshes.unity`, stop Play Mode, then run:

```
RIMBARA/UI/Setup authored HUD
```

That runs, in order:

1. `RIMBARA/UI/Build Fantastic theme` — builds `Assets/UI/FantasticUiKit.asset`
   from the Asset Store kit.
2. `RIMBARA/UI/Apply Fantastic theme to open scene` — applies the kit and
   authored layout to `UI - RIMBARA`.
3. `RIMBARA/UI/Build text catalog` — writes `Assets/UI/UiTextCatalog.asset`.
4. `RIMBARA/UI/Bake HUD prefab` — saves the hierarchy to
   `Assets/UI/RimbaraHud.prefab` and the shared `Assets/UI/Cards/*.prefab`.
5. `RIMBARA/UI/Wire HUD references` — stores every lookup as a serialized
   reference on the prefab and binds the text catalog.

## What is tracked

- Tracked: `RimbaraHud.prefab`, `Cards/*.prefab`, `UiTextCatalog.asset`, and
  their `.meta` files.
- Generated/imported, not tracked in Git: `Assets/UI/FantasticUiKit.asset` and
  `Assets/ThirdParty/FantasticUI` (Asset Store content). A fresh Git clone must
  have the kit imported before step 1.

## Assembly split

- `Assets/Scripts/UI/HudTheme.cs` — runtime-safe helpers (`StartButtonTint`,
  `ApplyReadableShadow`, surface/fill enums).
- `Assets/Editor/HudThemeBuilder.cs` — editor-only theme and layout builders.
- `Assets/Editor/HudFactory.cs`, `HudPrefabBaker.cs`, `HudReferenceWirer.cs`,
  `HudThemeApplier.cs`, `HudSetup.cs` — authoring pipeline.

Editing the prefab by hand is safe; the generators only run when one of the
menus above is invoked. Re-running the one-shot setup rebuilds styles from the
theme and re-wires references.
