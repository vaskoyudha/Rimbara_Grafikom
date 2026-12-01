# UI Flow

A reading guide for how the HUD is put together and how a screen gets shown.

## 1. The one-sentence model

`GameFlow` owns the current `ScreenMode`; every HUD controller listens to it and
turns its own objects on or off. Nothing toggles screens on its own.

## 2. Root objects

In `Assets/Scenes/FromAshes.unity` the HUD is an instance of
`Assets/UI/HudUtama.prefab` (root renamed `UI - RIMBARA`). It is a Screen Space
Overlay Canvas (1920x1080 reference, match 0.5).

The canvas root carries the drivers:

| Component | Role |
|---|---|
| `HudUtama` (order 200) | General/legacy HUD: interaction prompt, waypoint text, crosshair, menu button bindings, screen switching. |
| `HudBencana` (order 220) | Storyline HUD: coordinator dialogue, waypoint, mission counters, fire/water progress, victory text. |
| `MenuScreensController` | Settings sliders, quality tiers, zone progress, achievement cards, continue/new-game state. |
| `UiAudio` | UI click/hover sound routing and music by mode. |
| `TextCatalogBinding` (order -1000) | Binds `UiTextCatalog` into `IndonesianText` before labels are applied. |

`Safe area` has `SafeAreaFitter`; it keeps the HUD out of notches.

## 3. The state machine

`Assets/Scripts/Mission/GameFlow.cs`:

`Menu -> NameEntry -> ZoneSelect -> Briefing -> Playing <-> Paused / Inventory`,
plus `Settings`, `Achievements`, `Controls`, `Victory`, `Transition`, `Cinematic`.

`SetMode` is the single authority. It sets:

- `Time.timeScale` (0 while paused/inventory)
- player controls and the gameplay camera view
- cursor lock/visibility
- Cinemachine brain ownership
- gameplay fog (`DisasterAtmosphere`)
- the inventory panel
- then fires `ModeChanged`

Menu buttons call `GameFlow` methods directly (`StartNewGame`, `Continue`,
`ShowSettings`, `Begin`, `Resume`, `ReturnToMenu`, ...). The bindings live in
`HudUtama.Awake` (`view.Start.onClick.AddListener(flow.StartNewGame)` and so on).
The field-map button toggles the tactical overlay via `MapController`.

## 4. Who reacts to ModeChanged

- `HudUtama.RefreshMode` toggles the big groups:
  `Gameplay`, `Menu`, `NameEntry`, `ZoneSelect`, `Settings`, `Achievements`,
  `Briefing`, `Controls`, `Pause`, `Victory`, and the dimmer opacity.
- `HudBencana.RefreshMode` refreshes the storyline and rewrites the victory copy
  for the disaster/recovery/restored chapters.
- `MenuBackdropDirector` / `MenuPhaseMorph` drive the menu camera and scene mood.
- `UiAudio` switches music/ambience per mode.

## 5. Prefab layout (what to look for)

```
HudUtama (Canvas)
  Safe area (SafeAreaFitter)
    Gameplay HUD
      Volunteer card, Equipment card, Mission strip, Next destination
      Crosshair horizontal/vertical, Water contact progress
      Arunika field map (PETA radar)
      Arunika tactical map ([M] overlay)
    Menu dimmer
    Main menu
    Briefing screen
    Controls screen
    Pause screen
    Ending screen
    Zone select screen
    Settings screen
    Achievements screen
    Name entry screen
  Coordinator dialogue
  Story cinematic overlay
  Opening cinematic overlay
  Inventory
  Skip buttons
```

## 6. The reference bag: ReferensiHud

`Assets/Scripts/UI/ReferensiHud.cs` is a serializable class holding the
RectTransform/GameObject references the HUD scripts need. The prefab stores one
instance. `HudUtama` and `HudBencana` read from it instead of doing `Find`
calls. When you add a UI element that a script must touch:

1. Add a public field to `ReferensiHud`.
2. Wire it in the prefab (or in the builder that creates the HUD).
3. Use `view.YourField` from the controller.

## 7. Per-frame gameplay HUD

- `HudBencana.Update`: dialogue state, waypoint name/distance, 3D arrow
  direction, fire/water progress, map availability.
- `HudUtama.Update`: interaction prompt, waypoint fallback text, crosshair.
- `MapController.Update`: M key and pause/dialogue gating for the tactical map.
- `Minimap.LateUpdate`: moves the radar camera; the map itself has no marker math.

## 8. Theme and text pipeline

- `UiKit` (ScriptableObject) holds sprites. The generated
  `Assets/UI/FantasticUiKit.asset` is gitignored; build it with
  `RIMBARA/UI/Build Fantastic theme`.
- `PembangunTemaHud.Apply(canvas, kit)` (editor) styles every tagged surface.
  `TagPermukaanHud` marks an Image's panel role. `PenerapTemaHud` applies it to
  the open scene; `PabrikHud` builds a fresh HUD canvas.
- `TemaHud` applies runtime readability tweaks (shadows).
- Text: `TextCatalogBinding` binds `UiTextCatalog` into `IndonesianText` before
  any label work; `DialogueCopy` holds the story text.

## 9. How to trace a change

1. Find the object by name in `HudUtama.prefab`.
2. Grep the name or check `ReferensiHud` for the field that points to it.
3. Find who toggles it: `HudUtama.RefreshMode`, `HudBencana`, or
   `MenuScreensController`.
4. For button behavior, start at `HudUtama.Awake` (listeners) and the
   `GameFlow` method it calls.
5. For appearance, check `TagPermukaanHud` + `PembangunTemaHud.ApplyPanel`.
6. For text, check `UiTextCatalog` / `DialogueCopy` / `IndonesianText`.

## 10. Where to add things

- **New gameplay widget**: add it under `Gameplay HUD`, add a `ReferensiHud`
  field, drive it from `HudBencana` (storyline) or `HudUtama` (shared).
- **New screen**: add it under the Canvas, add a field in `ReferensiHud`, add a
  `ScreenMode` value if it is a real state, and toggle it in
  `HudUtama.RefreshMode`. Wire its buttons in `HudUtama.Awake`.
- **New map behavior**: `Minimap` (camera) or `MapController` (overlay).

## 11. Verify

1. Play `FromAshes`: menu -> name -> zone -> briefing -> playing -> pause ->
   inventory -> victory.
2. Watch the Game view while switching modes; only the expected group should be
   active.
3. Run EditMode tests (`TemaHudTests`, `TataLetakHudTests`, `UiKitTests`).
4. Never save `FromAshes.unity` for a temporary test.
