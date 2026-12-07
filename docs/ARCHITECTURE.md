# TEZOS ARENA — Technical Architecture

This document records the core architectural decisions, constraints, and trade-offs for **TEZOS ARENA**. Major changes to these decisions must be reviewed and documented here first.

---

## 1. Engine & Render Pipeline

- **Engine:** **Unity 6.6 (`6000.6.12f1`)** *(installed and verified)*
  - *Web Capabilities:* Ships with **WebGL 2.0** (default for maximum Chrome/Firefox reach), **WebAssembly 2023** (`PlayerSettings.WebGL.wasm2023 = true`), production-ready **WebGPU** (optional future upgrade with WebGL 2 automatic fallback), and **Progressive Asset Loading** (per-scene data splitting to help stay well below Cloudflare Pages' 25 MiB per-file ceiling).
- **Build Target:** **WebGL 2.0** + **WebAssembly 2023** (SIMD, bulk memory, native exceptions), Brotli compression (`WebGL.wasm.br` = `7.97 MiB`, `WebGL.data.br` = `3.20 MiB` on Milestone 1 smoke build).
- **Render Pipeline:** **Universal Render Pipeline (URP)** tuned specifically for stylized 60 FPS desktop browser gameplay:
  - SRP Batcher enabled; GPU instancing for repeated props/barrels/foliage.
  - Stylized toon/PBR-lite shaders avoiding expensive screen-space reflections, volumetric fog, or heavy real-time multi-light shadows.
  - Strict shadow distance & cascade budget, baked/mixed static lighting for environments.
  - **No C# managed multithreading** (`System.Threading` is unsupported in standard WebGL). Use Unity `Awaitable`/coroutines, zero-allocation update loops, and object pooling.
  - **IL2CPP Optimization Caution:** Watch aggressive LTO/`-O3` stripping regressions in Unity 6.3 WebGL; test release builds in Chrome and Firefox at every milestone.

---

## 2. Third-Person Camera Architecture

Instead of relying on an opaque black-box camera stack, Milestone 2 will implement a **custom deterministic third-person camera rig** (`TezosArena.Camera`) supporting four explicit states:

1. **Free Camera (Default):** Right stick / mouse orbit with configurable horizontal & vertical sensitivity, Y-invert, pitch clamps, distance slider, and spherecast environment collision avoidance.
2. **Locked / Auto-Follow Camera:** Automatically aligns behind character movement direction with smooth damping, while still allowing temporary manual nudges.
3. **Over-the-Shoulder (OTS) Aim (`LT / L2`):** Smoothly transitions FOV and shoulder offset for crisp manual aiming while shooting, then returns cleanly to the active exploration/combat mode on release.
4. **Boss Lock-On (`Y / Triangle`):** Independent targeting state that keeps both the hero and the boss framed cleanly in view, with automatic break if the boss is defeated or toggles off.

All camera settings live in a serializable `CameraSettings` profile exposed in the Settings menu.

---

## 3. Input & Browser Gamepad Strategy

- **Unity Input System (`com.unity.inputsystem`)** exclusively (legacy Input Manager disabled).
- Single `InputSystem_Actions.inputactions` asset defining logical actions (`Move`, `Look`, `Jump`, `Dodge`, `Melee`, `Shoot`, `Aim`, `Special`, `LockOn`, `Pause`) mapped to Xbox, DualShock/DualSense, and Keyboard+Mouse.
- **Browser Anti-Fingerprinting Gate:** Browsers suppress `navigator.getGamepads()` until the user interacts while the canvas has focus. Boot/Title flow must require a button press or click to unlock audio, gamepad polling, and (for KB+M) Pointer Lock.
- **Resilience:** Subscribe to `InputSystem.onDeviceChange` for live disconnect/reconnect notifications, expose adjustable stick dead zones, and gracefully auto-pause when the browser tab loses focus or Pointer Lock is released via `Esc`.

---

## 4. Unity Code Organization (Assembly Definitions)

Inside `unity/Assets/_Project/Scripts/`, code is split into strict Assembly Definitions to keep compile times fast and prevent circular dependencies:

- `TezosArena.Core` — Shared math, pooling, events, game state, settings persistence
- `TezosArena.Input` — Input System wrapper, device detection, dead-zone/control prompts
- `TezosArena.Camera` — Free, Locked, OTS Aim, Boss Lock-On, collision solver
- `TezosArena.Player` — Character motor, jump/dodge state, animation driver
- `TezosArena.RiftGate` — Modular dimensional level-select portal (`RiftGateController`) driven by `RiftWorldDefinition` & `RiftWorldCatalog` ScriptableObjects and `RiftGatePortal.shader` (with built-in `_PreviewTex` / `_PreviewBlend` slot for future live destination camera previews)
- `TezosArena.Combat` — Weapons, wrench melee, pooled projectiles, health/damage, hitstop
- `TezosArena.Boss` — Reusable boss state machine & Captain Scrapbeard phases
- `TezosArena.UI` — HUD, settings menu, controller glyph prompts, debug FPS/input overlay
- `TezosArena.WebBridge` — Minimal `.jslib` browser interop (Milestone 7 / 10 only)

---

## 5. Hosting, Asset Budget & Cloudflare Pages Constraints

- **Web Hosting:** Cloudflare Pages (free tier) serving the React + TypeScript site (`web/`) and Unity WebGL build.
- **Critical Constraint — 25 MiB Per-File Limit:** Cloudflare Pages allows large total deployments, but rejects any *individual file* over **25 MiB**.
  - **Budget Target:** Keep `.wasm.br` and `.data.br` under **20 MiB** during Milestones 1–3 using Brotli compression, Code Optimization = Size, compressed textures, and Vorbis audio.
  - **Scaling Plan (Milestone 4+):** Move level/boss heavy assets (Pirate's Cove, Captain Scrapbeard) into **Unity Addressables** served from **Cloudflare R2** (free 10 GB storage, zero egress fees) so core build files never cross 25 MiB.
- **Brotli Headers (`web/public/_headers`):** Explicit `Content-Encoding: br` and `Content-Type: application/wasm` headers are required, and Cloudflare Auto Minify must be disabled to prevent double compression.

---

## 6. Decoupled Tezos (XTZ) Architecture (Milestone 10)

- **Decision:** Keep all blockchain SDKs **out of the Unity runtime**. Do **not** embed `trilitech/tezos-unity-sdk` inside Unity.
  - *Verified Rationale:* As of our technical audit, `trilitech/tezos-unity-sdk` (`v4.0.1`) still targets Unity `2021.3`, pins `com.unity.textmeshpro: 3.0.6`, bundles non-WebGL DLLs (`Beacon.Sdk.dll`, `UniWebView`), replaces the WebGL template, and depends on legacy `@airgap/beacon-sdk: ^4.3.0`.
- **Target Design:**
  1. `web/` (React + TypeScript) integrates the official **`@tezos-x/octez.connect-sdk` (`v5.x`)** directly in the DOM (zero Unity `.wasm` bloat, native click triggers avoid browser popup blockers).
  2. Wallet connection is **100% optional**; core gameplay runs identically without any wallet.
  3. Ownership proof uses a **server-issued nonce** from Cloudflare Workers (`backend/`), signed via `octez.connect`, and verified server-side.
  4. Unity receives only minimal read-only profile/claim notifications via a tiny `.jslib` <-> `SendMessage` bridge.
  5. No custom token, no on-chain real-time gameplay/scoring, and never store private keys or seed phrases.
