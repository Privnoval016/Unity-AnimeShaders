# Changelog

## 0.9.0 (Unreleased)

- The wind: `WorldWind` (the one writer of `_AnimeWind` and `_AnimeWindMotion`), `WindSettings`, `WindMath`, gust holds
  (`WindGust`) and `Shaders/Includes/Wind/AnimeWind.hlsl`. It blows the current sky preset's cloud wind's way on
  unscaled time. `SkyPresetApplier.Current`. Tests: `WindTests`, with a probe entry shader
  compiling the include for every graphics API.
- Grass: `Anime/Grass` (ForwardLit, DepthOnly and DepthNormals, lit per vertex, the ground's colour at each blade's root, bending in
  the wind, thinning with distance; `Includes/Foliage/AnimeGrass.hlsl`), `GrassSettings`, `GrassMeshBuilder` (seeded
  blade tufts ordered by their own random, one 32-byte-a-vertex mesh per chunk), `GrassField` (builds its chunks when
  switched on; bakes the ground's colour and growth once, a texel a tuft, by the `BakeGround` pass and `GrassGroundMap`;
  before each camera draws only the tufts that can stand at a chunk's distance and tier, `GrassStanding`; builds again
  as its ground or template material is edited; chunks on its own layer), `GrassClearing` and `GrassMaterial`. The ground's field colour moved to `Includes/World/AnimeFieldColour.hlsl`,
  shared with the grass (`AnimeFieldAtRoot`); the ground renders as before. The tier drop `ThinScatter`.
  `AnimeCloudShadowLod` for vertex shaders, and `AnimeLitTone` / `AnimeShadeTone`; no shader that had them renders
  differently. Tests: `GrassMeshTests`, `GrassFieldTests`, `GrassStandingTests`, `GrassRenderTests`.
- Grass parts round bodies: `WindBender`, `WindBenders` (12 body slots, 4 timed push slots, published by `WorldWind`),
  `Includes/Wind/AnimeWindBenders.hlsl`, read by `Anime/Grass`. Tests: `WindBenderTests`, two cases in `GrassRenderTests`.
- Motes: `Anime/Motes` (`Includes/Ambience/AnimeMotes.hlsl`; drifting lit dust or glowing points in a box round the camera
  or at an object, no keyword for an option; round dots, or specks cut from a row of
  shapes, tumbling and tinted), `MoteMeshBuilder` and `MoteRow`. Uses the
  `ThinScatter` tier drop. Tests: `MoteTests`; `PropertyNameTests` holds the name table.
- Ambience: `AmbienceProfile`, `AmbienceDirector` (builds the mote layers; the one writer of `_AnimeAmbience` and
  `_AnimeAmbienceGlow`; scales gusts), `AmbienceArea`, `AmbienceHold`, per-sky rows; `AreaBox` taken out of `LightArea`,
  unchanged in behaviour. Tests: `AmbienceAreaTests`.
- Smoke: `Anime/Smoke`, `SmokeSource`, `RibbonMeshBuilder` (a two-tone ribbon that rises, leans in the wind, breaks up and
  thins). Tests: `SmokeTests`.
- Light shafts: `Anime/Light Shaft`, `LightShaft` (follows the sun; fades with a low or dim sun, edge on, near and into
  surfaces). Tests: `LightShaftTests`.
- `MoteBox` (a fixed box of motes, optionally in a shaft's middle). `AmbienceEmitter` is the base of
  `MoteBox`, `SmokeSource` and `LightShaft`; the include `AnimeAmbienceCommon.hlsl` holds what their shaders share.
- `AmbienceRenderers` lists every renderer the ambience makes. A second `WorldWind` or `AmbienceDirector` that goes hands
  back to the one before it.
- A hush quietens smoke and light shafts (`_AnimeAmbience` z and w; never to nothing). Timed `WindBenders.Push`es puff
  nearby motes away (`_MotePush`); the published push strength's y is how long its spot has been pushed. A push may ease in
  over a rise (0: whole at once), and one on the spot of a live push renews it. `WorldWind.Steady`, `WindMath.FrameStep`,
  `SkyPresetApplier.Use`.
- The depth-edge rim draws no pixel at no strength (its vertices are collapsed), so a pass can stay on until a property
  block raises it. Tests: `DepthRimTests`.

## 0.8.0 (2026-12-24)

- An entry shader's own clip, `ANIME_CUSTOM_CLIP` (`Core/AnimeCustomClip.hlsl`): `void AnimeCustomClip(float2 uv1)`,
  called by every pass, so what it drops is gone from the colour, the line, the rim, the shadow, the depth and the normals
  alike (a body drawn in along its length). `ANIME_EXTRA_UVS`: the surface hook also takes the mesh's second and third UV
  sets. Neither defined, no vertex input, interpolator or discard is added.
- `AnimeFade.ReadsFade` asks the shader's own SubShader tag (`"AnimeFade" = "True"`) instead of a list of names, so a
  project's shader over the pack's passes can fade. The character, face, hair and eye shaders carry it.
- Tests: `CustomClipTests`, through a probe entry shader.

## 0.7.0 (2026-12-15)

- The light director's **Sky** group gains **Cover** (cloud raised toward overcast, a floor on the preset's: the cloud
  field the sky and the far ground's cloud shadows read takes the higher), **Tint** (the sky's, its clouds' and the haze's
  colour, `_AnimeDirectorSkyTint` in the director's buffer; alpha 0 unset) and **Rolls Over** (a change of sky eased over
  real seconds by `SkyEase`, ticking only while it eases). The haze's brightness is a colour now
  (`AnimeHazeAlongAt(..., half3)`; a scalar still passes), and `AnimeDirectorSkyColour()` gives the sky's and haze's
  together. Defaults change nothing (every existing light set unchanged); no keyword, no new variant. Tests: `SkyEaseTests`.

## 0.6.1 (2026-12-08)

- `Anime/Eyes`: **Mask By Vertex Colour** and **Mask Channel** (`_EmissionVertexMask`, `_EmissionVertexChannel`; a new
  feature group, `ANIME_GROUP_EMISSION_VERTEX_MASK`): emission times one vertex colour channel, so one eye of two can glow.
  Off by default (every existing material unchanged); no keyword, no new variant; the colour and one interpolator are
  read only in that shader.

## 0.6.0 (2026-11-18)

- Quality tiers (`Runtime/Quality/`): `AnimeQualityTiers` (a drop set per pipeline asset), `AnimeTiers` (the one writer
  of `_AnimeTierDrops`, a float of the dropped bits in the director's constant buffer), `AnimeTiersEditorBoot` (the
  project's tiers in the Editor); the fresnel rim, the second band, the angel ring and the extra lights skip their work
  when dropped. No new variants. Tests: a dropped feature renders exactly as switched off,
  nothing dropped exactly as before, each bit alone, the global follows the quality level; break proofs.
- The shader warm-up (`Runtime/WarmUp/`): `AnimeTrace` records a `GraphicsStateCollection` in a build and saves it on
  quit; `AnimeWarmUp` warms the running API's trace all at once (`WarmNow`) or a few states a frame (`WarmAsync`: ends
  on cancel, gives up on a stalled trace), warning for an API with none. `Editor/WarmUp/AnimeTraceTools`: merging a
  recording into a trace, a trace's shape and which traced shaders changed.
- Plenary review fixes (four reviewers): the hair ring skips its work at zero strength and the stars below the horizon
  (both render as before); the credits name each source (the Hoskins hash, the URP-adapted passes, the GDC talk).
- `PackShaderTests`: every shader in `Shaders/` held to a recorded variant count and to the SRP Batcher (in place of
  the hand-listed batcher cases).

## 0.5.0 (2026-11-18)

- The material inspector (`Editor/Inspector/`): shaders declare their layout by markers (`AnimeSection`,
  `AnimeSectionSwitch`, `AnimeShowWith`, `AnimeOwn`; the old code table of feature settings is gone); section bars with
  a feature's switch, greyed but openable while off, a count of settings that differ from the look; a search field; a
  tooltip on every setting (`Tooltips.txt`; labels shortened); the ramp with the second band's edge and a lit ball drawn
  with the base map left white; a warning when the depth-edge rim has no Anime Rim feature to draw it. Every change to
  every selected material under one Undo.
- Looks (`AnimeLookPreset`, `AnimeMaterials.ApplyLook`, `SyncDerived`, `SyncToggleKeywords`; `Editor/Looks/`): Apply,
  Revert of one setting, Extract, Update (merged), the link a material follows in its importer's user data; a Default
  look per shader in `Looks/`.
- The Line section is named Outline. Review fixes (four reviewers): a show-with loop can't hang the Editor; no reimport
  or switch change mid-draw; one clamp for Apply, Revert and the count; another tool's user data kept whole.

## 0.4.0 (2026-11-17)

- The light director (`Runtime/Director/`): `LightSet` (a characters' and a world's light in groups, each with an
  Overrides switch), `AnimeLightDirector` (a stack by level, Base, Area and Shot; tokens; globals written only on a
  change; `Suspend`, `Isolate`), `LightArea` (an interior's light, with an edge margin), `AnimeLightExempt` (a camera
  keeping its own light). A sky preset's **Light** is the base, pushed by the applier owning the sky.
- The world light's **Sky**: the sky and the haze dimmed or brightened together (`_AnimeDirectorWorldScalars.y`), on
  every pack shader the haze reaches. Tests: the sky halved by 0.5 and untouched by the characters' light, the haze
  halved on world and character surfaces, written only when switched; break proofs.
- Review fixes (four reviewers): the sky hazes once and dims once (far ground meets a dimmed sky); the open-edge push
  is a unit world direction at any scale and only where a baked normal exists; a direction override cancelling the
  light falls back to it; the world channel never reads its sky as a rim or line multiplier; `Isolate` leaves
  suspensions alone; `Clear` releases its tokens (`LightToken.Released` public); the exempt camera recovers a lost end;
  a cleared preset releases its light; a light area's margin is metres at any scale. Light groups derive from
  `LightGroup`, drawn greyed while off (`Editor/Director/LightGroupDrawer`); the world's cast shadow and sky are groups
  (`LightShadowStrength`, `LightSky`). One global list and write path; `Writes` internal. The baker's open-edge scan is
  its own class, `DefaultQuantiseShare`, `long` weld keys. The inspector warns at Line On Open Edges with no Z offset.
  The project-wide line-cull scan moved to the host project. New tests and break proofs for each.
- `AnimeFade`: a coverage as the fade level in the pattern's sixteenths (`LevelFor`), written to a mesh or skinned
  renderer (`Apply`), and which shaders read it (`ReadsFade`, `Fades`); `AnimeShaderIds.CharacterShader`. Tests: a
  quarter, a half and three quarters kept as rendered.
- Day carries `DayLight`: the world's light and shadow a touch quieter, the characters' shadow side filled.
- Two channels: the world's director globals (`_AnimeDirectorWorld*`: light and shadow colour, ambient, cast shadow)
  read by `Anime/World` and `Anime/Ground` (`ANIME_DIRECTOR_WORLD`); the characters keep the existing names. The haze,
  the sky and cloud shadows take the real sun's direction, never the characters' override.
- Tests: the stack (levels, either push order, equal levels, groups only where switched, dispose in any order, twice
  or stale, edits rewrite, writes counted, suspension nested, isolation); each channel's shade only on its shaders and
  the characters' direction only on theirs; the light area's margin and switch-off; an exempt camera alone; the sky
  preset's base pushed, replaced and removed; break proofs.

## 0.3.0 (2026-11-16)

- **Breaking:** `SkyState` is one serializable struct held by `SkyPreset` (the presets migrated); `SkyApply` also
  publishes the world's globals (`AnimeShaderIds.World`); the sky's cloud cover, scale, speed and wind moved from its
  material to the preset's cloud field.
- The cloud field (`Core/AnimeClouds.hlsl`): one world-plane layer the sky draws and the cloud shadows will read.
  `Anime/Sky` redrawn: the field's drawn clouds, up to three analytic ridges hazed by distance, the haze, every noise
  read in uniform flow, a trig-free hash.
- The haze (`Core/AnimeFog.hlsl`): distance and height fog with a glow toward the sun, in the pack's forward and outline
  passes in place of URP's fog behind `_ANIME_ATMOSPHERE`; URP's fog takes the same colour and reach for other shaders.
- Step 3 (faces and hair) begins: `AnimeBlocks` (several writers on one renderer slot's property block, merged),
  `AnimeHeadFrame` (the head's frame from the bind pose, written after animation and cloth, only on change, with
  gizmos), `AnimeShaderIds.Head`. Tests: owners merge in either order, letting go, slots apart; the head frame on a rig
  whose bone axes differ from the model's, turning, still and moving, letting go; break proofs.
- The head frame reads the model's front from the character root (`BindAxes` takes it; `MeshFromModel`): Blender's
  meshes import turned 270° about X from their root, so the mesh's own +Z was up. The test rig's mesh is turned the same way.
- Lines on open cloth: **Line On Open Edges** (two-sided cloth: the line drawn from both sides behind the sheet, and
  pushed past open edges and hems), the hidden `_OutlineCull` kept in step by `AnimeMaterials.SetOpenEdges` /
  `SyncLineCull` and the inspector; the outline bake (version 4) adds each open edge's outward angle in UV3.w and welds
  on a grid relative to the mesh's size (tiny-unit models found no open edge and over-welded before). Closed meshes
  draw exactly as before. Tests: a flat sheet lined from front and back, none without it, the line never over the sheet;
  the cull in step on every project material; open edges outward, none inside, at seams, on closed meshes, on
  degenerate triangles; a mesh a ten-thousandth the size; break proofs.
- Characters over the world: the **Colour** group (`Core/AnimeColour.hlsl`): Brightness and Saturation on the shaded
  colour before the haze, taken by `Anime/Character`, `Anime/Face`, `Anime/Hair` and `Anime/Eyes` only; **Depth Rim
  Blend** (Add, or Brighten: the colour beneath brightened by the rim, the Rim Colour its tint). Tests: unchanged at 1,
  brightness by ratio, saturation from its own grey with the grey kept, every character shader takes it; Brighten keeps
  the part's hue where Add adds white; break proofs.
- Step 3's code review (four reviewers): the hair depth read checks the feature first and every camera resets its
  size; the front hair's shadow takes **Hair Shadow Range** (other characters' hair casts none) and none from behind
  the camera; eyes over the fringe draw far to near and keep the target's alpha; Eye Stencil Bit a dropdown; the
  ring's strand angle safe straight above the centre; `Anime/Eyes` hides depth-rim controls it can't use; the
  feature's per-camera reset held while any feature lives; the head frame retries once, warns once, guards its slots,
  `Reset` fills its renderers, an Inspector with warnings; the block store drops destroyed renderers' slots; the face
  map's out-of-date hash includes the model's import settings, a built-in mesh or one without skin weights refused
  with a message. Tests made to set what they rely on, and new ones for every fix and gap found; break proofs.
- Performance (step 3, B8): `AnimeHeadFrame` measures the head each frame and writes its renderers' blocks only just
  before a camera that can see one of them draws (its layers, its scene, its view), so hidden figures (a menu's, a
  cut-in's) skip the writes; `Refresh` still measures and writes at once. The hair depth's own depth buffer is 16-bit
  with no stencil. Tests: a camera looking away, skipping the layer or drawing another scene writes nothing, one that
  sees it writes; break proofs.
- Eyes and brows through their fringe (step 3, B6): `Anime/Eyes` (EyeMark marks the stencil where their own fringe is
  just in front; `AnimeHairDepthFeature` draws EyesOverHair after the opaques), `AnimeEyesOverHairPass`, the rules in
  `Includes/Character/AnimeEyes.hlsl` (Hair Over Eyes, Eye Yaw Limit, Eye Pitch Limit, Eye Hair Distance, Eye Hair Fade,
  Eye Thin Hair, Eye Thin Hair Need, Eye Through Tint, Eye Stencil Bit), the hair depth reads shared
  (`AnimeHairDepth.hlsl`), `ANIME_FORWARD_ALPHA` for a blended forward pass; `Anime/Hair` at Geometry+20. The ring after
  round 5 and Pranav's look at it: one soft streak on the head's sphere (Sphere Blend 1, no strokes, Facing 0), both
  edges fading by Ring Softness (1), and **Ring Lift** (1 by default): the hair's own colour brightened rather than light
  added, so it fades into dark hair; Hair Tint 0 (the texel-by-texel hue read as blotchy greens on dark hair). Tests: by
  Hair Over Eyes, without the feature, through far hair, behind something else, the head's turn, the fade, the thin-hair
  rule, the tint; Lift in proportion to the hair's brightness; break proofs.
- The angel ring (step 3, B5) on `Anime/Hair` (`Includes/Character/AnimeHair.hlsl`, group `ANIME_GROUP_HAIR`): Ring
  Strength, Colour, Hair Tint, Light Colour, Height, Width, Softness, Tilt, Sphere Blend, Facing, Follows View, Outer
  Glow, Breakup, Breakup Count, Breakup Shape, Strand Gap, Brightest, Mask (drawn as strand strokes: a top edge fading up,
  thin lines between strands, strand tips below; after Pranav's first look: "more subtle", "choppy"); `AnimeSurface.litHighlight`, added by the lit weight in
  `AnimeShade` (zero: unchanged). `Core/AnimeHash.hlsl`: the sky's trig-free hash, shared (was `AnimeSkyHash`). Tests: at its height and not away from it, none in shade, at strength 0 as
  `Anime/Character`, none without a head frame, following the view moves it, the breakup breaks its lower edge, the cap,
  the strand gap's lines, the hair's hue; break proofs (the head-frame guard's absence isn't seen on this GPU: kept, as zeroed values could turn
  the hair black elsewhere).
- The front hair's shadow (step 3, B4): `Anime/Hair` (`Anime/Character`'s passes plus HairDepth), `AnimeHairDepthFeature`
  and its render-graph pass (the hair's depth before the opaques into `_AnimeHairDepth`, half resolution or full, with
  `_AnimeHairDepthOn` and `_AnimeHairDepthSize`; every camera starts with it off), and on `Anime/Face` Hair Shadow
  Strength, Reach, Bias and Softness (a bilinear comparison of four texels). `AnimeShaderIds.HairShader`,
  `HairDepthLightMode`, `HairDepth`. Tests: the fringe shades just below it and not well below, at full resolution too;
  none without the feature, at reach or strength 0, with the hair level with the face, or once the hair is gone; break
  proofs (the per-camera reset matters only for a camera without the feature, which the stage can't stand up: untested).
- `Anime/Face` (`Shaders/AnimeFace.shader`, `Includes/Character/`): the face's form lit from its face map round the head
  frame, with Face Map Strength, Face Shadow Softness, Face Shadow Bias and Face Light Height (group `ANIME_GROUP_FACE`);
  `AnimeSurface` gains `formOverride` and `formOverrideWeight` (zero: unchanged), which `AnimeShade` blends into the form
  before the cast shadow, clouds and contact shading, and lifts the second band under. `AnimeShaderIds.FaceShader` and
  the face's material ids; `AnimeHeadFrame.Refresh`; the inspector warns under an empty or wrong face map. Tests: the map
  picks the side, Lambert round the horizon at eight angles, bias, height dimming and never moving the line, a light
  straight above, no weight and no head frame as `Anime/Character`; in the name, batcher and every-platform tests; break
  proofs.
- Face maps (`Editor/Face/`): the face's horizontal normal and face weight baked from its mesh into a half-float EXR for
  `Anime/Face`, with an asset, an Inspector and an import rule. `DataTextures` gains `WriteHalf`, `AddLabel` and
  `FileHash`; **breaking:** `HoldTo` takes a `DataSampling` (`Exact` for the old `point: true`). Tests: a hemisphere's
  stored normal and its Lambert agreement round the horizon, islands smoothed apart, the gutter, overlap, weights,
  vertical normals, determinism, the import rule, the hash, a mesh's problems; break proofs.
- After four reviewers over all of 2c: stars as a field of their own (they sat on the noise's lattice, a grid); the
  shafts' mask safe from an infinite pixel, their composite leaving alpha, no shafts on overlay, MSAA or XR cameras; full
  cloud cover cloud everywhere; no cloud reads at zero cover; hidden ridges skipped; the applier enabled last owns the
  globals (a scene change keeps the new sky); per-layer **Stone Joint**; the material inspector's stone map warnings;
  `SkyApply.Globals`/`Keywords` listed once; clamp minimums named (`SkyState.MinCloudSize`, `MinClearFade`,
  `MinStarScale`, `SkyRidge.MinHills`); `AnimeShaderIds.Sky.ShaderName`; test helpers shared in `FrameReads` and
  `TestMaterials.Sky()`; no game-specific words in the pack. Tests added for each, with break proofs.
- Sky presets' **shade** (`SkyState.Shade`, published as `_AnimeWorldShade`, zero for white): the time of day's tint on
  every pack material's shade tone, the director's on top; presets older than it load as white. Golden Hour, Dusk and
  Night darker and cooler (at dusk the dim sun had pulled the lit tone level with the shade, so cast shadows read as
  lilac stripes); Dusk's sun at 10° (4° stretched shadows 14 times a body's height and lifted them off the feet). The
  presets' air: thinner haze capped higher, more mist at the hills' feet; Day's sky deeper. Tests: the tint scales only
  the shade, the director's on top; the preset publishes and clears it; break proof.
- **Stones** (variation per stone, for any tiled set with an occlusion map): a detail set's Stones section writes a
  stone map beside it (`StoneMath`: the stones found on the tile as a torus at the occlusion's resolution, an exact
  home-tile code per texel; `AnimeStones` label, point-sampled, uncompressed); `Anime/Ground` gains per layer **Stone
  Map**, **Stone Shade** and **Stone Mix** (one point read and an integer hash, only while a layer varies stones).
  `DataTextures.HoldTo` takes a point-data option; `DetailMath.Blur` is shared. Tests: the stones of a made grid (one
  centred on the tile's corner) one home and value across the edges, pitting, joints, the fill across the edge, bands
  and flat maps, determinism, the codes; the stone map's import, Stones off removing it, the stale hash per setting; on
  the ground, no map or no variation the plain frame, a stone one shade and unlike its repeats, no seam across the tile's
  edge, the mix by ratio, the fade, the joints, Break Up; break proofs.
- `Anime/Ground`: the field's **Patch Tint** (`_PatchTint`, alpha the strength; `_PatchTintScale`, `_PatchTintCover`,
  `_PatchTintSoftness`): broad patches take the tint's hue at the colour's own brightness, from a second noise read
  (fbm) only when the strength is above 0. `AnimeLuma` in `Core/AnimeSurface.hlsl` holds the brightness weights. Test:
  no strength or cover is the plain frame, patches take the hue at the same brightness, the circle takes none; break
  proofs.
- The look pass (2c step F, part): the cloud field reads its noise twice at a scale and angle that never line up,
  blended to keep its contrast, so it never repeats (a test one noise tile on); stars as small dots from the value
  channel with a `starScale` in the state (the cell channel drew shards); Golden Hour, Dusk and Night retuned with Day's
  build (large drawn clouds, three ridges with mist, haze with a glow, their own colours).
- Sun shafts (2c step D): `AnimeSunShafts` (volume override), `AnimeSunShaftsFeature` and its pass (mask with a
  brightness threshold and a 2x2 far-depth test, two radial blurs, an additive composite before the post, at half
  resolution; skipped at 0, with the sun behind, or without post-processing), `Hidden/AnimeShaders/SunShafts`. Tests
  through a made pipeline and `MadeVolume` (in the stage's own scene, since URP blends only the volumes a camera renders):
  identity at 0, the sun behind, no post, rays over the sky against the wall beside the sun, the sun off the edge;
  break proofs.
- Contact shading (2c step C): URP's SSAO in the pack's forward passes through the tone step (`_ContactShading`,
  `_ContactThreshold` on the core block; characters 0.3, the world 1). Tests through URP's real SSAO feature in a made
  pipeline (a cube's foot shades the floor, the open floor doesn't; a response of 0 is the frame without it); break proofs.
- Cloud shadows (2c step B): the cloud field projected toward the sun dims the lit tone softly in every lit pack shader
  (`_CloudShadow` on the core block, the material's response; `_ANIME_CLOUD_SHADOWS`); once per body at its shadow
  point; a clear radius round the camera (`cloudShadowClearRadius`, `cloudShadowClearFade`; `_AnimeCloudShadowClear`);
  the ridges shaded where they stand. Tests: off and no response, full and part cover, the clear radius, past the shadow
  distance, one shade per body, the cloud overhead over its shadow, the ridges; break proofs.
- Mist at the ridges' feet (`ridgeMistHeight`, `ridgeMist` in the state; `_RidgeMist` on the sky): each ridge dissolves
  into the haze toward its base, so far ground and hills meet with no line.
- `SkyPresetApplier`: a Play Mode copy of the sky material, the sun and reflection restored, the globals cleared when
  switched off.
- Tests: the sky's clouds, ridges (colour, haze by distance, the sun behind, a pixel-wide edge, a varied, steady
  skyline), the haze (off, distance, height, orthographic, the glow, never twice, a wall at the sky's distance meeting
  the sky), presets (every value and global, no noise, clearing, the applier, every preset migrated), the world table;
  `WorldGlobals` in every stage, `MadeSky`, the finite scan. Break proofs.

## 0.2.0 (2026-11-16)

- **Breaking:** `Anime/Ground` paints two layers (Field, Circle) from packed detail maps instead of procedural grass and
  flagstones; the old grass, stone, grout and grain properties are gone. Reads only the layer that shows, its gradients
  taken outside the branches; shade steps; detail normals in a world-XZ frame; break-up tiling that keeps contrast.
- **Breaking:** the forward pass's hook is `ANIME_CUSTOM_SURFACE` (`AnimeCustomSurface(positionWS, uv, inout
  AnimeSurface)`), called once the base colour, faced normal and emission are set; `ANIME_CUSTOM_ALBEDO` is gone.
- **Breaking:** `AnimeShaderIds.MaterialProperties` loses the procedural ground's ids (grass, stone, grout, grain,
  patch scale) and gains the two layers', the patches' and the break-up's.
- Detail sets (`AnimeDetailSet`, `DetailMath`, `AnimeDetailPacker`): a scanned set packed into one map (shade, mask,
  normal XY), wrapping, mean-centred, occlusion optional, soften as a share of the tile, out-of-date check, video memory
  shown; `AnimeDetailImport`; the neutral detail map as the ground's default; `DataTextures` (the labelled data
  textures' writer and import rule, shared with the noise); `ShaderDefaults` sets defaults in every pack shader
  declaring the property, keeping the others; the material inspector warns on an unpacked texture in a detail slot.
- After four reviewers: the detail maps take their own samplers; whole-number steps that can't divide by zero; the
  break-up keeps the normal's spread too; the detail normal's frame turns smoothly on slopes; Edge Softness and tile
  sizes held off zero; the alpha clip after the surface hook; the second break-up read skipped where its weight is 0.
- Tests: the packer (luminance weights, occlusion, the stretch and mean, resampling with its wrap, non-square sets,
  soften and its wrap, every setting in the hash) and its import (the rule, a set's pixels on disk, out of date on a
  source or setting change, the shaders' defaults), the ground's layers each (tile, steps, normal in X and Z, break-up),
  gradient, mask, earth, DirectX through the packer, edge band, distance, degenerate settings, slopes, far from the
  origin, the reads' structure; the surface hook through a probe; the rim's band against its asked width, and baselines
  for its none-cases. Break proofs throughout.

## 0.1.0 (2026-11-15)

- The lit core (properties block, light director globals, surface, lighting, outline, fade, one include per pass) and
  the `Anime/Character` shader: two-tone analytic ramp with cast shadows folded in, second shadow band, additional
  lights through the ramp, fresnel rim, emission, procedural inside tone for two-sided cloth, normal map, alpha clip,
  hull outline from baked tangent-space normals, dither fade from the renderer's user value.
- `AnimeShaderIds` (every global and material property name and id, the toggles included) and the
  `AnimeOutlineNormals` import baker (smoothing across the whole mesh, so a material seam doesn't crack the line).
- The line reads baked normals only with *Line From Baked Normals* on (a mesh without UV3 is not zero on Metal).
- `ANIME_ENTRY_PROPERTIES`: an entry shader's own material properties join the one block.
- After four reviewers: the cast shadow joined by its own weight (edge on the shadow map's half, strength linear, the
  distance fade smooth); additional-light shadows; scene keywords fragment-only; a fully faded body culled in every
  pass; the line writes rendering layers; `AnimeMaterials`; `AnimeShaderIds.OutlineLightMode`; the baker leaves a
  model's own UV3 alone and builds tangents from UVs; clearer property labels with headers.
- *Shadow The Whole Body*: the main light's cast shadow read once per renderer, past the body toward the light (no
  self-shadowing, no crawl on an animated character), with its reach in metres.
- `AnimeShaderGUI`: sections, a live ramp preview, settings shown only while their feature is on.
- The depth-edge rim: `AnimeRimFeature` (an overlay after the skybox reading URP's depth copy) and the `AnimeRim` pass;
  `AnimeMaterials.SetRimDepth`; 7 tests through a made pipeline (`MadePipeline`), with break proofs.
- The core's material block in feature groups (a shader declares only the properties it uses); the includes in
  `Core/` and `Passes/`; the baked noise texture, its baker and import rule.
- `Anime/World`, `Anime/Ground` (procedural, a placeholder for texture sets), `Anime/Sky`; sky presets (Day, Golden Hour,
  Dusk, Night), `SkyApply`, `SkyPresetApplier`; the no-fade, custom-surface and world-UV seams.
- Tests: passes, messages, the SRP Batcher, the one block, names, every pass compiled for D3D, Vulkan, OpenGL Core,
  Metal and GLES3, and renders of the tones, threshold, softness, emission, rim, toggles, director light colour, cast
  shadows, inside tone, line and fade through a small lit stage; the baker on a hard cube.

## 0.0.1 (2026-11-15)

- The skeleton: README (what the pack will hold, its outline approach, its requirements). No shaders yet.
