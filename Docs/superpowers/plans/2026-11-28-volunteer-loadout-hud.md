# Volunteer Loadout & Top-Left HUD Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the top-left mission card with a volunteer portrait plus a functional, data-driven quick-slot bar (Hand / Extinguisher), and relocate mission text to a compact strip under the waypoint card.

**Architecture:** A pure `QuickSlotBar` model owns selection and unlock state. `VolunteerLoadout` (player component) binds input and `DisasterProgress.HasEquipment` to the bar and gates `WaterSprayer` / `EquipmentPose`. `QuickSlotHud` (on the volunteer card) renders the bar. The existing mission labels are moved, not recreated, into a new `Mission strip` so `HudReferences` and `DisasterHud` keep working.

**Tech Stack:** Unity 6 (`6000.3.x`), C# (`Rimbara.asmdef`, `Rimbara.Editor.asmdef`, `Rimbara.Tests.asmdef`), Unity Input System, TextMeshPro, uGUI, NUnit EditMode tests.

**Spec:** `Docs/superpowers/specs/2026-11-28-volunteer-loadout-hud-design.md`

## Global Constraints

- Player-facing language MUST be **Bahasa Indonesia (`id-ID`)**; no English/placeholder leaks (`TODO`, `TBD`, `Lorem`).
- Do NOT commit anything under `Assets/ThirdParty/FantasticUI`; it is Asset Store content.
- Do NOT regenerate `Assets/Scenes/FromAshes.unity` or `Main`; patch the open scene in place.
- Keep the existing `Mission number`, `Mission title`, and `Mission description` GameObject names and their serialized `HudReferences` links.
- Do NOT change `GameSaveSystem` format, mission logic, scene topology, or gameplay balance.
- Do NOT touch the untracked `Docs/Design/` folder or `Docs/Team-Jobdesk-3-Devs.md`.
- Stop Play Mode before compiling, installing scene nodes, or applying the theme.
- EditMode suite must stay green (currently 140/140).
- Selection is not persisted: a loaded game starts on Hand; `HasEquipment` still restores the unlock.

---

### File Structure

| File | Responsibility |
| :--- | :--- |
| `Assets/Scripts/Inventory/HeldItem.cs` | Selectable item enum. |
| `Assets/Scripts/Inventory/QuickSlotDefinition.cs` | Immutable slot metadata. |
| `Assets/Scripts/Inventory/QuickSlotBar.cs` | Pure selection/unlock state and catalog. |
| `Assets/Scripts/Player/VolunteerLoadout.cs` | Player component: input, equipment sync, `ActiveItem`, `Changed`. |
| `Assets/Scripts/Player/VolunteerInput.cs` | Adds slot 1/2/3 and cycle actions. |
| `Assets/Scripts/Interaction/Fire/WaterSprayer.cs` | Requires the Extinguisher to spray; hand hint. |
| `Assets/Scripts/Player/EquipmentPose.cs` | Holds the nozzle only for the Extinguisher. |
| `Assets/Scripts/UI/QuickSlotHud.cs` | Runtime slot highlighting and lock state. |
| `Assets/Scripts/UI/UiKit.cs` | Adds `VolunteerPortrait`, `IconHand`, `IconWater`. |
| `Assets/Scripts/UI/HudReferences.cs` | Unchanged; mission refs move with their GameObjects. |
| `Assets/Scripts/UI/HudFactory.cs` | Builds volunteer card, mission strip, slots, `QuickSlotHud`. |
| `Assets/Scripts/UI/HudLayout.cs` | Places `Volunteer card` and `Mission strip`. |
| `Assets/Scripts/UI/HudContentLayout.cs` | Pads/aligns the new card and strip. |
| `Assets/Scripts/UI/HudTheme.cs` | Styles the new surfaces and icon roles. |
| `Assets/Scripts/UI/IndonesianText.cs` | New labels and `HandEquippedHint`. |
| `Assets/Editor/VolunteerHudInstaller.cs` | Mutates the open `FromAshes` scene in place. |
| `Assets/Editor/VolunteerLoadoutInstaller.cs` | Adds `VolunteerLoadout` to the existing player prefab. |
| `Assets/Editor/VolunteerPortraitBuilder.cs` | Captures and assigns the volunteer portrait. |
| `Assets/Editor/FantasticThemeBuilder.cs` | Loads the new portrait and icons into the kit. |
| `Assets/Editor/ProjectVerification.cs` | Verifies the loadout and quick-slot HUD exist. |
| `Assets/Tests/EditMode/QuickSlotBarTests.cs` | Model tests. |
| `Assets/Tests/EditMode/HudLayoutTests.cs` | New placement assertions. |

---

### Task 1: Quick-Slot Model

**Files:**
- Create: `Assets/Scripts/Inventory/HeldItem.cs`
- Create: `Assets/Scripts/Inventory/QuickSlotDefinition.cs`
- Create: `Assets/Scripts/Inventory/QuickSlotBar.cs`
- Test: `Assets/Tests/EditMode/QuickSlotBarTests.cs`

**Interfaces:**
- Produces `Rimbara.Inventory.HeldItem` with `Hand = 0`, `Extinguisher = 1`, `Seedling = 2`.
- Produces `QuickSlotBar` with `Catalog`, `Count`, `ActiveIndex`, `Active`, `ActiveItem`, `IsUnlocked(int)`, `IsUnlocked(HeldItem)`, `Select(int)`, `Select(HeldItem)`, `Cycle(int)`, `SetUnlocked(HeldItem,bool)`, `Reset()`, and `event Action Changed`.
- Catalog order is fixed: Hand (unlocked), Extinguisher (locked), Seedling (locked, reserved).

- [x] **Step 1: Write the failing tests**

Create `Assets/Tests/EditMode/QuickSlotBarTests.cs`:

```csharp
using NUnit.Framework;
using Rimbara.Inventory;

namespace Rimbara.Tests
{
    public sealed class QuickSlotBarTests
    {
        [Test]
        public void DefaultsToHandWithOnlyHandUnlocked()
        {
            var bar = new QuickSlotBar();
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
            Assert.That(bar.IsUnlocked(HeldItem.Hand), Is.True);
            Assert.That(bar.IsUnlocked(HeldItem.Extinguisher), Is.False);
            Assert.That(bar.IsUnlocked(HeldItem.Seedling), Is.False);
        }

        [Test]
        public void LockedSlotRejectsSelection()
        {
            var bar = new QuickSlotBar();
            Assert.That(bar.Select(HeldItem.Extinguisher), Is.False);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
        }

        [Test]
        public void UnlockingAllowsSelectionAndCycleWraps()
        {
            var bar = new QuickSlotBar();
            Assert.That(bar.SetUnlocked(HeldItem.Extinguisher, true), Is.True);
            Assert.That(bar.Select(HeldItem.Extinguisher), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Extinguisher));
            Assert.That(bar.Cycle(1), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
            Assert.That(bar.Cycle(-1), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Extinguisher));
        }

        [Test]
        public void LockingActiveSlotFallsBackToHand()
        {
            var bar = new QuickSlotBar();
            bar.SetUnlocked(HeldItem.Extinguisher, true);
            bar.Select(HeldItem.Extinguisher);
            Assert.That(bar.SetUnlocked(HeldItem.Extinguisher, false), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
        }

        [Test]
        public void ChangedFiresOnlyOnRealChanges()
        {
            var bar = new QuickSlotBar();
            int count = 0;
            bar.Changed += () => count++;
            bar.Select(HeldItem.Hand);
            bar.Select(HeldItem.Extinguisher);
            bar.SetUnlocked(HeldItem.Extinguisher, true);
            bar.Select(HeldItem.Extinguisher);
            bar.Cycle(1);
            Assert.That(count, Is.EqualTo(3));
        }

        [Test]
        public void ResetRestoresDefaults()
        {
            var bar = new QuickSlotBar();
            bar.SetUnlocked(HeldItem.Extinguisher, true);
            bar.Select(HeldItem.Extinguisher);
            bar.Reset();
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
            Assert.That(bar.IsUnlocked(HeldItem.Extinguisher), Is.False);
        }
    }
}
```

- [x] **Step 2: Run the tests to verify failure**

Run:

```bash
cd /home/vyns/UnityProjects/Rimbara_Grafikom
unity command test run --mode EditMode --timeout 600 --json
```

Expected: FAIL compilation (`Rimbara.Inventory` does not exist).

- [x] **Step 3: Implement the model**

Create `Assets/Scripts/Inventory/HeldItem.cs`:

```csharp
namespace Rimbara.Inventory
{
    public enum HeldItem
    {
        Hand = 0,
        Extinguisher = 1,
        Seedling = 2
    }
}
```

Create `Assets/Scripts/Inventory/QuickSlotDefinition.cs`:

```csharp
namespace Rimbara.Inventory
{
    public readonly struct QuickSlotDefinition
    {
        public readonly HeldItem Item;
        public readonly string LabelKey;
        public readonly string IconKey;
        public readonly bool StartsUnlocked;

        public QuickSlotDefinition(HeldItem item, string labelKey, string iconKey, bool startsUnlocked)
        {
            Item = item;
            LabelKey = labelKey;
            IconKey = iconKey;
            StartsUnlocked = startsUnlocked;
        }
    }
}
```

Create `Assets/Scripts/Inventory/QuickSlotBar.cs`:

```csharp
using System;
using System.Collections.Generic;

namespace Rimbara.Inventory
{
    public sealed class QuickSlotBar
    {
        public static readonly IReadOnlyList<QuickSlotDefinition> Catalog = new[]
        {
            new QuickSlotDefinition(HeldItem.Hand, "Quick slot 0 label", "Icon_Hand", true),
            new QuickSlotDefinition(HeldItem.Extinguisher, "Quick slot 1 label", "Icon_Water", false),
            new QuickSlotDefinition(HeldItem.Seedling, "Quick slot 2 label", "Icon_Seedling", false)
        };

        private readonly bool[] unlocked = new bool[Catalog.Count];

        public int Count => Catalog.Count;
        public int ActiveIndex { get; private set; }
        public QuickSlotDefinition Active => Catalog[ActiveIndex];
        public HeldItem ActiveItem => Active.Item;
        public event Action Changed;

        public QuickSlotBar()
        {
            ResetState();
        }

        public static int IndexOf(HeldItem item)
        {
            for (int i = 0; i < Catalog.Count; i++)
                if (Catalog[i].Item == item) return i;
            return -1;
        }

        public bool IsUnlocked(int index) =>
            index >= 0 && index < Count && unlocked[index];

        public bool IsUnlocked(HeldItem item) => IsUnlocked(IndexOf(item));

        public bool Select(int index)
        {
            if (index < 0 || index >= Count || !unlocked[index] || index == ActiveIndex) return false;
            ActiveIndex = index;
            Changed?.Invoke();
            return true;
        }

        public bool Select(HeldItem item) => Select(IndexOf(item));

        public bool Cycle(int direction)
        {
            if (direction == 0) return false;
            int step = direction > 0 ? 1 : -1;
            for (int i = 1; i <= Count; i++)
            {
                int candidate = ((ActiveIndex + step * i) % Count + Count) % Count;
                if (unlocked[candidate]) return Select(candidate);
            }
            return false;
        }

        public bool SetUnlocked(HeldItem item, bool value)
        {
            int index = IndexOf(item);
            if (index < 0 || unlocked[index] == value) return false;
            unlocked[index] = value;
            if (!value && ActiveIndex == index) ActiveIndex = 0;
            Changed?.Invoke();
            return true;
        }

        public void Reset()
        {
            ResetState();
            Changed?.Invoke();
        }

        private void ResetState()
        {
            for (int i = 0; i < Catalog.Count; i++) unlocked[i] = Catalog[i].StartsUnlocked;
            ActiveIndex = 0;
        }
    }
}
```

- [x] **Step 4: Run the tests to verify they pass**

Run: `unity command test run --mode EditMode --timeout 600 --json`
Expected: PASS, 146/146 (140 existing + 6 new).

- [x] **Step 5: Commit**

```bash
git add Assets/Scripts/Inventory Assets/Tests/EditMode/QuickSlotBarTests.cs
git commit -m "feat(inventory): add data-driven quick-slot selection model"
```

---

### Task 2: Slot Input

**Files:**
- Modify: `Assets/Scripts/Player/VolunteerInput.cs`

**Interfaces:**
- Produces `VolunteerInput.Slot1Pressed`, `Slot2Pressed`, `Slot3Pressed`, `CycleDelta`.
- Produces test hooks `SetTestSlot(int index)` and `SetTestCycle(float delta)`.

- [x] **Step 1: Add fields, properties, and bindings**

In `Assets/Scripts/Player/VolunteerInput.cs`, add fields beside `inventory`:

```csharp
        private InputAction slot1;
        private InputAction slot2;
        private InputAction slot3;
        private InputAction cycle;
        private bool testSlot1;
        private bool testSlot2;
        private bool testSlot3;
        private float testCycle;
```

Add properties after `InventoryPressed`:

```csharp
        public bool Slot1Pressed => GameplayEnabled && (testMode ? testSlot1 : slot1.WasPressedThisFrame());
        public bool Slot2Pressed => GameplayEnabled && (testMode ? testSlot2 : slot2.WasPressedThisFrame());
        public bool Slot3Pressed => GameplayEnabled && (testMode ? testSlot3 : slot3.WasPressedThisFrame());
        public float CycleDelta => GameplayEnabled ? (testMode ? testCycle : cycle.ReadValue<float>()) : 0f;
```

Add bindings after the `inventory` action:

```csharp
            slot1 = actions.AddAction("Slot 1", InputActionType.Button, "<Keyboard>/1");
            slot1.AddBinding("<Gamepad>/dpad/up");
            slot2 = actions.AddAction("Slot 2", InputActionType.Button, "<Keyboard>/2");
            slot2.AddBinding("<Gamepad>/dpad/right");
            slot3 = actions.AddAction("Slot 3", InputActionType.Button, "<Keyboard>/3");
            slot3.AddBinding("<Gamepad>/dpad/down");
            cycle = actions.AddAction("Cycle slot", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");
            cycle.AddBinding("<Gamepad>/dpad/left").WithProcessor("scale(factor=-1)");
```

Add test hooks after `SetTestAim`:

```csharp
        public void SetTestSlot(int index)
        {
            if (index == 0) testSlot1 = true;
            else if (index == 1) testSlot2 = true;
            else if (index == 2) testSlot3 = true;
        }

        public void SetTestCycle(float delta) { testCycle = delta; }
```

- [ ] **Step 2: Compile and confirm no errors**

Run:

```bash
cd /home/vyns/UnityProjects/Rimbara_Grafikom
unity command script eval --code 'UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "requested";' --internals --timeout 40 --json
sleep 15
unity command script eval --code 'return "compiling="+UnityEditor.EditorApplication.isCompiling+" failed="+UnityEditor.EditorUtility.scriptCompilationFailed;' --internals --timeout 40 --json
```

Expected: `compiling=False failed=False`.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Player/VolunteerInput.cs
git commit -m "feat(input): add quick-slot selection actions"
```

---

### Task 3: Loadout Component and Spray Gating

**Files:**
- Create: `Assets/Scripts/Player/VolunteerLoadout.cs`
- Modify: `Assets/Scripts/Interaction/Fire/WaterSprayer.cs`
- Modify: `Assets/Scripts/Player/EquipmentPose.cs`
- Modify: `Assets/Editor/CharacterFactory.cs`
- Create: `Assets/Editor/VolunteerLoadoutInstaller.cs`

**Interfaces:**
- Produces `Rimbara.Player.VolunteerLoadout` with `QuickSlotBar Bar`, `HeldItem ActiveItem`, `event Action Changed`.
- Consumes `VolunteerInput.Slot1Pressed/Slot2Pressed/Slot3Pressed/CycleDelta`.
- `WaterSprayer` and `EquipmentPose` read `VolunteerLoadout.ActiveItem`.

- [x] **Step 1: Write the loadout component**

Create `Assets/Scripts/Player/VolunteerLoadout.cs`:

```csharp
using System;
using Rimbara.Inventory;
using UnityEngine;

namespace Rimbara.Player
{
    [DefaultExecutionOrder(-50)]
    public sealed class VolunteerLoadout : MonoBehaviour
    {
        [SerializeField] private VolunteerInput input;
        [SerializeField] private VolunteerActor actor;
        [SerializeField] private bool autoSelectOnUnlock = true;

        public QuickSlotBar Bar { get; } = new QuickSlotBar();
        public HeldItem ActiveItem => Bar.ActiveItem;
        public event Action Changed;

        private bool? lastEquipment;

        private void Awake()
        {
            if (input == null) input = GetComponent<VolunteerInput>();
            if (actor == null) actor = GetComponent<VolunteerActor>();
            Bar.Changed += OnBarChanged;
        }

        private void OnDestroy()
        {
            Bar.Changed -= OnBarChanged;
        }

        private void Update()
        {
            if (input != null)
            {
                if (input.Slot1Pressed) Bar.Select(0);
                if (input.Slot2Pressed) Bar.Select(1);
                if (input.Slot3Pressed) Bar.Select(2);
                float cycle = input.CycleDelta;
                if (Mathf.Abs(cycle) > 0.1f) Bar.Cycle(cycle > 0f ? 1 : -1);
            }
            SyncEquipment();
        }

        public void SyncEquipment()
        {
            bool has = actor != null && actor.Missions != null
                && actor.Missions.DisasterChapter != null
                && actor.Missions.DisasterChapter.Progress != null
                && actor.Missions.DisasterChapter.Progress.HasEquipment;
            if (lastEquipment == has) return;
            lastEquipment = has;
            if (has)
            {
                Bar.SetUnlocked(HeldItem.Extinguisher, true);
                if (autoSelectOnUnlock) Bar.Select(HeldItem.Extinguisher);
            }
            else
            {
                Bar.SetUnlocked(HeldItem.Extinguisher, false);
            }
        }

        private void OnBarChanged() => Changed?.Invoke();
    }
}
```

- [x] **Step 2: Gate the sprayer**

In `Assets/Scripts/Interaction/Fire/WaterSprayer.cs`:

a. Add `using Rimbara.Inventory;` at the top.

b. Add the serialized field after `obstructionLayers`:

```csharp
        [SerializeField] private VolunteerLoadout loadout;
```

c. Add `Awake` before `Update`:

```csharp
        private void Awake()
        {
            if (loadout == null) loadout = GetComponent<VolunteerLoadout>();
        }
```

d. In `Update`, immediately after `UpdateAim();`, insert:

```csharp
            bool equipped = loadout == null || loadout.ActiveItem == HeldItem.Extinguisher;
            if (nozzle != null) nozzle.gameObject.SetActive(equipped);
            if (!equipped)
            {
                SetSpraying(false);
                AimHint = Rimbara.UI.IndonesianText.HandEquippedHint;
                return;
            }
```

- [x] **Step 3: Gate the nozzle pose**

In `Assets/Scripts/Player/EquipmentPose.cs`:

a. Add `using Rimbara.Inventory;` at the top.

b. Add the field after `water`:

```csharp
        [SerializeField] private VolunteerLoadout loadout;
```

c. In `Awake`, add:

```csharp
                if (loadout == null) loadout = GetComponent<VolunteerLoadout>();
```

d. Replace the `holdNozzle` line with:

```csharp
            bool equipped = loadout == null || loadout.ActiveItem == HeldItem.Extinguisher;
            bool holdNozzle = equipped && actor?.SedangMenanam != true &&
                  (hasEquipment || (water != null && water.Spraying));
```

- [x] **Step 4: Add the component in the character factory**

In `Assets/Editor/CharacterFactory.cs`, after `var actor = root.AddComponent<VolunteerActor>();`, add:

```csharp
            root.AddComponent<VolunteerLoadout>();
```

- [x] **Step 5: Patch the existing prefab without regenerating it**

Create `Assets/Editor/VolunteerLoadoutInstaller.cs`:

```csharp
using Rimbara.Player;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    public static class VolunteerLoadoutInstaller
    {
        public const string PrefabPath = "Assets/Prefabs/Player/Volunteer_Ch42.prefab";

        [MenuItem("RIMBARA/Player/Install volunteer loadout")]
        public static void Install()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
                throw new System.InvalidOperationException("Missing " + PrefabPath);

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (root.GetComponent<VolunteerLoadout>() == null)
                    root.AddComponent<VolunteerLoadout>();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("RIMBARA: VolunteerLoadout installed on " + PrefabPath);
        }
    }
}
```

- [x] **Step 6: Compile and run the prefab installer**

Run:

```bash
cd /home/vyns/UnityProjects/Rimbara_Grafikom
unity command script eval --code 'UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "requested";' --internals --timeout 40 --json
sleep 15
unity command script eval --code 'Rimbara.Editor.VolunteerLoadoutInstaller.Install(); return "installed";' --internals --timeout 60 --json
```

Expected: `"installed"` and a log line.

- [ ] **Step 7: Commit**

```bash
git add Assets/Scripts/Player/VolunteerLoadout.cs Assets/Scripts/Player/EquipmentPose.cs \
  Assets/Scripts/Interaction/Fire/WaterSprayer.cs Assets/Editor/CharacterFactory.cs \
  Assets/Editor/VolunteerLoadoutInstaller.cs Assets/Prefabs/Player/Volunteer_Ch42.prefab
git commit -m "feat(player): add volunteer loadout and gate spraying by held item"
```

---

### Task 4: HUD Construction, Layout, and Theme

**Files:**
- Modify: `Assets/Scripts/UI/HudFactory.cs`
- Modify: `Assets/Scripts/UI/HudLayout.cs`
- Modify: `Assets/Scripts/UI/HudContentLayout.cs`
- Modify: `Assets/Scripts/UI/HudTheme.cs`
- Create: `Assets/Editor/VolunteerHudInstaller.cs`
- Test: `Assets/Tests/EditMode/HudLayoutTests.cs`

**Interfaces:**
- Produces scene nodes `Volunteer card`, `Mission strip`, `Quick slot 0..2`, and their children.
- Keeps `HudReferences.MissionNumber/Title/Description` pointing at the moved labels.
- Produces `HudFactory.InstallVolunteerCard(Transform card)` for the installer.

- [x] **Step 1: Write the failing layout tests**

Add to `Assets/Tests/EditMode/HudLayoutTests.cs`:

```csharp
        [Test]
        public void VolunteerCardIsTopLeft()
        {
            var go = new GameObject("Volunteer card", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            HudLayout.TopLeft(rect, new Vector2(484f, 250f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(HudLayout.Margin, -HudLayout.Margin)));
            Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(484f, 250f)));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void MissionStripSitsBelowTheWaypoint()
        {
            var go = new GameObject("Mission strip", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            HudLayout.TopCenter(rect, new Vector2(600f, 92f), new Vector2(0f, -160f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(0f, -160f)));
            Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(600f, 92f)));
            Object.DestroyImmediate(go);
        }
```

- [x] **Step 2: Run the tests to verify they pass (layout math is generic)**

Run: `unity command test run --mode EditMode --timeout 600 --json`
Expected: PASS, 148/148. (This task's real gate is the scene verification in Task 7.)

- [x] **Step 3: Replace the mission card in `HudFactory.Create`**

In `Assets/Editor/HudFactory.cs`, add `using Rimbara.Inventory;` at the top.

Replace the mission card block (the `Image mission = Panel(...)` through the three `Label(...)` calls) with:

```csharp
            Image volunteer = Panel(hud, "Volunteer card", new Vector2(-541f, 331f), new Vector2(484f, 250f), Ink);
            BuildVolunteerCard(volunteer.transform);

            Image missionStrip = Panel(hud, "Mission strip", Vector2.zero, new Vector2(600f, 92f), Ink);
            references.MissionNumber = Label(missionStrip.transform, "Mission number", new Vector2(18f, -10f), new Vector2(564f, 18f), "MISI LAPANGAN    01 / 05", 12f, Muted);
            references.MissionNumber.characterSpacing = 1.8f;
            references.MissionTitle = Label(missionStrip.transform, "Mission title", new Vector2(18f, -30f), new Vector2(564f, 28f), "KEDATANGAN", 20f, Green, FontStyles.Bold);
            references.MissionDescription = Label(missionStrip.transform, "Mission description", new Vector2(18f, -60f), new Vector2(564f, 26f), "Datangi posko darurat. Tekan E untuk berbicara dengan koordinator.", 13f, Light);
```

- [x] **Step 4: Add the volunteer card builder and helpers**

Add these members to `HudFactory`:

```csharp
        internal static void InstallVolunteerCard(Transform card)
        {
            UiKit loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<UiKit>(FantasticThemeBuilder.AssetPath);
            if (loaded == null)
                throw new System.InvalidOperationException("Missing " + FantasticThemeBuilder.AssetPath);
            kit = loaded;
            font = loaded.HeadingFont;
            rounded = loaded.Window;
            BuildVolunteerCard(card);
        }

        private static void BuildVolunteerCard(Transform card)
        {
            if (card.Find("Volunteer portrait frame") == null)
            {
                Image frame = ChildPanel(card, "Volunteer portrait frame", new Vector2(24f, -24f), new Vector2(132f, 160f), new Color(0.08f, 0.05f, 0.03f, 0.96f));
                Image portrait = ChildPanel(frame.transform, "Volunteer portrait", new Vector2(8f, -8f), new Vector2(116f, 144f), Color.white);
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
            }

            if (card.Find("Volunteer name") == null)
                Label(card, "Volunteer name", new Vector2(172f, -28f), new Vector2(288f, 34f), "RELAWAN ARUNIKA", 22f, Green, FontStyles.Bold);
            if (card.Find("Volunteer role") == null)
                Label(card, "Volunteer role", new Vector2(172f, -64f), new Vector2(288f, 22f), "PEMULIH HUTAN", 11f, Amber, FontStyles.Bold);
            if (card.Find("Volunteer divider") == null)
                ChildPanel(card, "Volunteer divider", new Vector2(172f, -96f), new Vector2(288f, 2f), new Color(0.86f, 0.68f, 0.28f, 0.92f));
            if (card.Find("Quick slots label") == null)
                Label(card, "Quick slots label", new Vector2(172f, -110f), new Vector2(288f, 18f), "PERLENGKAPAN", 10f, Muted, FontStyles.Bold);

            for (int i = 0; i < QuickSlotBar.Catalog.Count; i++)
            {
                if (card.Find("Quick slot " + i) != null) continue;
                Image slot = ChildPanel(card, "Quick slot " + i, new Vector2(172f + i * 86f, -140f), new Vector2(78f, 78f), new Color(0.16f, 0.25f, 0.19f, 0.9f));
                Image icon = ChildPanel(slot.transform, "Quick slot " + i + " icon", Vector2.zero, new Vector2(44f, 44f), Color.white);
                icon.preserveAspect = true;
                CenterInParent(icon.rectTransform);

                Image selected = ChildPanel(slot.transform, "Quick slot " + i + " selected", Vector2.zero, new Vector2(78f, 78f), Color.white);
                Stretch(selected.rectTransform);
                selected.gameObject.SetActive(false);

                Label(slot.transform, "Quick slot " + i + " key", new Vector2(8f, -6f), new Vector2(24f, 20f), (i + 1).ToString(), 12f, Amber, FontStyles.Bold);
                TMP_Text locked = Label(slot.transform, "Quick slot " + i + " lock", Vector2.zero, new Vector2(78f, 18f), "TERKUNCI", 9f, Muted, FontStyles.Bold);
                locked.alignment = TextAlignmentOptions.Center;
                CenterInParent(locked.rectTransform);
            }
        }

        private static void CenterInParent(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
```

- [x] **Step 5: Update `HudLayout`**

In `Assets/Scripts/UI/HudLayout.cs`, replace the `Mission card` entry with:

```csharp
            { "Volunteer card", r => TopLeft(r, new Vector2(484f, 250f)) },
            { "Mission strip", r => TopCenter(r, new Vector2(600f, 92f), new Vector2(0f, -160f)) },
```

- [x] **Step 6: Update `HudContentLayout`**

In `Assets/Scripts/UI/HudContentLayout.cs`, replace the `Mission card` block (lines starting with `// Mission card`) with:

```csharp
            // Volunteer card (484x250): portrait, identity, then the quick-slot row.
            Box(canvas, "Volunteer card", "Volunteer portrait frame", 132f, 160f, 24f, -24f);
            Box(canvas, "Volunteer portrait frame", "Volunteer portrait", 116f, 144f, 8f, -8f);
            TextAt(canvas, "Volunteer card", "Volunteer name", 34f, 22f, TextAlignmentOptions.Left, 172f, 24f, -28f);
            TextAt(canvas, "Volunteer card", "Volunteer role", 22f, 11f, TextAlignmentOptions.Left, 172f, 24f, -64f);
            Box(canvas, "Volunteer card", "Volunteer divider", 288f, 2f, 172f, -96f);
            TextAt(canvas, "Volunteer card", "Quick slots label", 18f, 10f, TextAlignmentOptions.Left, 172f, 24f, -110f);
            for (int i = 0; i < Rimbara.Inventory.QuickSlotBar.Catalog.Count; i++)
            {
                string slot = "Quick slot " + i;
                Box(canvas, "Volunteer card", slot, 78f, 78f, 172f + i * 86f, -140f);
                Box(canvas, slot, slot + " selected", 78f, 78f, 0f, 0f);
                Box(canvas, slot, slot + " icon", 44f, 44f, 17f, 14f);
                TextAt(canvas, slot, slot + " key", 20f, 11f, TextAlignmentOptions.Left, 8f, 54f, -6f);
                Box(canvas, slot, slot + " lock", 78f, 18f, 0f, 30f);
            }

            // Mission strip (600x92) under the waypoint card.
            Text(canvas, "Mission strip", "Mission number", 18f, 12f, TextAlignmentOptions.Left, 16f, -8f);
            Text(canvas, "Mission strip", "Mission title", 28f, 19f, TextAlignmentOptions.Left, 16f, -28f);
            Text(canvas, "Mission strip", "Mission description", 32f, 13f, TextAlignmentOptions.TopLeft, 16f, -58f);
```

Add the `Box` helper near `Icon`:

```csharp
        private static void Box(Canvas canvas, string panelName, string childName, float width, float height, float left, float top)
        {
            RectTransform panel = Find(canvas.transform, panelName);
            if (panel == null) return;
            RectTransform child = Find(panel, childName);
            if (child == null) return;
            child.anchorMin = new Vector2(0f, 1f);
            child.anchorMax = new Vector2(0f, 1f);
            child.pivot = new Vector2(0f, 1f);
            child.sizeDelta = new Vector2(width, height);
            child.anchoredPosition = new Vector2(left, top);
        }
```

- [x] **Step 7: Update `HudTheme` surfaces and text sets**

In `Assets/Scripts/UI/HudTheme.cs`:

a. Add the new kit roles in `Assets/Scripts/UI/UiKit.cs` so this task compiles before the art lands:

```csharp
        [Header("Portraits")]
        public Sprite VolunteerPortrait;
```

and under `[Header("Icons")]`:

```csharp
        public Sprite IconHand;
        public Sprite IconWater;
```

b. Add `using Rimbara.Inventory;` at the top of `HudTheme.cs`.

c. Replace `{ "Mission card", HudSurface.Window },` with:

```csharp
            { "Volunteer card", HudSurface.Window },
            { "Mission strip", HudSurface.Inset },
```

d. Add to `GoldText`: `"Volunteer role", "Quick slot 0 key", "Quick slot 1 key", "Quick slot 2 key"`.

e. Add to `SuccessText`: `"Volunteer name"`.

f. Add to `MutedText`: `"Quick slots label", "Quick slot 0 lock", "Quick slot 1 lock", "Quick slot 2 lock"`.

g. Add to `CenteredText`: `"Quick slot 0 lock", "Quick slot 1 lock", "Quick slot 2 lock"`.

- [x] **Step 8: Replace the mission chrome with volunteer chrome**

In `EnsureCornerChrome`, replace the `Transform mission = FindNode(canvas.transform, "Mission card"); ...` block with:

```csharp
            Transform volunteer = FindNode(canvas.transform, "Volunteer card");
            if (volunteer != null)
            {
                EnsureImageChild(volunteer, "Volunteer portrait frame",
                    kit.CardInset != null ? kit.CardInset : kit.Inset,
                    UnityEngine.UI.Image.Type.Sliced, Color.white, 0);
                Transform portrait = EnsureImageChild(volunteer, "Volunteer portrait", kit.VolunteerPortrait,
                    UnityEngine.UI.Image.Type.Simple, Color.white, 1, true);
                if (portrait != null && portrait.GetComponent<UnityEngine.UI.Image>() is UnityEngine.UI.Image portraitImage)
                    portraitImage.preserveAspect = true;
                EnsureImageChild(volunteer, "Volunteer divider",
                    kit.Divider != null ? kit.Divider : kit.Ribbon,
                    UnityEngine.UI.Image.Type.Simple, new Color(0.86f, 0.68f, 0.28f, 0.92f), 0);

                for (int i = 0; i < QuickSlotBar.Catalog.Count; i++)
                {
                    Transform slot = EnsureRectImage(volunteer, "Quick slot " + i, kit.SlotEmpty, Color.white, 2 + i);
                    if (slot.GetComponent<UnityEngine.UI.Image>() is UnityEngine.UI.Image slotImage)
                    {
                        slotImage.type = UnityEngine.UI.Image.Type.Sliced;
                        slotImage.raycastTarget = false;
                    }

                    Sprite icon = i == 0 ? kit.IconHand : i == 1 ? kit.IconWater : kit.IconSeedling;
                    Transform iconT = EnsureImageChild(slot, "Quick slot " + i + " icon", icon,
                        UnityEngine.UI.Image.Type.Simple, Color.white, 0, true);
                    if (iconT != null && iconT.GetComponent<UnityEngine.UI.Image>() is UnityEngine.UI.Image iconImage)
                        iconImage.preserveAspect = true;

                    Transform selected = EnsureImageChild(slot, "Quick slot " + i + " selected", kit.SlotSelected,
                        UnityEngine.UI.Image.Type.Sliced, Color.white, 1);
                    selected.gameObject.SetActive(false);

                    EnsureTextChild(slot, "Quick slot " + i + " key", (i + 1).ToString(), kit, 11f, 0f, kit.Cream, FontStyles.Bold);
                    EnsureTextChild(slot, "Quick slot " + i + " lock", "TERKUNCI", kit, 8f, 0f, kit.Muted, FontStyles.Bold);
                }
            }
```

- [x] **Step 9: Add the scene installer**

Create `Assets/Editor/VolunteerHudInstaller.cs`:

```csharp
using System.Linq;
using Rimbara.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.Editor
{
    public static class VolunteerHudInstaller
    {
        [MenuItem("RIMBARA/UI/Install volunteer loadout HUD")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Stop Play mode before installing the volunteer HUD.");

            Canvas canvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name == "UI - RIMBARA");
            if (canvas == null) throw new System.InvalidOperationException("UI - RIMBARA canvas not found.");
            Transform gameplay = canvas.transform.Find("Gameplay HUD");
            if (gameplay == null) throw new System.InvalidOperationException("Gameplay HUD not found.");

            Transform oldMission = gameplay.Find("Mission card");
            Transform missionStrip = gameplay.Find("Mission strip");
            if (missionStrip == null)
            {
                var stripGo = new GameObject("Mission strip", typeof(RectTransform), typeof(Image));
                stripGo.layer = 5;
                stripGo.transform.SetParent(gameplay, false);
                missionStrip = stripGo.transform;
            }

            if (oldMission != null)
            {
                foreach (string child in new[] { "Mission number", "Mission title", "Mission description" })
                {
                    Transform label = oldMission.Find(child);
                    if (label != null) label.SetParent(missionStrip, false);
                }
                Object.DestroyImmediate(oldMission.gameObject);
            }

            Transform volunteer = gameplay.Find("Volunteer card");
            if (volunteer == null)
            {
                var cardGo = new GameObject("Volunteer card", typeof(RectTransform), typeof(Image));
                cardGo.layer = 5;
                cardGo.transform.SetParent(gameplay, false);
                volunteer = cardGo.transform;
            }
            if (volunteer.GetComponent<Image>() == null) volunteer.gameObject.AddComponent<Image>();

            HudFactory.InstallVolunteerCard(volunteer);

            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            EditorSceneManager.SaveScene(canvas.gameObject.scene);
            HudThemeApplier.ApplyToOpenScene();
            Debug.Log("RIMBARA: Volunteer loadout HUD installed.");
        }
    }
}
```

- [x] **Step 10: Compile**

Run the compile check from Task 2, Step 2.
Expected: `compiling=False failed=False`.

- [ ] **Step 11: Commit**

```bash
git add Assets/Scripts/UI/HudFactory.cs Assets/Scripts/UI/HudLayout.cs \
  Assets/Scripts/UI/HudContentLayout.cs Assets/Scripts/UI/HudTheme.cs \
  Assets/Scripts/UI/UiKit.cs \
  Assets/Editor/VolunteerHudInstaller.cs Assets/Tests/EditMode/HudLayoutTests.cs
git commit -m "feat(ui): replace mission card with volunteer card and mission strip"
```

---

### Task 5: Portrait and Icons

**Files:**
- Create: `Assets/Art/UI/VolunteerPortrait.png` (+ `.meta`)
- Create: `Assets/Art/UI/Icons/Icon_Hand.png` (+ `.meta`)
- Create: `Assets/Art/UI/Icons/Icon_Water.png` (+ `.meta`)
- Modify: `Assets/Scripts/UI/UiKit.cs`
- Modify: `Assets/Editor/FantasticThemeBuilder.cs`
- Modify: `Assets/Editor/CoordinatorPortraitBuilder.cs`
- Create: `Assets/Editor/VolunteerPortraitBuilder.cs`
- Modify: `THIRD_PARTY_NOTICES.md`

**Interfaces:**
- Consumes `UiKit.VolunteerPortrait`, `UiKit.IconHand`, `UiKit.IconWater` (fields added in Task 4).
- Produces `FantasticThemeBuilder` assignments for those fields.
- Produces `VolunteerPortraitBuilder.Install()`.

- [x] **Step 1: Confirm the kit fields exist**

Task 4 Step 7a added `UiKit.VolunteerPortrait`, `UiKit.IconHand`, and `UiKit.IconWater` so the HUD code could compile. Verify:

```bash
grep -n "VolunteerPortrait\|IconHand\|IconWater" Assets/Scripts/UI/UiKit.cs
```

Expected: three field declarations. If they are missing, add them under `[Header("Portraits")]` and `[Header("Icons")]`.

- [x] **Step 2: Load the new roles in the theme builder**

In `Assets/Editor/FantasticThemeBuilder.cs`, after the `kit.IconTree = LoadIcon("Icon_Tree");` line, add:

```csharp
            kit.IconHand = LoadIcon("Icon_Hand");
            kit.IconWater = LoadIcon("Icon_Water");
            kit.VolunteerPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/VolunteerPortrait.png");
```

- [x] **Step 3: Download the two icons**

Run:

```bash
cd /home/vyns/UnityProjects/Rimbara_Grafikom
mkdir -p Assets/Art/UI/Icons
curl -L "https://api.iconify.design/game-icons/hand.png?color=white&width=256" -o Assets/Art/UI/Icons/Icon_Hand.png
curl -L "https://api.iconify.design/game-icons/water-drop.png?color=white&width=256" -o Assets/Art/UI/Icons/Icon_Water.png
file Assets/Art/UI/Icons/Icon_Hand.png Assets/Art/UI/Icons/Icon_Water.png
unity command script eval --code 'UnityEditor.AssetDatabase.ImportAsset("Assets/Art/UI/Icons/Icon_Hand.png", UnityEditor.ImportAssetOptions.ForceUpdate); UnityEditor.AssetDatabase.ImportAsset("Assets/Art/UI/Icons/Icon_Water.png", UnityEditor.ImportAssetOptions.ForceUpdate); return "imported";' --internals --timeout 60 --json
```

Expected: both are PNG images, 256×256. If the icon names are unavailable, use `open-hand` for Hand and `water` for Water; confirm the author page on game-icons.net before committing.

- [x] **Step 4: Add the portrait builder**

In `Assets/Editor/CoordinatorPortraitBuilder.cs`, change:

```csharp
        private static void CaptureStudioPortrait(Transform coordinatorRoot, string outputPath)
```

to:

```csharp
        internal static void CaptureStudioPortrait(Transform coordinatorRoot, string outputPath, int width = 512, int height = 512)
```

Inside the method, replace the hard-coded `const int size = 512;` and its four uses with the `width`/`height` parameters:

```csharp
            cam.aspect = (float)width / height;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
```

Create `Assets/Editor/VolunteerPortraitBuilder.cs`:

```csharp
using System.IO;
using Rimbara.Player;
using Rimbara.UI;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    public static class VolunteerPortraitBuilder
    {
        public const string PortraitPath = "Assets/Art/UI/VolunteerPortrait.png";

        [MenuItem("RIMBARA/UI/Install volunteer portrait")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Stop Play mode before capturing the portrait.");

            VolunteerRig rig = Object.FindFirstObjectByType<VolunteerRig>(FindObjectsInactive.Include);
            if (rig == null)
                throw new System.InvalidOperationException("Open FromAshes with the volunteer in the scene.");

            Directory.CreateDirectory(Path.GetDirectoryName(PortraitPath) ?? "Assets/Art/UI");
            CoordinatorPortraitBuilder.CaptureStudioPortrait(rig.transform, PortraitPath, 384, 512);
            AssetDatabase.ImportAsset(PortraitPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(PortraitPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            UiKit kit = AssetDatabase.LoadAssetAtPath<UiKit>(FantasticThemeBuilder.AssetPath);
            if (kit != null)
            {
                kit.VolunteerPortrait = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitPath);
                EditorUtility.SetDirty(kit);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("RIMBARA: Volunteer portrait installed at " + PortraitPath);
        }
    }
}
```

- [x] **Step 5: Add attribution**

Append to `THIRD_PARTY_NOTICES.md`:

```markdown
## game-icons.net icons (CC BY 3.0)

The following UI icons are from game-icons.net, licensed CC BY 3.0:

| File | Icon | Author | Source |
| :--- | :--- | :--- | :--- |
| `Assets/Art/UI/Icons/Icon_Hand.png` | hand | Lorc | https://game-icons.net/1x1/lorc/hand.html |
| `Assets/Art/UI/Icons/Icon_Water.png` | water-drop | Lorc | https://game-icons.net/1x1/lorc/water-drop.html |
```

- [x] **Step 6: Build the kit and capture the portrait**

Run:

```bash
cd /home/vyns/UnityProjects/Rimbara_Grafikom
unity command script eval --code 'Rimbara.Editor.FantasticThemeBuilder.Build(); return "kit";' --internals --timeout 180 --json
unity command script eval --code 'Rimbara.Editor.VolunteerPortraitBuilder.Install(); return "portrait";' --internals --timeout 180 --json
```

Expected: `"kit"` and `"portrait"`, plus a 512×512 `VolunteerPortrait.png`.

- [x] **Step 7: Commit**

```bash
git add Assets/Editor/FantasticThemeBuilder.cs \
  Assets/Editor/CoordinatorPortraitBuilder.cs Assets/Editor/VolunteerPortraitBuilder.cs \
  Assets/Art/UI/VolunteerPortrait.png Assets/Art/UI/Icons/Icon_Hand.png \
  Assets/Art/UI/Icons/Icon_Water.png THIRD_PARTY_NOTICES.md
git commit -m "feat(ui): add volunteer portrait and hand/water slot icons"
```

---

### Task 6: Runtime Slot HUD and Localization

**Files:**
- Create: `Assets/Scripts/UI/QuickSlotHud.cs`
- Modify: `Assets/Scripts/UI/IndonesianText.cs`

**Interfaces:**
- `QuickSlotHud` finds `VolunteerLoadout` at runtime and reads `Bar`.
- `IndonesianText.Labels` gains `Volunteer name`, `Volunteer role`, `Quick slots label`.
- `IndonesianText.HandEquippedHint` is a public constant.

- [x] **Step 1: Add the runtime HUD**

Create `Assets/Scripts/UI/QuickSlotHud.cs`:

```csharp
using Rimbara.Inventory;
using Rimbara.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    public sealed class QuickSlotHud : MonoBehaviour
    {
        private VolunteerLoadout loadout;
        private Image[] icons;
        private GameObject[] selected;
        private TMP_Text[] lockLabels;

        private void OnEnable()
        {
            loadout = FindFirstObjectByType<VolunteerLoadout>(FindObjectsInactive.Include);
            Cache();
            if (loadout != null)
            {
                loadout.Changed += Refresh;
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (loadout != null) loadout.Changed -= Refresh;
        }

        private void Cache()
        {
            int count = QuickSlotBar.Catalog.Count;
            icons = new Image[count];
            selected = new GameObject[count];
            lockLabels = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                Transform slot = transform.Find("Quick slot " + i);
                if (slot == null) continue;
                icons[i] = slot.Find("Quick slot " + i + " icon")?.GetComponent<Image>();
                selected[i] = slot.Find("Quick slot " + i + " selected")?.gameObject;
                lockLabels[i] = slot.Find("Quick slot " + i + " lock")?.GetComponent<TMP_Text>();
            }
        }

        private void Refresh()
        {
            if (loadout == null) return;
            QuickSlotBar bar = loadout.Bar;
            for (int i = 0; i < bar.Count; i++)
            {
                bool unlocked = bar.IsUnlocked(i);
                bool active = i == bar.ActiveIndex;
                if (selected[i] != null) selected[i].SetActive(active);
                if (icons[i] != null)
                {
                    Color color = icons[i].color;
                    color.a = unlocked ? 1f : 0.28f;
                    icons[i].color = color;
                }
                if (lockLabels[i] != null) lockLabels[i].gameObject.SetActive(!unlocked);
            }
        }
    }
}
```

- [x] **Step 2: Wire the component into the factory and installer**

In `Assets/Editor/HudFactory.cs`, after `BuildVolunteerCard(volunteer.transform);`, add:

```csharp
            volunteer.gameObject.AddComponent<QuickSlotHud>();
```

In `Assets/Editor/VolunteerHudInstaller.cs`, after `HudFactory.InstallVolunteerCard(volunteer);`, add:

```csharp
            if (volunteer.GetComponent<QuickSlotHud>() == null) volunteer.gameObject.AddComponent<QuickSlotHud>();
```

- [x] **Step 3: Add the labels and hint**

In `Assets/Scripts/UI/IndonesianText.cs`, add near the other constants:

```csharp
        public const string HandEquippedHint = "Pilih alat pemadam dengan tombol 2";
```

Add inside `Labels`:

```csharp
            { "Volunteer name", "RELAWAN ARUNIKA" },
            { "Volunteer role", "PEMULIH HUTAN" },
            { "Quick slots label", "PERLENGKAPAN" },
            { "Quick slot 0 label", "TANGAN" },
            { "Quick slot 1 label", "PEMADAM AIR" },
            { "Quick slot 2 label", "BIBIT" },
```

- [x] **Step 4: Compile and run tests**

Run the compile check from Task 2, Step 2, then:

```bash
unity command test run --mode EditMode --timeout 600 --json
```

Expected: `compiling=False failed=False`, tests PASS.

- [x] **Step 5: Commit**

```bash
git add Assets/Scripts/UI/QuickSlotHud.cs Assets/Scripts/UI/IndonesianText.cs \
  Assets/Editor/HudFactory.cs Assets/Editor/VolunteerHudInstaller.cs
git commit -m "feat(ui): render quick-slot state and Indonesian loadout labels"
```

---

### Task 7: Install into the Scene and Verify

**Files:**
- Modify: `Assets/Scenes/FromAshes.unity` (via installer, not hand-edited)

- [ ] **Step 1: Stop Play Mode and compile**

Run:

```bash
cd /home/vyns/UnityProjects/Rimbara_Grafikom
unity command script eval --code 'UnityEditor.EditorApplication.isPlaying=false; return "stopping";' --internals --timeout 40 --json
sleep 9
unity command script eval --code 'UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "requested";' --internals --timeout 40 --json
sleep 15
unity command script eval --code 'return "playing="+UnityEditor.EditorApplication.isPlaying+" compiling="+UnityEditor.EditorApplication.isCompiling+" failed="+UnityEditor.EditorUtility.scriptCompilationFailed;' --internals --timeout 40 --json
```

Expected: `playing=False compiling=False failed=False`.

- [ ] **Step 2: Run the installers in order**

```bash
unity command script eval --code 'Rimbara.Editor.FantasticThemeBuilder.Build(); return "kit";' --internals --timeout 180 --json
unity command script eval --code 'Rimbara.Editor.VolunteerLoadoutInstaller.Install(); return "prefab";' --internals --timeout 60 --json
unity command script eval --code 'Rimbara.Editor.VolunteerPortraitBuilder.Install(); return "portrait";' --internals --timeout 180 --json
unity command script eval --code 'Rimbara.Editor.VolunteerHudInstaller.Install(); return "hud";' --internals --timeout 180 --json
```

Expected: `"kit"`, `"prefab"`, `"portrait"`, `"hud"`.

- [ ] **Step 3: Verify the scene nodes and serialized links**

```bash
unity command script eval --code 'var arr=UnityEngine.Object.FindObjectsByType<UnityEngine.RectTransform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None); UnityEngine.RectTransform v=null,m=null; bool missionCard=false; foreach(var r in arr){ if(r.name=="Volunteer card")v=r; if(r.name=="Mission strip")m=r; if(r.name=="Mission card")missionCard=true; } var hud=UnityEngine.Object.FindFirstObjectByType<Rimbara.UI.RimbaraHud>(UnityEngine.FindObjectsInactive.Include); var so=new UnityEditor.SerializedObject(hud); var view=so.FindProperty("view"); var mt=view.FindPropertyRelative("MissionTitle"); return "volunteer="+(v!=null)+" strip="+(m!=null)+" missionTitleLinked="+(mt.objectReferenceValue!=null)+" missionCardExists="+missionCard;' --internals --timeout 60 --json
```

Expected: `volunteer=True strip=True missionTitleLinked=True missionCardExists=False`.

- [ ] **Step 4: Verify the quick-slot state in Play Mode**

```bash
unity command script eval --code 'UnityEditor.EditorApplication.isPlaying=true; return "starting";' --internals --timeout 40 --json
sleep 11
unity command script eval --code 'Rimbara.Mission.GameSaveSystem.Clear(); var f=UnityEngine.Object.FindFirstObjectByType<Rimbara.Mission.GameFlow>(UnityEngine.FindObjectsInactive.Include); f.Begin(); f.EndOpeningCinematic(); var load=UnityEngine.Object.FindFirstObjectByType<Rimbara.Player.VolunteerLoadout>(UnityEngine.FindObjectsInactive.Include); return "mode="+f.Mode+" active="+load.ActiveItem+" extinguisherUnlocked="+load.Bar.IsUnlocked(Rimbara.Inventory.HeldItem.Extinguisher);' --internals --timeout 40 --json
```

Expected: `active=Hand extinguisherUnlocked=False` before equipment pickup.

Capture the locked state:

```bash
unity command script eval --code 'UnityEngine.ScreenCapture.CaptureScreenshot("/home/vyns/.cache/tmp/opencode/loadout_locked.png", 1); return "queued";' --internals --timeout 40 --json
sleep 2
```

Then collect equipment through the real interaction (or use the smoke driver) and re-check:

```bash
unity command script eval --code 'var f=UnityEngine.Object.FindFirstObjectByType<Rimbara.Mission.GameFlow>(UnityEngine.FindObjectsInactive.Include); var load=UnityEngine.Object.FindFirstObjectByType<Rimbara.Player.VolunteerLoadout>(UnityEngine.FindObjectsInactive.Include); var ch=UnityEngine.Object.FindFirstObjectByType<Rimbara.Mission.MissionSystem>(UnityEngine.FindObjectsInactive.Include).DisasterChapter; ch.Progress.AcceptBriefing(true); ch.Progress.CollectEquipment(true); load.SyncEquipment(); return "active="+load.ActiveItem+" extinguisherUnlocked="+load.Bar.IsUnlocked(Rimbara.Inventory.HeldItem.Extinguisher);' --internals --timeout 40 --json
```

Expected: `active=Extinguisher extinguisherUnlocked=True`.

- [ ] **Step 5: Capture screenshots**

```bash
rm -f /home/vyns/.cache/tmp/opencode/loadout_locked.png /home/vyns/.cache/tmp/opencode/loadout_ready.png
unity command script eval --code 'UnityEngine.ScreenCapture.CaptureScreenshot("/home/vyns/.cache/tmp/opencode/loadout_ready.png", 1); return "queued";' --internals --timeout 40 --json
sleep 2
```

Exit Play Mode, re-enter, capture the locked state before pickup as `loadout_locked.png`. Review both images: portrait visible, slots aligned, active frame on the right slot, lock label gone for the unlocked slot, mission strip readable and not overlapping the waypoint.

- [ ] **Step 6: Run the full EditMode suite**

```bash
unity command script eval --code 'UnityEditor.EditorApplication.isPlaying=false; return "stopping";' --internals --timeout 40 --json
sleep 9
unity command test run --mode EditMode --timeout 600 --json > /home/vyns/.cache/tmp/opencode/editmode_loadout.json 2>&1
python3 - <<'PY'
import json
p=f=s=0; fails=[]
for ln in open('/home/vyns/.cache/tmp/opencode/editmode_loadout.json'):
    ln=ln.strip()
    if not ln.startswith('{'): continue
    try: o=json.loads(ln)
    except: continue
    st=o.get('status')
    if st=='Passed': p+=1
    elif st=='Failed': f+=1; fails.append((o.get('fullName'),o.get('message')))
    elif st in ('Skipped','Ignored'): s+=1
print('passed',p,'failed',f,'skipped',s)
for n,m in fails[:10]: print('FAIL',n,'|',(m or '')[:240])
PY
```

Expected: `passed 148 failed 0`.

- [ ] **Step 7: Commit**

```bash
git add Assets/Editor/ProjectVerification.cs Assets/Scenes/FromAshes.unity
git commit -m "feat(ui): install volunteer loadout HUD into FromAshes"
```

---

### Task 8: Documentation and QA Record

**Files:**
- Modify: `Docs/Verification.md`

- [ ] **Step 1: Add the QA matrix**

Append to `Docs/Verification.md`:

```markdown
## Volunteer loadout HUD (2026-11-28)

| Case | Expected | Evidence |
| :--- | :--- | :--- |
| Default state | Hand active, Extinguisher locked, slot 3 locked | `loadout_locked.png` |
| Equipment pickup | Extinguisher unlocks and auto-selects | Play-mode check: `active=Extinguisher extinguisherUnlocked=True` |
| Key 1 / key 2 | Switches active slot and selected frame | Play-mode check |
| Mouse wheel | Cycles only unlocked slots | Play-mode check |
| Hand + left click | No spray, hint `Pilih alat pemadam dengan tombol 2` | Play-mode check |
| Extinguisher + left click | Spray works as before | Play-mode check |
| Save/load | Unlock restored, selection resets to Hand | Play-mode check |
| Pause/menu | Gameplay HUD and volunteer card hidden | `pause_final.png` |
| EditMode | 148/148 pass | `editmode_loadout.json` |
```

- [ ] **Step 2: Commit**

```bash
git add Docs/Verification.md
git commit -m "docs(ui): record volunteer loadout HUD verification"
```

---

## Self-Review Notes

- Spec coverage: decisions a–f map to Tasks 1–6; QA maps to Task 7–8.
- The mission labels are moved, not recreated, so `HudReferences` and `DisasterHud` keep working.
- `QuickSlotBar.Catalog` is the single source of truth for slot count in `HudFactory`, `HudContentLayout`, `HudTheme`, and `QuickSlotHud`.
- The third slot is present but locked and has no gameplay wiring, matching the "extensible" decision without expanding scope.
- No save-format change; no `FromAshes` regeneration.
