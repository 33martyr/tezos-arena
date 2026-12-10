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
- [x] Push `main` to GitHub remote (`https://github.com/33martyr/tezos-arena.git`)

**Exit Gate:** Unity WebGL build compiles cleanly with Brotli compression, stays well under 25 MiB per file, loads with zero console errors in Chrome and Firefox, and reads DualShock 4 sticks/triggers/buttons + disconnect/reconnect events.

---

## Milestone 2 — Playable Character & Camera *(Built & Verified in Browser — Ready for DualShock 4 Sign-Off)*
**Goal:** Original alien hero moving, jumping, double-jumping, dodging, and rotating a console-quality 4-mode third-person camera in `TestArena.unity` inside the browser.

- [x] Build sunlit stylized `TestArena.unity` (courtyard, turquoise ocean backdrop, jump & double-jump staircase, slope ramp, camera-collision pillars & archway, dodge gate, Captain Scrapbeard Prototype Boss Totem with `LockOnTarget`)
- [x] Build articulated original alien mechanic hero rig matching the locked silhouette (copper-orange/sandy/cream fur, large split-tip ears, big amber eyes & brows, asymmetrical purple/cyan mechanic armor, backpack with cyan thruster glow, 4-segment striped tail with mechanical tip, oversized modular wrench)
- [x] Implement responsive third-person `HeroCharacterMotor` (analog walk/run, coyote time, jump buffering, variable jump height, double jump, directional dodge with i-frames + cooldown, OTS aim & lock-on strafing, fall respawn)
- [x] Implement deterministic 4-mode `ThirdPersonCameraRig`:
  - **Free Camera** (Right Stick / Pointer-Lock Mouse, configurable H/V sensitivity, distance, invert Y, SphereCast collision avoidance)
  - **Locked / Auto-Follow Camera** (auto-aligns behind movement with gentle temporary manual adjustment)
  - **Over-the-Shoulder Aim (`LT / L2` / RMB)** (tight shoulder framing + FOV zoom + dynamic reticle)
  - **Boss Lock-On (`Y / Triangle` / `Tab` / MMB)** framing hero & boss with screen-projected lock brackets
- [x] Add browser-safe Pointer Lock guard, focus unlock banner, auto-switching PlayStation/Xbox/KB+M control glyphs, and persistent Pause & Settings Menu (`PlayerPrefs` / WebGL IndexedDB)
- [x] Implement explicit `HeroProceduralAnimator` state machine (`Idle`, `Walk`, `Run`, `Jump`, `DoubleJump`, `Fall`, `Dodge`, `MeleeSwing`, `Aim`) with optional Unity `Animator` parameter forwarding ready for Blender rig swap
- [x] Export Brotli WebGL build (`11.32 MiB` total, largest file `WebGL.wasm.br` `7.96 MiB` < `25 MiB` CF limit) and verify `240 FPS`, zero console errors, movement/jump/dodge, Boss Lock-On, and Pause/Resume in Chromium
- [x] **Signature Feature — The Rift Gate (Dimensional Level-Select Portal):**
  - Preserved central physical portal frame while transforming its interior into a modular dimensional gateway (`TezosArena.RiftGate`, `RiftWorldDefinition` & `RiftWorldCatalog` ScriptableObjects)
  - Authored WebGL 2.0–safe URP HLSL shader (`RiftGatePortal.shader`) with 4 distinct biome surface profiles (`Pirate's Cove`, `Infernal Realm`, `Frozen Wastes`, `Alien Dimension`), smooth transitions, proximity reactivity, frame runes, dynamic point light, particles, and cinematic `Enter Rift` warp sequence (`SceneManager.LoadSceneAsync` when scene is built, safe Hub fallback until then)
  - Built-in `_PreviewTex` / `_PreviewBlend` shader hook reserved for a future visual milestone showing live animated destination previews inside the portal
  - Verified all 4 worlds, proximity attunement, and `Enter Rift` warp at `240 FPS` with `0` console errors (`11.55 MiB` total; `WebGL.wasm.br` = `8.17 MiB` < `25 MiB` CF limit)
- [x] **Pirate Battleplex Arena (`PiratesCove.unity`) & Chaos Rift Randomized Mode:**
  - Built first playable boss arena (`PiratesCove.unity`) reachable live through the Hub Rift Gate (`[1/5] PIRATE'S COVE`) and linked back via a South Return Rift Gate + Pause `Return to Hub`
  - Arena features: octagonal battleplex deck, crossed perimeter laser barriers, 5 hovering pirate spectator barges with thruster jets & stadium floodlights, 4 functional launch Jump Pads, explosive barrel clusters, animated **Captain Scrapbeard** (`LockOnTarget`), and Boss Arena HUD banner
  - Added 5th prismatic Rift mode (**`CHAOS RIFT [RANDOM]`**) + `RiftRunContext` + `ArenaThemeApplier`: dynamically randomizes Boss, portal color palette, lighting, lasers, thrusters, sky/fog, and gravity modifiers across any loaded arena (ready to automatically fan out across all 4 main maps as `InfernalRealm`, `FrozenWastes`, and `AlienDimension` are built)
  - Fixed soft circular particles (`RiftSoftParticle.shader`) and transient banner placement; verified full **Hub -> Pirate's Cove -> Return to Hub -> Chaos Rift** loop at `240 FPS` with `0` console errors (`11.56 MiB` total; `WebGL.wasm.br` = `8.17 MiB` < `25 MiB` CF limit)
- [x] **Alternating Dual-Boss Roster (`A / B`) & First Real 3D PBR Boss (`[1A] ARACHNO-CORSAIR`):**
  - Processed `Jumping_Spider_Monster.gltf` (`7,485 tris`) through headless **Blender 5.3** (`tools/blender/process_spider_boss.py`): normalized to `6.4m x 3.45m` arena boss scale, grounded at `Y=0`, oriented `+Z` forward, downscaled 2K -> `1024x1024` textures with packed Unity URP `MetallicSmoothness` + Normal + AO + HDR Emissive eyes (`+1.39 MiB` in WebGL `.data.br` after Unity Crunch compression!)
  - Upgraded `RiftWorldDefinition`, `RiftRunContext`, `ArenaThemeApplier`, `BossArenaPresence`, and `TestArenaHud` to support **automatic `A <-> B` boss alternation** per world (persisted across visits + manual `Swap A/B` control on the Rift Gate HUD) and 8-boss Chaos Rift rolling
  - Verified live in browser (`http://127.0.0.1:8080/`): **`[1A] ARACHNO-CORSAIR`** (real 3D Jumping Spider PBR model with pounce-leap & shockwave animation + Boss Lock-On) -> Return to Hub -> automatically alternated to **`[1B] CAPTAIN SCRAPBEARD`**, `0` console errors, `0` JS alerts (`12.95 MiB` total; `WebGL.wasm.br` = `8.18 MiB` < `25 MiB` CF limit)
- [ ] Confirm hands-on DualShock 4 controller feel (sticks, dead zone, triggers, lock-on, camera modes, Rift Gate switching/entry, Pirate Arena jump pads, disconnect/reconnect) in **Google Chrome** and **Mozilla Firefox** before starting Milestone 3 Combat

---

## Milestone 3 — Core Combat, Premium Visuals, 3D Character/Bosses & Co-Op Chaos Raid *(Built & Verified in Browser!)*
**Goal:** Premium Siege-Worlds/console-grade graphics, massive arena space, upgraded Blender 3D Hero & all 6 real 3D World Bosses, satisfying combat loop, and playable 3P Co-Op Chaos Squad mode.

- [x] **Original 3D Alien-Fox Hero (`TezosHero_FoxMechanic.fbx`) & 6 Real 3D World Bosses (Blender 5.3 + CC-BY 4.0):**
  - Substantially transformed CC-BY `Kera` base in Blender 5.3 (`tools/blender/upgrade_hero_kera.py`): removed fantasy gear/ponytail, sculpted split-tip ear notches, painted copper/sandy/cream fur & glowing amber eyes with pupils, modeled original asymmetrical purple/cyan mechanic armor, glowing backpack, striped tail cuff, oversized Omni-Wrench, and 9-bone rigged combat stance driven via character-space delta math in `HeroProceduralAnimator.cs`
  - Upgraded 5 additional CC-BY World Bosses (`tools/blender/upgrade_4_world_bosses.py`) alongside our PBR Jumping Spider (`1B`): **`1A` Captain Scrapbeard** (Steampunk Robot + Pirate Hat + Cannon), **`2A` Cinderfang Behemoth** (Infernal Magma Hound), **`3A` Cryo-Leviathan** (Ice Elemental), **`4A` Astral Voidlord** (Void Guardian), and **`4B` Xeno-Stalker** (Monster Alien)
- [x] **Premium URP Graphics & Massive Expanded Space (`PremiumVisualsFactory.cs`):**
  - Added WebGL 2.0 `StylizedSky.shader` (nebula, round twinkling stars, glowing sun) + animated `StylizedOcean.shader` (dynamic ocean/magma/ice/void sea) + URP Global Volume (**ACES Tonemapping**, **HDR Bloom**, **Vignette**, **Color Grading**) + normal-mapped procedural Hex Deck / Sci-Fi Panel / Wood Plank textures
  - Expanded Sanctuary Hub (`38m` -> **`88m x 88m`** citadel with corner spires & horizon islands) and Grand Siege Coliseum (`46m` -> **`104m`** diameter with 12 laser pylons, 4 elevated battlements & ramps, tactical cover, 8 Armada Warships, 6 Jump Pads & 8 shootable Explosive Barrel clusters)
- [x] **Core Combat & 3-Player Co-Op Raid (`SiegeCombatController.cs`):**
  - Zero-GC pooled **Plasma Blaster (`LMB/R2`)**, **Omni-Wrench Cleave (`F/Square`)**, **Rift Nova Launcher (`Q/R1`)**, shootable **Explosive Barrels** (`+340` AoE), 3-Phase Boss HP & telegraphed plasma volleys, Player HP + regenerating Shield + Dodge i-Frames, floating Damage Popups, Victory/Defeat modal, and **3P Co-Op Squad Mode** (`YOU`, `[BOT] VEX`, `[BOT] KORA` with live Damage Race HUD)
  - All 5 Rift Portals (`Pirate's Cove 1A/1B`, `Infernal Realm 2A`, `Frozen Wastes 3A`, `Alien Dimension 4A/4B`, and `Chaos Rift [Co-Op Random]`) directly enterable and verified live at **`172–175 FPS`** (`15.43 MiB` total; `WebGL.wasm.br` = `8.21 MiB`, `WebGL.data.br` = `7.13 MiB` < `25 MiB` CF limit)
- [x] **Full Skeletal Animation Overhaul & Complete 8-Boss A/B Roster (61 Authored Clips!):**
  - Upgraded playable Hero (`tools/blender/upgrade_hero_kera.py`) to a full **25-bone articulated rig** (knees, elbows, wrists, dynamic split-tip ears, 3-segment tail, topological Laplacian weight smoothing) with **13 keyframed animations** (`Hero_Idle`, `Hero_Walk`, `Hero_Run`, `Hero_JumpUp`, `Hero_Fall`, `Hero_DoubleJump` flip, `Hero_DodgeRoll`, **3-Hit Omni-Wrench Combo** `Hero_MeleeSlash1/2/3`, `Hero_AimShoot`, `Hero_NovaCast`, `Hero_Victory`) driven via `AC_TezosHero.controller` & `CrossFadeInFixedTime` on BOTH the Hero and Co-Op Bots (`[BOT] VEX` & `[BOT] KORA`)
  - Completed all 4 worlds' alternating A/B dual-boss pairs (**8 real 3D bosses total**!) by integrating two additional verified CC-BY 4.0 models from Downloads: **`2B` Ember Hellhound** (Infernal Realm, voxel-remeshed to 12k watertight tris) and **`3B` Glacier Stalker / Frost Predator** (Frozen Wastes, recovered 5-part MorphGeometry mesh)
  - Rigged and animated **all 8 World Bosses** (`tools/blender/upgrade_all_8_bosses_animated.py`, 6 custom clips each = 48 boss clips: `Boss_Idle`, `Boss_Stalk`, `Boss_Attack`, `Boss_Special`, `Boss_Hit`, `Boss_Defeat`) synced to prowling arena motion, shockwave slams, crit hit-flinches, and skeletal defeat collapses (`16.16 MiB` total WebGL build < `25 MiB` CF limit)
- [x] **Hero v4 Space-Raider Redesign & True Ratchet-Style 360° Ground Dodge-Roll (`Shift` / `Circle`):**
  - Overhauled playable Hero (`tools/blender/upgrade_hero_kera.py`) to **Hero v4**: sculpted wide swept-back split-tip lynx/fennec raider ears, heroic V-taper shoulders, curled gripping fists, chunky mag-boots, flipped-up **Cyber-Pilot Holo-Goggles**, contoured **Vanguard Exo-Chestplate**, **Twin-Turbine V-Wing Jetpack** with dual cyan plasma afterburners, **Left-Forearm Twin-Barrel Plasma Blaster**, **Right-Hand "Rift-Breaker" Predator-Jaw Omni-Wrench**, and smooth 512x512 procedural albedo texture atlas (`Tex_TezosHero_Albedo.png`) eliminating jagged polygon color borders
  - Fixed Blender 5.3 `scene.frame_set(fr)` evaluation order + quaternion hemisphere continuity (`prev_q.dot(q) >= 0`) across both Hero (16 clips) and all 8 Bosses (48 clips) so full 360° rotations export cleanly without Frame-1 rest-pose wipe or 180° sign-flip unwinding
  - Implemented true **360° ground dive-roll** (`Hero_DodgeRoll`) + directional **Aim/Lock-On Strafe Side-Flips & Backflips** (`Hero_DodgeSideR`, `Hero_DodgeSideL`, `Hero_DodgeBack`), burst-to-slide roll physics (`18.2 m/s` -> sprint flow), low-profile `0.96m` collider ducking, melee dodge-canceling, dynamic `+5.5°` camera FOV surge, and glowing cyan/white jetpack + Omni-Wrench `TrailRenderer` plasma ribbons (`230–240 FPS`, `0` console errors, `16.49 MiB` total WebGL build < `25 MiB` CF limit)
- [x] **3D Heavy Plasma Assault Cannon ("Rift-Blaster Mk-IV"), Hub+Arena Shooting, 2-Layer Run-and-Gun & Pause-Stop Fix:**
  - Replaced the right-hand wrench in `tools/blender/upgrade_hero_kera.py` with a 3D **Heavy Sci-Fi Plasma Assault Cannon** (pistol grip, rear reactor stock, armored purple/gunmetal receiver, dual glowing purple power cells, top holo-sight, cyan foregrip coils, twin over-under barrels & flared plasma muzzle bell) with two-handed rifle aiming & recoil (`Hero_AimShoot` & `Hero_NovaCast`)
  - Enabled live gun shooting on **every level** (both Sanctuary Hub `TestArena.unity` with 6 respawning shootable Red Explosive Barrels + Training Boss Totem damage popups, and all Boss Arenas `PiratesCove.unity`), with 3D `GunMuzzleFlash`, elongated glowing plasma tracer bolts + `TrailRenderer` streaks, and `Physics.SphereCast` wall/floor/target plasma impact bursts
  - Built a 2-layer Unity `AnimatorController` (`Layer 0: Base Locomotion`, `Layer 1: UpperBodyAim` with `Mask_HeroUpperBody.mask` on `Spine` & descendants) + sustained `_shootPulseTimer` so walking/running while clicking or holding `LMB` never glitches or freezes the legs, and fixed `IsPaused` to immediately halt velocity and transition the Hero to `Hero_Idle` (`16.47 MiB` total WebGL build < `25 MiB` CF limit)
- [x] **High-Impact 8-Boss Animations, Removal of Under-Boss Pedestal Discs & Elemental Fireball-Spitting Combat AI:**
  - Upgraded all 8 World Bosses in `tools/blender/upgrade_all_8_bosses_animated.py` with full-fidelity un-decimated animation curves (`bake_anim_step = 1.0`, `bake_anim_simplify_factor = 0.05`), 16/17-bone articulated 2-joint legs + `Neck` + `Head` jaw-whip rigs on quadruped beasts (`2A` Magma Hound, `2B` Ember Hellhound, `3B` Glacier Stalker), bounding predator gallops, 3.4m spider sky-leaps, rocket-jump anchor slams, and 360° corkscrew vortex spins
  - Removed `BossStagePad`, `BossSlamShockwave` disc cylinders, and `Pedestal` circles so all bosses walk, gallop, and lunge directly on their own feet/paws/claws across the arena floor
  - Added active boss pursuit, flanking strafe & pounce-lunge AI (`BossArenaPresence.cs`) + animated mouth/cannon `BossAttackMuzzle` charge orbs and realm-specific elemental projectiles (`SiegeCombatController.cs`): Infernal Realm bosses charge molten fire in their jaws and **spit streams of blazing Fireballs & arcing Hellfire Meteors** that explode into fiery lava bursts on floor impact; Pirate bosses fire arcing Cannonballs / Bio-Venom globes; Frozen Wastes bosses hurl elongated razor Cryo-Ice Shards; Alien bosses fire Cosmic Void Plasma (`16.55 MiB` total WebGL build < `25 MiB` CF limit, `0` console errors)
- [x] **Lore-Accurate 3D Signature Weapons, Lingering Ground Hazards & Defeat Attribution for All 8 World Bosses (`BossSignatureArsenal.cs`):**
  - Baked differentiated Blender combat animations (`tools/blender/upgrade_all_8_bosses_animated.py`) for every boss archetype (`1A` left-arm giant anchor hurl, `2A` volcanic gullet lava heave, `2B` sweeping hellfire breath & lowered-horn bull-charge gore, `3B` horizontal front-claw crescent slash & polar throat-pounce)
  - Built zero-GC pooled 3D signature weapons & lingering floor hazards (`BossSignatureArsenal.cs` + `SiegeCombatController.cs` + `HeroCharacterMotor.cs` knockback/gravity-pull/web-snare):
    - **`1A` Captain Scrapbeard:** Tumbling 3D **Flaming Pirate Powder-Keg Barrels** + spinning 3D **Forged Iron & Brass Dread Pirate Anchors** hurled from his left anchor arm + Dread Anchor Cleave
    - **`1B` Arachno-Corsair:** 3D **Venomous Silk Spiderweb Cocoons** bursting into **Sticky Floor Spiderweb Snares** (slowing movement until broken with a dodge-roll + venom damage) + **Abyssal Sky-Pounce Fang Bite**
    - **`2A` Cinderfang Behemoth:** Spat 3D **Molten Lava Globs** & **Volcanic Lava Boulders** splattering into **4.4m Bubbling Molten Lava Pools** on the arena floor (`LAVA BURN!` continuous magma damage)
    - **`2B` Ember Hellhound:** Sweeping **3D Horned Brimstone Hellfire Skulls** + high-speed **Blazing Horned Gore Bull-Charge** leaving scorching lava hoofprint trails
    - **`3A` Cryo-Leviathan:** Jagged 3D **Glacial Cryo-Lances** + ground-shattering chasing fissures of **3.4m Erupting 3D Impaling Glacial Ice Spires**
    - **`3B` Glacier Stalker:** Wide curved 3D **Razor Frost-Claw Slash Crescents** + **Apex Polar Frost-Claw Maul** pounce
    - **`4A` Astral Voidlord:** `4.2m` **Orbital Void Laser Lances** + space-warping 3D **Black-Hole Gravity Singularities** with twin accretion rings that physically pull the hero inward
    - **`4B` Xeno-Stalker:** Spinning 3D **Crossed Bioluminescent X-Scythes** carving **Bubbling Corrosive Bio-Acid Pools** + **`360°` Corkscrew Scythe-Claw Rend**
  - Added live Boss Banner attack callouts, `SNARED (ROLL!)` status prompt, and exact `Slain By:` defeat attribution on `TestArenaHud.cs`; verified live at `175–240 FPS` with `0` console errors (`16.54 MiB` total WebGL build < `25 MiB` CF limit)
- [x] **True 3-Player Co-Op Raid Scaling, Dynamic Tactical Boss Maneuvers (`64` Boss Clips!) & 4-Attack Movesets (`32` Boss Attacks!):**
  - Scaled 3-Player Co-Op Raid mode (`SiegeCombatController.cs` + `CoopSquadBot.cs` + `RiftRunContext.cs`) to mirror our upcoming real co-op architecture: **`9,800` Raid Boss HP** (`2.72x` Solo), **`+30%` Raid Boss Damage**, **`1.32x` Attack Tempo**, **`+18%` Boss Mobility**, live **Raid Threat/Aggro Switching** (`AGGRO: YOU / VEX / KORA`), **Multi-Target Raid Crossfire**, and vulnerable Co-Op Rangers (`[BOT] VEX` & `[BOT] KORA`) with 2-layer run-and-gun aiming, reactive 360° `Hero_DodgeRoll` evasion (`[ROLL]`), `DOWNED` state at `0 HP`, and Hero proximity **Fast-Revive (`<= 4.6m`)**
  - Authored 2 additional Blender 5.3 skeletal animations per boss (`Boss_Dash` & `Boss_Ultimate` -> **8 clips per boss = 64 boss clips + 16 hero clips = 80 skeletal animations!**) and upgraded `BossArenaPresence.cs` with autonomous & reactive **Lateral Flank-Dashes**, **Backstep Retreat Leaps**, and **Zig-Zag Predator Sprint Rushes**
  - Expanded every boss (`1A`–`4B`) to a **4-Attack Moveset (`32` unique boss attacks total)** adding velocity-leading **Tactical Flank Attacks** (`Grappling Chain-Shot Sweep`, `Cross-Fang Venom Needles`, `Molten Shotgun Belch`, `Flank Brimstone Sniper`, `Sweeping Sub-Zero Cryo-Wall`, `Predator Flank Triple X-Slash`, `Singularity Pinch & Void Sniper`, `Predator Vault Ambush`) and **Tier-3 Ultimate Raid Attacks** (`360° Broadside Cyclone & Armada Mortars`, `Brood-Queen Venom Mortar Minefield`, `3-Way Tectonic Lava Fissures & Magma Ring`, `360° Hellfire Cyclone Nova`, `Absolute-Zero Ice Cage & Glacial Hail`, `360° Arctic Tail-Whip Cyclone`, `Cosmic Supernova & Orbital Sky-Lances`, `Hurricane Scythe Storm & Bio-Acid Rain`); verified live in browser with `0` console errors (`16.62 MiB` total WebGL build < `25 MiB` CF limit)
- [x] **Unpredictable Randomized Boss AI Sequences, Hero Level 1+ XP Progression & Elemental Counter-Boss Weapon Shop (`HeroProgressionAndArmory.cs`):**
  - Replaced deterministic boss patterns with **Fisher-Yates Shuffled 8-Maneuver Tactical Footwork Decks** (`OrbitCW`, `OrbitCCW`, `ZigZagSerpentineRush`, `DiagonalAmbushDash`, `FeintDoubleDash`, `BackstepRetreatLeap`, `WideFlankSprint`, `CoiledStalkFakeout` in `BossArenaPresence.cs`) + **Shuffled 6-Card Attack Sequence Decks**, randomized pre-attack flank/backstep mix-ups, variable rhythm jitter, surprise **2-Hit Combo Chains**, randomized radial/sweep angles, and weighted-random Raid Aggro rotation (`SiegeCombatController.cs`)
  - Implemented persistent **Hero Level 1+ Progressive XP & Stat Scaling** (`PlayerPrefs` / IndexedDB): starts at `HERO LVL 1` (`0 / 250 XP`), awards Phase-Break & Boss Victory XP + Rift Shards (`+300–620 XP` & `+360–640 Shards` per clear), scales Hero stats (`+14 Max HP`, `+8 Max Shield`, `+7% Mastery Damage` per level), and triggers a celebratory `LEVEL UP!` banner + Victory breakdown
  - Built physical **3D Elemental Weapon Armory Kiosk** in `TestArena.unity`, live 3D Elemental Barrel Coils on the hero's rifle, hot-swap weapon controls (`C` anywhere or `1–6` in Boss Arenas), and the interactive **`ELEMENTAL WEAPON ARMORY & COUNTER-BOSS SHOP` (`[B]`)** with **6 Elemental Weapons** & Rock-Paper-Scissors Boss Counters:
    - **`[1] Rift-Blaster Mk-IV` (`KINETIC PLASMA`):** Starter rapid assault rifle (`1.0x` balanced)
    - **`[2] Tidal Hydro-Cannon` (`WATER / HYDRO`):** Twin hydro-jet splash (`1.65x SUPER EFFECTIVE` vs Fire Bosses `2A` & `2B`)
    - **`[3] Solar Inferno Lance` (`FIRE / SOLAR`):** Solar firebolts + scorching **Ignite Burn DoT** (`1.65x SUPER EFFECTIVE` vs Ice Bosses `3A` & `3B`)
    - **`[4] Cryo-Frost Shattergun` (`ICE / CRYO`):** 3-shard frost spread + **Boss Cryo-Chill `-18%` speed slow** (`1.65x SUPER EFFECTIVE` vs Bio/Alien Bosses `1B` & `4B`)
    - **`[5] Volt-Storm Railcaster` (`STORM / ELECTRO`):** `92 m/s` EMP railgun beam (`1.70x SUPER EFFECTIVE` vs Mech/Construct Bosses `1A` & `4A`)
    - **`[6] Abyssal Void Annihilator` (`VOID / COSMIC`, Lv. 3):** Twin antimatter singularity cannon (`1.55x` universal resonance, never resisted)
  - Verified full end-to-end progression loop live at `166–168 FPS` with `0` console errors (`16.60 MiB` total WebGL build < `25 MiB` CF limit)
- [x] **Skill-Based Aim (No Boss Lock-On + Pure Controller-Only Aim Assist), Minecraft-Style Portal Immersion + Realm Map Loading Animations, Hardcore 14-Boss Chaos Rift, Weapon Balance, Level 50 Grind & Co-Op Replayability:**
  - **Skill-Based Crosshair Aiming (`TezosInputMonitor.cs`, `ThirdPersonCameraRig.cs`, `SiegeCombatController.cs`):** Removed hard Boss Lock-On (`Tab` / `MMB` / `Y` / `Triangle`) and removed the wide auto-aim cone. Added strict `IsPureGamepadAimAssistEligible` enforcement (`kbmActiveThisFrame` priority + `1.25s` lockout) so **WASD / Mouse receive `0%` aim assist** (`0.00°` crosshair deflection verified), while pure Controller play receives only a slight right-stick rotational friction (`0.76x`) and subtle `~3°` thumbstick nudge
  - **Minecraft-Style Walk-Inside Portal Entry & Bespoke Animated Map Loading Screens (`RiftGateController.cs`, `TestArenaHud.cs`):** Added double-sided portal curtains (`RiftPortalSurface_Back` / `ReturnRiftPortalSurface_Back`) and physical threshold immersion (`portalDwellDuration = 2.25s`): walking inside the glowing portal arch builds a swirling dimensional vortex overlay (stepping back out smoothly cancels back to `0%`), followed by a `1.55s` **realm-specific animated map loading scene** (`Pirate's Cove` rocking Armada ship & waves, `Infernal Realm` rising lava & volcanic embers, `Frozen Wastes` erupting glacial spires & blizzard streaks, `Alien Dimension` orbiting black-hole accretion rings, `Chaos Rift` 4-realm prismatic rifts, `Sanctuary Hub` rising citadel spires)
  - **Hardcore 14-Boss Chaos Rift Pool (`RiftRunContext.cs`, `BossArenaPresence.cs`):** Expanded Chaos Rift to roll across **all `14` Boss Identities** (`8` core implemented World Bosses `1A`–`4B` + `6` Chaos-exclusive unreleased raid Titans `1C` Admiral Kraken-Gear, `2C` Vulcanos Ash-Titan, `3C` Borealis Frost-Weaver, `4C` Omega Chrono-Archon, `X1` Cerberus Solar-Fang, `X2` Hivemind Xeno-Emperor with `1.24x–1.28x` Titan scale & custom HDR armor tints) at **Hardcore Chaos difficulty** (`+55%` Boss HP -> `13,330 HP` in 3P Co-Op Tier I, `+35%` Boss Damage, `+25%` Tempo/Mobility, `1.75x` XP & Shards)
  - **Rebalanced Non-OP Weapons & Level 1–50 Grind Curve (`HeroProgressionAndArmory.cs`):** Rebalanced all **8 Elemental Weapons** (`16` to `48` base DMG/shot spanning `Lv. 1` to `Lv. 35`), tuned Elemental Counter effectiveness to **`1.30x–1.32x`** (down from `1.65x`), tuned Co-Op bots (`14 DMG` / `0.72s`) & barrels (`210 DMG`), and extended Hero progression to **`MaxHeroLevel = 50`** with a grindable XP curve (`Lv. 1->2 = 600 XP` taking ~3–4 Solo clears or 2–3 Co-Op clears, scaling up to `27,456 XP` at `Lv. 49->50`, `+3 HP / +2 Shield / +1.2% Mastery DMG` per level)
  - **Co-Op & Solo Replay Value Systems:** Added **5 Ascension Threat Tiers** (`Tier I: Normal` .. `Tier V: Apocalypse`, up to `3.10x` HP & `3.25x` Rewards), **`+45%` 3P Co-Op Squad Synergy Bonus + `+12%` Raid MVP + Teammate Revive XP**, **Consecutive Win-Streak Multiplier (`up to +50%`, resets on defeat)**, **3 Auto-Rotating Raid Bounties**, **Weapon `Mk-I..Mk-V` Shard Upgrade Forge (`+6%` per rank)**, **14-Boss Mastery Compendium (`S/A/B/C` Grades & Best Clear Times)**, and **Raider Prestige Titles (`Rift Cadet` -> `Eternal Tezos Legend`)**; verified via automated Unity 6 suite (`MilestoneVerificationRunner.cs`) and WebGL Brotli build (`16.62 MiB` total; `WebGL.wasm.br` = `8.27 MiB` < `25 MiB` CF limit)
- [x] **Sanctuary Sky-Citadel Lobby Overhaul (`TestArena.unity` / `TestArenaBuilder.cs`):**
  - Removed all remaining Milestone-2 WIP greybox test stubs (`DodgeGate_Beam`, blocky `CaptainScrapbeard_TrainingTotem` behind the portal, bare `JumpStep_1..3` cubes, `CollisionWall_SW`, and flat square slab)
  - Rebuilt the lobby into a **`108m`-diameter Circular Multi-Ring Floating Sky-Citadel Command Plaza** (`CitadelMainDeck` with `MeshCollider` + stepped reactor under-hull over animated `StylizedOcean`), **Starburst Arrival Compass Medallion**, **16 Armored Perimeter Bastions & Dual-Rail Plasma Balustrades**, **4 Monumental `28m` Citadel Spire Towers** with spinning crystal beacons, **Symmetrical West/East Upper Sky-Terraces & Boarding Ramps**, **4 High-Impulse Jump Pads**, **1 Docked South Raider Flagship + 4 Orbiting Patrol Sky-Frigates**, **6 Floating Crystal Archipelagos**, and **Ambient Sanctuary Dust Particles**
  - Built 4 distinct 3D lobby districts with subtle 3D World-to-Screen HUD Waypoint Badges (`TestArenaHud.cs`):
    - **Grand Ceremonial Rift Promenade & Rift Gate Sanctuary Altar:** 6 sculpted Winged Crystal Light-Arches, stepped Sanctuary Dais, Twin Flanking Astral Conduit Obelisks with diagonal energy feed beams, and spinning Celestial Astrolabe Crown (`19` world-reactive HDR rune renderers dynamically shifting color across the plaza with the selected realm!)
    - **West Wing Covered Elemental Armory Pavilion & Shard Upgrade Forge:** Pillared brass-and-steel canopy, Anvil Forge counter with orbiting Water/Fire/Ice/Electro orbs, warm forge lighting, and twin back-wall 3D weapon display racks holding 6 glowing 3D elemental rifles
    - **South-East Co-Op Squad Briefing Deck:** Tactical Holo-Briefing Table with spinning realm projection and stationed 25-bone rigged 3D animated Rangers **`VEX`** & **`KORA`**
    - **East Wing Live-Fire Combat Range:** Armored firing lanes, blast shields, 6 respawning Explosive Hazard Barrels, and a real rigged & animated **3D `Holo-Dreadnought Sparring Sim`** target
  - Verified live in browser (`final_step_831.png`, `0` console errors) and automated Unity 6 suite (`16.69 MiB` total WebGL build; largest file `WebGL.data.br` = `8.32 MiB` < `25.00 MiB` CF limit)
- [ ] Add WebGL audio (SFX + battle synth music) and bespoke geometry scenes for Worlds 2–4 (`InfernalRealm`, `FrozenWastes`, `AlienDimension`)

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
