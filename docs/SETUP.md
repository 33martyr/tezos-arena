# TEZOS ARENA — Development Setup Guide

## 1. Verified Local Environment Baseline

Already installed and verified on this machine:
- **OS / Hardware:** Windows, Ryzen 5 5600X, NVIDIA RTX 3070, 32 GB RAM
- **Game Engine:** Unity Hub `4.0.2` + **Unity 6.6 (`6000.6.12f1`)** with `WebGLSupport` and `windowsstandalonesupport`
- **Version Control:** Git `2.56.0` + Git LFS `3.8.0`
- **Web / Tooling:** Node.js `v24.21.0`, npm `11.19.0`, Python `3.14.10`
- **IDEs:** Visual Studio Professional 2026 (`18.10.3`), VS Code `1.149.0`
- **Browsers:** Google Chrome, Mozilla Firefox
- **Controller:** Sony DualShock 4 v2 (USB)

---

## 2. Optional Tools for Upcoming Milestones

1. **Visual Studio Professional 2026 — `Game development with Unity` workload** *(recommended for C# editing/debugging in Milestone 2+)*.
2. **Blender 4.x LTS** *(needed when replacing Milestone 2–3 greybox proxies with custom hero/environment/boss models)*.

---

## 3. Rebuilding the WebGL Project From CLI or Unity Editor

- **Inside Unity Editor:** Open `C:\Users\007\Desktop\tezos\unity` in Unity `6000.6.12f1` -> top menu **TezosArena -> Pirate Arena -> Build Hub + Pirate Arena WebGL**.
- **From PowerShell (headless batchmode):**
  ```powershell
  & "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath C:\Users\007\Desktop\tezos\unity -buildTarget WebGL -executeMethod TezosArena.Editor.PirateArenaBuilder.BuildHubAndPirateArenaWebGL
  ```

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
