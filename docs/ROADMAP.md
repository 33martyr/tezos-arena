# TEZOS ARENA — Development Roadmap

Work proceeds strictly **one milestone at a time**. Every gameplay milestone must be exported to WebGL and verified in **both Google Chrome and Mozilla Firefox** (with controller and keyboard+mouse) before moving to the next milestone.

---

## Milestone 1 — Project Foundation *(In Progress — Ready for Controller Verification)*
**Goal:** Clean monorepo, verified toolchain, Unity 6.6 (`6000.6.12f1`) URP WebGL baseline, and a working browser/gamepad smoke build.

- [x] Audit local hardware, dev tools, DualShock 4 detection, Unity 6 lifecycle, and Tezos WebGL SDK compatibility
- [x] Initialize Git repository with Git LFS and monorepo layout (`unity/`, `art/`, `web/`, `backend/`, `docs/`, `tools/`)
- [x] Write foundational docs (`README.md`, `ROADMAP.md`, `ARCHITECTURE.md`, `SETUP.md`, `KNOWN_ISSUES.md`, `ASSET_LICENSES.md`)
- [x] Build and verify local WebGL test harness (`tools/webgl-server/`) with Brotli/WASM headers, 25 MiB Cloudflare Pages file-size checks, and browser WebGL2 + Gamepad diagnostics
- [x] Install Unity Hub (`4.0.2`) + Unity 6.6 (`6000.6.12f1`) + WebGL Build Support
- [x] Create Unity 6.6 URP project in `unity/` with Assembly Definitions (`TezosArena.Core`, `Input`, `UI`, `Editor`), Input System (`1.20.0`), custom `TezosArena` WebGL template, and WebGL 2.0 / WebAssembly 2023 Brotli settings
- [x] Export first Brotli Unity WebGL smoke build (`SmokeTest.unity`, `11.26 MiB` total, largest file `WebGL.wasm.br` `7.97 MiB` < `25 MiB` CF limit) and verify zero console errors, `Content-Encoding: br`, URP 3D rendering, and keyboard jump/move in Chromium
- [ ] Verify hands-on DualShock 4 controller input (sticks, dead zone, buttons, `L2`/`R2` triggers, disconnect/reconnect) and 60 FPS foreground frame rate in **Google Chrome** and **Mozilla Firefox**
- [ ] Push `main` to GitHub remote once repository URL is provided

**Exit Gate:** Unity WebGL build compiles cleanly with Brotli compression, stays well under 25 MiB per file, loads with zero console errors in Chrome and Firefox, and reads DualShock 4 sticks/triggers/buttons + disconnect/reconnect events.

---

## Milestone 2 — Playable Character & Camera *(Next)*
**Goal:** Original alien hero blockout moving, jumping, double-jumping, dodging, and rotating a console-quality third-person camera in `TestArena.unity` inside the browser.

- [ ] Build sunlit stylized `TestArena.unity` (platforms, slopes, dodge gaps, boss lock-on dummy totem)
- [ ] Create proportioned stylized hero proxy matching the hero's locked silhouette (copper-orange/cream palette, split-tip ears, striped tail, backpack, wrench)
- [ ] Implement responsive third-person `CharacterController` (analog run/walk, coyote time, jump buffering, double jump, dodge with i-frames + cooldown)
- [ ] Implement custom deterministic third-person camera:
  - **Free Camera** (right stick / mouse, configurable H/V sensitivity, distance, smooth spherecast collision)
  - **Locked / Auto-Follow Camera**
  - **Over-the-Shoulder Aim (`LT / L2`)**
  - **Boss Lock-On (`Y / Triangle`)** targeting the boss dummy
- [ ] Add browser-safe *"Press any button or click to start"* focus/gamepad gate + in-game Settings menu (camera mode, sensitivities, dead zones, invert Y)
- [ ] Set up Animator state machine structure ready for final Blender rig swap
- [ ] Verify 60 FPS in Chrome & Firefox with DualShock 4 and KB+M

---

## Milestone 3 — Core Combat
**Goal:** Satisfying wrench melee combo, blaster shooting, weapon switching, special weapon, damage/health, boss targeting, and tactile combat juice (hitstop, recoil, VFX, audio).

- [ ] Modular weapon architecture (`ScriptableObject` definitions + pooled projectiles)
- [ ] Wrench 3-hit melee combo + jump slam + hitbox frames
- [ ] Primary blaster shooting (`RT / R2`) with tighter spread / OTS aiming (`LT / L2`) + special weapon (`RB / R1`)
- [ ] Health, damage, invulnerability frames, floating combat feedback, and hit-react on test target
- [ ] Browser WebGL performance & zero-GC pool verification

---

## Milestone 4 — Pirate's Cove (First Playable Map)
**Goal:** Colorful stylized tropical pirate island arena optimized for 60 FPS WebGL and Cloudflare Pages / R2 asset streaming.

- [ ] Arena layout, cliffs, wooden pirate ships, stylized turquoise ocean shader (WebGL2-safe), pirate machinery, platforms, cannons, explosive barrels
- [ ] Baked/mixed URP lighting, LODs, occlusion/frustum culling, texture compression budget
- [ ] Addressables + Cloudflare R2 asset split if `.data.br` approaches 20 MiB

---

## Milestone 5 — Captain Scrapbeard (First Boss Encounter)
**Goal:** Complete 4-phase mechanical pirate boss fight powered by a clean state machine.

- [ ] Boss rig/blockout -> final Blender model & animations (cannon arm, mechanical anchor)
- [ ] Explicit Boss AI State Machine:
  - **Phase 1:** Cannon barrages, explosive barrels, telegraphed projectile patterns
  - **Phase 2:** Close-quarters anchor sweeps & shockwaves
  - **Phase 3:** Pirate ship broadside arena hazards
  - **Final Phase:** Exposed energy core vulnerability window
- [ ] Boss HUD, telegraph audio/VFX, victory & defeat sequences

---

## Milestone 6 — Progression & Local Persistence
- [ ] XP, player stats, run timer/scores, achievements, unlockable cosmetics (consistent hero silhouette)
- [ ] Browser `IndexedDB` / `localStorage` persistence with clean serialization ready to sync with accounts later

---

## Milestone 7 — Website & Cloudflare Pages Launch
- [ ] React + TypeScript + Vite web app in `web/`
- [ ] Homepage, full-screen browser game launcher, loading progress UI, settings, profile, leaderboard views
- [ ] Deploy static site + Unity WebGL build to Cloudflare Pages with verified Brotli `_headers`

---

## Milestone 8 — Online Features & Backend
- [ ] Cloudflare Workers + D1 + Durable Objects architecture in `backend/`
- [ ] Accounts, anti-tamper server-side run/score validation, global leaderboards, matchmaking lobby scaffolding

---

## Milestone 9 — Multiplayer Modes
- [ ] Mode 1: Competitive boss damage race
- [ ] Mode 2: Cooperative boss fights
- [ ] Mode 3: 1v1 parallel boss kill-time challenge

---

## Milestone 10 — Optional Native Tezos (XTZ) Integration
- [ ] Integrate `@tezos-x/octez.connect-sdk` in `web/` (React host) — zero Unity runtime bloat
- [ ] Lightweight `.jslib` <-> `SendMessage` bridge for optional wallet status & claim prompts
- [ ] Server-side nonce challenge & Ed25519 signature verification in Cloudflare Workers
- [ ] Server-validated native XTZ tournament/reward claim flows (no custom token, no on-chain gameplay, never store private keys)
