# Unity-AnimeShaders

Anime (non-photorealistic) shaders for Unity's Universal Render Pipeline that can be dropped into any project: a clean
two-tone look in the manner of modern anime games, outlines that hold up on two-sided cloth, faces that shade cleanly
as the head turns, and a light director so a project can set a mood per scene and relight a single shot. Everything is
tuned through its own material inspector with look presets, with nothing needing code.

**Status: in construction (0.9.0).** The lit core, the character, face, hair and eye shaders, the depth-edge rim, the
world, ground and sky shaders, sky presets with clouds, ridges and haze, detail sets, the light director, the material inspector,
look presets, quality tiers and the shader warm-up are written, with grass, the wind and the ambience (motes, smoke, light shafts).

- **Requires:** Unity 6, URP 17, the Forward or Forward+ renderer with depth priming off. Deferred is not supported
  (it would draw the line but not the body), and depth priming would test the line against the body's primed depth and
  drop it.
- **Platforms:** D3D11/12, Vulkan, Metal, OpenGL Core and GLES3; the tests compile every pass for each of them from any
  Editor.
- **Namespace:** `AnimeShaders` (editor tools: `AnimeShaders.EditorTools`).
- **Written by hand in HLSL**, every material property in one per-material block so the SRP Batcher holds, material
  toggles as local keywords so a feature turned off costs nothing.

## What it will hold (the core, `Anime/Character`, `Anime/Face`, `Anime/Hair`, `Anime/Eyes`, `Anime/World`, `Anime/Ground` and `Anime/Sky` exist; the rest is planned)

| Part | What it is |
|---|---|
| `Shaders/Includes/` | The one lit core every shader shares: the properties block, the lighting (two tones, shadow tint, rim, highlight, emission, the inside tone of two-sided cloth), the light director's names, the outline pass, the dither fade, cast shadows folded into the tones |
| `Shaders/` | Thin entry shaders over the core: character (body, cloth, accessories), face, hair, an eye overlay for brows through hair, world (terrain, buildings, props), foliage. A project can write its own thin entry shader over the core to add passes of its own |
| `Runtime/` | The light director (a layered stack of light sets: a base, then layers pushed and removed by a token), light sets, head facing for faces, presets, the property names in one place |
| `Editor/` | One inspector for every pack shader (sections, presets, a live ramp preview, fields shown only when their feature is on, a tooltip on each), preset apply and extract, the outline-normal baker (on import, opt-in by label), a face shadow map baker |
| `Tests/` | EditMode tests and a kit that renders a lit mesh to a small target |

None of its assemblies will be auto-referenced.

## Outlines

A second pass of the same shader (one mesh, skinned once) pushes a copy of the mesh outward along a second set of
normals, smoothed so hard edges don't crack the line. Those normals are baked on import into a spare UV channel,
leaving the tangents free for normal maps. Width follows the camera's distance and field of view, can be painted per
vertex, and has a global multiplier.

## What exists now (0.9.0)

| File | What it is |
|---|---|
| `Shaders/AnimeCharacter.shader` | `Anime/Character`: passes ForwardLit (`UniversalForward`), Outline (`SRPDefaultUnlit`, Cull Front), ShadowCaster, DepthOnly, DepthNormals. No Meta pass (characters are not baked) |
| `Shaders/AnimeFace.shader`; `Shaders/Includes/Character/AnimeFace.hlsl`, `AnimeHead.hlsl` | `Anime/Face`: `Anime/Character`'s passes (no second band, emission or inside tone) with its form lit from a face map (`Editor/Face/`) round the head frame (`AnimeHeadFrame`): the light flattened onto the head's horizontal plane against the map's stored direction, lit where they face each other (Lambert round the horizon, **Face Shadow Bias**, **Face Shadow Softness** in degrees), dimmed by a light above or below (**Face Light Height**), blended by the map's face weight and **Face Map Strength**; without a map, a face weight or a head frame it shades as `Anime/Character`. Cast shadows, clouds and contact shading still apply. The head frame's values are per renderer, so the face leaves the SRP Batcher; one more texture read. `AnimeHead.hlsl` holds those values for the face and, later, the hair. The face also takes the front hair's shadow (`AnimeHairShadow.hlsl`, below) |
| `Shaders/AnimeHair.shader`; `Shaders/Includes/Passes/AnimeHairDepthPass.hlsl`; `Shaders/Includes/Character/AnimeHair.hlsl` | `Anime/Hair`: `Anime/Character`'s passes plus HairDepth (LightMode `AnimeHairDepth`: one over the eye depth, alpha-clipped and faded as the hair), and the angel ring round the head frame (group `ANIME_GROUP_HAIR`): a band at **Ring Height** on the head (the latitude of each point's direction from the head's centre, or its normal by **Ring Sphere Blend**, against the head's up tilted by **Ring Tilt**), **Ring Width**, sliding toward the view's band by **Ring Follows View**, drawn as strokes, one per strand round the head (**Ring Breakup Count**): its top edge fading up into the hair (**Ring Softness**), thin lines between strands (**Ring Strand Gap**), its lower edge breaking into strand tips of their own lengths (**Ring Breakup**: most short, a few long) and points (**Ring Breakup Shape**: square to sharp), crisp and anti-aliased (by default one soft streak on the head's sphere: Breakup and Strand Gap 0, Softness 1, Sphere Blend 1, Lift 1); the strands' randomness from the shared `Core/AnimeHash.hlsl` (the sky's stars use it too), **Ring Facing**, **Ring Outer Glow**, its colour (**Ring Colour**, the hair's hue by **Ring Hair Tint**, the light's by **Ring Light Colour**) times **Ring Strength** and the optional **Ring Mask**, capped at **Ring Brightest**, and **Ring Lift** (the hair's own colour brightened rather than light added, so it fades into dark hair; light hair wants a lower strength); added on the lit side only. No ring without a head frame listing the hair |
| `Shaders/AnimeEyes.shader`; `Shaders/Includes/Character/AnimeEyes.hlsl`, `Shaders/Includes/Passes/AnimeEyeMarkPass.hlsl`; `Runtime/Rendering/AnimeEyesOverHairPass.cs` | `Anime/Eyes`, for eyes and brows (lashes with the brows): `Anime/Character`'s look, no line or depth rim, Queue Geometry+10 (hair is +20). EyeMark (SRPDefaultUnlit) marks the stencil bit (**Eye Stencil Bit**, a dropdown of single bits, default Bit4 = 16: free in Forward and Forward+, URP's light stencil in Deferred, so pick another there) where they show and their own fringe is within **Eye Hair Distance** in front (from the hair depth); the hair depth feature then draws EyesOverHair over the marked pixels after the opaques, far to near so a nearer layer (lashes) blends over a farther one, keeping the target's alpha, blended by `AnimeEyesThrough`: **Hair Over Eyes** the fringe's least cover, opaque by **Eye Yaw Limit** and **Eye Pitch Limit** (degrees round and up or down, against the head frame), **Eye Hair Fade** before the distance, **Eye Thin Hair** and **Eye Thin Hair Need** (only where the fringe is thin: a ring of hair-depth reads round the pixel), **Eye Through Tint**. Never through another character's hair or anything else in front; without the feature, hidden as any opaque |
| `Shaders/Includes/Character/AnimeHairDepth.hlsl` | The hair depth's globals and reads, shared by the face's front-hair shadow and the eyes |
| `Runtime/Rendering/AnimeHairDepthFeature.cs`, `AnimeHairDepthPass.cs`; `Shaders/Includes/Character/AnimeHairShadow.hlsl` | The front hair's shadow: the feature draws every HairDepth pass in view before the opaques into `_AnimeHairDepth` (half resolution, or full with **Full Resolution**; cleared to 0, its own 16-bit depth buffer with no stencil), with `_AnimeHairDepthOn` and `_AnimeHairDepthSize`; every camera starts with it black and off, so a camera it skips (previews, reflections, a renderer without it) never reads another's. The face reads it at its point moved toward the light across the screen by **Hair Shadow Reach** (metres), shaded where hair is nearer by more than **Hair Shadow Bias**, over **Hair Shadow Softness**, by **Hair Shadow Strength**, and none from hair farther in front than **Hair Shadow Range** (another's, metres away); the four nearest texels compared and blended, so the edge is smooth across a texel. With no feature drawing on a camera, nothing is read. Game and Scene cameras; not XR |
| `Shaders/Includes/Core/AnimeProperties.hlsl` | The one `UnityPerMaterial` block every pass includes (SRP Batcher): a core plus feature groups a shader opts into in its `HLSLINCLUDE` (`ANIME_GROUP_BAND`, `_BODY`, `_EMISSION`, `_INSIDE`, `_RIM`, `_LINE`, `_GROUND`, `_FACE`, `_HAIR`, `_EYES`, `_COLOUR`; the code reading a group compiles only with it, and the shader's Properties list holds exactly its groups); its own extra properties through `ANIME_ENTRY_PROPERTIES`; the dynamic-branch keyword macros |
| `Shaders/Textures/AnimeNoise.png` | The pack's noise, baked by `Editor/AnimeNoiseBaker.cs` (Tools > Anime Shaders > Bake Noise Texture; our own code, deterministic, versioned): 1024 square, R value noise, G fbm, B distance to the nearest cell edge, A a value per cell, every channel tiling; held linear, uncompressed and mipmapped by `Editor/AnimeNoiseImport.cs` (label `AnimeNoise`) |
| `Shaders/Includes/Core/AnimeDirector.hlsl` | The light director's global properties, in two channels: the characters' and the world's (below); and the quality tiers' `_AnimeTierDrops` (a float holding the dropped features' bits) with its `ANIME_TIER_DROPS_*` tests |
| `Shaders/Includes/Core/AnimeColour.hlsl` | Group `ANIME_GROUP_COLOUR` (taken by `Anime/Character`, `Anime/Face`, `Anime/Hair`, `Anime/Eyes`, never the world's shaders): **Brightness** scales the shaded colour and **Saturation** moves it from its own grey (0 grey, 1 unchanged, above 1 richer), before the haze, so a shader can lift what it draws over what doesn't; a few ALU a pixel |
| `Shaders/Includes/Core/AnimeWorld.hlsl`, `AnimeClouds.hlsl`, `AnimeFog.hlsl` | The world's globals (published by a sky preset), the cloud field the sky and the cloud shadows share, and the haze that replaces URP's fog in the pack's shaders (below) |
| `Shaders/Includes/Core/AnimeSurface.hlsl` | The surface struct (with a form override and its weight: an entry shader's lit weight in place of the normal's; and a lit highlight added by the lit weight, as the hair's ring; zero for every other shader), base and emission sampling, alpha clip, the inside tone |
| `Shaders/Includes/Core/AnimeLighting.hlsl` | The ramp, cast shadows folded into it, the second band, additional lights, the rim, emission, ambient: `AnimeShade` |
| `Shaders/Includes/Passes/AnimeForwardPass.hlsl`, `AnimeShadowCasterPass.hlsl`, `AnimeDepthOnlyPass.hlsl`, `AnimeDepthNormalsPass.hlsl` | One file per pass: structs, vertex, fragment |
| `Shaders/Includes/Passes/AnimeOutline.hlsl` | The hull pass: baked-normal reconstruction, screen-consistent width, Z offset. Front faces culled; with **Line On Open Edges** (two-sided cloth, set through `AnimeMaterials.SetOpenEdges` or the inspector, which keep the hidden `_OutlineCull` in step) it draws from both sides, turns the hull's part toward the camera away so it sits behind the sheet, and pushes open-edge vertices outward in their sheet's plane by the same width, so hems seen face-on are lined. The Line Z Offset keeps the hull behind a curved sheet (cloth wants a few centimetres). Two coincident cloth layers read as closed and get no hem push |
| `Shaders/Includes/Core/AnimeFade.hlsl`; `Runtime/AnimeFade.cs` | The dither fade, and setting it from code: a coverage as the level in sixteenths (`AnimeFade.LevelFor`), written to a mesh or skinned renderer (`Apply`), which shaders read it (`ReadsFade`: those whose SubShader carries the tag `"AnimeFade" = "True"`, a project's own too) |
| `Shaders/Includes/Core/AnimeCustomClip.hlsl` | An entry shader's own clip (`ANIME_CUSTOM_CLIP`: it defines `AnimeCustomClip(float2 uv1)`, given the mesh's second UV set), called by every pass of the character, hair and eye shaders, the hair's depth and the eyes' mark with them; without the define nothing is added |
| `ANIME_EXTRA_UVS` (a define, read by `Passes/AnimeForwardPass.hlsl`) | With it the surface hook (`ANIME_CUSTOM_SURFACE`) also takes the mesh's second and third UV sets |
| `Runtime/AnimeShaderIds.cs` | Every global and material property name and id, the toggles, the keywords, the line's light mode, and the fade constants |
| `Runtime/AnimeMaterials.cs` | Setting a feature (its keyword and its toggle together), receiving shadows, the line pass on or off, the depth rim on or off |
| `Runtime/Rendering/AnimeRimFeature.cs`, `AnimeRimPass.cs` | The depth-edge rim's renderer feature and its render-graph pass (below) |
| `Runtime/Rendering/AnimeSunShafts.cs`, `AnimeSunShaftsFeature.cs`, `AnimeSunShaftsPass.cs`; `Shaders/AnimeSunShafts.shader` | The sun shafts: the volume override, the renderer feature, its render-graph passes and their shader (below) |
| `Shaders/Includes/Passes/AnimeRimPass.hlsl` | The rim pass: the scene depth read past the line along the normal, the threshold, the light-facing mask |
| `Editor/OutlineNormalBaker.cs` | The import-time outline normal bake: smoothed normals in tangent space (UV3.xyz) and each open edge's outward angle (UV3.w), vertices welded on a grid relative to the mesh's size (so a centimetre export bakes as one in metres) |
| `Editor/ShaderDefaults.cs` | Sets the pack shaders' default textures (the noise, the neutral detail map) in every pack shader declaring the property, keeping their other defaults |
| `Editor/ShaderCompileCheck.cs` | `Failures(shader, keywordSets, platform, target)`: compiles every pass, vertex and fragment, of any shader for one graphics API and build target and names each failure (shader, pass, stage, keywords, errors); general, so a project can hold its own shaders to the same check. The pack's `PlatformCompileTests` use it |
| `Editor/DataTextures.cs`, `Editor/DataSampling.cs` | Textures that hold data: written as labelled PNGs or half-float EXRs, held by their import rule to linear, alpha-as-data settings, sampled as each needs (`DataSampling`: mipmapped and trilinear; point-sampled without mips for ids and codes; bilinear, clamped, no mips for a map laid once over a mesh's UVs); a source file's cached content hash for "out of date" (the noise's, the detail maps', the stone maps' and the face maps' rules all use it) |
| `Editor/Detail/` | Detail sets (below): `AnimeDetailSet` (the asset), `AnimeDetailSetEditor` (Pack, out of date, video memory), `DetailMath` (the packing as pure image maths), `AnimeDetailPacker` (the sources read from disk, the map written and recorded, the neutral map), `AnimeDetailImport` (the labels `AnimeDetail` and `AnimeStones`), `DetailImage`, `DetailSources`, `DetailSettings`, `NormalConvention`; `Stones/`: `StoneMath` (finding the stones as pure image maths), `StoneSettings`, `StoneMap` |
| `Editor/Director/` | `LightGroupDrawer`: a light set's group as a foldout, its values greyed while its Overrides switch is off |
| `Editor/Face/` | Face maps (Create > Anime Shaders > Face Map): `AnimeFaceMap` (the asset: a face mesh, size, smoothing, sphere blend, gutter; the baked map and what the bake found), `AnimeFaceMapEditor` (Bake, out of date, video memory, warnings: few texels across the face, overlapping or mirrored UVs, a face not facing the root's +Z, a lost label), `FaceMapMath` (the bake as pure maths: each face triangle drawn into UV space with its horizontal normal in the model's space, smoothed within each UV island and never across one, normalised, near-vertical texels given their neighbour's direction, each island padded; R and G the direction, B the face weight, A coverage), `AnimeFaceMapBaker` (out of date by the model's file and import settings and the map's settings; refuses a mesh with no model, no skin weights, no Read/Write; the mesh read from its model at rest, turned into the root's space, its face weight its skin weight to the humanoid head and the bones below; the EXR written beside the asset), `AnimeFaceMapImport` (label `AnimeFaceMap`: linear, uncompressed, clamped, no mips), `FaceMapSource`, `FaceMapSettings`, `FaceMap` |
| `Shaders/Textures/AnimeDetailNeutral.png` | The neutral detail map (shade 0.5, mask 1, flat normal): the ground's default, so a layer with no set renders as its palette's middle (Tools > Anime Shaders > Make Neutral Detail Map) |
| `Shaders/AnimeWorld.shader`, `AnimeGround.shader`, `AnimeSky.shader`; `Shaders/Includes/World/` | The world's shaders and the ground's and sky's own code (below). `AnimeFieldColour.hlsl` holds the ground's painting (layers, reads, patch tint, circle and bare-earth weights) and a vertex-safe `AnimeFieldAtRoot` (the field's far colour and whether something grows there) for grass to read the same values |
| `Runtime/Blocks/` | `AnimeBlocks` (every owner's values on each renderer slot written as one property block, so no writer wipes another's; a slot no one holds goes back to no block; a destroyed renderer's slot is dropped as an owner lets go, and the store empties as play starts), `AnimeBlockValues`, `IAnimeBlockOwner` |
| `Runtime/Character/` | `AnimeHeadFrame`: the head's centre, forward, right and up (the model's own front and up at rest: the character root's forward and up, carried through the bind pose by the head bone, whatever the bone's or the mesh's axes; Blender's meshes import turned from their root) measured each frame, after animation and cloth, and written into the face, hair, eye and brow renderers' blocks once it changes, just before a camera that can see one of them draws (its layers, scene and view), so a hidden figure pays only the measuring (`Refresh` measures and writes now, for a body posed offscreen); it tries once more after everything woke and warns once if it found no head; Reset lists the children with face, hair or eye materials; gizmos in the Scene view. Its Inspector (`Editor/Character/AnimeHeadFrameEditor`) warns when it found no head, lists nothing, or lists a renderer that reads no head frame |
| `Runtime/Director/` | The light director (below): `LightSet` (the asset) and its groups (`LightGroups.cs`), `AnimeLightDirector` (the stack and the one writer), `LightLevel`, `LightToken`, `LightArea` (an interior's light), `AnimeLightExempt` (a camera keeping its own light) |
| `Shaders/Foliage/AnimeGrass.shader`; `Shaders/Includes/Foliage/AnimeGrass.hlsl` | `Anime/Grass` (below): ForwardLit, DepthOnly, DepthNormals and the field's BakeGround, lit per vertex; the include holds the thinning, growth and bending the passes share |
| `Runtime/Wind/`; `Shaders/Includes/Wind/AnimeWind.hlsl`; `Editor/Wind/` | The wind (below): `WorldWind` (the one writer of the wind's globals), `WindSettings` (the asset), `WindGust` (a hold scaling the gusts), `WindMath` (the step, the wraps, the gust field's period); the include shaders read it through; the two inspectors' warnings; `WindBender` (a body that parts grass) and `WindBenders` (the registry: 12 body slots, 8 push slots), read through `Includes/Wind/AnimeWindBenders.hlsl` |
| `Shaders/Ambience/AnimeMotes.shader`; `Shaders/Includes/Ambience/AnimeMotes.hlsl` | `Anime/Motes` (below): drifting dust or faint glowing points in a box round the camera, one unlit-or-lit transparent pass |
| `Runtime/Ambience/` | `Motes/`: `MoteMeshBuilder` (N seeded quads, 24 bytes a vertex), `MoteRow` (a layer as data), `MoteLayer` and `MoteLayers` (drawn rows), `MoteBox`. `Emitters/`: `AmbienceEmitter` (the base of `MoteBox`, `SmokeSource` and `LightShaft`: hidden renderers built on enable, moved on unscaled time), `HiddenRenderer` (one of them: its own mesh, the shared material itself), `RibbonMeshBuilder`. `Places/`: `AmbienceProfile` (mote rows and per-sky rows), `AmbienceArea` (another profile inside a box). Beside them `AmbienceDirector` (a renderer a row, the wind, sky and holds applied), `AmbienceHold` (quietens it until disposed), `AmbienceRenderers` (every renderer all of these make, for whatever must hide them from a camera) |
| `Shaders/Ambience/AnimeSmoke.shader`; `Shaders/Includes/Ambience/AnimeSmoke.hlsl` | `Anime/Smoke` (below): a two-tone ribbon of smoke |
| `Shaders/Ambience/AnimeLightShaft.shader`; `Shaders/Includes/Ambience/AnimeLightShaft.hlsl` | `Anime/Light Shaft` (below): a soft shaft of sunlight |
| `Shaders/Includes/Ambience/AnimeAmbienceCommon.hlsl` | What motes, smoke and shafts share: the ambience's globals, the light on a speck, its fog, the scene's depth |
| `Runtime/EnabledStack.cs`, `Runtime/MadeObject.cs` | Which of several switched-on instances acts (the wind, the ambience); destroying what the pack made, in play or not |
| `Runtime/AreaBox.cs` | Whether a point is in an area's box, shared by `LightArea` and `AmbienceArea` |
| `Editor/Ambience/` | The ambience inspectors and their warnings |
| `Runtime/Foliage/` | The grass's data and meshes: `GrassSettings` (the asset: template material, tufts, blades, chunk size, thinning, seed; `ChunkCeiling` for a chunk's tufts and memory) and `GrassMeshBuilder` (one chunk, a `GrassBuild`, to one seeded mesh of blade tufts in the order of their own random, never saved, with its `GrassTufts`: what each is, for thinning; its vertex layout, 32 bytes with no normal, is in its doc comment), `GrassStanding` and `GrassChunk` (which tufts a chunk draws at a distance), `GrassGroundMap` (the baked ground), `GrassField` (a field over the ground, centred on its object: its chunks built when it is switched on, in the Editor too, hidden and never saved, drawn with a copy of the settings' template carrying the ground material's values; ground height by a ray down against chosen layers; an optional readable density mask), `GrassClearing` (a disc or box with a soft edge where no grass grows) and `GrassMaterial` (the settings' thinning written to the material); inspectors in `Editor/Foliage/` warn of a missing or wrong template or ground and show a chunk's tufts and memory |
| `Runtime/Sky/` | `SkyPreset`, `SkyState` (everything a preset sets, held once), `SkyRidge`, `SkyApply` (the one writer), `SkyPresetApplier`, and the shipped presets in `Presets/` (Day with its light, `DayLight`) |
| `Editor/Inspector/` | The material inspector for every pack shader (`AnimeShaderGUI`, below): the layout read from the shader (`InspectorLayout`, the four markers in `LayoutDecorators`), section bars (`SectionBar`), the look row (`LookRow`), the ramp and lit ball (`RampPreview`, `MaterialPreview`), the warnings under a setting (`InspectorWarnings`), the tooltips (`Tooltips`, `Tooltips.txt`) |
| `Editor/Looks/` | Looks in the Editor (`AnimeLooks`: Extract, Update, Apply, Revert, what differs, the link a material follows) and a look's own inspector |
| `Runtime/Looks/` | `AnimeLookPreset`, a look; applied by `AnimeMaterials.ApplyLook` (scripts can apply one in play), which keeps keywords and passes in step (`SyncDerived`) |
| `Looks/` | A neutral Default look per shader |
| `Runtime/Quality/` | Quality tiers (below): `AnimeQualityTiers` (the asset: what each pipeline asset drops), `AnimeTierDrop`, `AnimeTiers` (the one writer of `_AnimeTierDrops`) |
| `Runtime/WarmUp/` | The shader warm-up (below): `AnimeTrace` (records a trace in a build), `AnimeWarmUp` (warms the running API's trace, all at once or a few states a frame) |
| `Editor/WarmUp/`, `Editor/Quality/` | `AnimeTraceTools` (merging a recording into a trace; a trace's shape, to tell a traced shader that changed); `AnimeTiersEditorBoot` (hands `AnimeTiers` the project's one tiers asset in the Editor) |
| `Tests/Editor/` | `Support/` (in `Stage/`, `World/` and `Sources/`: `LitStage`: a preview scene, camera and light rendering into a linear float target; `MadePipeline`: a URP asset made for a test with given features, swapped in and always put back; meshes, materials with colours as the shader reads them, frame reads, source readers, the director's globals and the world's globals held neutral (`WorldGlobals`; every stage holds them), a sky preset made field by field (`MadeSky`), a volume only the stage camera sees (`MadeVolume`), the finite scan, the batcher check), `Shader/` (passes, batcher, names and constants, every platform's compile, and `Probe/`: an entry shader adding its own property, one through the surface hook, and one with its own clip), `Inspector/` (the feature map, the preview against a render), `Character/` (the block store, the head frame, the face against Lambert round the horizon, the front hair's shadow, the angel ring, eyes through their fringe), `Face/` (the face map's bake on made faces, against Lambert; its import and hash), `Look/` (tones, band, rim, director, cast shadows, cloud shadows, contact shading, inside tone, fade, the surface hook, an entry shader's own clip; `Screen/`: the depth rim, the sun shafts), `Ambience/` (the motes, the director and its areas and holds, smoke, light shafts), `Wind/` (the wind: travel, wraps, sky direction, ownership, gust holds, no allocation, the include on every API), `World/` (the noise, world UVs; `Ground/`: the detail packer and its import, the ground; `Sky/`: the sky, its ridges and clouds, the haze, presets), `Outline/` (the line, the baker). `Foliage/GrassMeshTests` covers the grass meshes on made settings, set through `Support/Data/SerializedFields` |

A thin entry shader (face, hair, world, or a project's own with extra passes) includes the same files, declares its own
pragmas, and calls `AnimeShade`; it adds nothing else to the lighting. Its own material properties go in through
`ANIME_ENTRY_PROPERTIES` (defined in its SubShader's `HLSLINCLUDE`), its own textures are declared after the core is
included, and its `Properties` block repeats the character shader's whole list before its own: the SRP Batcher refuses a
shader whose per-material variables are not all declared there (ShaderLab cannot include a `Properties` block). The
tests' probe shader (`Tests/Editor/Shader/Probe/`) is the pattern.

### The look

Two tones from an analytic ramp: the lit tone is the base colour times the light, the shadow tone the base colour times
`_ShadowTint`. The ramp runs on a half-lambert value; `_ShadowThreshold` 0.5 puts the terminator at N.L = 0 and
`_ShadowSoftness` is the width of the smoothstep. The main light's cast shadow is a second weight with its edge where
the shadow map crosses one half, as hard or soft as the ramp, joined to the tone by `min`; `_CastShadowStrength` blends
it in linearly (0.5 lands halfway between the tones), and URP's own fade toward the shadow distance lowers that strength
smoothly. *Shadow The Whole Body* (`_ANIME_BODY_SHADOW`, a dynamic branch, off by default as every toggle) reads that
shadow once per renderer instead of per pixel: at its bounds' centre moved `_BodyShadowReach` metres toward the light,
outside the body, so a hat, hair or an arm never shades it and nothing crawls as it animates, while scenery between it
and the light still does; the body then fades into shade with the shadow map's own filtering. Under screen-space
shadows it falls back to the surface. Additional lights cast their shadows when the pipeline gives them. Additional lights go through the same ramp
at `_ExtraLightStrength`, capped by `_ExtraLightCap` (a toggle, off by default). The rim is a fresnel band. Emission is
added after the tones and is never darkened. On `Anime/Eyes` (the emission vertex mask group,
`ANIME_GROUP_EMISSION_VERTEX_MASK`), **Mask By Vertex Colour** (`_EmissionVertexMask`, a float, off by default) multiplies
the emission by one vertex colour channel (**Mask Channel**), so only marked vertices glow (one eye of two); no keyword,
one interpolator, only in that shader. Ambient is the probe's average, or the director's tint, added gently to the
shadow tone.

### Keywords (forward pass)

Static material keywords (variants, `shader_feature`): `_NORMALMAP`, `_RECEIVE_SHADOWS_OFF`, `_ALPHATEST_ON`,
`_ANIME_EXTRA_LIGHTS`. A build keeps only the variants some material in it uses, so a feature switched on at runtime
needs a material in the build with it on; set a feature with `AnimeMaterials.SetFeature` (its keyword and its toggle
together: setting a toggle's float alone does not change the keyword).
Dynamic branches (no variants): `_ANIME_BAND2`, `_ANIME_RIM`, `_ANIME_EMISSION`, `_ANIME_EMISSION_MAP`,
`_ANIME_INSIDE_TONE`, `_ANIME_INSIDE_FADE`. Outline pass: `_ANIME_OUTLINE_BAKED`, `_ANIME_OUTLINE_VCOLOR`,
`_ANIME_OUTLINE_BASETINT`, `_ALPHATEST_ON`. Scene keywords as URP's Lit has them, fragment-only where the vertex stage
doesn't read them (main light shadows, soft shadow quality, additional lights and their shadows, Forward+, light layers,
rendering layers, fog): about 2560 fragment combinations before the render pipeline strips what its assets never use,
times at most 16 material combinations. Not supported: GPU instancing, lightmaps, reflection probes, decals, vertex
lights, light cookies, LOD cross-fade, and a motion vectors pass (object motion blur and TAA would see characters as
still).

### Two-sided cloth and the inside tone

Set `_Cull` to Off. Back faces (`FRONT_FACE_TYPE`, correct on mirrored rigs) are lit from their own side with the normal
flipped. With the inside tone on, the back face's base colour is tinted by `_InsideTint`, its saturation scaled by
`_InsideSaturation` and darkened by `_InsideDarken`; the fade option ramps that from 0 to full along the U or V axis
between `_InsideFadeStart` and `_InsideFadeEnd`. The shadow caster, depth and depth-normals passes follow `_Cull`.

### The depth-edge rim

Add **`AnimeRimFeature`** to each URP renderer that should show it (Forward or Forward+; the camera depth texture on,
which the feature asks for). It draws, after the skybox, every opaque material whose `AnimeRim` pass is on, additively
over the camera colour, reading URP's own depth copy (scenery and every body), so no extra target and no prepass; the
pass is enqueued every frame and draws nothing where no such body is in view. Each pixel reads the depth past the body's own line, `_RimDepthWidth` pixels (at
1080p, held on screen to the line's far distance, then thinning, never under one pixel) along its normal; where it is
farther than `_RimDepthThreshold` metres (scaled up past 10 m) the pixel takes `_RimColor` times `_RimStrength` (by **Depth Rim Blend**: Add adds it as light; Brighten multiplies the colour beneath by one plus it, so the part's own colour brightens and the Rim Colour is a tint), faded
by how much the edge faces the light (`_RimLightMask`). Turn it on with **Use Depth Edge Rim** or
`AnimeMaterials.SetRimDepth` (the switch and the pass together, so a material without it costs nothing). A body whose Rim Strength is
0 shades no pixel: the rim's vertices are collapsed, so a material can keep the pass on for a property block to raise
later, at the cost of its draw call. A fading body takes no rim; a camera whose renderer lacks the feature draws none. XR single-pass is not handled. The fresnel rim
(**Use Fresnel Rim**) is the forward pass's own and needs no feature.

### The world: `Anime/World`, `Anime/Ground`, `Anime/Sky` and sky presets

- **`Anime/World`** (buildings and props): the core with the band and emission groups; cast shadows per surface; no
  line, rim or fade (`ANIME_NO_FADE`: no clip, so tile-based GPUs keep early depth rejection); **Base Map In World XZ**
  tiles the base map by metres (its tiling and offset per metre), so a large plane needs no UVs.
- **`Anime/Ground`** (the ground group, through `ANIME_CUSTOM_SURFACE`): two layers with the same settings, the
  **Field** and, inside an optional disc (centre x, centre z, radius, edge wobble; radius 0 for none), the **Circle**.
  Each is painted from a packed detail map in world XZ (its tile size in metres): the map's shade picks a colour between
  the layer's **Dark** and **Light**, or its **Second** pair where the map's mask is off (blended in a perceptual space),
  optionally in **Shade Steps**; its normal tilts the surface by **Normal Strength**; **Break Up Tiling** blends a second
  read at another scale and angle by the noise, keeping the contrast, so a large field shows no repeat. The baked noise
  adds soft patches (**Patch Strength**) and bare earth on the field; the field's **Patch Tint** (its alpha the strength;
  its own scale, cover and softness) gives broad patches the tint's hue at the colour's own brightness. Reads: the noise
  once (twice with a patch tint), then only the layer that shows (once, or twice with break-up): 2 a pixel inside the
  circle, 3 outside, up to 5 on the edge band, and one point read of a layer's stone map while it varies stones
  (**Stones**, below); the reads sit
  in branches with their gradients taken before them, each map with its own sampler; the steps, painting and tilt run
  after (branching the reads measured about 5% faster than reading every layer everywhere). Far off
  (**Detail Fade**) the normal flattens and the steps smooth; the shade is left to the mips, which settle on each map's
  mean of 0.5. Shade Steps are whole numbers; an Edge Softness or Tile Size of 0 is held to a small minimum. The
  depth-normals pass keeps the geometric normal (screen-space effects don't see the detail); the alpha clip runs after
  the surface hook. The material inspector warns under a detail slot holding a texture that is not a packed map,
  and under a stone map slot that is empty while Stone Shade or Mix is up, or holds a texture that is not a stone map.
  Breaking change from 0.1.0's procedural ground: its grass, stone and grout properties (and their ids) are gone.
- **Detail sets** (Create > Anime Shaders > Detail Set): a photo-scanned surface's colour and normal maps, and
  optionally its occlusion and a mask (read from their files' bytes, so their import settings never matter; OpenGL or
  DirectX normals), packed by **Pack** into one map beside the set: R the shade (the colour's brightness, softened by
  **Soften**, a percentage of the tile so it looks the same at any resolution, darkened by occlusion by **Occlusion
  Weight**, stretched over 0..1 and curved to a mean of 0.5), G the mask, B and A the normal's X and Y. Every step
  wraps, so a tiling set packs to a tiling map. The Inspector says when the packed map is out of date (a hash of the
  source files' bytes and the settings), what it costs in video memory, and warns above 2048 square (a 2K map packs in
  seconds; the import rule's version, if raised, reimports every texture in the project). The packed map is held linear, compressed at high quality, mipmapped and repeating by its
  label. Its four channels compress worse than one: measured on two scanned sets (BC7 and ASTC 4x4 alike), a
  smooth stone keeps about 3° of normal and 4 of 255 shade levels, a noisy grass about 9° and 11; a set that needs better
  can be packed without its mask, or its normal split out (not built).
- **Stones** (a detail set's Stones section, for any tiled set whose joints are darker in its occlusion: paving, tiles,
  bricks, flagstones): Pack also writes a **stone map** beside the set (`<set>_Stones.png`, 512 square, 1 MB,
  uncompressed, point-sampled, no mips, label `AnimeStones`). The stones are found at the occlusion's own resolution
  (thin joints vanish when averaged down): **Stone Blur** (percent of the tile) so pitting doesn't split a stone,
  **Stone Threshold** (above it stone, below it joint), the tile seen as a torus so a stone cut by the tile's edge is one
  stone, pieces under **Stone Min Size** joined to a neighbour, every joint texel given its nearest stone, a stone that
  wraps onto itself or spans the whole tile dropped. Each texel holds R its stone's value (1 to 255) and G a code for
  the tile holding the stone's centre relative to the texel's own copy (each axis -1, 0 or 1; 0 none): exact, so both
  pieces of a stone across the tile's edge agree. The Inspector shows the stone count and warns with no occlusion, no
  stones, or over 400 (pitting splitting them). Turning Stones off removes the map. On the ground: the layer's **Stone
  Map**, **Stone Shade** (each stone's shade moves by up to this) and **Stone Mix** (that share of stones painted with
  the layer's Second pair, which a mask also uses). The shader hashes the stone's home tile with its value, so every
  stone on the floor differs and the tile stops repeating; the variation fades in the joints (below the layer's **Stone Joint**
  shade, over a fixed width), with
  distance (Detail Fade) and where Break Up Tiling blends a second read. Cost: one point read and an integer hash a
  pixel, only on a layer with Stone Shade or Mix above 0; nothing otherwise. To use it on another texture: give its
  detail set the occlusion map, tick Stones, Pack, read the count against the stones you see (raise the blur if it is
  far above, raise the threshold if neighbours merge), then set the layer's Stone Map, Shade and Mix.
- **`Anime/Sky`** (the skybox): the gradient; the **cloud field** where the view ray meets its plane (a world plane at
  the clouds' altitude, so they parallax with the camera; two reads of the noise that never line up, so the field never
  repeats; drawn shapes with an anti-aliased edge and one shade band
  away from the sun; the same field the ground's cloud shadows read); stars at night (a field of its own: at most one star a cell of **Star Scale**, anywhere in it, its own brightness,
  kept by **Star Density**, its radius **Star Size** as a share of a cell, so none lines up); the sun's halo and disc where the
  main light points (or the director's override); the haze at the sky's distance; and up to three **ridges** of hills on
  the horizon, drawn analytically (no texture), farthest first, each hazed at its own distance, lit softly along its
  line where it faces the sun, hiding the sun behind it, its foot dissolving into the haze over the sky (the **mist**:
  how high it reaches and how thick, in the preset), so the far ground meets the hills softly. Everything but the disc stays under **Brightest Sky**. Every
  noise read is in uniform flow.
- **Cloud shadows** (`Core/AnimeClouds.hlsl`, in the lighting): the cloud field read where the ray toward the sun meets
  its plane, so a shadow lies under its cloud; it dims the lit tone toward the shadow tone softly (by the cloud's own
  edge, not the ramp; not faded by the shadow distance); a body reads it once at its body-shadow point; a material's
  **Cloud Shadow** sets how much it takes; none within the preset's clear radius round the camera, so the action there never
  changes light; the sky's ridges take it where they stand. Behind the global dynamic branch `_ANIME_CLOUD_SHADOWS`
  (on while a preset has cover and strength): off costs nothing, on one noise read a pixel.
- **Contact shading** (the lighting): URP's screen-space ambient occlusion, when a renderer has its feature, through the
  tone step: the occlusion below a material's **Contact Threshold** turns the lit tone to the shadow tone (a crisp shade
  where things meet, never a smudge), and it dims the ambient; both by the material's **Contact Shading** (low on
  characters by default, so they read bright; full on the world). The forward passes compile `_SCREEN_SPACE_OCCLUSION`;
  the renderer's SSAO settings (intensity, radius) decide how deep the occlusion runs, the threshold where it shows.
- **Sun shafts** (`AnimeSunShafts`, a volume override: Add Override > Anime Shaders > Sun Shafts; drawn by
  **`AnimeSunShaftsFeature`** on the renderers that have it): at half resolution, the sky brighter than **Threshold**
  (near the sky's bloom ceiling: the sun and its hottest glow, so clouds and bodies crossing it break the light into
  rays), where all four depths under a texel are the far plane and weighted by **Reach** round the sun on screen, blurred
  toward the sun twice (**Length**, **Decay**, **Samples**), added before the post in the sun's colour times **Tint** and
  **Intensity**, faded by the sun's angle from the view. Nothing is recorded at intensity 0, with the sun behind, or on a
  camera with post-processing off (menu figures, portraits). Base Game and Scene view cameras only; none with MSAA or in XR.
- **The haze** (`Core/AnimeFog.hlsl`): distance and height fog in the horizon colour, glowing toward the sun, applied
  per pixel by the pack's forward and outline passes in place of URP's fog while a preset turns it on (the global
  dynamic branch `_ANIME_ATMOSPHERE`); exact on orthographic cameras and transparents; off, URP's fog as before. The sky
  reads it at the sky's distance and each ridge at its own, so far ground, ridges and sky meet.
- **Sky presets** (`SkyPreset` assets: Day, Golden Hour, Dusk, Night in `Runtime/Sky/Presets/`): one `SkyState` each:
  the sky's colours, the sun, the cloud field (cover, size, simplicity, softness, altitude, drift, shade, shadow
  strength), the ridges, the stars, the ambient (Trilight), the **shade** (a tint multiplying every pack material's
  shade tone, white by day, darker and cooler for a low or absent sun so shade stays below the dimmer light and cast
  shadows still read as shadow; the director's shade change multiplies on top) and the haze (start, density, base height
  and falloff, most opacity, the glow toward the sun, the sky's distance). `SkyApply.Apply` is the one writer: the sky material, the sun
  light, the scene's render settings (reflections off; URP's fog set to the haze's colour and reach for shaders outside
  the pack) and the **world's globals** (`AnimeShaderIds.World`: the cloud field, the haze, the clouds' noise and two
  keywords, the shade tint). **`SkyPresetApplier`** applies one on enable in Edit and Play Mode; no preset (Authored) leaves the scene
  alone; in Edit Mode it writes the sky material itself, in Play Mode a copy (the material stays as authored) and
  switched off it puts back everything it changed, the sun and reflection included; switched off in either mode it
  clears the world's globals; only the applier enabled last clears or restores, so a scene change leaves the new
  scene's sky alone. Applied between moments of play, never during one. A preset's **Light** (a `LightSet`) is the
  director's base light: the applier that owns the sky pushes it and removes it when switched off.

### The light director

A **`LightSet`** (Create > Anime Shaders > Light Set) holds a light for the characters and one for the world, in
groups, each with its own **Overrides** switch; a group switched off leaves what lies beneath. The characters':
**Direction** (yaw and pitch toward the light, world space, and how much of it replaces the scene's light),
**Colours** (light and shadow, multipliers: white changes nothing), **Ambient** (a colour and how much it replaces the
probe's) and **Strengths** (cast shadow, rim and line width, multipliers). The world's: Colours, Ambient, its cast
shadow, and **Sky** (the sky and the haze together, so far ground still meets the sky: its **Brightness**; a **Cover** of
cloud raised toward overcast, a floor on the preset's own, thickening a sky that has clouds (a preset with cloud noise), the far ground's cloud shadows
following where the preset casts them; a **Tint** the sky,
its clouds and the haze take, its alpha 0 leaving a lower light's tint; and **Rolls Over**, the seconds a change of sky
eases in and out over, on real time (or the clock a game gives as `AnimeLightDirector.SkyClock`, to keep step with a recording), so a storm gathers and clears instead of snapping), adjusting the sky preset's
light, never its direction (the sun's angle is the preset's).

**`AnimeLightDirector`** keeps the lights pushed (`Push(set, level)` returns a `LightToken`; disposing it removes that
light, and disposing again or late does nothing; pushed with `leavesOver`, it eases out over those seconds from what was
shown, sky and all, for a light that goes where nothing cuts, and another change of light meanwhile takes over at once).
Each group comes from the highest light switching it on; levels are
**Base** (a sky preset's, pushed by its applier), **Area** (a `LightArea`) and **Shot** (a project's, a cut in a
sequence); at one level the later push wins. It writes the globals only when a light is pushed, removed or edited
(`Changed`, called by the set's `OnValidate`), and while the sky eases or a light leaves (`SkyEase`, `EaseRun`: each frame before rendering, and the
Editor's update outside Play Mode, only until it settles; a change eases over the longer of the old and new skies' Rolls
Over, from wherever the sky is); clearing and isolating put the sky at rest at once (asked during a suspension, once it ends); a suspension writes no
light meanwhile, the ease keeping its clock. It zeroes them on a domain reload and as Play Mode starts.
`Suspend()` (or `BeginSuspend`/`EndSuspend`) renders with no director light until the last scope ends, for offscreen
stages; `Isolate()` sets the lights aside and starts with none, putting back those not removed meanwhile, for tests.

A **`LightArea`** (a box) pushes its set at Area while what it tracks (empty: the main camera) is inside, and removes
it once that is past the box by its **Edge Margin** or as it is switched off (Play Mode). An **`AnimeLightExempt`** on a
camera renders that camera with no director light (a figure framed on its own, a portrait).

Never set, every global is zero and means no change. Names and ids in `AnimeShaderIds.Director`. The character shaders
read the characters' channel; a shader defining `ANIME_DIRECTOR_WORLD` in its `HLSLINCLUDE` (`Anime/World`,
`Anime/Ground`) reads the world's. The haze, the sky and cloud shadows take the real sun's direction; the haze and the sky take only the world's Sky brightness.

| Global | Encoding |
|---|---|
| `_AnimeDirectorLightDirection` | Characters only. xyz: world direction toward the light; w: weight 0..1 (0 = the scene's main light). Steers tones, rim and additional lights; cast shadows still come from the real light |
| `_AnimeDirectorLightColor`, `_AnimeDirectorWorldLightColor` | rgb: light colour multiplier minus 1 |
| `_AnimeDirectorShadowColor`, `_AnimeDirectorWorldShadowColor` | rgb: shadow tone multiplier minus 1 |
| `_AnimeDirectorAmbient`, `_AnimeDirectorWorldAmbient` | rgb: ambient colour; w: weight 0..1 of replacing the probe's ambient |
| `_AnimeDirectorScalars`, `_AnimeDirectorWorldScalars` | x: cast shadow strength multiplier minus 1; y: rim and z: line width multipliers minus 1 (characters only); the world's y: the sky's and haze's brightness multiplier minus 1, read by the sky and by the haze in every pack shader; w: reserved |

### The wind

One **`WorldWind`** in a scene, holding a **`WindSettings`** (Create > Anime Shaders > Wind Settings: steady strength in
metres a second, what a gust adds, a gust's size, the sway rate, and a direction used only with no sky). It blows the
way of the current sky preset's cloud wind (`SkyPresetApplier.Current`), so clouds and ground agree. Only the one
enabled last writes; switched off, it clears its globals (still air) and the one enabled before it writes again.

It moves on unscaled time (a freeze, a slow or a pause leaves it drifting; clouds stay on game time), a frame's step
held to `Time.maximumDeltaTime`, and a capture's fixed step while frames are captured. It integrates in double precision
and wraps every offset at that consumer's own period, so no shader reads an unbounded clock:

- **Shaders** include `Includes/Wind/AnimeWind.hlsl`: `AnimeWindGust` (one read of the caller's noise, mip 0),
  `AnimeWindSpeed` and `AnimeWindSway` (whole-number rates only). No keyword, no variant.
- **Code** asks `Offset(period, share)` for how far the wind has carried something of its own period.
- **`PushGust`** scales the gusts until the hold is disposed; several holds multiply.

### Grass

`Anime/Grass` draws `GrassMeshBuilder`'s blade tufts on an `Anime/Ground`. Copy the ground material's values into the
grass material (`CopyMatchingPropertiesFromMaterial`): its hidden settings are the ground's, so each blade takes the
field's colour at its root (`AnimeFieldAtRoot`), is lit in the ground's two tones and grows nowhere in the circle or on
bare earth. Its own settings: tip lightness, blade jitter, how the wind bends and sways it, and how it thins (survivors
widen and shorten, then fade out; blades at the camera shrink; a quality level may drop a share). No look presets.

Everything is worked out in the vertex shader, so its cost goes with vertices. A `GrassField` keeps both down. As it
builds it bakes the ground's answer at every tuft into a small half-float map (8 bytes a tuft; `AnimeFieldAtRoot` run by
the `BakeGround` pass), so a standing vertex reads that texel, the gust while the wind blows, the shadow map once and the
cloud noise twice; the depth passes read the texel and the gust. Before each camera draws, each chunk draws only the
tufts that can stand at its distance and tier (tufts are ordered by their own random, so those are a leading run), and a
chunk past the thinning is not drawn. The map is baked again if the device loses it and when the field rebuilds, which
an edit to the ground or the template material in the Editor causes; after reimporting a ground texture press Rebuild. A mesh drawn
with a material nothing baked asks the ground at every vertex, as before. It casts no shadow, takes no additional
lights, contact shading or soft shadows, and receives no shadow under screen-space shadows. Chunks must stand
unrotated and unscaled. Warm the three drawing passes and `BakeGround`.
The whole field is built and held whatever is in view and whatever the tier: a tier that thins it draws fewer tufts, never
builds fewer. The inspector shows what a field holds; cover a large place with several. The ground is looked for 50 m above
and below the field.

**Parting round bodies.** A **`WindBender`** (radius, centre offset) on anything that walks, and `WindBenders.Push`
(position, radius, strength, seconds and, if it should come on over a moment, a rise) for a blow, bend blade tips away from them and a little down; roots stay put, and
grass more than 0.3 m under or over a sphere is left alone. A `WorldWind` in the scene publishes them once a step, so
without one nothing parts. 20 slots: 12 bodies (the nearest the main camera when there are more) and 8 pushes (they
fade on unscaled time). A push within half the radius of one still alive renews that one, from the level it is at and never
weaker, smaller or shorter, so a flurry on one spot takes one slot and, with a rise, never jumps; elsewhere, with every slot taken, the oldest is
replaced. No keyword: the vertex shader loops only over the slots in use.

### Motes

Make an **Ambience Profile** (Create > Anime Shaders > Ambience Profile) with mote rows: each an `Anime/Motes` material
(colour, alpha, **Glows**, softness) and the layer's count, box, size, drift and wander, which replace the material's.
Put an **`AmbienceDirector`** in the scene with it as the base profile. An **`AmbienceArea`** (a box) swaps in another
while what it tracks is inside. A profile's **sky rows** set, for a `SkyPreset`, the share of lit and of glowing motes,
the gusts' multiple and the glow's colour (`_AnimeAmbience`, `_AnimeAmbienceGlow`; unset changes nothing).
`_AnimeAmbience` is x: one minus the lit motes' share, y: the glowing motes', z: one minus the smoke's strength, w: the
light shafts'. Holds scale all four and the gusts; sky rows scale motes, glow and gusts only. Smoke and shafts never go
below the director's **Smoke When Hushed** and **Shaft When Hushed**, and keep moving.
A timed `WindBenders.Push` (not a body) shifts motes near it away by up to **Pushed By Blows**, easing in and out.
`AmbienceHold.Push(level, easeSeconds)` quietens all of it until disposed: the lowest hold wins, eased on unscaled
time. Layers draw with the row's own material, so an edit to it shows at once. Switched off, the director draws nothing
and clears the globals; only the one enabled last draws, and once it goes the one before it takes over. To hide the
ambience from a camera, read **`AmbienceRenderers`** (`All`, `Made`): it lists every renderer motes, smoke and shafts make. Motes repeat every box round whatever camera draws them, drift in the `WorldWind` on its unscaled time (no
wind: they hang still) and wander in whole multiples of its sway rate. They fade near the lens, at the box's faces and
into surfaces (**Depth Fade**, which needs the pipeline's depth texture; 0 reads none), and are never drawn smaller than
**Least Size**. Lit dust takes the world's light, ambient and fog; glow keeps its colour (keep it under your bloom
threshold). No keyword for either. **Follows The Camera** off stands the box at the object, its axes the world's (rotation
and scale ignored). **Shapes** is a row of square cells (white where the speck is; clamped, linear) and **Shapes In The
Row** how many it holds: each mote takes one, from a few pixels across up (smaller ones stay dots); 0 is round dots and
reads no texture. **Tumble** turns and narrows them with the wind's sway; the two **Tints** spread the motes' colours
between them, through none. A shape covers less than a dot, so give it a larger size. One draw a row; a `ThinScatter`
tier draws each row's low-tier share. They are not in the depth or
motion textures and sort with other transparents by the origin.

### Motes in a place

A **`MoteBox`** holds one `MoteRow` in a fixed box at its object (dust in a room), or, given a `LightShaft`, in the middle
of that shaft as the sun moves it, and gone while the shaft is switched off.

### Smoke

A **`SmokeSource`** with an `Anime/Smoke` material: height, foot and top width, strands, rise speed, the farthest it leans, seed on the
component; tones, break-up, curl, lean and fades on the material. It rises on unscaled time and leans in the
`WorldWind`. It always rises along the world's up. Per pixel two noise reads and one depth read (**Depth Fade** 0 reads
none); strands are drawn over each other, so each one adds a layer. No quality tier thins it. A hush quietens it.

### Light shafts

A **`LightShaft`** at an opening, with an `Anime/Light Shaft` material: width, length and streak drift on the component.
It falls away from the main light, and fades with a low or dim sun (so moonlight gives none), along its own length, near
the lens and into surfaces. It reads no shadows: place it where the light would fall. Per pixel one noise read and one
depth read over one card. No quality tier thins it. A hush quietens it.

### The dither fade

Set per renderer with `Renderer.SetShaderUserValue(uint)`; it costs no property block and keeps the SRP Batcher. The low
8 bits are the fade level: 0 = solid (what an unset renderer holds), 255 = fully faded; higher bits are reserved.
Coverage is `1 - level / 255` through a fixed screen-space 4x4 Bayer matrix, so a rising level only removes pixels and
nothing flickers. The forward, outline, shadow, depth and depth-normals passes all read it: a fading body's shadow fades
with it, and a fully faded renderer draws no line. Constants: `AnimeShaderIds.Fade`.

### The outline

Add the asset label `AnimeOutlineNormals` to a model and reimport it (labels do not trigger a reimport). The baker
averages normals of vertices at the same quantised position across the whole mesh (weighted by corner angle, across
submeshes so a material seam doesn't crack the line) and writes
them to UV3 as a vector in each vertex's own tangent space (x along the tangent, y along the bitangent, z along the
normal), so the line follows skinning; a mesh without tangents gets built tangents; lighting normals are untouched. Turn on
*Line From Baked Normals* (`_ANIME_OUTLINE_BAKED`) on a material whose meshes were baked; off (the default), the line
follows the vertex normals. The channel is only read with the toggle on: a mesh without UV3 does not read as zero on
every graphics API (Metal reads garbage), so the shader never guesses. Width is in thousandths of the screen height at the view
depth clamped to `_OutlineDistanceMin`..`_OutlineDistanceMax`, times the director's multiplier. The Z offset pushes the
hull away from the camera along the view ray. Width and Z offset can read vertex colour channels (`_ANIME_OUTLINE_VCOLOR`,
off by default, because meshes' vertex colours often mean something else). Disable the line on a material with
`material.SetShaderPassEnabled("SRPDefaultUnlit", false)`.

Positions are welded on a grid a share of the mesh's size (`OutlineNormalBaker.DefaultQuantiseShare`), so UV and
material seams are not edges and a centimetre export welds as finely as one in metres. An **open edge** is an edge of
one triangle among the welded positions; its vertices also get, in UV3.w, the outward direction in the sheet's plane
(perpendicular to the edge, away from the triangle's third corner, summed over the position's open edges and
normalised) as an angle in the tangent plane plus `AnimeShaderIds.OutlineOpenEdgeOffset` (0 inside). Degenerate and
too-thin triangles are skipped, an edge on three or more triangles is not open, and two coincident layers read as
closed. With **Line On Open Edges** the line is drawn from both sides behind a two-sided sheet and pushed past its open
edges and hems by that direction (a unit direction in world space, whatever the object's scale); only a vertex with a
baked normal takes the push. The line turned behind the sheet sits behind a closed part's surface only where it faces
the camera within about 45 degrees; past that, a closed part sharing the material needs a **Z offset** of about
the square root of half its radius times the line's width (millimetres on a character's limb; the characters' 5 cm is
ample), or the line shows across its sides (the inspector warns at none). A model that already has UV3 is left alone
with a warning.

### The inspector and looks

Every pack shader names `AnimeShaders.EditorTools.AnimeShaderGUI` as its `CustomEditor`. The window: a header card (the
look the material follows; a search field; the ramp, and a lit ball for shaders tagged `"AnimePreview" = "Ball"`), then
the shader's sections as foldout bars. A section switched off is greyed (it still opens, to show what turning it on
gives); a folded bar counts its settings that differ from the look; a setting that differs has a dot, and a right-click
reverts it alone. Every change applies to every selected material under one Undo.

**Laying out a shader** (the shader is the one owner; no code): four markers, each a zero-height decorator that sits
beside a property's own drawer such as `[Toggle(KW)]`:

| Marker | On | Does |
|---|---|---|
| `[AnimeSection(Name)]` | the first property of a section | starts the section `Name` (in place of `[Header]`, which would draw its title twice) |
| `[AnimeSectionSwitch]` | a toggle | is its section's on/off switch, on the bar |
| `[AnimeSectionSwitch(Pass, LightMode)]` | any property of a section | the section is switched by that pass (the outline) |
| `[AnimeShowWith(_Toggle)]` | a setting | shown only while `_Toggle` is on (and every toggle above it: settings nest) |
| `[AnimeOwn]` | a setting | the material's model's own (base colour, cull, the line's offset): a look never stores or sets it |

A label stays short; its explanation is a line in `Editor/Inspector/Tooltips.txt` (`_Property: text`, or
`Shader Name/_Property: text` for one shader, which wins). A test holds every shown setting of every pack shader to a
tooltip; a project's own shader shows none for a setting with no line.

**Looks** (`AnimeLookPreset`, Create > Anime Shaders > Look Preset): the values of the sections it covers (ticked on the
asset), never a texture, the render queue or an `[AnimeOwn]` setting. Any pack material takes the settings its shader
has, so one look can serve a character's body, face, hair and eyes. In the inspector: **Look** (which one the material
follows; kept in the material importer's user data as `anime.look=GUID`, so the material itself carries nothing; a copy
follows none; a variant, a material inside a model or one in a package can't follow one, and says why), **Apply**
(back to the look), **Extract** (a new look from this material, beside it), **Update Look** (this material's values into
the look, merged: settings its shader lacks are kept; confirmed by a second click; Undo takes it back).

### Quality tiers

A quality level drops features by two means, neither adding a shader variant:

- **Screen-space features by renderer**: a level that doesn't want a renderer feature (the depth-edge rim's
  `AnimeRimFeature`) is given a renderer without it, so its pass never runs. Keep the hair depth feature on every
  renderer whose characters have eyes: the eyes through the hair need it.
- **In-shader features by one global**, `_AnimeTierDrops` in the director's constant buffer (not the material block, so
  the SRP Batcher holds): one float holding the dropped features' bits (`AnimeTierDrop`: 1 the fresnel rim, 2 the second
  band, 4 the angel ring, 8 the extra lights, 16 a share of the grass), read with float maths, exact on every API. The branches the shaders
  already have read it (`ANIME_TIER_DROPS_RIM` and the rest) and skip their work: a dropped ring returns before computing
  anything, dropped extra lights before their loop. Unset reads 0: nothing dropped. A new drop is an enum value and a
  line in `AnimeDirector.hlsl` (a test holds the two together).

`AnimeQualityTiers` (Create > Anime Shaders > Quality Tiers) lists a drop set per pipeline asset (a quality level's
own: two levels sharing one pipeline asset drop the same). A project hands its tiers to `AnimeTiers.Use` as it starts
(before the first scene loads); in the Editor the pack hands over the project's one tiers asset itself
(`AnimeTiersEditorBoot`). `AnimeTiers` writes the global at once and again whenever the quality level changes. Never handed any, nothing is dropped. Its own owner, apart
from the light director, whose neutral writes never touch it. A dropped feature renders exactly as switched off, and
nothing dropped renders exactly as with no tiers (tests).

### Shader warm-up

A shader variant compiles for the GPU the first time it is drawn, which shows as a hitch the first time a fight, a
technique or a menu appears in a build. A trace records every graphics state the game draws with; a build then
compiles them before they are needed.

- **Recording**: `AnimeTrace.Record(path)` in a build on the platform's real GPU (never without one), while someone
  plays what the trace should cover; the trace is saved on a normal quit. One trace per graphics API, at the quality
  level played (a level with another renderer draws other states: switch levels while recording to cover them). Saved
  on a normal quit only. In the Editor, `AnimeTraceTools.Merge(into, from)` adds a later recording to a trace, so
  something new needs only itself played, and `AnimeTraceTools.Shape(trace)` records each traced shader's passes and
  keywords: kept beside the trace, `Changed(recorded, now)` names a traced shader that gained or lost one since.
- **Warming**: `AnimeWarmUp.WarmNow(traces)` compiles every state of the trace recorded on the running API
  (`AnimeWarmUp.For`) before returning: at launch, before anything draws. `WarmAsync(traces, perFrame, cancel)` warms
  a few states a frame, for behind a loading screen whose own shaders are warm: whatever draws meanwhile still compiles
  as it is drawn, so warming a few a frame under a live scene still stalls it. It ends on cancel without throwing, and
  gives up with a warning if the trace stops warming more. With no trace for the API, either warns and does nothing. Never warm while recording: the trace would take in the warmed states.

### Variant budget

`Tests/Editor/Shader/PackShaderTests` holds every shader in `Shaders/` to a recorded variant count (Unity's own,
before stripping) and to the SRP Batcher. A change that adds a compiled keyword multiplies a count and fails; a
deliberate one records the new count in the same change. A cheap switch stays a dynamic branch or a uniform.

## Credits and sources

The pack's code and its two textures are its own; nothing in it is copied from a GPL source, and it holds no
third-party texture or model.

- **Ideas, not code**: the inverted-hull line with smoothed normals and the shading ramp, as described in Arc System
  Works' GDC 2015 talk on Guilty Gear Xrd's art style (Junya Motomura); the screen-space depth-edge rim and the face
  shadow from a map, as community breakdowns of recent anime-styled games describe them; Unity's own Toon Shader as a
  reference for which controls artists expect.
- **`Shaders/Includes/Core/AnimeHash.hlsl`**: the one-dimensional "Hash without Sine" by Dave Hoskins
  (https://www.shadertoy.com/view/4djSRW), under its MIT licence, wrapped with a seed.
- **`Shaders/Includes/Passes/AnimeShadowCasterPass.hlsl`, `AnimeForwardPass.hlsl`**: the shadow-caster position and the
  forward pass's input data follow URP's `ShadowCasterPass.hlsl` and `LitForwardPass.hlsl` (Unity Companion License,
  for use with Unity); every other URP function is called from URP's own includes, never copied.
- **Standard constructions**: the 4x4 Bayer matrix of the dither fade (`AnimeFade.hlsl`); MurmurHash2's mixing
  constant in the noise baker (public domain).
- **Textures**: `AnimeNoise.png` is baked by `Editor/AnimeNoiseBaker.cs` from maths alone; `AnimeDetailNeutral.png`
  is a flat 16-pixel default.
