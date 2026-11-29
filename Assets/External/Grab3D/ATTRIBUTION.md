# Grab3D assets (CC0 1.0 Universal)

Source: https://grab3d.com
License: CC0 1.0 Universal (public domain). No attribution required; recorded here anyway.
License text: `moped/LICENSE.txt`.

| Asset | Slug | Triangles | Used for |
|-------|------|-----------|----------|
| Moped (Cozy Vehicles Kit) | `moped` | 14,926 (light) | Parked village mopeds (`PF_Moped`) |

Model used: `moped-light.fbx` (low-poly / 1K variant). Dimensions 0.71 x 1.91 x 1.29 m,
front faces the model's -Y in the Blender source; Unity imports it upright with the
length along Z. The light model ships solid-colour materials for the frame, engine,
paint and tyres plus one textured body atlas.

Textures: `tex/moped_body_basecolor.jpg`, `tex/moped_body_normal.jpg`.

Derived texture written next to the originals (generated once, committed):

- `tex/moped_body_metallic_smoothness.png` — R = metallic, A = 1 - roughness, built from
  the exported metallic and roughness maps so URP Lit can use it through `_MetallicGlossMap`.

Materials: `Assets/Art/Materials/Environment/M_Moped*.mat`.
Prefab: `Assets/Art/Environment/Props/PF_Moped.prefab`.
Placed by `Assets/Editor/VillagePropsBuilder.cs` under
`Environment - RIMBARA/Authored set dressing/Props - village mopeds`.
