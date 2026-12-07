# TEZOS ARENA

A browser-native **third-person 3D sci-fi action-adventure & boss-fighting game** built with **Unity 6.3 LTS (WebGL / URP)**, hosted on **Cloudflare Pages**, with optional **native Tezos (XTZ)** wallet connectivity layered cleanly outside the gameplay runtime.

> **Core Principle:** Build a genuinely fun, responsive, 60 FPS console-quality third-person action game first. Players must always be able to play directly in the browser without installing anything or connecting a wallet.

---

## Current Status

- **Active Milestone:** Milestone 2 + **Rift Gate & Pirate Battleplex Arena (`PiratesCove.unity`) + Chaos Rift Randomized Mode** *(exported & verified live at `240 FPS` in Chromium with zero console errors; ready for Milestone 3 Combat)*
- **Engine Version:** Unity 6.6 (`6000.6.12f1`) + Universal Render Pipeline (URP `17.6.0`) + Unity Input System (`1.20.0`) + WebGL 2.0 / WebAssembly 2023
- **Latest Verified Build Size:** `11.56 MiB` total — largest file `Build/WebGL.wasm.br` at **`8.17 MiB` / `25.00 MiB`** Cloudflare Pages limit (PASS)
- **Playable Scenes (Dual-Scene WebGL Build):**
  - `TestArena.unity` (Hub) — articulated original alien mechanic hero, 4-mode camera (`Free`, `Locked Follow`, `OTS Aim`, `Boss Lock-On` + SphereCast collision), Settings menu, and the modular 5-mode **Rift Gate** (`Pirate's Cove`, `Infernal Realm`, `Frozen Wastes`, `Alien Dimension`, and **`Chaos Rift [Randomized]`**).
  - `PiratesCove.unity` (Pirate Battleplex Arena) — octagonal sci-fi pirate coliseum with crossed perimeter laser barriers, 5 hovering pirate spectator barges with glowing thruster jets & floodlights, 4 functional Jump Pads, explosive barrels, animated **Captain Scrapbeard** Boss (`LockOnTarget`), dynamic portal-color `ArenaThemeApplier` (supports Chaos Rift recoloring + low-gravity modifiers), and a **Return Rift Gate** back to the Hub.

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
