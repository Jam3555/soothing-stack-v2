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
