# AGENTS.md — Rimbara_Grafikom

Unity 6.3 restoration game (URP). Player-facing text is **Bahasa Indonesia**.
Current scene: `Assets/Scenes/FromAshes.unity` (five-mission storyline).
`Main.unity` is the legacy MVP scene and is what the old build path targets.

## Unity and tooling

- Project version: **6000.3.27f2** (`ProjectSettings/ProjectVersion.txt`). README,
  `Docs/`, and `Tools/*.ps1` still say 6000.3.6f1; trust ProjectVersion.
- The Editor may already be open. `unity status` shows the pipeline port;
  `unity command ...` drives that running instance.
- `unity` CLI is v1.1.0 at `~/.local/bin/unity`. There is no `pwsh` here, so the
  `Tools/*.ps1` wrappers (Windows CIM/SendKeys) cannot run; use the CLI instead.
- On this machine only `LinuxStandaloneSupport` is installed.
  `BuildTarget.StandaloneWindows64` will fail until the `windows-mono` module is
  installed; do not promise a Windows build here.

## Commands

```sh
unity status
unity recompile                                   # compile the open Editor
unity test --mode EditMode                        # spawns a batch Editor
unity command test run --mode editor              # run in the open Editor
unity command test run --filter <TestName> --filter-type TestName
unity command editor invoke_menu --path "RIMBARA/Verify authored project"
unity command scene open --path Assets/Scenes/FromAshes.unity
unity command editor.playmode start
```

Build/verify menu entrypoints (defined in `Assets/Editor`):

- `RIMBARA/Verify authored project` → `ProjectBuilder.VerifyProject`.
- `RIMBARA/Build Windows x64` → builds **Main** to `Builds/Windows/RIMBARA.exe`.
- `RIMBARA/Storyline/Build Disaster Windows x64` → builds **FromAshes** to
  `Builds/Storyline-Windows/RIMBARA-FromAshes.exe`.
- `RIMBARA/Regenerate authored Main scene` → destructive generator (see below).

On Windows with PowerShell, the equivalent wrappers are
`Tools/Invoke-EditorCommand.ps1 -Command verify|build`,
`Tools/Invoke-UnityCommand.ps1`, `Tools/Invoke-Storyline.ps1`, and
`Tools/Test-EditMode.ps1`.

## Scene and generator traps

- `ProjectBuilder.ScenePath` is hardcoded to `Main.unity`;
  `StorylineBuilder.ScenePath` is `FromAshes.unity`. Building the legacy menu
  will not build the current game.
- `SetupScene` / `RIMBARA/Regenerate authored Main scene` replaces Main and the
  generated volunteer/interaction prefabs. `StorylineBuilder.CreateChapter`
  refuses to overwrite FromAshes. Patch the open scene in place; regenerate only
  when explicitly asked.
- Stop Play Mode before compiling, installing scene nodes, or applying the HUD
  theme.
- `EditorBuildSettings` lists only Main; the storyline build sets FromAshes
  explicitly.
- `Assets/Scenes/Arunika.unity` is binary-serialized (`m_SerializationMode: 2`);
  the other scenes are text YAML.
- `Assets/UI/FantasticUiKit.asset` is generated and gitignored. After a fresh
  clone, run `RIMBARA/UI/Build Fantastic theme` before relying on the UI kit.
- The bottom-right radar is display-only: the HUD prefab owns a `Radar minimap
  camera` (orthographic, height 80, 256² `RadarMinimap.renderTexture`) and a
  `Radar live image` RawImage inside `Map coordinates`; `Minimap` follows the
  player like the Brackeys tutorial. It disables global fog only for its own
  camera pass — scene fog ends at 50 m and would otherwise blank the RT. The
  [M] tactical map reuses that same RenderTexture at a larger size; no 2D markers
  remain and the baked `ArunikaTopDownMap` is retired. `PembangunTemaHud.EnsureRadarCamera`
  re-authors the camera and RawImages when the HUD is rebuilt.

## Code layout

- `Assets/Scripts` → `Rimbara` asmdef: `Mission` (deterministic progress/mission
  models plus Unity adapters), `Interaction`, `Player`, `UI`, `Inventory`,
  `Audio`, `World`, `Diagnostics`.
- `Assets/Editor` → `Rimbara.Editor` (editor-only): map/scene builders,
  HUD/theme installers, `ProjectBuilder`, `StorylineBuilder`,
  `ProjectVerification`.
- `Assets/Tests/EditMode` → `Rimbara.Tests` (NUnit, EditMode only). Keep it green.
- Vendor `Assets/Starter Assets` is preserved byte-for-byte (`-text !eol` in
  `.gitattributes`); do not reformat it.
- `Assets/ThirdParty/FantasticUI` is Asset Store content and is gitignored; do
  not commit it.
- Layers: 8 World, 9 Volunteer, 10 Interaction, 11 Fire, 12 MissionZone.
  Raycast masks and triggers depend on these.

## Local scratch and diagnostics

- `AgentScripts/*.cs` is scratch outside `Assets` (not compiled into the game).
  Run one with `unity command script run --file AgentScripts/Foo.cs --entry Foo.Bar`.
- `Artifacts/`, `Backups/`, `Screenshots/`, `ProfilerCaptures/`, `Library/`,
  `Temp/`, and `Logs/` are local/generated. Do not hand-write
  `Artifacts/editor-command.v2.json`; use `unity command` or the PS wrapper.
- `com.unity.ai.assistant` logs repeated `NoSubscription` stack traces; harmless
  noise unless working on Unity AI features.
- Active feature plans/specs live in `Docs/superpowers/plans/` and
  `Docs/superpowers/specs/` (current: volunteer loadout / top-left HUD).

## Version control and working tree

- **UVCS is the team's primary VCS; GitHub is a manual mirror**
  (`Docs/Unity-Version-Control.md`). `git push` does not sync UVCS and vice
  versa; do not mirror or push unless asked.
- The working tree has uncommitted feature work plus untracked art/docs. Never
  `git checkout -- .`, `git clean`, or revert assets without asking.
- Binary assets (png/fbx/wav/ttf/psd) are Git LFS.
- README/Docs lag the code (Unity version, test counts). Trust
  `ProjectSettings`, asmdefs, and editor code.
