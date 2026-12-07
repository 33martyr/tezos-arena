# TEZOS ARENA

A browser-native **third-person 3D sci-fi action-adventure & boss-fighting game** built with **Unity 6.3 LTS (WebGL / URP)**, hosted on **Cloudflare Pages**, with optional **native Tezos (XTZ)** wallet connectivity layered cleanly outside the gameplay runtime.

> **Core Principle:** Build a genuinely fun, responsive, 60 FPS console-quality third-person action game first. Players must always be able to play directly in the browser without installing anything or connecting a wallet.

---

## Current Status

- **Active Milestone:** Milestone 1 — Project Foundation *(Unity WebGL smoke build exported & verified in Chromium; awaiting hands-on DualShock 4 verification in Chrome & Firefox)*
- **Engine Version:** Unity 6.6 (`6000.6.12f1`) + Universal Render Pipeline (URP `17.6.0`) + Unity Input System (`1.20.0`) + WebGL 2.0 / WebAssembly 2023
- **Latest Verified Build Size:** `11.26 MiB` total — largest file `Build/WebGL.wasm.br` at **`7.97 MiB` / `25.00 MiB`** Cloudflare Pages limit (PASS)
- **Perspective & Camera:** Third-person action with **Free Camera**, **Locked / Auto-Follow Camera**, **Over-the-Shoulder Aim (`LT / L2`)**, and dedicated **Boss Lock-On (`Y / Triangle`)**
- **First Playable Objective:** Original alien mechanic hero running, jumping, double-jumping, dodging, and rotating the camera in a 3D browser test arena at 60 FPS with full DualShock/Xbox + Keyboard/Mouse support.

---

## Repository Structure

```text
tezos/
├── README.md                  # Project overview & quickstart
├── .gitignore                 # Unity, Web, Backend, Art & OS ignores
├── .gitattributes             # Git LFS tracking for binary art/audio
├── docs/
│   ├── ROADMAP.md             # Milestone 1–10 plan & acceptance criteria
│   ├── ARCHITECTURE.md        # Core technical decisions & constraints
│   ├── SETUP.md               # Environment setup & Unity 6.3 LTS config guide
│   ├── KNOWN_ISSUES.md        # Open blockers, bugs & unfinished features
│   └── ASSET_LICENSES.md      # Original IP rules & third-party license log
├── unity/                     # Unity 6.3 LTS URP project (initialized after Unity install)
├── art/                       # Source .blend models & raw audio (kept outside unity/Assets)
├── web/                       # React + TypeScript host app (Cloudflare Pages, Milestone 7 & 10)
│   └── public/_headers        # Brotli/WASM response headers for Cloudflare Pages
├── backend/                   # Cloudflare Workers + Durable Objects + D1 (Milestone 8–10)
└── tools/
    └── webgl-server/          # Zero-dependency local WebGL & Gamepad test harness
```

---

## Default Controls

| Action | PlayStation | Xbox | Keyboard & Mouse |
| :--- | :--- | :--- | :--- |
| **Move** | Left Stick | Left Stick | `W A S D` |
| **Camera** | Right Stick | Right Stick | Mouse (Pointer Lock) |
| **Jump / Double Jump** | Cross (`X`) | `A` | `Space` |
| **Dodge** | Circle (`O`) | `B` | `Left Shift` |
| **Melee / Wrench** | Square | `X` | `F` / `E` / Mouse Side |
| **Shoot** | `R2` | `RT` | Left Click |
| **Aim (Over-the-Shoulder)** | `L2` | `LT` | Right Click |
| **Special Weapon** | `R1` | `RB` | `Q` |
| **Boss Lock-On** | Triangle | `Y` | Middle Click / `Tab` |
| **Pause** | Options / Start | Menu / Start | `Esc` / `P` |

---

## Local WebGL & Controller Test Harness

Run the local preview server (requires only Node.js—already installed):

```powershell
# Launch browser capability & DualShock/Xbox Gamepad diagnostics (before first Unity build):
node tools/webgl-server/server.mjs

# Or preview an exported Unity WebGL build with Cloudflare-equivalent Brotli/WASM headers
# and automatic 25 MiB per-file budget auditing:
node tools/webgl-server/server.mjs --dir unity/Builds/WebGL --port 8080
```

Then open `http://localhost:8080` in **Google Chrome** and **Mozilla Firefox**.

---

## Documentation Index

- [Development Roadmap](docs/ROADMAP.md)
- [Technical Architecture](docs/ARCHITECTURE.md)
- [Development Setup Guide](docs/SETUP.md)
- [Known Issues & Blockers](docs/KNOWN_ISSUES.md)
- [Asset Licenses & Original IP Policy](docs/ASSET_LICENSES.md)
