# TEZOS ARENA — Known Issues, Blockers & Unfinished Features

This file is kept updated at the end of every milestone and work session.

---

## Active Blockers

- **[M1-BLOCK-001] Unity 6.3 LTS (`6000.3.x`) not yet installed:**
  - *Status:* Awaiting user approval of the Milestone 1 software installation plan before installing Unity Hub, Unity 6.3 LTS + WebGL Build Support, and Visual Studio's Unity workload.
  - *Impact:* `unity/` cannot be initialized with valid Unity 6 project metadata or exported to WebGL until the Editor is installed.

---

## Known Technical Risks Being Tracked

- **[WEBGL-001] Cloudflare Pages 25 MiB per-file ceiling:**
  - Mitigated proactively via `tools/webgl-server/server.mjs` startup file-size auditor (warns > 20 MiB, fails check > 25 MiB) and planned Addressables + Cloudflare R2 pipeline for Milestone 4+.
- **[INPUT-001] Cross-browser DualShock 4 mapping differences (Chrome vs. Firefox):**
  - Needs real hardware verification on the connected DualShock 4 v2 in both Chrome and Firefox during the Milestone 1 smoke test and Milestone 2 controller mapping pass.
- **[UNITY63-001] Unity 6.3 IL2CPP LTO / `-O3` stripping edge cases:**
  - Keep `Managed Stripping Level` conservative initially and verify release WebGL builds in both browsers whenever optimization flags change.

---

## Unfinished Features (Planned by Milestone)

- Milestone 1: Unity 6.3 LTS project initialization + first Unity WebGL smoke build.
- Milestone 2–10: See [ROADMAP.md](ROADMAP.md).
