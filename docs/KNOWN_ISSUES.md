# TEZOS ARENA — Known Issues, Blockers & Unfinished Features

This file is kept updated at the end of every milestone and work session.

---

## Active Verification Items

- **[M3-VERIFY-001] DualShock 4 & Firefox hands-on check pending:**
  - *Status:* Premium Grand Siege WebGL build (`15.43 MiB` total; `WebGL.wasm.br` = `8.21 MiB`, `WebGL.data.br` = `7.13 MiB`) verified live in Chromium at `172–175 FPS` with `0` JS alerts, upgraded Blender 3D Skinned Hero facing forward, all 6 real 3D World Bosses across all 5 enterable Rift Portals, URP ACES/Bloom, Procedural Skybox & Animated Ocean, live Combat (`Plasma Blaster`, `Omni-Wrench Cleave`, `Rift Nova`, shootable `Explosive Barrels`), and `3P Co-Op Squad` mode (`YOU`, `[BOT] VEX`, `[BOT] KORA`). Ready for hands-on DualShock 4 testing in Chrome & Firefox!
- **[HUD-004] Narrow-viewport (`< 1050px` width) Co-Op Squad HUD edge overlap:**
  - *Status:* On narrow `< 1050px` browser split panes (such as `851x758`), the right-side `CO-OP SQUAD RAID` box touches the right edge of the centered Boss HP banner. On standard `1280px+` desktop / Fullscreen mode there is clean clearance. *Planned fix:* anchor `CO-OP SQUAD RAID` to bottom-right (above the `Fullscreen` button) on the next rebuild.
- **[WEBGL-LOAD-001] Non-fatal `level1` serialization log on scene load:**
  - *Status:* Unity logs one non-fatal `"The file 'level1' is corrupted! [Position out of bounds!]"` message on `SceneManager.LoadSceneAsync("PiratesCove")` (zero gameplay impact, 0 JS alerts, 172 FPS). Investigate `PostProcess_TezosArena.asset` / Unity 6.6 `PROGRESSIVE_ASSET_LOADING` interaction before Milestone 4.
- **[M1-GIT-001] GitHub remote not yet configured:**
  - *Status:* Local commits are clean on `main`; awaiting target GitHub repository URL to add `origin` and push.

---

## Recently Fixed Bugs & Visual Polish

- **[ARENA-COL-001] Fixed:** Replaced default Unity `Cylinder` `CapsuleCollider` on non-uniform scaled `BattleplexMainCylinder` and `BossPedestalBase` with exact `MeshCollider`s so the hero spawns cleanly inside the Pirate Battleplex ring.
- **[RIFT-VFX-001] Fixed:** Replaced URP `Particles/Unlit` square quads with custom WebGL2 additive radial shader (`RiftSoftParticle.shader`) — verified soft glowing circular orbs in browser.
- **[HUD-003] Fixed:** Moved transient Rift status banners to bottom-center so they never overlap top HUD cards.
- **[WEBGL-PTR-001] Fixed:** `WrongDocumentError` unhandled Pointer Lock Promise rejection on `Resume Game`.
- **[HUD-002] Fixed:** Boss Lock-On label and `2x JUMP: READY` single-line wrapping.

---

## Upcoming Worlds & Future Visual Milestones

- **[WORLDS-001] Remaining 3 Dedicated Main Arenas (`InfernalRealm`, `FrozenWastes`, `AlienDimension`):**
  - Each will have its own unique arena geometry and dedicated Boss; once added to Build Settings, **Chaos Rift [Randomized]** automatically includes all 4 main maps in its random pool alongside dynamic portal-color theming and boss randomization.
- **[RIFT-FUTURE-001] Live animated destination preview inside the Rift Gate:**
  - Intentionally deferred to a future visual milestone; `RiftGatePortal.shader` (`_PreviewTex`, `_PreviewBlend`) and `RiftWorldDefinition` already expose the hook.

---

## Known Technical Risks Being Tracked

- **[WEBGL-001] Cloudflare Pages 25 MiB per-file ceiling:**
  - Milestone 2 build passes comfortably (`WebGL.wasm.br` = `7.96 MiB`, `WebGL.data.br` = `3.25 MiB`, `11.32 MiB` total). Audited automatically via `tools/webgl-server/server.mjs --check-only`.
- **[BUILD-SPEED-001] Release Brotli compression time (~2–3 min):**
  - Brotli level 11 gives tiny builds (`7.96 MiB`) but takes ~2 minutes per WebGL build; consider adding a separate fast-dev Gzip/uncompressed menu option for rapid Milestone 3 iteration while keeping Brotli mandatory for release/Cloudflare verification.
- **[INPUT-001] Cross-browser DualShock 4 mapping differences (Chrome vs. Firefox):**
  - Verify axes/triggers on the connected DualShock 4 v2 in both Chrome and Firefox.
- **[IDE-001] Visual Studio 2026 Unity workload not yet installed:**
  - Optional for batchmode builds (which succeed cleanly), recommended if editing C# inside VS Professional 2026.

---

## Unfinished Features (Planned by Milestone)

- Milestone 1: Unity 6.3 LTS project initialization + first Unity WebGL smoke build.
- Milestone 2–10: See [ROADMAP.md](ROADMAP.md).
