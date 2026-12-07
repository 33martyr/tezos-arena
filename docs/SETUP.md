# TEZOS ARENA — Development Setup Guide

## 1. Verified Local Environment Baseline

Already installed on this machine:
- **OS / Hardware:** Windows, Ryzen 5 5600X, NVIDIA RTX 3070, 32 GB RAM
- **Version Control:** Git `2.56.0` + Git LFS `3.8.0`
- **Web / Tooling:** Node.js `v24.21.0`, npm `11.19.0`, Python `3.14.10`
- **IDEs:** Visual Studio Professional 2026 (`18.10.3`), VS Code `1.149.0`
- **Browsers:** Google Chrome, Mozilla Firefox
- **Controller:** Sony DualShock 4 v2 (USB)

---

## 2. Required Software to Install (Milestone 1+)

1. **Unity Hub** (Official Unity download)
2. **Unity 6.3 LTS (`6000.3.x`, latest patch)** via Unity Hub with modules:
   - **WebGL Build Support** *(mandatory)*
   - Windows Build Support (IL2CPP) *(optional, helpful for local sanity comparisons)*
3. **C# IDE Integration (pick one):**
   - **Recommended:** Open Visual Studio Installer -> Modify Visual Studio Professional 2026 -> check **Game development with Unity** workload.
   - *Alternative:* VS Code with Unity + C# Dev Kit extensions and a `.NET 8/9/10 SDK`.
4. **Blender 4.x LTS** *(needed starting Milestone 2/4/5 for original 3D character, environment, and boss art; not required for Milestone 1).*

---

## 3. Unity 6.3 LTS Project Creation Checklist (When Unity Is Installed)

Create a new project via Unity Hub inside `C:\Users\007\Desktop\tezos\unity`:
1. **Template:** `Universal 3D (URP)`
2. **Location:** `C:\Users\007\Desktop\tezos` with Project Name `unity` (so project root is `C:\Users\007\Desktop\tezos\unity`)
3. **Platform Switch:** Switch Build Profile to **Web** (`WebGL`)
4. **Player Settings (Web):**
   - Graphics API: **WebGL 2**
   - WebAssembly Language Features: **WebAssembly 2023**
   - Compression Format: **Brotli**
   - Decompression Fallback: **Disabled** (we serve proper `Content-Encoding: br` headers via `web/public/_headers` and `tools/webgl-server/`)
   - Code Optimization: **Runtime Speed** for Milestone 1–2 testing, evaluate **Disk Size** as build grows (avoid aggressive LTO without browser testing)
   - Active Input Handling: **Input System Package (New)**
5. **Packages:** Ensure `com.unity.inputsystem` is installed and up to date.
6. **Version Control Settings:** Mode = `Visible Meta Files`, Asset Serialization = `Force Text`.

---

## 4. Running the Local WebGL Test Harness

To preview a Unity WebGL export (or run the pre-Unity WebGL2 + Gamepad diagnostics page):

```powershell
# Start local server (defaults to unity/Builds/WebGL, or falls back to smoke-test page if not built yet)
node tools/webgl-server/server.mjs

# Explicitly serve a specific build folder on a custom port
node tools/webgl-server/server.mjs --dir unity/Builds/WebGL --port 8080
```

Verify in **both Google Chrome and Mozilla Firefox** at `http://localhost:8080`:
- Confirm `Content-Encoding: br` and `Content-Type: application/wasm` in DevTools -> Network.
- Confirm the startup console reports **no files exceeding 25 MiB** (Cloudflare Pages limit).
- Press a button on the connected DualShock 4 controller and verify stick/trigger/button input + disconnect/reconnect detection.
