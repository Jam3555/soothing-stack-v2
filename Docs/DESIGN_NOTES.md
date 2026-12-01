# Soothing Stack v2: Resonant Monolith — Design Notes

Living design notes. Ruling ids (A1, B4, ...) refer to the rulings sheet confirmed on 2026-11-30 (`rulings/resonant-monolith-rulings.html`).

## Project
- Fresh **Unity 6000.6.9f1 URP** project (A1/A2). v1 (`F:\SoothingStack`) is the source to port from; `F:\SoothingStack_OG` (the original template) is a read-only reference.
- Android package id: `com.datacrafttechnologies.soothingstackasmr` (A10). v2 replaces v1 on the store.
- **Public** repo `Jam3555/soothing-stack-v2` (James's own account; this supersedes ounick in A4), default branch `main` (A3–A8). **No paid third-party packs** (Hovl Studio, FX_UI, etc.): all VFX, materials and environments are original.
- Git LFS is for binaries only. Scenes, prefabs, materials, assets and animations stay as plain text (A7).
- Packages and dependencies come in only once v2 uses them (A9).

## Core mechanic
- **Expanding faceted core**: 1 face → cube → hexagonal prism → polyhedra. A sphere is saved for a late stage (B1).
- Blocks still **slide across the active face**, which keeps the tactile rub loop and the brick/stone chop.
- Blocks drop with **scripted gravity**, plus a light physics settle (wobble or crack) on landing (B2).
- **Swipe to rotate the core, tap to drop** (B3), using the New Input System (C3).
- The core **evolves at milestones within a run** (e.g. every 60 blocks) (B6).
- Store built-monolith structure data cleanly, so it can later feed a bonus climb or side-scroll round.
- Difficulty levers: **more faces/zones to manage**, and a **slightly narrower perfect window** (B7).
- Camera: **fixed by default**, with a slow cinematic orbit at milestones (B8).

## Modes
| | Zen | Challenge |
|---|---|---|
| Colour/zone match | Bonus | Required (B4) |
| Full miss | Block softly crumbles or dissolves; run continues | Run ends, with a Continue hook (B5) |

## Audio
### Separation rule: success vs. break/crumble (strict)
- **Chimes and harmonic layers play ONLY for positive/success events:** perfect drops, combo/stack milestones, colour/zone matches, and blessing/environment unlocks.
- **Breaking, crumbling, chopping or missing a block must NEVER play a chime or harmonic layer.** This includes Zen mode, where a missed block softly crumbles without ending the run.
- **Overhang chops** use the sequential break sounds, plus the rub loop while sliding.
- **Falling and crumbling debris** uses height-pitched sub-rock/stone impact and crumble sounds.

Implementation guard: route every sound through two separate cue categories, `SuccessCue` (chimes/harmonics) and `MaterialCue` (rub, break, impact, crumble). Gameplay code for chop, miss and crumble may only request `MaterialCue`s. An editor or play-mode test should assert that no `SuccessCue` fires on those paths.

### Carried over from v1 (refactored, C1)
- Rub loop that fades in while the block overlaps the face
- Sequential break sounds for chops
- Height-pitched impacts for debris
- Chime sets for success events only

## Systems ported from v1 (cleanly refactored, no god class) (C1)
Audio system, camera controller (tween follow + frame monolith), object pooler, MeshUVAdjuster, and Ads/IAP manager **stubs** (disabled; hooks only) (C5).

## Rewards and meta
- Rewards unlock **atmospheric background environments** (original art in a surreal-architecture mood) and **Blessings**, replacing v1's block skins (C1/C4).
- Gem sink: to be decided after the prototype (C4).
- No live monetisation at launch; hooks only (C5).
- Save: **versioned JSON** now, with a cloud-save hook later (C2). If a v1 BinaryFormatter save (`gameData.sv`) is detected, start fresh and grant a **"Veteran" gift** (C6).

## Workflow (D1–D5)
- **Milestone 1:** scaffold the repo and push the initial commit. Then build a greybox prototype: a single-face core with swipe rotation, a sliding block, stacking and chopping.
- Hybrid editor workflow: batch mode where reliable, and James tests in the open Editor.
- Commit freely on feature branches. **Ask James before merging or pushing to `main`.**

## Greybox playtest rulings (2026-11-30)
- **Audio storage (A1–A3):** the repo stays public. James's own audio lives in `Assets/_Project/Audio/Original` and is tracked with Git LFS; so far that is only `Music/ambient_1.mp3`. Purchased sound effects stay local in the git-ignored `Assets/_Project/Audio/V1`. The library builder checks Original first, then V1. It logs one warning that lists any missing files, and those cues stay silent.
- **Feel:** slide speed is halved to 1.7 units/s and is tunable on `MonolithGame` (B4). Music plays at 75% (D1). Everything else keeps the first greybox values.
- **Debris (C1, C3):** a piece that falls more than 4 units breaks into smaller bricks when it lands, playing a CinderBreak sound and never a chime. Pieces shrink away about 2.5 s after coming to rest.
- **360° cube (E1–E2, F2):** every run starts with a six-sided cube with one coloured face.
  - Drag (or swipe) turns it freely. On release it snaps gently to the nearest face-up position. Tap or Space drops a block.
  - Each block's colour comes from an unlocked face. Stacks grow outward along that face's normal.
  - A new face unlocks every 15 blocks, and the next block takes the new face's colour.
  - Matching colours is required in Challenge (a mismatch ends the run) and gives a bonus in Zen.
  - Playtest keys: N unlocks the next face, Esc or the End run button ends the run.
  - Glowing sacred-geometry effects wait until this loop feels right. Any effects or images that aren't James's own will be rebuilt from scratch.

## Playtest round 2 (2026-11-30)
- **Radial gravity:** cut-off overhangs and missed blocks fall toward the centre of the cube, and there is no ground. When a piece hits the cube or a stack, it welds on, turns with the cube and plays CinderBreak (never a chime). A piece that falls more than 3 units breaks into bricks first, and those weld too.
  - Welded pieces stay for the whole run. Only past 200 do the oldest shrink away.
  - They are visuals plus colliders for other debris. The stacking maths never reads physics, so they cannot change a slice.
- **Camera:** the zoom follows the height of the stack on the face that is on top. It closes in on a fresh face and pulls back smoothly for a tall one.
- **Combo chime:** CeleChime1–4, picked at random, plays on every 3rd perfect in a row, as in v1. A 15/60 milestone on the same block takes precedence, also as in v1.
- **Sacred geometry VFX** (original, generated from maths, with its own `SoothingStack/GlowAdditive` shader plus URP bloom):
  - Seed of Life on a perfect.
  - Star-and-seed on a combo.
  - Metatron's Cube at a 15-block milestone; layered Metatron at 60.
  - It is driven by the same success cues as the chimes, so a chop or miss can never show a celebration.

## Playtest round 3: v1 cadence and gravity (2026-11-30)
- **Workflow:** tests and builds run headlessly in batch mode. James does all interactive, visual and audio playtesting.
- **Slide cadence from v1:** v1's base block was 3 × 0.5 × 3, the same as one face, so its numbers carry over directly.
  - Constant 1 unit/s.
  - The block swings about the face centre by ±(0.85 × 3 + half the block's own size), which is ±4.05 for a full-size block.
  - Every pass starts from the near end.
  - Music plays at full volume, as in v1.
- **Music pitch fix:** every AudioSource now has Doppler off. Unity applies Doppler even to 2D sources, and the camera dollies as the face on top changes (first at the 15-block unlock), which bent `ambient_1` down.
- **Glow timing:** each pattern blooms in over 0.25 s, holds for 40% of its life, then fades slowly. Lifetimes follow the chimes: perfect 3.2 s, combo 6 s, 15-block milestone 8 s, 60-block milestone 11 s.
- **Gravity:** falling pieces are pulled firmly (2.5 g, the same as the placed block's drop) straight inward along the normal of the face they came from, which is straight down while that face is on top.
  - Pieces that land on the cube or a stack weld on.
  - Pieces that miss the cube fall on into space and fade away.

## Playtest round 4: rubbing and lingering glow (2026-11-30)
- **Rubbing:** the sliding block now sits flush on the stack (no hover gap), as in v1, so it visibly scrapes across the block below while the stone rub loop plays. A drop lands at once, with no fall.
  - A cut-off overhang starts a hair (0.03) outward so it falls clear instead of welding to the stack's side.
- **Glow size:** fixed, whatever the block's size, and larger than a face: perfect radius 3, combo 3.8, 15-block milestone 4.6, 60-block milestone 6.
- **Glow strength:** brighter lines (HDR 4, thicker strokes) and a wider bloom (threshold 1.0, intensity 1.1, scatter 0.75).
- **Glow timing:** each burst blooms in over 0.4 s, holds for 45%, then eases down to a faint see-through ghost (14% brightness, below the bloom threshold). The ghost stays where it was earned and fades out over 15 s.
  - Burst lengths are perfect 5 s, combo 8 s, 15-block milestone 11 s, 60-block milestone 14 s.

## Playtest round 5: palette, free view, minimal HUD, environments (2026-11-30)
- **Rulings:** R1 keeps one fixed glow size per event. R2 keeps the 14% ghost, and the ghost now stays on the monolith instead of fading.
  - At most 60 ghost patterns are kept; past that the oldest fades out over 2.5 s.
- **Floating blocks fix:** debris used to weld on the first contact report. A fast piece reports contact a frame before it touches, and a corner hit froze it tilted on an edge, so pieces stuck in mid-air beside the cube.
  - Now a piece settles under gravity and welds only once it has rested on the cube for 0.12 s, or after 1.5 s of rocking.
  - Debris never sleeps, so its contact reports keep coming until it welds.
- **Palette:** bricks wear their face's pastel hue. Up a face's stack they follow v1's height gradient: richest at the bottom (saturation 0.5, value 0.8), paler and brighter by layer 40 (0.13, 0.98), with a 0.14 hue drift (`BlockPalette`).
- **Concrete:** original procedural tileable concrete (`ConcreteNoise`): value-noise surface, grain and air pits, with a matching normal map. The textures are regenerated from code by the scene builder.
  - Brick UVs are scaled to the brick's real size (`BrickMesh`, 1.5 units per tile), so slabs, slivers and fragments share one grain.
- **Free view:**
  - Mouse wheel / pinch zoom from 0.45× to 3.5× the automatic framing.
  - Right- or middle-drag, or a two-finger drag, orbits freely; pitch goes from 60° below to 85° above the horizon.
  - Nothing pulls the view back while inspecting. It eases home when the player taps to drop, or presses C; zoom stays where the player left it.
- **HUD:**
  - A slim top strip: small Zen/End/Restart buttons, the score, and one summary line.
  - A thin face-unlock bar flanked by the next-block and top-face swatches.
  - Event text shows for 2.5 s then fades. The controls hint shows only until the first block lands.
- **Environments per core shape:** `CoreShape` → `EnvironmentPreset` asset (Settings/Environments), with built-in defaults in `EnvironmentPresets`.
  - Each preset sets an original gradient sky (`GradientSky` shader: three-colour gradient, sun glow, drifting haze bands, dither), fog, ambient and key light, and the core tone.
  - The sky drifts from its start palette to its grown palette as the monolith rises.
  - The cube uses "Dawn Terrace". Desert Dusk (hexagonal prism), Sea Mist (triangular prism) and Night Bloom (octahedron) are ready for later shapes.

## Crash report after a9bfb29 (2026-11-30)
- **Findings:**
  - `Player.log` for the a9bfb29 runs has no exception and no crash marker.
  - There is no Unity `Crashes` folder and no Windows Error Reporting or Application Hang entry for SoothingStack.exe.
  - Both instances James started (02:23 and 02:24) were still alive, responding, and paused in the background.
- **Real defect fixed:** `[RequireComponent(Rigidbody)]` on DebrisPiece stopped welding from removing the body ("Can't remove Rigidbody because DebrisPiece depends on it", logged once per weld). Every welded piece stayed a separate kinematic body nested inside the turning cube instead of joining its compound collider.
- **Rendering hardening (the likely "looks crashed" cause, which cannot be seen headlessly):** a single NaN pixel spread by bloom turns the screen black. Fixes:
  - URP Stop-NaN is on for the camera.
  - Brick UV edges are clamped to at least 0.02, so normal-mapped slivers never get zero tangents.
  - The sky shader no longer calls `atan2(0,0)` straight up or down, and clamps its output.
- **Diagnostics:** RunDiagnostics writes `[Run]` lines to `Player.log`: a heartbeat every 10 s (fps, worst frame, score, debris, memory), window focus and pause changes, and a marker on any error.
- **Regression test:** PlayMode `ActivePlayStressTests` plays the real scene headlessly for 300 s of game time.
  - It drives perfects, chops, misses, debris welding, turns, face unlocks, and zoom and orbit.
  - It fails on any logged error, a stalled drop, unbounded debris, or runaway memory, meshes or materials.

## Round 7 (playtest notes)

- Free view stays put: tapping to drop no longer eases the camera home, so blocks slide and drop from any orbited angle. C / Home still recentres.
- Sacred geometry always plays at the centre of the face plane (not over the block's offset), and every pattern comes to rest at the face's own angle, so the permanent ghosts stack up in one clean, aligned column.
- Glow colour follows the stack height: white at the bottom, through lavender to purple by layer 30 (BlockPalette.Glow). Layered bursts use a paler shade of the same colour inside.
- Zen fail option: 5 misses in a row brings up "Start over / Keep going" (MonolithGame.zenMissLimit, 0 turns it off). No new block until the player picks. A landed block resets the count. Challenge is unchanged.

## Round 8: faster bloom, 5% ghost within 5 s

- Glow brightness and opacity now follow separate curves (GlowEnvelope.Boost and Alpha).
- Bloom: full HDR flash for 0.5 s with the chime, then gone by 1.5 s (colour drops to 0.5, under URP bloom's soft knee, so zero bloom).
- Lines: fully visible until the bloom has gone, then ease down to a 5% ghost. Perfect settles at 3.5 s, combo 4 s, milestone 4.5 s, super 5 s; nothing takes longer than 5 s. The ghost stays (R2).

## Round 9: stack on any face, glowing target face, seamless geometry, lighter bricks

- The face in play is the one turned toward the player, leaning toward the top of the screen (CubeFaces.PresentedFace, TopLean 0.35, Stickiness 0.12 so it does not flicker mid-orbit). From the usual view that is the top face; orbit down to about 25 degrees above the horizon (or lower) and the side face you are looking at takes over. Turning the cube works as before.
- The block falls toward its own face (face-local drop), and missed blocks and chops fall on past the cube along that face's normal, exactly as on top.
- Turning the cube and orbiting are allowed at any time, including while a block is falling; the block keeps sliding while the cube turns.
- Face halos (FaceHalo): a glowing frame just outside each face. The face the incoming block belongs on glows brightest and breathes (blooms); other open faces glow faintly (no bloom); locked faces are dark.
- Camera focus follows the stack in play, whichever way it points.
- Sacred geometry is now drawn into a texture (max of strokes, never the sum) on one quad, so crossings and segment joins no longer show as bright seams.
- Bricks: saturation 0.3 to 0.08, value 0.94 to 1 (was 0.5 to 0.13, 0.8 to 0.98).

## Round 10: soft gel look (playtest)

- Bricks, plates and the core use `SoothingStack/Gel`: translucent, wrapped soft lighting, light-through glow,
  fresnel rim that thickens at the edges, faint inner cloudiness, fog. Translucency is constant all the way up;
  the height colour gradient still applies. No shadows from the gel.
- Core: clearer (opacity 0.4) and lit from within (glow 0.6), its tone lifted halfway to white.
- Locked faces are pale, barely tinted gel instead of dark grey.
- If it does not read as dreamy, pivot. Candidate pivot raised by James: a sphere core with convex (curved shell)
  slabs stacking on its surface, gravity toward the centre.

## Round 11: solid bricks, no frame, bigger core (playtest)

- Bricks are opaque gel (GelMaterial.SetOpaque) with the rock texture kept very dim (_Cloud 0.3); the soft rim
  glow and wrapped light stay. The core stays translucent and lit from within.
- The face plates no longer sit outside the core (they read as a frame); the face's own surface glows, and a
  full slab is 94% of the face so a glowing rim shows round each stack.
- Core edge 3 -> 3.45 (15% larger).

## Round 12: drag orbits, the view stays, gravity follows the open face (playtest)

- Any drag (left, right, middle, two-finger) orbits the camera, and the view stays where it is left. Arrow keys / WASD
  orbit in quarter steps (pitch in 45 degree steps). Only C / Home eases back to the start view. The cube no longer turns.
- Play goes to the best *open* face turned toward the camera; a locked face never takes play, so orbiting anywhere
  keeps stacking on an open face, with blocks falling toward it.
- Pitch can go down to -85 degrees, so the bottom face is reachable from underneath.
- With the cube still, chopped pieces fall straight past it and fade, so welding onto neighbouring stacks is rare.

## Round 13: magic glow, glide to new faces, v1-style colour steps (playtest)

- New face: the camera glides round (2.8 s, eased, like the milestone orbit) to look straight at it; a drag takes over.
  The milestone orbit is skipped while a glide is running.
- Sacred geometry: line edges feathered over the line's half-width, a pre-blurred halo texture (quarter size,
  3x box blur) adds soft spill light, the middle of each line burns toward white, brighter peak (intensity 6,
  line width 0.045). Each success also spawns a MagicFlourish: a quick flash, a blurred shock ring that swells
  and fades, and ~36 sparkles drifting off the face; all gone in 2.6 s. Bloom/ghost timings from round 8 unchanged.
  Reference: v1's rune effect layered rune + blurred glow + flash + shock + sparkles (third-party FX_UI asset, not
  copied; rebuilt procedurally).
- Colours: like v1 (which stepped a fifth of the way to the next palette colour per block), each block is a visible
  step: face colour (S 0.45) to near white (S 0.03) in even steps over 12 layers. The sliding block already shows the
  colour it will have in the stack it is over; the glowing face still marks where it "belongs".

## Round 14: v1 colour and glow as stacks grow, palette from the sky (playtest)

- v1 reference (GameplayController.ApplyHeightBasedMaterial, scene values): over 60 units of height, hue 0.5 -> 3.0,
  saturation 1 -> 0, value 0.5 -> 1, and emission HSV(hue, sat, 1) x 0.01 -> 3. Blocks glow harder the higher they are.
- Now: each environment has a sky arc (blockHueStart/Span); the six faces spread along it, interleaved so neighbours
  differ (Dawn Terrace: periwinkle, lavender, orchid, rose, coral, apricot). Up a stack, over 24 layers: hue flows on
  by 0.2, saturation 0.55 -> 0.02, value 0.86 -> 1, and the gel's inner glow 0 -> 2.2 (blooms near the top).

## Round 15: AO, shadows and subtle texture, kept dreamy

- Shadows: bricks cast (ShadowCaster pass); everything gel receives them at 45% strength, tinted lavender
  (_ShadowTint), never black. The clear core receives but does not cast. Mobile soft shadows on (low quality).
- AO: screen-space AO (already on the PC renderer) now sees the bricks (DepthNormals pass) and is applied at 60%,
  tinted like the shadows; plus a cheap contact shade at the base of each brick (14%) that also works on phones.
- Texture: the rock normal map is back at a whisper (relief 0.25) on top of the dim rock cloudiness (0.3).
  Glow and rim are unshadowed, so high glowing bricks stay luminous.

## Round 16: faster, faces open every 3, a resting camera per face (playtest)

- Blocks slide 20% faster (blockSpeed = v1 speed x 1.2).
- A new face opens every 3 placed blocks (all six by 15); milestones keep their own rhythm (every 15).
- Camera rewritten around a direction + "up": each face has a resting view, the default view carried onto that
  face (same yaw and elevation over it, the face as screen-up, so its stack rises up the screen and blocks fall
  down it). A new face: glide (2.8 s) to its resting view. C / Home: glide (1.4 s) to the resting view of the face
  in play. Dragging orbits around the current "up" and takes over from any glide.

## Round 17: no spawn during a glide; the breathing beacon

- SpawnNext waits while the camera glides to a new face, plus 0.25 s to settle, then spawns on the face now in view.
  Dragging during the glide ends it, and the block then spawns straight away.
- Breathing beacon (calm call-and-response): the face that wants the next block, and the brick on top of its stack,
  glow on one slow 3.6 s breath (brightest on the in-breath). No timers, no flashing. When that face is turned away,
  a faint glow (12-38% opacity) breathes at the screen edge on the side to orbit toward.
- Kept as before: auto-glides only on a new face unlock; later face changes are the player's, guided by the beacon.
  Zen accepts any open face (only the match bonus is missed); Challenge ends the run on the wrong colour.

## Round 18: v1's rune-light effects brought over (James's call, reverses "no paid third-party assets")

- The six FX_UI_RuneLight prefabs from v1 (F:\SoothingStack) and only the materials/textures they use are in
  Assets/ThirdParty/FX_UI (28 files, ~7 MB, GUIDs kept, textures capped at 1024). They use Unity's legacy particle
  shaders, which URP still draws. Licensed to James via the Asset Store: kept out of the public GitHub repo
  (.gitignore). Without them the game falls back to the procedural geometry, and the asset tests skip.
- Same cues as v1: perfect = RuneLight, combo = RuneLight 1, milestones cycle RuneLight 2-4, super = RuneLight 5,
  at v1's rune-to-block proportions. v1's world-flat layers are re-oriented to lie on whichever face earned them, and
  recoloured to the glow palette (white low, toward purple higher), keeping v1's brightness and fades.
- Each rune leaves a faint ghost of its rune circle (ruling R2): fades in from 2.5 s to the 5% ghost level by 4.5 s.
- Prefabs are pre-loaded at start so the first perfect does not stutter.

## Round 19: brighter rune bloom; one warm palette

- Rune lights: runtime copies of v1's legacy additive materials with the tint lifted 4x into HDR (v1's 0.5 tints
  topped out at the bloom threshold), so every layer blooms strongly. Alpha and fades unchanged.
- Palette: the six faces are now one warm family, peach (9 deg) through apricot, amber and honey to soft gold
  (52 deg), about 9 deg apart, at a subtle saturation (0.42 at the base, value 0.92) fading to glowing white. This is
  the complement of the lavender dawn sky; the clear core and the white-to-lavender glow stay cool against it.

## Round 20: slower fade, brighter resting ghost
- The fade-out is 3 s longer. Rune lights: the rune circle's after-image rises unseen under the bright rune, is still there (60%) when v1's particles vanish at 2.5 s, then eases down over 5 s (was 2 s), settling at 7.5 s.
- Procedural fallback patterns: every fade-out gets 3 s more; nothing takes longer than 8 s (was 5 s).
- Resting ghost (R2) is 15% opacity, up 10 points from 5%. Ghosts still stay, still never bloom.

## Round 21: one gradient per level, complementary skies
- Per-face colours are gone. Each game ("level") uses one of James's six gradients for every block on every face:
  Orchid Dawn (level 1, the cube), Ember Gold, Meadow, Lagoon Sunset, Lilac Haze, Glacier. Nine stops each, sampled
  from his reference.
- A stack climbs the whole gradient over 24 layers, deep end (right of the drawing) at the base to the light end at
  the top, so the palest bricks are the ones that glow most (v1 behaviour). `BlockPalette.DeepEndAtBase` flips it.
- Each level has its own pastel sky set across the colour wheel from the gradient's key hue (mint for orchid, azure
  for ember, lavender for meadow, periwinkle for lagoon, pale champagne for lilac, apricot for glacier). The sun,
  key light and core tint follow the sky; fog, haze and sun position still come from the shape's environment.
- New games rotate through the levels: game 1 is level 1, each restart moves on, wrapping after 6. A fresh launch
  starts at level 1.

## Round 22: keep moving round the monolith
- Once all six faces are open, every 6 landed blocks the camera glides to the shortest stack's resting view (a
  random one when several tie) and the next block goes there, waiting for the glide to settle as for a new face.
  `MonolithGame.GlideToLowestEvery` sets the rhythm; misses do not count.

## Round 23: towers and levels
- Perfect landings no longer whiten their block (it broke the gradient steps); every brick is exactly its gradient colour.
- A tower is complete at 12 blocks (`MonolithGame.TowerHeight`); the gradient now spans those 12, so the first block
  is the deep end, the twelfth the light end, each a bold step. A finished tower plays a milestone rune, takes no more
  blocks, and play glides on to the shortest tower still building.
- All six towers complete = level complete: the super rune, a slow orbit, then (after 5 s) a fresh monolith with the
  next level's gradient and sky. The score carries on; faces unlock again from the new monolith's blocks. HUD shows
  level and towers done. A new game after a game over still moves to the next gradient (round 21 rotation).
- Rune ghost size left as is (James kept it).
- Next (James, round 23): each level a new environment and core shape, e.g. hexagonal faces on core and blocks, with
  the final level a sphere carrying convex slabs. Not built yet: only the cube is playable.
