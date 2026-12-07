# TEZOS ARENA — Known Issues, Blockers & Unfinished Features

This file is kept updated at the end of every milestone and work session.

---

## Active Blockers & Open Verification Items

- **[M1-VERIFY-001] DualShock 4 & Firefox hands-on check pending:**
  - *Status:* Unity `6000.6.12f1` WebGL build (`SmokeTest.unity`) is verified live in Chromium (zero console errors, Brotli headers, URP 3D shadows, keyboard move/jump), and local server is ready on `http://127.0.0.1:8080/`. Awaiting hands-on DualShock 4 verification in both Chrome and Firefox before officially closing Milestone 1.
- **[M1-GIT-001] GitHub remote not yet configured:**
  - *Status:* Local commits are clean on `main`; awaiting target GitHub repository URL to add `origin` and push.

---

## Known Technical Risks & Minor Issues Being Tracked

- **[HUD-001] Minor IMGUI height clip in initial exported M1 build:**
  - Fixed in source ([SmokeTestHud.cs](file:///C:/Users/007/Desktop/tezos/unity/Assets/_Project/Scripts/UI/SmokeTestHud.cs): left box `235 -> 275px`, right box `390 -> 430px`); will take effect automatically on the next WebGL export.
- **[WEBGL-001] Cloudflare Pages 25 MiB per-file ceiling:**
  - Current M1 build passes comfortably (`WebGL.wasm.br` = `7.97 MiB`, `WebGL.data.br` = `3.20 MiB`). Audited automatically on every build via `tools/webgl-server/server.mjs --check-only`. Plan to use Unity 6.6 Progressive Asset Loading / Addressables + Cloudflare R2 in Milestone 4+.
- **[INPUT-001] Cross-browser DualShock 4 mapping differences (Chrome vs. Firefox):**
  - Needs real hardware verification on the connected DualShock 4 v2 in both Chrome and Firefox during Milestone 1 sign-off and Milestone 2 controller mapping pass.
- **[IDE-001] Visual Studio 2026 Unity workload not yet installed:**
  - Optional for batchmode CLI builds (which already succeed), but recommended before heavy Milestone 2 C# development inside Visual Studio Professional 2026.

---

## Unfinished Features (Planned by Milestone)

- Milestone 1: Unity 6.3 LTS project initialization + first Unity WebGL smoke build.
- Milestone 2–10: See [ROADMAP.md](ROADMAP.md).
