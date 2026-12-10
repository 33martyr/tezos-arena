# TEZOS ARENA — Known Issues, Blockers & Unfinished Features

This file is kept updated at the end of every milestone and work session.

---

## Active Verification Items

- **[M3-VERIFY-001] Hands-on DualShock 4 & Firefox Playtest (`http://127.0.0.1:8080/`):**
  - *Status:* Dual-scene Unity 6.6 WebGL Brotli build (`16.69 MiB` total; largest file `WebGL.data.br` = `8.32 MiB` < `25.00 MiB` Cloudflare Pages limit) verified live in Chromium (`final_step_831.png`) with **`0` console errors** and **`0` JS alerts**, plus `5/5` automated Unity 6 scene & gameplay suites passing (`MilestoneVerificationRunner.cs`). Ready for hands-on DualShock 4 controller verification in Chrome & Firefox.

---

## Recently Fixed Bugs & Visual Polish

- **[LOBBY-CITADEL-001] Completed:** Eliminated all old Milestone-2 WIP greybox elements from `TestArena.unity` (removed `DodgeGate_Beam`, primitive cube `CaptainScrapbeard_TrainingTotem` behind the portal, bare `JumpStep` cubes, and square slab) and overhauled the lobby into the **`108m` Sanctuary Sky-Citadel** with a circular multi-ring plaza, Starburst Spawn Medallion, world-reactive Grand Ceremonial Rift Promenade + Winged Light-Arches + Flanking Astral Conduit Obelisks + Celestial Astrolabe Crown, Covered Elemental Armory Pavilion with 3D weapon racks, Co-Op Tactical Holo-Briefing Table with live 3D animated Rangers `VEX` & `KORA`, East Live-Fire Combat Range with real rigged 3D Animated Holo-Boss & explosive barrels, 16 Perimeter Bastions, 4 `28m` Citadel Spire Towers, 4 Jump Pads, 5 hovering Raider Sky-Vessels, and 3D HUD District Waypoints.
- **[REPLAY-GRIND-050] Completed:** Removed hard Boss Lock-On (`Tab`/`MMB`/`Y`), restricted slight aim assist strictly to pure Controller input (`0%` whenever `WASD` or Mouse is active), converted Rift Gates into double-sided Minecraft-style walk-inside portals (`2.25s` swirling immersion + step-out cancel + realm-specific animated map loading screens), expanded Chaos Rift to a Hardcore 14-Boss Master Pool (`8` core + `6` unreleased Chaos-exclusive Titans at `+55%` HP / `+35%` DMG / `+25%` Tempo), rebalanced all 8 weapons (`16–48` base DMG, `1.30x` counter), extended Hero progression to Level 50 (`600` -> `27,456` XP grind curve), and added Ascension Tiers `I–V`, `+45%` 3P Co-Op Synergy, Win Streaks, 3 Rotating Raid Bounties, Weapon `Mk-I..Mk-V` Upgrade Forge, and the 14-Boss `S/A/B/C` Mastery Compendium.
- **[RPG-SHOP-001] Completed:** Added persistent Hero Level 1+ XP & Rift Shards progression (`HeroProgressionAndArmory.cs`), 3D Sanctuary Hub Elemental Armory Kiosk, 3D elemental rifle barrel coils, interactive Elemental Shop (`[B]`) with live hot-swapping (`C` / `1–8`) and Counter-Elemental effectiveness, plus Fisher-Yates shuffled boss movement & attack sequence decks so no boss ever repeats fixed sequences.
- **[COOP-RAID-001] Completed:** Upgraded 3-Player Co-Op mode to true Raid difficulty (`9,800` Boss HP, `+30%` damage, `1.32x` attack tempo, `+18%` mobility, dynamic threat/aggro switching, multi-target raid crossfire, and vulnerable Co-Op teammates with 360° dodge-rolls, downed state, and proximity fast-revive), added `Boss_Dash` & `Boss_Ultimate` animations (`8` clips × `8` bosses = `64` boss clips) + tactical flank/backstep/zig-zag movement AI, and expanded all 8 bosses to 4 distinct attacks (`32` total boss attacks).
- **[BOSS-ARSENAL-001] Completed:** Replaced generic elemental boss projectiles with dedicated zero-GC 3D signature weapons, lingering ground hazards (`MoltenLavaPool`, `StickySpiderWeb`, `ImpalingIceSpire`, `CorrosiveAcidPool`), Black-Hole gravity pull, knockback/charge hits, tailored Blender combat animations, live Boss Banner attack callouts, and `Slain By:` defeat attribution across all 8 World Bosses (`1A`–`4B`).
- **[BOSS-ANIM-002] Fixed:** Removed `BossStagePad` and `BossSlamShockwave` circular discs underneath all 8 World Bosses, upgraded Blender FBX animation export fidelity (`bake_anim_simplify_factor = 0.05` + 2-joint quadruped legs & articulated `Neck + Head` whip rigs), added active arena pursuit/flanking/pounce-lunge AI, and wired bone-attached elemental projectiles (Infernal Realm bosses charging molten fire in their jaws and spitting streams of blazing Fireballs & arcing Hellfire Meteors with flame trails and floor explosions).
- **[RUN-GUN-001] Fixed:** Added 2-layer `AC_TezosHero.controller` (`Mask_HeroUpperBody.mask` on `Spine` & descendants) and continuous `_shootPulseTimer` refresh so clicking or holding `LMB` while walking/running keeps legs striding smoothly in `Walk`/`Run` while the upper body aims and fires the 3D Heavy Plasma Rifle.
- **[PAUSE-STOP-001] Fixed:** Zeroed horizontal velocity and reset active timers on `HeroCharacterMotor.IsPaused = true` while transitioning `HeroProceduralAnimator` directly to `Hero_Idle` (weight `0` on upper-body gun layer) so pausing mid-sprint immediately stops the character instead of jogging in place.
- **[HUB-SHOOT-001] Fixed:** Enabled `SiegeCombatController` (`isHubSandboxMode = true`) in `TestArena.unity` alongside 6 respawning shootable Red Explosive Barrels and Training Totem hit popups so the 3D Heavy Plasma Rifle shoots with muzzle flashes, glowing tracer trails, and surface impact sparks on every level.
- **[HERO-FACING-002] Fixed:** Isolated the `180°` Y forward orientation on dedicated plain scene wrapper `GameObject`s (`HeroFacingPivot`, `BotFacingPivot`, `BossModelPivot`) with unpacked `Object.Instantiate` hierarchies in `PremiumVisualsFactory.cs` & `PirateArenaBuilder.cs` (preventing `PrefabInstance` reimport sync from resetting `localRotation` to `0°`), and corrected the `Hero_Walk` / `Hero_Run` knee-lift cosine phase in `upgrade_hero_kera.py`.
- **[ANIM-360-001] Fixed:** Fixed Blender 5.3 `scene.frame_set(fr)` order bug (which previously overwrote one-shot clip frames back to Frame 1 rest pose) and added quaternion hemisphere continuity (`prev_q.dot(q) >= 0`) so full 360° ground dodge-rolls (`Hero_DodgeRoll`), strafe flips (`Hero_DodgeSideR/L/Back`), and double-jump flips (`Hero_DoubleJump`) play smoothly through 360° without unwinding or staying upright.
- **[HERO-VISUAL-004] Fixed:** Redesigned playable character to Hero v4 in Blender 5.3 (swept-back split-tip lynx/fennec raider ears, curled gripping fists, flipped-up holo-goggles, Twin-Turbine V-Wing Jetpack with cyan plasma flames, left-forearm Twin-Barrel Blaster, Rift-Breaker Predator-Jaw Omni-Wrench, and smooth 512x512 procedural albedo atlas eliminating jagged per-polygon boundaries).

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
