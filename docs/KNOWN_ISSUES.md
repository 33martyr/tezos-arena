# TEZOS ARENA — Known Issues, Blockers & Unfinished Features

This file is kept updated at the end of every milestone and work session.

---

## Active Verification Items

- **[M2-VERIFY-001] DualShock 4 & Firefox hands-on check pending:**
  - *Status:* Milestone 2 Unity `6000.6.12f1` WebGL build (`TestArena.unity`) is verified live in Chromium at `240 FPS` with zero console errors, Brotli headers, `7.96 MiB` largest file, movement/jump/dodge, Boss Lock-On, and Pause/Settings Resume. Ready for hands-on DualShock 4 testing in Chrome and Firefox before starting Milestone 3 (Combat).
- **[M1-GIT-001] GitHub remote not yet configured:**
  - *Status:* Local commits are clean on `main`; awaiting target GitHub repository URL to add `origin` and push.

---

## Recently Fixed Bugs

- **[WEBGL-PTR-001] Fixed:** `WrongDocumentError` unhandled Promise rejection when `Cursor.lockState = Locked` ran inside `OnGUI` (`Resume Game`). Resolved by guarding `canvas.requestPointerLock` promises in `Assets/WebGLTemplates/TezosArena/index.html` and moving lock acquisition strictly to intentional focused clicks in `Update()`. Verified 0 errors in browser re-test.
- **[HUD-002] Fixed:** Boss Lock-On label and `2x JUMP: READY` single-line wrapping in `TestArenaHud.cs`. Verified clean in browser re-test.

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
