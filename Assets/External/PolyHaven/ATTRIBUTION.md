# Poly Haven assets (CC0 1.0 Universal)

Source: https://polyhaven.com/models
License: CC0 1.0 Universal (public domain). No attribution required; recorded here anyway.

| Asset | ID | Triangles | Used for |
|-------|----|-----------|----------|
| Shrub Sorrel 01 | `shrub_sorrel_01` | 3,319 | Low green / dry ground-cover clumps |
| Fern 02 | `fern_02` | 6,232 | Green ferns in the recovery / restored edges |
| Dry Branches Medium 01 | `dry_branches_medium_01` | 16,803 | Dry branch piles / sticks on the burnt forest floor |
| Dead Quiver Branch 01 | `dead_quiver_branch_01` | 14,834 | Scattered dead branches / sticks |
| Grass Bermuda 01 | `grass_bermuda_01` | 941 | Downloaded for evaluation; not used (the model is a flat grass strip, not a clump) |
| Weed Plant 02 | `weed_plant_02` | 17,062 | Downloaded for evaluation; not used (the model is a flat ground mat) |
| Moon Rock 02 | `moon_rock_02` | 3,304 | Small ash-covered boulders / rock shards |
| Moon Rock 03 | `moon_rock_03` | 5,598 | Mid-size flat rocks; its PBR textures also face the outer farmstead foundations (`M_StoneFoundation`) |
| Moon Rock 07 | `moon_rock_07` | 6,820 | Large boulders anchoring the floor and regrowth grove |
| Dead Quiver Branch 02 | `dead_quiver_branch_02` | 14,386 | Second dead-branch variety in the debris field |
| Grass Medium 02 | `grass_medium_02` | 7,842 | Pale ash-covered tall grass tufts (`AshGrass`) |
| Celandine 01 | `celandine_01` | 8,966 | Low ash-covered shrubs / ground plants (`AshShrub`) |
| Moss 01 | `moss_01` | 204 | Flat ash-moss ground patches (`AshMoss`) |

Textures are the 1K Poly Haven PBR sets (Diffuse JPG, OpenGL normal, Roughness/AO JPG, Alpha PNG where present).

Ground and prop textures (CC0, from https://polyhaven.com/textures):

| Asset | ID | Used for |
|-------|----|----------|
| Brown Mud 02 | `brown_mud_02` | Terrain-conforming village approach path (`M_RoadMud`) |
| Old Planks 02 | `old_planks_02` | Welcome signpost board / post wood (`M_SignWood`) |

Derived textures written next to the originals (generated once, committed as assets):

- `*_metallic_smoothness.png` — R = metallic, A = 1 - roughness, so URP Lit can use the
  Poly Haven roughness map through `_MetallicGlossMap`.
- `fern_02_basecolor.png` — diffuse JPG with the alpha mask applied, for alpha-clip foliage.
- `shrub_sorrel_01_dry_diff.jpg` — hue/saturation-shifted diffuse for the dry, burnt variant.
- `grass_medium_02_ash_diff.png`, `celandine_01_ash_diff.png`, `moss_01_ash_diff.png` —
  desaturated, lifted-to-grey diffuse maps so the added undergrowth reads as ash-covered
  rather than green.

Materials and prefabs live in `Assets/Art/Materials/Environment/` and
`Assets/Art/Environment/Details/`; the scatter layout is
`Assets/Settings/DisasterMap/EnvironmentDetailLayout.asset`.
