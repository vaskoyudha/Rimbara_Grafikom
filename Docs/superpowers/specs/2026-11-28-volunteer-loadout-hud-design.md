# Volunteer Loadout & Top-Left HUD Design

**Date:** 2026-11-28
**Status:** Proposed (awaiting review)
**Scope:** Replace the top-left mission card with a volunteer portrait + quick-slot bar, add a real Hand / Extinguisher selection layer, and relocate mission text to a compact strip under the waypoint card.

---

## 1. Problem

The top-left HUD is currently a `Mission card` (484×192) that shows the mission number, title, and instruction. It does not show who the player is or what they are holding. The only usable tool is the water sprayer (`WaterSprayer`, left-click), gated by `DisasterProgress.HasEquipment`, with no explicit equip/selection state.

The requested outcome is a top-left card with a character portrait and selectable items (hand, fire extinguisher/water tool), built so more tools can be added later.

## 2. Decisions

a. **Functional equip.** Selecting a slot changes what the player can do. Hand is the default and cannot spray. Extinguisher enables spraying.
b. **Extensible catalog.** The bar is data-driven from a static catalog. Initial functional slots are Hand and Extinguisher; a third slot is reserved for a future seedling/tool and renders locked.
c. **Input.** `1` and `2` select slots directly; mouse wheel cycles unlocked slots. Gamepad d-pad left/right mirrors the wheel.
d. **Top-left composition.** `Mission card` is replaced by `Volunteer card` (portrait + name/role + quick slots).
e. **Mission text relocation.** `Mission number`, `Mission title`, and `Mission description` move unchanged (same GameObject names, same `HudReferences` fields) into a new `Mission strip` placed under the existing top-center `Next destination` card. `DisasterHud` and `RimbaraHud` keep writing to the same references.
f. **Art pipeline.** The volunteer portrait is captured from the existing `Volunteer_Ch42` 3D model with the same studio-capture approach as `CoordinatorPortraitBuilder`. Item icons are 256 px white silhouettes from game-icons.net (CC BY 3.0), tinted through `Image.color`, matching the existing icon set.

## 3. UX Layout

Top-left card (reference resolution 1920×1080):

```
+--------------------------------------------------+  484 x 250
|  +------------+   RELAWAN ARUNIKA                |
|  |            |   PEMULIH HUTAN                  |
|  |  portrait  |   ------------------------------  |
|  |  132x160   |   PERLENGKAPAN                  |
|  |            |   [1 Hand] [2 Water] [3 Locked]  |
|  +------------+                                   |
+--------------------------------------------------+
```

- Portrait frame 132×160 at (24, −24), image inset 8 px, `preserveAspect`.
- Name 22 pt bold, role 11 pt gold uppercase.
- Three slots 78×78 at x = 172, 258, 344, y = −140.
- Active slot shows the `SlotSelected` frame; locked slot dims its icon and shows `TERKUNCI`.

Mission strip (top-center, under waypoint):

```
+--------------------------------------------------+  600 x 92
| MISI LAPANGAN 01 / 05                            |
| KEDATANGAN                                       |
| Datangi posko darurat. Tekan E untuk berbicara…  |
+--------------------------------------------------+
```

Placed with `TopCenter(600×92, offset (0, −160))`.

## 4. Architecture

| Unit | Responsibility | Depends on |
| :--- | :--- | :--- |
| `HeldItem` | Enum of selectable items (`Hand`, `Extinguisher`). | none |
| `QuickSlotDefinition` | Immutable slot metadata: item, localization key, icon key, starts-unlocked. | `HeldItem` |
| `QuickSlotBar` | Pure selection state: catalog, unlock set, active index, select/cycle, `Changed` event. No Unity types. | the two above |
| `VolunteerLoadout` | MonoBehaviour on the player. Owns a `QuickSlotBar`, reads slot input, syncs the Extinguisher unlock to `DisasterProgress.HasEquipment`, exposes `ActiveItem` and `Changed`. | `QuickSlotBar`, `VolunteerInput`, `VolunteerActor` |
| `QuickSlotHud` | MonoBehaviour on `Volunteer card`. Finds `VolunteerLoadout`, subscribes to `Changed`, toggles selected overlay, dims locked icons, shows lock labels. | `VolunteerLoadout`, slot children by name |
| `HudFactory` | Builds the HUD for scene regeneration: volunteer card, mission strip, slot visuals, `QuickSlotHud`. | `UiKit`, `QuickSlotBar.Catalog` |
| `VolunteerHudInstaller` | Editor installer that mutates the open `FromAshes` scene: moves mission labels, replaces the mission card, adds slot visuals, adds `QuickSlotHud`, then applies the theme. Idempotent. | `HudFactory`, `HudThemeApplier` |
| `VolunteerPortraitBuilder` | Editor menu that captures `Assets/Art/UI/VolunteerPortrait.png` and assigns it to `UiKit.VolunteerPortrait`. | `CoordinatorPortraitBuilder.CaptureStudioPortrait` |

## 5. Data Model

```csharp
public enum HeldItem { Hand = 0, Extinguisher = 1 }

public readonly struct QuickSlotDefinition
{
    public readonly HeldItem Item;
    public readonly string LabelKey;
    public readonly string IconKey;
    public readonly bool StartsUnlocked;
}

public sealed class QuickSlotBar
{
    public static readonly IReadOnlyList<QuickSlotDefinition> Catalog;
    public int Count { get; }
    public int ActiveIndex { get; }
    public QuickSlotDefinition Active { get; }
    public HeldItem ActiveItem { get; }
    public bool IsUnlocked(int index);
    public bool IsUnlocked(HeldItem item);
    public bool Select(int index);
    public bool Select(HeldItem item);
    public bool Cycle(int direction);
    public bool SetUnlocked(HeldItem item, bool value);
    public void Reset();
    public event Action Changed;
}
```

Catalog order is fixed: `Hand` (unlocked), `Extinguisher` (locked until equipment pickup), `Seedling` (reserved, locked). The third entry exists so the layout is final; it has no gameplay wiring in this scope.

## 6. Input & Gating

`VolunteerInput` gains:

- `Slot1Pressed`, `Slot2Pressed`, `Slot3Pressed` (keyboard `1`/`2`/`3`; gamepad d-pad).
- `CycleDelta` (mouse scroll Y; gamepad d-pad left/right), normalized to sign in `VolunteerLoadout`.

`VolunteerLoadout.Update`:

1. If `Slot1Pressed` → `Bar.Select(0)`.
2. If `Slot2Pressed` → `Bar.Select(1)`.
3. If `|CycleDelta| > 0.1` → `Bar.Cycle(sign)`.
4. Sync equipment: when `HasEquipment` becomes true, unlock Extinguisher and auto-select it once; when false (new game/reset), lock it and fall back to Hand.

`WaterSprayer`:

- Requires `loadout.ActiveItem == HeldItem.Extinguisher` before spraying fire, seedlings, or the final tree.
- With Hand equipped, `AimHint` becomes `IndonesianText.HandEquippedHint` and the spray particle stays off.

`EquipmentPose`:

- Holds the nozzle only when the Extinguisher is active (and the existing `HasEquipment` / `Spraying` conditions hold).

## 7. Persistence

No save-format change. `HasEquipment` is already persisted by `GameSaveSystem`. Selection is intentionally **not** persisted: a loaded game starts on Hand and unlocks Extinguisher from the restored `HasEquipment` flag.

## 8. Localization

New `IndonesianText.Labels` entries:

| Key | Value |
| :--- | :--- |
| `Volunteer name` | `RELAWAN ARUNIKA` |
| `Volunteer role` | `PEMULIH HUTAN` |
| `Quick slots label` | `PERLENGKAPAN` |

New constant: `IndonesianText.HandEquippedHint = "Pilih alat pemadam dengan tombol 2"`.

Slot key labels remain literal `1`, `2`, `3` and are not localized. Locked text uses `TERKUNCI`.

## 9. Testing

- **EditMode (`QuickSlotBarTests`)**: default Hand; locked Extinguisher rejects selection; unlock then select; wheel wrap; locking the active slot falls back to Hand; `Changed` fires exactly when state changes; `Reset` restores defaults.
- **EditMode (`HudLayoutTests`)**: `Volunteer card` is top-left at 484×250; `Mission strip` is top-center at 600×92 with the −160 offset.
- **EditMode (`IndonesianTextTests` / existing validation)**: new labels are non-empty and present.
- **Play mode manual QA**: portrait renders; slots show 1/2/3; `1`/`2` and wheel switch; Extinguisher locked before pickup; after pickup it unlocks and auto-selects; left-click with Hand does nothing and shows the hint; left-click with Extinguisher sprays; pause/menu modes hide the gameplay HUD; save/load restores unlock but resets to Hand.
- **Screenshots**: top-left card locked, top-left card with Extinguisher active, mission strip under waypoint, and the existing pause/briefing screens to confirm no regressions.

## 10. Out of Scope

- Functional seedling/planting tool (slot 3 is reserved and locked).
- Item durability, ammo, cooldowns, or inventory grid changes.
- Save-format changes or persisting the selected slot.
- Mission logic, scene topology, or gameplay balance changes.
- Regenerating `Main` or `FromAshes`.

## 11. Risks & Mitigations

| Risk | Mitigation |
| :--- | :--- |
| Moving mission labels breaks serialized `HudReferences`. | Move the existing GameObjects with `SetParent(..., false)`; never recreate them. `HudReferences` points at the components, so references survive. |
| Regenerating the volunteer prefab resets scene overrides. | Patch the existing prefab with `VolunteerLoadoutInstaller`; also add the component in `CharacterFactory` for future regenerations. |
| `HudTheme.Apply` auto-sizes labels and overrides slot typography. | Keep slot key/lock labels in `HudContentLayout` after `ApplyStaticLabels`; set alignment explicitly. |
| The kit asset is generated and gitignored. | `UiKit` script fields are tracked; rebuild `FantasticUiKit.asset` with `RIMBARA/UI/Build Fantastic theme`, then re-apply the theme. |
| Missing portrait sprite renders a blank frame. | `HudTheme` keeps the inset frame visible; portrait image is optional and only tinted white when the sprite exists. |
| Editor left in Play Mode during scene mutation. | Installer refuses to run while `EditorApplication.isPlaying`; tests exit Play Mode first. |
