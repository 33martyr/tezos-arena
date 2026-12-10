using UnityEngine;
using UnityEngine.Rendering;

namespace TezosArena.RiftGate
{
    public enum BossProjectileKind
    {
        None = 0,
        PiratePowderKeg = 1,       // 1A Captain Scrapbeard: Flaming red/brass Pirate Powder-Keg Barrel
        PirateAnchor = 2,          // 1A Captain Scrapbeard: Spinning 3D Forged Iron & Brass Dread Anchor
        SpiderWebCocoon = 3,       // 1B Arachno-Corsair: Criss-crossed Silk Spiderweb Cocoon w/ Venom Sac
        MoltenLavaGlob = 4,        // 2A Cinderfang Behemoth: Spat Molten Magma Glob w/ Obsidian Crust Rocks
        HellfireBrimstoneHorn = 5, // 2B Ember Hellhound: Blazing Horned Demon Hellfire Skull
        GlacialIceSpear = 6,       // 3A Cryo-Leviathan: Multi-Crystal Jagged Glacial Cryo-Lance
        FrostClawCrescent = 7,     // 3B Glacier Stalker: Wide Curved 3-Blade Razor Frost-Claw Slash Arc
        VoidLaserLance = 8,        // 4A Astral Voidlord: 4.2m Piercing Orbital Void Laser Lance
        VoidBlackHole = 9,         // 4A Astral Voidlord: Black-Hole Singularity w/ Twin Accretion Rings
        XenoAcidScythe = 10,       // 4B Xeno-Stalker: Spinning Crossed Bioluminescent X-Scythe Blades
        PirateChainCannonball = 11,// 1A Captain Scrapbeard: Heavy Iron Broadside Chain-Shot & Armada Mortar Shell
        BioAcidMortarSac = 12      // 1B / 4B: High-Arc Brood Venom / Corrosive Bio-Acid Mortar Glob
    }

    public enum BossHazardKind
    {
        None = 0,
        MoltenLavaPool = 1,    // 2A / 2B: Bubbling Molten Lava Pool w/ Obsidian Crust & Magma Blisters
        StickySpiderWeb = 2,   // 1B: Sticky Venomous Spiderweb Floor Snare (Slows + Poisons)
        ImpalingIceSpire = 3,  // 3A: Towering 3.4m Erupting 3D Glacial Ice Crystal Spire
        CorrosiveAcidPool = 4  // 4B: Bubbling Bioluminescent Xeno-Acid Pool
    }

    public struct BossSignatureMaterials
    {
        public Material ironDark;
        public Material brassGold;
        public Material barrelRed;
        public Material silkWeb;
        public Material lavaBright;
        public Material fireBlast;
        public Material cannonGlow;
        public Material venomGreen;
        public Material iceCrystal;
        public Material voidViolet;
    }

    /// <summary>
    /// Pure static 3D procedural weapon & hazard mesh builder (no MonoBehaviour — zero scene serialization risk,
    /// zero runtime GC allocations after pool warmup at Start).
    /// Constructs lore-accurate 3D signature boss projectiles and ground hazards for all 8 World Bosses.
    /// </summary>
    public static class BossSignatureArsenal
    {
        private const int IgnoreRaycastLayer = 2;

        public const int ProjectileKindCount = 13;
        public const int HazardKindCount = 5;

        public static GameObject[] BuildAllProjectileVisuals(Transform spinPivot, BossSignatureMaterials m)
        {
            GameObject[] visuals = new GameObject[ProjectileKindCount];
            visuals[(int)BossProjectileKind.PiratePowderKeg]       = BuildPiratePowderKeg(spinPivot, m);
            visuals[(int)BossProjectileKind.PirateAnchor]          = BuildPirateDreadAnchor(spinPivot, m);
            visuals[(int)BossProjectileKind.SpiderWebCocoon]       = BuildSpiderWebCocoon(spinPivot, m);
            visuals[(int)BossProjectileKind.MoltenLavaGlob]        = BuildMoltenLavaGlob(spinPivot, m);
            visuals[(int)BossProjectileKind.HellfireBrimstoneHorn] = BuildHellfireBrimstoneSkull(spinPivot, m);
            visuals[(int)BossProjectileKind.GlacialIceSpear]       = BuildGlacialIceSpear(spinPivot, m);
            visuals[(int)BossProjectileKind.FrostClawCrescent]     = BuildFrostClawCrescent(spinPivot, m);
            visuals[(int)BossProjectileKind.VoidLaserLance]        = BuildVoidLaserLance(spinPivot, m);
            visuals[(int)BossProjectileKind.VoidBlackHole]         = BuildVoidBlackHole(spinPivot, m);
            visuals[(int)BossProjectileKind.XenoAcidScythe]        = BuildXenoAcidScythe(spinPivot, m);
            visuals[(int)BossProjectileKind.PirateChainCannonball] = BuildPirateChainCannonball(spinPivot, m);
            visuals[(int)BossProjectileKind.BioAcidMortarSac]      = BuildBioAcidMortarSac(spinPivot, m);

            for (int i = 1; i < ProjectileKindCount; i++)
            {
                if (visuals[i] != null) visuals[i].SetActive(false);
            }
            return visuals;
        }

        public static GameObject[] BuildAllHazardVisuals(Transform hazardRoot, BossSignatureMaterials m)
        {
            GameObject[] visuals = new GameObject[HazardKindCount];
            visuals[(int)BossHazardKind.MoltenLavaPool]    = BuildLavaPoolHazard(hazardRoot, m);
            visuals[(int)BossHazardKind.StickySpiderWeb]   = BuildSpiderWebHazard(hazardRoot, m);
            visuals[(int)BossHazardKind.ImpalingIceSpire]  = BuildImpalingIceSpireHazard(hazardRoot, m);
            visuals[(int)BossHazardKind.CorrosiveAcidPool] = BuildCorrosiveAcidHazard(hazardRoot, m);

            for (int i = 1; i < HazardKindCount; i++)
            {
                if (visuals[i] != null) visuals[i].SetActive(false);
            }
            return visuals;
        }

        private static GameObject Part(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Vector3 localEuler = default)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.layer = IgnoreRaycastLayer;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(localEuler);
            g.transform.localScale = localScale;
            Collider col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            Renderer r = g.GetComponent<Renderer>();
            if (r != null)
            {
                if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return g;
        }

        // 1A PRIMARY: 3D Flaming Pirate Powder-Keg Barrel (Red wood staves + Brass hoops + Sparking Fuse!)
        private static GameObject BuildPiratePowderKeg(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_PiratePowderKeg");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material red = m.barrelRed != null ? m.barrelRed : m.fireBlast;
            Material brass = m.brassGold != null ? m.brassGold : m.cannonGlow;
            Material spark = m.lavaBright != null ? m.lavaBright : m.cannonGlow;

            Part(root.transform, "KegBody", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.05f, 0.68f, 1.05f), red);
            Part(root.transform, "BrassHoopTop", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(1.12f, 0.08f, 1.12f), brass);
            Part(root.transform, "BrassHoopBot", PrimitiveType.Cylinder, new Vector3(0f, -0.38f, 0f), new Vector3(1.12f, 0.08f, 1.12f), brass);
            Part(root.transform, "FuseStem", PrimitiveType.Cylinder, new Vector3(0f, 0.78f, 0.10f), new Vector3(0.10f, 0.22f, 0.10f), m.ironDark, new Vector3(18f, 0f, 0f));
            Part(root.transform, "FuseSpark", PrimitiveType.Sphere, new Vector3(0f, 0.98f, 0.16f), Vector3.one * 0.42f, spark);
            return root;
        }

        // 1A SPECIAL: Giant 3D Forged Iron & Brass Pirate Dread Anchor (2.4m tall, tumbles end-over-end!)
        private static GameObject BuildPirateDreadAnchor(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_PirateDreadAnchor");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material iron = m.ironDark != null ? m.ironDark : m.cannonGlow;
            Material brass = m.brassGold != null ? m.brassGold : m.cannonGlow;
            Material glow = m.cannonGlow != null ? m.cannonGlow : m.lavaBright;

            // Main vertical forged shank + glowing top shackle ring + brass crossbar stock
            Part(root.transform, "AnchorShank", PrimitiveType.Cube, Vector3.zero, new Vector3(0.24f, 2.35f, 0.24f), iron);
            Part(root.transform, "ShackleRing", PrimitiveType.Cylinder, new Vector3(0f, 1.32f, 0f), new Vector3(0.68f, 0.10f, 0.68f), glow, new Vector3(90f, 0f, 0f));
            Part(root.transform, "BrassStock", PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(1.55f, 0.22f, 0.22f), brass);
            // Twin curved bottom crown & flukes
            Part(root.transform, "CrownBase", PrimitiveType.Cube, new Vector3(0f, -1.12f, 0f), new Vector3(0.76f, 0.28f, 0.28f), brass);
            Part(root.transform, "FlukeLeft", PrimitiveType.Cube, new Vector3(-0.66f, -0.84f, 0f), new Vector3(0.95f, 0.24f, 0.26f), iron, new Vector3(0f, 0f, -34f));
            Part(root.transform, "FlukeRight", PrimitiveType.Cube, new Vector3(0.66f, -0.84f, 0f), new Vector3(0.95f, 0.24f, 0.26f), iron, new Vector3(0f, 0f, 34f));
            Part(root.transform, "BarbLeft", PrimitiveType.Cube, new Vector3(-1.02f, -0.52f, 0f), new Vector3(0.36f, 0.36f, 0.22f), glow, new Vector3(0f, 0f, 45f));
            Part(root.transform, "BarbRight", PrimitiveType.Cube, new Vector3(1.02f, -0.52f, 0f), new Vector3(0.36f, 0.36f, 0.22f), glow, new Vector3(0f, 0f, 45f));
            return root;
        }

        // 1B: 3D Criss-Crossed Silk Spiderweb Cocoon wrapped around a pulsing Venom Sac
        private static GameObject BuildSpiderWebCocoon(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_SpiderWebCocoon");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material silk = m.silkWeb != null ? m.silkWeb : m.venomGreen;
            Material venom = m.venomGreen;

            Part(root.transform, "VenomSacCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.82f, 0.82f, 1.05f), venom);
            Part(root.transform, "SilkStrandA", PrimitiveType.Cube, Vector3.zero, new Vector3(1.55f, 0.08f, 0.10f), silk, new Vector3(0f, 25f, 35f));
            Part(root.transform, "SilkStrandB", PrimitiveType.Cube, Vector3.zero, new Vector3(1.55f, 0.08f, 0.10f), silk, new Vector3(0f, -25f, -35f));
            Part(root.transform, "SilkStrandC", PrimitiveType.Cube, Vector3.zero, new Vector3(0.10f, 1.50f, 0.08f), silk, new Vector3(30f, 0f, 0f));
            return root;
        }

        // 2A: 3D Spat Molten Lava Glob studded with jagged Obsidian Crust Rocks
        private static GameObject BuildMoltenLavaGlob(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_MoltenLavaGlob");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material lava = m.lavaBright;
            Material obsidian = m.ironDark != null ? m.ironDark : m.fireBlast;

            Part(root.transform, "MagmaCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(1.12f, 0.96f, 1.32f), lava);
            Part(root.transform, "ObsidianChunk1", PrimitiveType.Cube, new Vector3(0.34f, 0.28f, -0.10f), new Vector3(0.46f, 0.36f, 0.44f), obsidian, new Vector3(28f, 42f, 15f));
            Part(root.transform, "ObsidianChunk2", PrimitiveType.Cube, new Vector3(-0.36f, -0.22f, 0.16f), new Vector3(0.44f, 0.38f, 0.42f), obsidian, new Vector3(-34f, 18f, 52f));
            Part(root.transform, "ObsidianChunk3", PrimitiveType.Cube, new Vector3(0.05f, 0.38f, 0.26f), new Vector3(0.36f, 0.30f, 0.38f), obsidian, new Vector3(14f, -48f, 22f));
            return root;
        }

        // 2B: 3D Blazing Horned Brimstone Hellfire Skull
        private static GameObject BuildHellfireBrimstoneSkull(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_HellfireBrimstoneHorn");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material fire = m.lavaBright;
            Material horn = m.ironDark != null ? m.ironDark : m.fireBlast;

            Part(root.transform, "FireSkullCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.88f, 0.84f, 1.25f), fire);
            Part(root.transform, "SnoutJaw", PrimitiveType.Cube, new Vector3(0f, -0.14f, 0.46f), new Vector3(0.50f, 0.34f, 0.62f), m.fireBlast);
            Part(root.transform, "DemonHornL", PrimitiveType.Cube, new Vector3(-0.48f, 0.34f, -0.22f), new Vector3(0.18f, 0.18f, 1.05f), horn, new Vector3(-22f, -26f, 0f));
            Part(root.transform, "DemonHornR", PrimitiveType.Cube, new Vector3(0.48f, 0.34f, -0.22f), new Vector3(0.18f, 0.18f, 1.05f), horn, new Vector3(-22f, 26f, 0f));
            return root;
        }

        // 3A: 3D Multi-Crystal Jagged Glacial Cryo-Lance
        private static GameObject BuildGlacialIceSpear(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_GlacialIceSpear");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material ice = m.iceCrystal;
            Part(root.transform, "MainIceLance", PrimitiveType.Cube, Vector3.zero, new Vector3(0.38f, 0.38f, 2.75f), ice, new Vector3(0f, 0f, 45f));
            Part(root.transform, "SideShardL", PrimitiveType.Cube, new Vector3(-0.26f, 0.10f, -0.35f), new Vector3(0.24f, 0.24f, 1.45f), ice, new Vector3(8f, -16f, 30f));
            Part(root.transform, "SideShardR", PrimitiveType.Cube, new Vector3(0.26f, -0.10f, -0.35f), new Vector3(0.24f, 0.24f, 1.45f), ice, new Vector3(-8f, 16f, 60f));
            return root;
        }

        // 3B: 3D Wide Curved Razor Frost-Claw Slash Crescent (2.6m wide!)
        private static GameObject BuildFrostClawCrescent(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_FrostClawCrescent");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material ice = m.iceCrystal;
            Part(root.transform, "ClawCenterBlade", PrimitiveType.Cube, new Vector3(0f, 0f, 0.22f), new Vector3(1.25f, 0.12f, 0.52f), ice);
            Part(root.transform, "ClawWingL", PrimitiveType.Cube, new Vector3(-0.98f, 0f, -0.14f), new Vector3(1.10f, 0.10f, 0.38f), ice, new Vector3(0f, -32f, 0f));
            Part(root.transform, "ClawWingR", PrimitiveType.Cube, new Vector3(0.98f, 0f, -0.14f), new Vector3(1.10f, 0.10f, 0.38f), ice, new Vector3(0f, 32f, 0f));
            Part(root.transform, "ClawUpperEcho", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0.05f), new Vector3(1.65f, 0.07f, 0.28f), ice, new Vector3(0f, 0f, 6f));
            return root;
        }

        // 4A PRIMARY: 4.2m Orbital Void Laser Lance (Violet & Acid-Green Winged Beam!)
        private static GameObject BuildVoidLaserLance(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_VoidLaserLance");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Part(root.transform, "OuterVoidBeam", PrimitiveType.Cube, Vector3.zero, new Vector3(0.32f, 0.32f, 3.85f), m.voidViolet, new Vector3(0f, 0f, 45f));
            Part(root.transform, "AcidCoreBeam", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.16f, 4.25f), m.venomGreen);
            Part(root.transform, "StabilizerFinH", PrimitiveType.Cube, new Vector3(0f, 0f, -1.1f), new Vector3(1.15f, 0.08f, 0.65f), m.voidViolet);
            return root;
        }

        // 4A SPECIAL: 3D Black-Hole Gravity Singularity (Dark Event Horizon + Twin Accretion Rings!)
        private static GameObject BuildVoidBlackHole(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_VoidBlackHole");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material darkCore = m.ironDark != null ? m.ironDark : m.voidViolet;
            Part(root.transform, "EventHorizonCore", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.18f, darkCore);
            Part(root.transform, "AccretionRingViolet", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.45f, 0.05f, 2.45f), m.voidViolet, new Vector3(24f, 0f, 18f));
            Part(root.transform, "AccretionRingGreen", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.95f, 0.06f, 1.95f), m.venomGreen, new Vector3(-28f, 35f, -20f));
            return root;
        }

        // 4B: 3D Spinning Crossed Bioluminescent X-Scythe Blades
        private static GameObject BuildXenoAcidScythe(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_XenoAcidScythe");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Part(root.transform, "ScytheBladeA", PrimitiveType.Cube, Vector3.zero, new Vector3(2.15f, 0.10f, 0.34f), m.venomGreen, new Vector3(0f, 45f, 0f));
            Part(root.transform, "ScytheBladeB", PrimitiveType.Cube, Vector3.zero, new Vector3(2.15f, 0.10f, 0.34f), m.venomGreen, new Vector3(0f, -45f, 0f));
            Part(root.transform, "BioCoreNode", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.56f, m.voidViolet);
            return root;
        }

        // 1A ULTIMATE / TACTICAL: Twin Forged Iron Pirate Chain-Shot Broadside Cannonballs
        private static GameObject BuildPirateChainCannonball(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_PirateChainCannonball");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material iron = m.ironDark != null ? m.ironDark : m.cannonGlow;
            Material brass = m.brassGold != null ? m.brassGold : m.cannonGlow;

            Part(root.transform, "BallLeft", PrimitiveType.Sphere, new Vector3(-0.72f, 0f, 0f), Vector3.one * 0.76f, iron);
            Part(root.transform, "BallRight", PrimitiveType.Sphere, new Vector3(0.72f, 0f, 0f), Vector3.one * 0.76f, iron);
            Part(root.transform, "GlowCoreL", PrimitiveType.Cylinder, new Vector3(-0.72f, 0f, 0f), new Vector3(0.80f, 0.08f, 0.80f), m.cannonGlow);
            Part(root.transform, "GlowCoreR", PrimitiveType.Cylinder, new Vector3(0.72f, 0f, 0f), new Vector3(0.80f, 0.08f, 0.80f), m.cannonGlow);
            Part(root.transform, "ChainBar", PrimitiveType.Cube, Vector3.zero, new Vector3(1.35f, 0.14f, 0.18f), brass);
            return root;
        }

        // 1B / 4B ULTIMATE: Pulsing Bioluminescent Brood Venom / Corrosive Acid Mortar Sac
        private static GameObject BuildBioAcidMortarSac(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Proj_BioAcidMortarSac");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Part(root.transform, "MortarBioSac", PrimitiveType.Sphere, Vector3.zero, new Vector3(1.08f, 1.28f, 1.08f), m.venomGreen);
            Part(root.transform, "ChitinBandA", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.16f, 0.07f, 1.16f), m.voidViolet, new Vector3(32f, 0f, 18f));
            Part(root.transform, "ChitinBandB", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.16f, 0.07f, 1.16f), m.voidViolet, new Vector3(-32f, 45f, -18f));
            return root;
        }

        // =========================================================================
        // 3D PERSISTENT FLOOR HAZARDS (LAVA POOLS, STICKY WEBS, ICE SPIRES, ACID)
        // =========================================================================

        private static GameObject BuildLavaPoolHazard(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Hazard_MoltenLavaPool");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material obsidian = m.ironDark != null ? m.ironDark : m.fireBlast;
            Part(root.transform, "OuterScorchRim", PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(4.35f, 0.03f, 4.35f), m.fireBlast);
            Part(root.transform, "InnerMoltenMagma", PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(3.75f, 0.035f, 3.75f), m.lavaBright);
            Part(root.transform, "CrustRockA", PrimitiveType.Cube, new Vector3(-0.95f, 0.16f, 0.55f), new Vector3(0.68f, 0.24f, 0.58f), obsidian, new Vector3(12f, 34f, 8f));
            Part(root.transform, "CrustRockB", PrimitiveType.Cube, new Vector3(0.88f, 0.15f, -0.62f), new Vector3(0.62f, 0.22f, 0.54f), obsidian, new Vector3(-10f, -28f, 14f));
            Part(root.transform, "LavaBubble1", PrimitiveType.Sphere, new Vector3(0.25f, 0.18f, 0.30f), new Vector3(0.55f, 0.38f, 0.55f), m.lavaBright);
            Part(root.transform, "LavaBubble2", PrimitiveType.Sphere, new Vector3(-0.45f, 0.14f, -0.50f), new Vector3(0.42f, 0.30f, 0.42f), m.lavaBright);
            return root;
        }

        private static GameObject BuildSpiderWebHazard(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Hazard_StickySpiderWeb");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material silk = m.silkWeb != null ? m.silkWeb : m.venomGreen;
            for (int i = 0; i < 4; i++)
            {
                Part(root.transform, $"WebSpoke_{i}", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(4.10f, 0.04f, 0.12f), silk, new Vector3(0f, i * 45f, 0f));
            }
            Part(root.transform, "WebRingOuter", PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 0f), new Vector3(3.40f, 0.018f, 3.40f), m.venomGreen);
            Part(root.transform, "VenomNodeCenter", PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.65f, 0.34f, 0.65f), m.venomGreen);
            return root;
        }

        private static GameObject BuildImpalingIceSpireHazard(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Hazard_ImpalingIceSpire");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Material ice = m.iceCrystal;
            Part(root.transform, "FrostBaseDisc", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(2.45f, 0.04f, 2.45f), ice);
            Part(root.transform, "MainIceSpire", PrimitiveType.Cube, new Vector3(0f, 1.55f, 0f), new Vector3(0.72f, 3.25f, 0.72f), ice, new Vector3(4f, 25f, -3f));
            Part(root.transform, "SideCrystalA", PrimitiveType.Cube, new Vector3(-0.55f, 0.95f, 0.25f), new Vector3(0.46f, 1.95f, 0.46f), ice, new Vector3(12f, 10f, 22f));
            Part(root.transform, "SideCrystalB", PrimitiveType.Cube, new Vector3(0.52f, 0.88f, -0.28f), new Vector3(0.44f, 1.80f, 0.44f), ice, new Vector3(-14f, 40f, -20f));
            return root;
        }

        private static GameObject BuildCorrosiveAcidHazard(Transform parent, BossSignatureMaterials m)
        {
            GameObject root = new GameObject("Hazard_CorrosiveAcidPool");
            root.layer = IgnoreRaycastLayer;
            root.transform.SetParent(parent, false);

            Part(root.transform, "OuterBioRim", PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(4.05f, 0.025f, 4.05f), m.voidViolet);
            Part(root.transform, "InnerAcidPool", PrimitiveType.Cylinder, new Vector3(0f, 0.055f, 0f), new Vector3(3.55f, 0.03f, 3.55f), m.venomGreen);
            Part(root.transform, "AcidBubbleA", PrimitiveType.Sphere, new Vector3(0.55f, 0.16f, -0.35f), new Vector3(0.48f, 0.34f, 0.48f), m.venomGreen);
            Part(root.transform, "AcidBubbleB", PrimitiveType.Sphere, new Vector3(-0.62f, 0.15f, 0.42f), new Vector3(0.44f, 0.30f, 0.44f), m.venomGreen);
            return root;
        }
    }
}
