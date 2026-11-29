# Third-Person Camera: Research and Improvement Plan

Status: research + P0 implementation. Scope is the gameplay camera and the
look/aim input path; movement, animation and mission logic are out of scope.

## 1. Current mechanism

| Piece | Where | Current value / behaviour |
| --- | --- | --- |
| Follow rig | `Assets/Editor/ProjectBuilder.cs` (`CreateCameras`) | `CinemachineThirdPersonFollow`, shoulder `(0.50, -0.08, 0)`, arm `0.35`, distance `4.2 m`, side `1` |
| Damping | same | `(0.10, 0.20, 0.12)` |
| Collision | same | enabled, filter `1 << 8` (World), radius `0.18`, `DampingIntoCollision = 0`, `DampingFromCollision = 0.45` |
| Brain | same | `LateUpdate`, EaseInOut blend `0.7 s` |
| Look input | `Assets/Scripts/Player/VolunteerInput.cs` | `<Mouse>/delta` only; no right stick |
| Look adapter | `Assets/Scripts/Player/VolunteerRig.cs` | `(x, -y) * (0.12 * sensitivity)`, sensitivity saved in `PlayerPrefs` |
| Camera target | `Assets/Starter Assets/.../ThirdPersonController.cs` (`CameraRotation`) | raw delta added per frame; pitch clamp `-30..+70`; yaw clamp is a no-op |
| Movement | `ThirdPersonController.Move` | camera-relative; player turns to input direction |
| Aim | `Assets/Scripts/Interaction/Fire/WaterSprayer.cs` (`UpdateAim`) | viewport-centre raycast from the camera; nozzle rotates to the hit point |
| Aim extension | — | none |

## 2. Flaws, ranked

1. **No gamepad camera look.** `<Gamepad>/rightStick` is unbound, so a
   controller can move, jump and spray but cannot orbit the camera. This is
   the single largest input gap.
2. **The camera never changes framing.** Distance, shoulder offset and FOV are
   constant. There is no aim mode, no sprint framing, no shoulder swap and no
   recenter, so the camera feels the same in every situation.
3. **Aim is not unified.** The crosshair, the camera and the nozzle are three
   different things. `WaterSprayer` raycasts the camera centre, but the player
   origin (the follow target) is offset from the camera, so the point the
   player would actually hit can differ from the point the crosshair selects.
   Cinemachine ships `CinemachineThirdPersonAim` specifically for this
   parallax problem; it is not used.
4. **Collision snaps and only sees one layer.** `DampingIntoCollision = 0`
   makes the camera jump when an obstacle enters the boom, and only the
   `World` layer is tested, so foliage, fences or props can hide the player
   without any correction.
5. **Sensitivity is a hardcoded scalar.** Mouse delta is applied per frame
   (correct) but there is no per-device scaling, no deadzone, no invert-Y and
   no in-game control. A stick, if bound, must be treated as a rate
   (`deltaTime`), not as a displacement.
6. **Tuning lives only in the map generator.** Every camera value is authored
   in `ProjectBuilder`, so changing framing means regenerating `Main.unity`.
   There is no camera settings asset and no runtime tuning path.
7. **Brittle orbit API.** `VolunteerRig.SetCameraOrbit` writes private fields
   on the vendor controller through reflection, and the "clamp" in
   `CameraRotation` does not constrain yaw.
8. **No camera juice.** No impulse on jump/landing, no handheld noise, no
   speed-based framing.

## 3. What the research says

### Treat the camera as picture-plane placement

Max Kaufmann (Solar Ash) argues against modelling the camera as a second actor
that follows the player. Instead expose `trackingPosition`, `framing`
(viewport-space placement), `distance`, `pitch`, `yaw`, and smooth the
*tracking position* with a low-pass filter or critically damped spring, not the
whole camera. Solar Ash projected the player onto the ground so the camera did
not chase jumps, and added a yaw "leash" from the cross product of view
direction and player velocity.
Source: <https://blog.littlepolygon.com/posts/cameras/>

### Dynamic third-person cameras are the hardest type

John Nesky (Journey), *50 Game Camera Mistakes* (GDC 2014/2015): the camera
exists to focus attention, it is most noticeable when it fails, and dynamic
third-person cameras are the hardest camera type to design. Expect to iterate,
and build a debug camera.
Sources: <https://gdcvault.com/play/1020460/50-Camera-Mistakes>,
<https://www.gameanim.com/2016/04/09/50-game-camera-mistakes/>,
<https://www.vice.com/en/article/lights-camera-distraction-the-problem-with-virtual-camera-systems/>

### Expose the right knobs

Eric Martel, *Tips and Tricks for a Robust Third-Person Camera System*
(Game AI Pro ch. 47): designers need the ideal offset, per-axis clamp ranges
(including pitch) and per-axis speed exposed, plus a debug camera.
Source: <https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter47_Tips_and_Tricks_for_a_Robust_Third-Person_Camera_System.pdf>

### Cinemachine 3 already provides the missing pieces

- `CinemachineThirdPersonFollow` has no direct input: it follows a rotatable
  tracking target, has built-in collision resolution and per-axis damping.
  <https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineThirdPersonFollow.html>
- `CinemachineThirdPersonAim` raycasts to set `ReferenceLookAt` and exposes
  `AimTarget`, the point the player would actually hit from the player origin.
  This is the documented fix for camera-vs-projectile parallax.
  <https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineThirdPersonAim.html>
- `SimplePlayerAimController` decouples camera rotation from body rotation
  through an *Aiming Core* child, with `Coupled`, `Coupled When Moving` and
  `Decoupled` modes. Strafe-vs-face-movement becomes a switch.
  <https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/SimplePlayerController.html>
- Samples *Third Person With Aim Mode* (aim camera, dynamic crosshair, noise
  cancellation) and *Third Person With Roadie Run* (sprint camera with noise,
  hidden crosshair, recoil).
  <https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/samples-tutorials.html>
- `CinemachineDeoccluder` supports transparent layers, minimum occlusion time
  and separate damping when occluded.
  <https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineDeoccluder.html>

### Occlusion: dither-fade instead of only moving the camera

When geometry sits between camera and player, the clean fix is occluder
fade/dither-out: a per-fragment Bayer screen-door discard that stays opaque and
avoids transparency sorting. Tune "full" just short of the subject and "gone"
about one metre out. This complements, rather than replaces, boom collision.
Sources: <https://gamedev.stackexchange.com/questions/184700/what-is-the-term-for-making-an-object-transparent-when-it-blocks-the-players-vi>,
<https://github.com/iniGlowee/occluder-dither-fade>

### Sensitivity must be per-device and frame-rate correct

Mouse delta is already a per-frame displacement: apply it directly. A stick is
a rate: multiply it by `deltaTime`. Never mix the two. The Input System's raw
mouse delta is larger than the legacy input manager; many projects scale it by
`0.5 * 0.1` to match.
Sources: <https://bugnet.io/blog/how-to-fix-eng-mouse-look-sensitivity-changes-with-frame-rate>,
<https://gamedev.stackexchange.com/questions/123445/should-camera-rotation-be-framerate-independent>

### Camera juice is cheap and high-impact

Squirrel Eiserloh, *Juicing Your Cameras With Math*, and the Cinemachine
*Impulse Wave* sample (fire an impulse on jump/land) are the standard recipe
for adding feel without reworking the rig.
Source: <https://www.youtube.com/watch?v=tu-Qe66AvtY>

## 4. Roadmap

### P0 — implemented in this change

- Bind `<Gamepad>/rightStick` to Look with a `stickDeadzone` processor.
- Split mouse vs stick scaling in `VolunteerRig`: mouse `* 0.12 * sensitivity`,
  stick `* degreesPerSecond * sensitivity * Time.deltaTime`.
- Add invert-Y, per-device sensitivity and save sensitivity to `PlayerPrefs`.
- Add an aim mode (hold right mouse / left trigger) that blends the gameplay
  camera from `4.2 m` to `2.4 m`, shifts the shoulder to `0.62` and narrows the
  FOV from `57` to `48`; release blends back.
- Face the camera while aiming, not only while spraying.
- Add `CinemachineThirdPersonAim` to the gameplay camera (`World | Fire`
  layers, ignore `Player`, no noise cancellation) and use its `AimTarget` to
  point the water nozzle at the true impact point.
- Author the extension in `ProjectBuilder` and verify it in
  `ProjectVerification`.

### P1 — movement and framing

- Add an Aiming Core child and `SimplePlayerAimController` so strafing while
  aiming is a mode, not a hardcoded turn-to-movement.
- Sprint framing: pull the camera out and widen the FOV slightly; hide the
  crosshair (Roadie Run pattern).
- Optional shoulder swap on stick click, with the same damped blend.

### P2 — occlusion and configuration

- Add `CinemachineDeoccluder` with transparent layers, `Minimum OcclusionTime`
  and `DampingWhenOccluded`; raise the camera radius to about `0.25`.
- Add a dither-fade shader/renderer feature for foliage and props that do not
  collide with the boom.
- Move camera tuning into a `CameraSettings` `ScriptableObject` and expose
  sensitivity/invert in the pause menu.

### P3 — feel and maintainability

- Yaw leash from view direction × velocity, and auto-recenter when moving.
- `CinemachineImpulseSource` on jump/land and fire suppression.
- Replace the reflection-based `SetCameraOrbit` with a public camera-orbit API
  and make the yaw clamp real.

## 5. Implementation notes

- The suppression contract is intentionally unchanged: `WaterSprayer` still
  selects fires/seedlings with the camera-centre ray, and still validates range
  and the nozzle linecast. `AimTarget` only improves where the nozzle points.
- Mouse behaviour is byte-for-byte compatible with the previous adapter when
  sensitivity is `1` and invert-Y is off, so the existing runtime smoke checks
  for orbit, pitch clamp and aim selection remain valid.
- The gamepad path multiplies by `Time.deltaTime` because the vendor
  `ThirdPersonController` adds `_input.look` directly (its `lookFromTouch`
  multiplier is forced off by `VolunteerRig.Awake`).
