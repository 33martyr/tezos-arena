# TEZOS ARENA — Known Issues, Blockers & Unfinished Features

This file is kept updated at the end of every milestone and work session.

---

## Active Verification Items

- **[M3-VERIFY-001] DualShock 4 & Firefox hands-on check pending:**
  - *Status:* Animated 8-Boss Grand Siege WebGL build (`16.17 MiB` total; `WebGL.wasm.br` = `8.22 MiB`, `WebGL.data.br` = `7.86 MiB`) verified live in Chromium at **`238–240 FPS` (`4.2 ms`)** with **`0` console errors across both Hub and Arena scene load**, **`0` JS alerts**, forward-facing 25-bone Hero with 13 authored skeletal clips + 3-Hit Omni-Wrench Combo, both animated Co-Op Squad Bots (`[BOT] VEX` & `[BOT] KORA`) dealing live damage, and all 8 rigged & animated 3D World Bosses (6 clips each = 48 boss clips, including `2B Ember Hellhound` and `3B Glacier Stalker / Frost Predator`). Ready for hands-on DualShock 4 testing in Chrome & Firefox!
- **[M1-GIT-001] GitHub remote not yet configured:**
  - *Status:* Local commits are clean on `main`; awaiting target GitHub repository URL to add `origin` and push.

---

## Recently Fixed Bugs & Visual Polish

- **[WEBGL-LOAD-001] Fixed:** Split `CoopSquadBot.cs` and `ExplosiveBarrelTarget.cs` out of `SiegeCombatController.cs` into matching dedicated `.cs` files — completely eliminated the `level1` serialization warning and restored `[BOT] KORA (Heavy Gunner)` (`0` console errors across both Hub and Boss Arena!).
- **[HERO-FACING-001] Fixed:** Cached `ConfigureAnimatedFbxImporter` in `AnimationRigFactory.SessionCache` so Hero & Co-Op Bot prefab overrides (`180°` forward facing & custom squad armor colors) are never wiped on subsequent bot instantiation.
- **[HUD-004] Fixed:** Anchored `CO-OP SQUAD RAID` panel to bottom-right above the browser Fullscreen button so it has full clearance from the top-center Boss HP bar on every viewport width.
- **[ANIM-GUID-001] Fixed:** Preserved `AC_TezosHero.controller` asset GUID in-place inside `AnimationRigFactory.cs` (with per-session cache) so Hub Hero, Arena Hero, and both Co-Op Bots share the same valid controller reference without GUID invalidation.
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
