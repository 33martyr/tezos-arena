using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TezosArena.Core;
using TezosArena.Player;
using TezosArena.RiftGate;

namespace TezosArena.Editor
{
    /// <summary>
    /// Shared Premium Visuals Factory for TEZOS ARENA:
    /// - Generates tileable WebGL-compressed PBR surface detail textures (Sci-Fi Armor Panels, Hex Coliseum, Wood Planks)
    /// - Builds URP Global Post-Processing Volume (ACES Filmic Tonemapping, HDR Bloom, Vignette, Color Grading)
    /// - Creates WebGL 2.0 StylizedSky & StylizedOcean materials
    /// - Instantiates our upgraded Blender 3D Skinned Hero Rig (TezosHero_FoxMechanic.fbx) with URP materials & bone wiring
    /// - Builds stylized Co-Op Squad AI Ranger bots using the same lightweight 3D Hero FBX
    /// </summary>
    public static class PremiumVisualsFactory
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string TexturesDir = "Assets/_Project/Art/Textures";
        private const string HeroFbxPath = "Assets/_Project/Art/Models/Hero/TezosHero_FoxMechanic.fbx";
        private const string HeroAtlasPath = "Assets/_Project/Art/Textures/Tex_TezosHero_Albedo.png";
        private const string PostProfilePath = "Assets/_Project/Art/PostProcess_TezosArena.asset";
        private const int IgnoreRaycastLayer = 2;

        public static void EnsurePostProcessingAndSky(UnityEngine.Camera cam, Color zenith, Color horizon, Color cloud, Color sun)
        {
            // Ensure active URP asset supports HDR so Bloom glows crisply in WebGL 2.0!
            UniversalRenderPipelineAsset rp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (rp != null && !rp.supportsHDR)
            {
                rp.supportsHDR = true;
                EditorUtility.SetDirty(rp);
            }

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                UniversalAdditionalCameraData uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }

            Material skyMat = CreateOrUpdateSkyMaterial("Mat_StylizedSky_Default", zenith, horizon, cloud, sun);
            RenderSettings.skybox = skyMat;

            VolumeProfile profile = CreateOrUpdatePostProcessProfile();
            GameObject volGo = new GameObject("GlobalPostProcessVolume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        public static VolumeProfile CreateOrUpdatePostProcessProfile()
        {
            Directory.CreateDirectory("Assets/_Project/Art");
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.62f);
            bloom.scatter.Override(0.68f);
            bloom.clamp.Override(8.0f);

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.20f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(new Color(0.02f, 0.03f, 0.08f));

            if (!profile.TryGet(out ColorAdjustments ca)) ca = profile.Add<ColorAdjustments>(true);
            ca.active = true;
            ca.postExposure.Override(0.12f);
            ca.contrast.Override(12f);
            ca.saturation.Override(14f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        public static Material CreateOrUpdateSkyMaterial(string name, Color zenith, Color horizon, Color cloud, Color sun)
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/{name}.mat";
            Shader sh = Shader.Find("TezosArena/StylizedSky");
            if (sh == null) throw new InvalidOperationException("Shader 'TezosArena/StylizedSky' not found.");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            mat.SetColor("_ZenithColor", zenith);
            mat.SetColor("_HorizonColor", horizon);
            mat.SetColor("_NadirColor", zenith * 0.45f);
            mat.SetColor("_CloudColor", cloud);
            mat.SetColor("_SunColor", sun);
            mat.SetVector("_SunDir", new Vector4(-0.42f, 0.34f, 0.84f, 0f));
            mat.SetFloat("_StarIntensity", 0.95f);
            mat.SetFloat("_NebulaIntensity", 0.72f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material CreateOrUpdateOceanMaterial(string name, Color deep, Color shallow, Color crest)
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/{name}.mat";
            Shader sh = Shader.Find("TezosArena/StylizedOcean");
            if (sh == null) throw new InvalidOperationException("Shader 'TezosArena/StylizedOcean' not found.");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            mat.SetColor("_DeepColor", deep);
            mat.SetColor("_ShallowColor", shallow);
            mat.SetColor("_CrestColor", crest);
            mat.SetFloat("_WaveScale", 0.065f);
            mat.SetFloat("_WaveSpeed", 0.45f);
            mat.SetFloat("_EmissiveBoost", 0.90f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Generates crisp procedural 256x256 tileable surface textures (Albedo + Normal) so arenas & structures
        /// look like detailed sculpted sci-fi architecture instead of plain flat Unity cubes!
        /// </summary>
        public static void ApplyProceduralSurfaceDetail(Material mat, string patternKind, Vector2 tiling)
        {
            if (mat == null) return;
            EnsureProceduralTextures(patternKind, out Texture2D albedo, out Texture2D normal);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", 0.75f);
            }
            EditorUtility.SetDirty(mat);
        }

        private static void EnsureProceduralTextures(string kind, out Texture2D albedo, out Texture2D normal)
        {
            Directory.CreateDirectory(TexturesDir);
            string albPath = $"{TexturesDir}/Tex_Proc_{kind}_Albedo.png";
            string nrmPath = $"{TexturesDir}/Tex_Proc_{kind}_Normal.png";

            if (!File.Exists(albPath) || !File.Exists(nrmPath))
            {
                const int sz = 256;
                float[,] h = new float[sz, sz];
                Texture2D albTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);

                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float u = (float)x / sz;
                        float v = (float)y / sz;
                        float heightVal = 0.65f;
                        float shade = 0.88f;

                        if (kind == "SciFiPanel")
                        {
                            // Beveled modular armor plates with subtle seams & corner rivets
                            float gx = Mathf.Min(x % 128, 128 - (x % 128));
                            float gy = Mathf.Min(y % 128, 128 - (y % 128));
                            float edge = Mathf.Min(gx, gy);
                            float seam = Mathf.Clamp01(edge / 6f);
                            float subSeam = Mathf.Clamp01(Mathf.Min(Mathf.Min(x % 64, 64 - (x % 64)), Mathf.Min(y % 64, 64 - (y % 64))) / 3f);
                            float grain = Mathf.Sin(u * 190f + v * 32f) * 0.025f + Mathf.Cos(v * 140f) * 0.02f;
                            heightVal = 0.35f + seam * 0.45f + subSeam * 0.15f + grain;
                            shade = 0.70f + seam * 0.24f + subSeam * 0.06f + grain;
                        }
                        else if (kind == "HexDeck")
                        {
                            // Tech coliseum stone-hex floor pattern with recessed grooves
                            float fx = Mathf.Abs(((u * 4f) % 1f) - 0.5f) * 2f;
                            float fy = Mathf.Abs(((v * 4f) % 1f) - 0.5f) * 2f;
                            float diag = Mathf.Abs(fx + fy - 1.0f);
                            float groove = Mathf.Clamp01((Mathf.Min(1f - fx, Mathf.Min(1f - fy, diag * 0.85f))) * 9f);
                            float speckle = Mathf.Sin(x * 0.41f) * Mathf.Cos(y * 0.37f) * 0.04f;
                            heightVal = 0.30f + groove * 0.60f + speckle;
                            shade = 0.74f + groove * 0.22f + speckle;
                        }
                        else // WoodPlanks
                        {
                            int plank = y / 32;
                            float py = y % 32;
                            float plankEdge = Mathf.Clamp01(Mathf.Min(py, 32f - py) / 3f);
                            float jointX = ((x + plank * 97) % 256);
                            float jointEdge = Mathf.Clamp01(Mathf.Min(jointX, 256f - jointX) / 3f);
                            float grain = Mathf.Sin(v * 240f + Mathf.Sin(u * 18f + plank) * 2.4f) * 0.06f;
                            heightVal = 0.35f + plankEdge * jointEdge * 0.52f + grain;
                            shade = 0.72f + plankEdge * jointEdge * 0.22f + grain;
                        }

                        h[x, y] = heightVal;
                        float s = Mathf.Clamp01(shade);
                        albTex.SetPixel(x, y, new Color(s, s, s, 1f));
                    }
                }
                albTex.Apply();
                File.WriteAllBytes(albPath, albTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(albTex);

                // Compute clean tangent-space OpenGL normal map from height field
                Texture2D nrmTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float hL = h[(x - 1 + sz) % sz, y];
                        float hR = h[(x + 1) % sz, y];
                        float hD = h[x, (y - 1 + sz) % sz];
                        float hU = h[x, (y + 1) % sz];
                        Vector3 n = new Vector3((hL - hR) * 2.8f, (hD - hU) * 2.8f, 1.0f).normalized;
                        nrmTex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                    }
                }
                nrmTex.Apply();
                File.WriteAllBytes(nrmPath, nrmTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(nrmTex);

                AssetDatabase.ImportAsset(albPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(nrmPath, ImportAssetOptions.ForceUpdate);
            }

            ConfigureProcImporter(albPath, isNormal: false);
            ConfigureProcImporter(nrmPath, isNormal: true);
            albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
        }

        private static void ConfigureProcImporter(string path, bool isNormal)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;
            TextureImporterType t = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != t) { imp.textureType = t; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (imp.maxTextureSize != 256) { imp.maxTextureSize = 256; dirty = true; }
            if (!imp.crunchedCompression) { imp.crunchedCompression = true; dirty = true; }
            if (imp.compressionQuality != 75) { imp.compressionQuality = 75; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        private static Material EnsureHeroBodyAtlasMaterial()
        {
            if (File.Exists(HeroAtlasPath))
            {
                AssetDatabase.ImportAsset(HeroAtlasPath, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter imp = AssetImporter.GetAtPath(HeroAtlasPath) as TextureImporter;
                if (imp != null)
                {
                    bool dirty = false;
                    if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
                    if (!imp.sRGBTexture) { imp.sRGBTexture = true; dirty = true; }
                    if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                    if (imp.maxTextureSize != 512) { imp.maxTextureSize = 512; dirty = true; }
                    if (!imp.crunchedCompression) { imp.crunchedCompression = true; dirty = true; }
                    if (imp.compressionQuality != 85) { imp.compressionQuality = 85; dirty = true; }
                    if (dirty) imp.SaveAndReimport();
                }
            }

            Material mat = TestArenaBuilder.MakeUrpMat("Mat_HeroBodyAtlas", Color.white, 0.36f, 0.06f);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HeroAtlasPath);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", Vector2.one);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Material EnsureAcrobaticTrailMaterial(string matName, Color baseCol, Color hdrEmit)
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/{matName}.mat";
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetColor("_BaseColor", hdrEmit);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", hdrEmit);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Maps Blender material slot names cleanly onto vibrant URP Lit + HDR Emissive materials
        /// so every imported FBX character & boss glows cleanly under URP Bloom!
        /// </summary>
        public static Material ResolveUrpMaterialByName(string slotName, Color? squadArmorOverride = null)
        {
            string clean = (slotName ?? "").Replace(" (Instance)", "").Trim();
            if (clean.Contains("HeroBodyAtlas"))  return EnsureHeroBodyAtlasMaterial();
            if (clean.Contains("FurCopper"))      return TestArenaBuilder.MakeUrpMat("Mat_HeroFurCopper",   new Color(0.86f, 0.42f, 0.14f), 0.24f);
            if (clean.Contains("FurSand"))        return TestArenaBuilder.MakeUrpMat("Mat_HeroFurSand",     new Color(0.62f, 0.30f, 0.12f), 0.24f);
            if (clean.Contains("FurCream"))       return TestArenaBuilder.MakeUrpMat("Mat_HeroFurCream",    new Color(0.96f, 0.90f, 0.76f), 0.22f);
            if (clean.Contains("EyeAmber"))       return TestArenaBuilder.MakeUrpMat("Mat_HeroEyeAmber",    new Color(1.00f, 0.72f, 0.12f), 0.88f, 0f, new Color(1.35f, 0.85f, 0.12f));
            if (clean.Contains("DarkAccent"))     return TestArenaBuilder.MakeUrpMat("Mat_HeroDarkAccent",  new Color(0.09f, 0.07f, 0.07f), 0.45f);
            if (clean.Contains("SuitDark"))       return TestArenaBuilder.MakeUrpMat("Mat_HeroSuitDark",    new Color(0.14f, 0.12f, 0.24f), 0.48f, 0.30f);
            if (clean.Contains("ArmorPurple"))
            {
                if (squadArmorOverride.HasValue)
                    return TestArenaBuilder.MakeUrpMat("Mat_SquadArmor_" + ColorUtility.ToHtmlStringRGB(squadArmorOverride.Value), squadArmorOverride.Value, 0.62f, 0.50f);
                return TestArenaBuilder.MakeUrpMat("Mat_HeroArmorPurple", new Color(0.38f, 0.16f, 0.66f), 0.65f, 0.52f);
            }
            if (clean.Contains("GlowCyan"))
            {
                if (squadArmorOverride.HasValue)
                {
                    Color sc = Color.Lerp(squadArmorOverride.Value, Color.white, 0.45f);
                    return TestArenaBuilder.MakeUrpMat("Mat_SquadGlow_" + ColorUtility.ToHtmlStringRGB(sc), sc, 0.82f, 0f, sc * 2.2f);
                }
                return TestArenaBuilder.MakeUrpMat("Mat_GlowCyan", new Color(0.12f, 0.94f, 1.00f), 0.82f, 0f, new Color(0.16f, 1.65f, 2.05f));
            }
            if (clean.Contains("GlowPurple"))     return TestArenaBuilder.MakeUrpMat("Mat_GlowPurple",      new Color(0.70f, 0.28f, 1.00f), 0.82f, 0f, new Color(1.30f, 0.42f, 2.10f));
            if (clean.Contains("WrenchMetal"))    return TestArenaBuilder.MakeUrpMat("Mat_HeroWrenchMetal", new Color(0.78f, 0.83f, 0.90f), 0.78f, 0.82f);

            // Boss 1A Captain Scrapbeard
            if (clean.Contains("ScrapbeardBrass"))return TestArenaBuilder.MakeUrpMat("Mat_ScrapbeardBrass", new Color(0.80f, 0.56f, 0.20f), 0.66f, 0.78f);
            if (clean.Contains("ScrapbeardIron")) return TestArenaBuilder.MakeUrpMat("Mat_ScrapbeardIron",  new Color(0.20f, 0.23f, 0.30f), 0.58f, 0.72f);
            if (clean.Contains("ScrapbeardHat"))  return TestArenaBuilder.MakeUrpMat("Mat_ScrapbeardHat",   new Color(0.16f, 0.10f, 0.08f), 0.36f, 0.10f);
            if (clean.Contains("ScrapbeardGold")) return TestArenaBuilder.MakeUrpMat("Mat_ScrapbeardGold",  new Color(0.96f, 0.76f, 0.22f), 0.74f, 0.86f);
            if (clean.Contains("ScrapbeardCore")) return TestArenaBuilder.MakeUrpMat("Mat_ScrapbeardCore",  new Color(1.00f, 0.48f, 0.08f), 0.82f, 0f, new Color(2.40f, 1.05f, 0.16f));
            if (clean.Contains("ScrapbeardCyan")) return TestArenaBuilder.MakeUrpMat("Mat_ScrapbeardCyan",  new Color(0.14f, 0.94f, 1.00f), 0.84f, 0f, new Color(0.20f, 1.90f, 2.30f));

            // Boss 2A Infernal Magma Hound
            if (clean.Contains("MagmaObsidian"))  return TestArenaBuilder.MakeUrpMat("Mat_MagmaObsidian",   new Color(0.11f, 0.08f, 0.09f), 0.54f, 0.42f);
            if (clean.Contains("MagmaChar"))      return TestArenaBuilder.MakeUrpMat("Mat_MagmaCharCrust",  new Color(0.32f, 0.10f, 0.05f), 0.44f, 0.22f);
            if (clean.Contains("MagmaLava"))      return TestArenaBuilder.MakeUrpMat("Mat_MagmaLavaVeins",  new Color(1.00f, 0.30f, 0.04f), 0.80f, 0f, new Color(2.40f, 0.65f, 0.06f));
            if (clean.Contains("MagmaHot"))       return TestArenaBuilder.MakeUrpMat("Mat_MagmaHotCore",    new Color(1.00f, 0.62f, 0.10f), 0.85f, 0f, new Color(2.80f, 1.45f, 0.18f));

            // Boss 2B Ember Hellhound (CC-BY 4.0)
            if (clean.Contains("EmberHide"))      return TestArenaBuilder.MakeUrpMat("Mat_EmberHide",        new Color(0.11f, 0.06f, 0.08f), 0.52f, 0.32f);
            if (clean.Contains("EmberCrimson"))   return TestArenaBuilder.MakeUrpMat("Mat_EmberCrimson",     new Color(0.46f, 0.09f, 0.06f), 0.46f, 0.25f);
            if (clean.Contains("EmberHorn"))      return TestArenaBuilder.MakeUrpMat("Mat_EmberHorn",        new Color(0.95f, 0.26f, 0.04f), 0.80f, 0.15f, new Color(2.40f, 0.62f, 0.08f));
            if (clean.Contains("EmberGlow"))      return TestArenaBuilder.MakeUrpMat("Mat_EmberGlow",        new Color(1.00f, 0.66f, 0.12f), 0.86f, 0f,    new Color(2.90f, 1.55f, 0.20f));

            // Boss 3A Ice Elemental
            if (clean.Contains("CryoDeep"))       return TestArenaBuilder.MakeUrpMat("Mat_CryoDeepGlacier", new Color(0.10f, 0.42f, 0.78f), 0.82f, 0.26f);
            if (clean.Contains("CryoFrost"))      return TestArenaBuilder.MakeUrpMat("Mat_CryoFrostArmor",  new Color(0.45f, 0.84f, 1.00f), 0.84f, 0.18f);
            if (clean.Contains("CryoSnow"))       return TestArenaBuilder.MakeUrpMat("Mat_CryoSnowCrystal", new Color(0.88f, 0.97f, 1.00f), 0.88f, 0.10f, new Color(0.45f, 0.88f, 1.25f));
            if (clean.Contains("CryoEnergy"))     return TestArenaBuilder.MakeUrpMat("Mat_CryoEnergyCore",  new Color(0.28f, 0.96f, 1.00f), 0.90f, 0f, new Color(0.35f, 2.15f, 2.60f));

            // Boss 3B Frost Predator (CC-BY 4.0)
            if (clean.Contains("FrostPredHide"))  return TestArenaBuilder.MakeUrpMat("Mat_FrostPredHide",   new Color(0.14f, 0.25f, 0.44f), 0.48f, 0.20f);
            if (clean.Contains("FrostPredFur"))   return TestArenaBuilder.MakeUrpMat("Mat_FrostPredFur",    new Color(0.76f, 0.91f, 1.00f), 0.36f, 0.05f);
            if (clean.Contains("FrostPredClaw"))  return TestArenaBuilder.MakeUrpMat("Mat_FrostPredClaw",   new Color(0.20f, 0.90f, 1.00f), 0.84f, 0.28f, new Color(0.28f, 1.65f, 2.15f));
            if (clean.Contains("FrostPredGlow"))  return TestArenaBuilder.MakeUrpMat("Mat_FrostPredGlow",   new Color(0.42f, 0.98f, 1.00f), 0.90f, 0f,    new Color(0.45f, 2.35f, 2.80f));

            // Boss 4A Void Guardian
            if (clean.Contains("VoidObsidian"))   return TestArenaBuilder.MakeUrpMat("Mat_VoidObsidianMetal", new Color(0.14f, 0.10f, 0.26f), 0.68f, 0.78f);
            if (clean.Contains("VoidPurple"))     return TestArenaBuilder.MakeUrpMat("Mat_VoidPurpleArmor",   new Color(0.42f, 0.16f, 0.74f), 0.66f, 0.60f);
            if (clean.Contains("VoidNeon"))       return TestArenaBuilder.MakeUrpMat("Mat_VoidNeonViolet",    new Color(0.78f, 0.24f, 1.00f), 0.85f, 0f, new Color(1.85f, 0.45f, 2.50f));
            if (clean.Contains("VoidAcid"))       return TestArenaBuilder.MakeUrpMat("Mat_VoidAcidGreen",     new Color(0.18f, 1.00f, 0.48f), 0.85f, 0f, new Color(0.30f, 2.30f, 0.95f));

            // Boss 4B Monster Alien
            if (clean.Contains("XenoChitin"))     return TestArenaBuilder.MakeUrpMat("Mat_XenoChitinDark",    new Color(0.14f, 0.10f, 0.28f), 0.64f, 0.40f);
            if (clean.Contains("XenoViolet"))     return TestArenaBuilder.MakeUrpMat("Mat_XenoVioletCarap",   new Color(0.46f, 0.18f, 0.78f), 0.70f, 0.52f);
            if (clean.Contains("XenoBio"))        return TestArenaBuilder.MakeUrpMat("Mat_XenoBioGreen",      new Color(0.18f, 0.98f, 0.48f), 0.85f, 0f, new Color(0.28f, 2.10f, 0.85f));

            return TestArenaBuilder.MakeUrpMat("Mat_DefaultFallback", new Color(0.55f, 0.58f, 0.68f), 0.45f);
        }

        public static void ApplyUrpMaterialsToInstance(GameObject instance, Color? squadArmorOverride = null)
        {
            if (instance == null) return;
            Renderer[] rends = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                Material[] mats = r.sharedMaterials;
                Material[] mapped = new Material[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    mapped[m] = ResolveUrpMaterialByName(mats[m] != null ? mats[m].name : "", squadArmorOverride);
                }
                r.sharedMaterials = mapped;
            }
        }

        private static Transform FindDeepChild(Transform root, string exactName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, exactName, StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform res = FindDeepChild(root.GetChild(i), exactName);
                if (res != null) return res;
            }
            return null;
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }

        /// <summary>
        /// Builds our playable Hero using the REAL upgraded Blender 3D Skinned Alien-Fox Mechanic FBX!
        /// </summary>
        public static GameObject BuildUpgraded3DHero(
            Vector3 spawnPos,
            out HeroCharacterMotor motor,
            out HeroProceduralAnimator heroAnim)
        {
            AssetDatabase.Refresh();
            GameObject heroGo = new GameObject("TezosArenaHero");
            heroGo.layer = IgnoreRaycastLayer;
            heroGo.transform.position = spawnPos;

            CharacterController cc = heroGo.AddComponent<CharacterController>();
            cc.height = 1.84f;
            cc.radius = 0.44f;
            cc.center = new Vector3(0f, 0.92f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;
            cc.skinWidth = 0.04f;

            motor = heroGo.AddComponent<HeroCharacterMotor>();
            motor.spawnPosition = spawnPos;

            heroAnim = heroGo.AddComponent<HeroProceduralAnimator>();
            heroAnim.motor = motor;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.layer = IgnoreRaycastLayer;
            visualRoot.transform.SetParent(heroGo.transform, false);
            heroAnim.visualRoot = visualRoot.transform;

            RuntimeAnimatorController heroCtrl = AnimationRigFactory.EnsureHeroAnimatorController(HeroFbxPath);
            GameObject heroFbx = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFbxPath);
            if (heroFbx != null)
            {
                // Wrap FBX instance inside a plain scene GameObject rotated 180 deg around Y (and use Object.Instantiate
                // rather than PrefabInstance) so subsequent AssetDatabase imports can NEVER reset Hero forward (+Z) facing!
                GameObject facingPivot = new GameObject("HeroFacingPivot");
                facingPivot.layer = IgnoreRaycastLayer;
                facingPivot.transform.SetParent(visualRoot.transform, false);
                facingPivot.transform.localPosition = Vector3.zero;
                facingPivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                facingPivot.transform.localScale = Vector3.one;

                GameObject modelInst = UnityEngine.Object.Instantiate(heroFbx, facingPivot.transform);
                modelInst.name = "TezosHero_FoxMechanic_3D";
                modelInst.transform.localPosition = Vector3.zero;
                modelInst.transform.localRotation = Quaternion.identity;
                modelInst.transform.localScale = Vector3.one;
                SetLayerRecursive(modelInst.transform, IgnoreRaycastLayer);
                ApplyUrpMaterialsToInstance(modelInst);

                // Wire real Unity Animator + 13-clip AC_TezosHero.controller!
                Animator anim = modelInst.GetComponent<Animator>();
                if (anim == null) anim = modelInst.AddComponent<Animator>();
                anim.runtimeAnimatorController = heroCtrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                heroAnim.optionalUnityAnimator = anim;

                // Keep bone references cleanly mapped for diagnostics & safe fallback
                heroAnim.torsoPivot = FindDeepChild(modelInst.transform, "Chest") ?? FindDeepChild(modelInst.transform, "Spine");
                heroAnim.headPivot = FindDeepChild(modelInst.transform, "Head");
                heroAnim.leftArmPivot = FindDeepChild(modelInst.transform, "UpperArm_L");
                heroAnim.rightArmPivot = FindDeepChild(modelInst.transform, "UpperArm_R");
                heroAnim.leftLegPivot = FindDeepChild(modelInst.transform, "Thigh_L");
                heroAnim.rightLegPivot = FindDeepChild(modelInst.transform, "Thigh_R");

                Transform t1 = FindDeepChild(modelInst.transform, "Tail_1");
                Transform t2 = FindDeepChild(modelInst.transform, "Tail_2");
                Transform t3 = FindDeepChild(modelInst.transform, "Tail_3");
                if (t1 != null && t2 != null && t3 != null) heroAnim.tailSegments = new[] { t1, t2, t3 };
                else if (t1 != null && t2 != null) heroAnim.tailSegments = new[] { t1, t2 };
                else if (t1 != null) heroAnim.tailSegments = new[] { t1 };

                // Attach Twin-Turbine Jetpack Afterburner Glow + Acrobatic Dodge-Roll & Omni-Wrench Plasma Trails!
                Transform chestBone = heroAnim.torsoPivot;
                if (chestBone != null)
                {
                    Material jetGlowMat = TestArenaBuilder.MakeUrpMat(
                        "Mat_HeroJetpackFlame",
                        new Color(0.18f, 0.96f, 1.00f),
                        0.90f,
                        0f,
                        new Color(0.28f, 2.35f, 2.90f));

                    GameObject thrusterRoot = new GameObject("JetpackThrusterRoot");
                    thrusterRoot.layer = IgnoreRaycastLayer;
                    thrusterRoot.transform.position = spawnPos + new Vector3(0f, 0.78f, -0.17f);
                    thrusterRoot.transform.rotation = Quaternion.identity;
                    thrusterRoot.transform.SetParent(chestBone, true);

                    TestArenaBuilder.AddPart(thrusterRoot.transform, "JetFlame_L", PrimitiveType.Sphere, new Vector3(-0.09f, -0.05f, -0.01f), new Vector3(0.068f, 0.15f, 0.068f), jetGlowMat, new Vector3(14f, 0f, -10f), true, IgnoreRaycastLayer);
                    TestArenaBuilder.AddPart(thrusterRoot.transform, "JetFlame_R", PrimitiveType.Sphere, new Vector3( 0.09f, -0.05f, -0.01f), new Vector3(0.068f, 0.15f, 0.068f), jetGlowMat, new Vector3(14f, 0f,  10f), true, IgnoreRaycastLayer);
                    heroAnim.backpackThrusterGlow = thrusterRoot.transform;

                    GameObject rollTrailGo = new GameObject("HeroAcrobaticTrail");
                    rollTrailGo.layer = IgnoreRaycastLayer;
                    rollTrailGo.transform.position = spawnPos + new Vector3(0f, 0.88f, -0.18f);
                    rollTrailGo.transform.SetParent(chestBone, true);
                    TrailRenderer rollTrail = rollTrailGo.AddComponent<TrailRenderer>();
                    rollTrail.time = 0.24f;
                    rollTrail.minVertexDistance = 0.06f;
                    rollTrail.startWidth = 0.34f;
                    rollTrail.endWidth = 0.02f;
                    rollTrail.numCornerVertices = 3;
                    rollTrail.numCapVertices = 2;
                    rollTrail.shadowCastingMode = ShadowCastingMode.Off;
                    rollTrail.receiveShadows = false;
                    rollTrail.sharedMaterial = EnsureAcrobaticTrailMaterial("Mat_HeroRollTrail", new Color(0.14f, 0.95f, 1.0f), new Color(0.20f, 1.95f, 2.45f));
                    rollTrail.emitting = false;
                    heroAnim.acrobaticTrail = rollTrail;
                }

                Transform handRBone = FindDeepChild(modelInst.transform, "Hand_R");
                if (handRBone != null)
                {
                    GameObject muzzleGo = new GameObject("GunMuzzlePoint");
                    muzzleGo.layer = IgnoreRaycastLayer;
                    muzzleGo.transform.position = handRBone.position + heroGo.transform.forward * 0.62f + Vector3.up * 0.08f;
                    muzzleGo.transform.rotation = heroGo.transform.rotation;
                    muzzleGo.transform.SetParent(handRBone, true);
                    heroAnim.gunMuzzlePoint = muzzleGo.transform;
                    heroAnim.wrenchPivot = muzzleGo.transform;

                    Material muzzleFlashMat = TestArenaBuilder.MakeUrpMat(
                        "Mat_HeroGunMuzzleFlash",
                        new Color(0.25f, 0.98f, 1.00f),
                        0.92f,
                        0f,
                        new Color(0.55f, 2.85f, 3.30f));

                    GameObject flashRoot = new GameObject("GunMuzzleFlash");
                    flashRoot.layer = IgnoreRaycastLayer;
                    flashRoot.transform.SetParent(muzzleGo.transform, false);
                    flashRoot.transform.localPosition = Vector3.zero;
                    TestArenaBuilder.AddPart(flashRoot.transform, "FlashCrossA", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.32f, 0.08f, 0.08f), muzzleFlashMat, null, true, IgnoreRaycastLayer);
                    TestArenaBuilder.AddPart(flashRoot.transform, "FlashCrossB", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.08f, 0.32f, 0.08f), muzzleFlashMat, null, true, IgnoreRaycastLayer);
                    TestArenaBuilder.AddPart(flashRoot.transform, "FlashJet",    PrimitiveType.Sphere, new Vector3(0f, 0f, 0.14f), new Vector3(0.14f, 0.14f, 0.34f), muzzleFlashMat, null, true, IgnoreRaycastLayer);
                    flashRoot.transform.localScale = Vector3.zero;
                    heroAnim.gunMuzzleFlash = flashRoot.transform;

                    // 3D Elemental Barrel Coils & Energy Core mounted along the rifle barrel (re-tints live per equipped element!)
                    GameObject coreRingA = TestArenaBuilder.AddPart(muzzleGo.transform, "ElementalBarrelRingA", PrimitiveType.Cylinder, new Vector3(0f, -0.01f, -0.08f), new Vector3(0.11f, 0.025f, 0.11f), muzzleFlashMat, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
                    GameObject coreRingB = TestArenaBuilder.AddPart(muzzleGo.transform, "ElementalBarrelRingB", PrimitiveType.Cylinder, new Vector3(0f, -0.01f, -0.20f), new Vector3(0.13f, 0.025f, 0.13f), muzzleFlashMat, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
                    GameObject coreOrb   = TestArenaBuilder.AddPart(muzzleGo.transform, "ElementalPowerCell",   PrimitiveType.Sphere,   new Vector3(0f, 0.05f, -0.15f),  new Vector3(0.085f, 0.085f, 0.16f), muzzleFlashMat, null, true, IgnoreRaycastLayer);
                    heroAnim.weaponGlowRenderers = new[]
                    {
                        coreRingA.GetComponent<Renderer>(),
                        coreRingB.GetComponent<Renderer>(),
                        coreOrb.GetComponent<Renderer>()
                    };

                    GameObject wrenchTrailGo = new GameObject("GunMeleePlasmaTrail");
                    wrenchTrailGo.layer = IgnoreRaycastLayer;
                    wrenchTrailGo.transform.SetParent(muzzleGo.transform, false);
                    wrenchTrailGo.transform.localPosition = Vector3.zero;

                    TrailRenderer wrenchTrail = wrenchTrailGo.AddComponent<TrailRenderer>();
                    wrenchTrail.time = 0.16f;
                    wrenchTrail.minVertexDistance = 0.05f;
                    wrenchTrail.startWidth = 0.22f;
                    wrenchTrail.endWidth = 0.01f;
                    wrenchTrail.numCornerVertices = 3;
                    wrenchTrail.shadowCastingMode = ShadowCastingMode.Off;
                    wrenchTrail.receiveShadows = false;
                    wrenchTrail.sharedMaterial = EnsureAcrobaticTrailMaterial("Mat_HeroWrenchTrail", new Color(0.55f, 0.32f, 1.0f), new Color(0.85f, 1.55f, 2.65f));
                    wrenchTrail.emitting = false;
                    heroAnim.wrenchArcTrail = wrenchTrail;
                }
            }
            else
            {
                Debug.LogWarning($"[TezosArena] Hero FBX missing at {HeroFbxPath}; fallback capsule created.");
                Material fallback = TestArenaBuilder.MakeUrpMat("Mat_HeroFurCopper", new Color(0.84f, 0.42f, 0.14f), 0.24f);
                TestArenaBuilder.AddPart(visualRoot.transform, "HeroFallback", PrimitiveType.Capsule, new Vector3(0f, 0.92f, 0f), new Vector3(0.6f, 0.92f, 0.6f), fallback, null, true, IgnoreRaycastLayer);
            }

            // Subtle bright rim light attached to hero so fur & cyan gear shine even in dramatic dark arenas
            GameObject rimGo = new GameObject("HeroRimLight");
            rimGo.transform.SetParent(heroGo.transform, false);
            rimGo.transform.localPosition = new Vector3(0f, 2.1f, -1.6f);
            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.range = 6.5f;
            rim.intensity = 2.6f;
            rim.color = new Color(0.55f, 0.88f, 1.0f);

            return heroGo;
        }

        /// <summary>
        /// Spawns a stylized 3D Co-Op Squad Companion Bot (using the same lightweight Hero FBX with unique squad armor tint!).
        /// </summary>
        public static CoopSquadBot BuildCoopSquadBot(
            string callsign,
            string roleTitle,
            Vector3 spawnPos,
            Color armorTint,
            float orbitRadius,
            float orbitSpeed,
            float phaseOffset)
        {
            GameObject botGo = new GameObject($"CoopBot_{callsign}");
            botGo.transform.position = spawnPos;

            RuntimeAnimatorController heroCtrl = AnimationRigFactory.EnsureHeroAnimatorController(HeroFbxPath);
            GameObject heroFbx = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFbxPath);
            Animator botAnim = null;
            if (heroFbx != null)
            {
                GameObject botFacingPivot = new GameObject("BotFacingPivot");
                botFacingPivot.transform.SetParent(botGo.transform, false);
                botFacingPivot.transform.localPosition = Vector3.zero;
                botFacingPivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                botFacingPivot.transform.localScale = Vector3.one;

                GameObject inst = UnityEngine.Object.Instantiate(heroFbx, botFacingPivot.transform);
                inst.name = $"BotMesh_{callsign}";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.96f;
                ApplyUrpMaterialsToInstance(inst, squadArmorOverride: armorTint);

                botAnim = inst.GetComponent<Animator>();
                if (botAnim == null) botAnim = inst.AddComponent<Animator>();
                botAnim.runtimeAnimatorController = heroCtrl;
                botAnim.applyRootMotion = false;
                botAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            // Glowing overhead squad beacon ring so player immediately tracks their Co-Op teammates in big battles!
            Material beaconMat = TestArenaBuilder.MakeUrpMat("Mat_SquadBeacon_" + callsign, armorTint, 0.85f, 0f, armorTint * 2.2f);
            TestArenaBuilder.AddPart(botGo.transform, "SquadHoloRing", PrimitiveType.Cylinder, new Vector3(0f, 2.28f, 0f), new Vector3(0.55f, 0.04f, 0.55f), beaconMat, null, true);

            CoopSquadBot bot = botGo.AddComponent<CoopSquadBot>();
            bot.callsign = callsign;
            bot.roleTitle = roleTitle;
            bot.accentColor = armorTint;
            bot.botAnimator = botAnim;
            bot.orbitRadius = orbitRadius;
            bot.orbitSpeed = orbitSpeed;
            bot.phaseOffset = phaseOffset;
            return bot;
        }

        /// <summary>
        /// Spawns a stationed 3D animated Co-Op Squad Ranger NPC in the Grand Sanctuary Lobby (playing Hero_Idle
        /// around the Tactical Raid Holo-Briefing Table with custom squad armor colors).
        /// </summary>
        public static GameObject BuildLobbySquadNpc(
            Transform parent,
            string callsign,
            Vector3 worldPos,
            Vector3 lookAtWorldPos,
            Color armorTint)
        {
            GameObject npcGo = new GameObject($"SanctuaryRanger_{callsign}");
            if (parent != null) npcGo.transform.SetParent(parent, false);
            npcGo.transform.position = worldPos;
            Vector3 lookDir = lookAtWorldPos - worldPos;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                npcGo.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            }

            CapsuleCollider col = npcGo.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.42f;
            col.center = new Vector3(0f, 0.9f, 0f);

            RuntimeAnimatorController heroCtrl = AnimationRigFactory.EnsureHeroAnimatorController(HeroFbxPath);
            GameObject heroFbx = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFbxPath);
            if (heroFbx != null)
            {
                GameObject facingPivot = new GameObject("BotFacingPivot");
                facingPivot.transform.SetParent(npcGo.transform, false);
                facingPivot.transform.localPosition = Vector3.zero;
                facingPivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                facingPivot.transform.localScale = Vector3.one;

                GameObject inst = UnityEngine.Object.Instantiate(heroFbx, facingPivot.transform);
                inst.name = $"LobbyNpcMesh_{callsign}";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.98f;
                ApplyUrpMaterialsToInstance(inst, squadArmorOverride: armorTint);

                Animator anim = inst.GetComponent<Animator>();
                if (anim == null) anim = inst.AddComponent<Animator>();
                anim.runtimeAnimatorController = heroCtrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            Material ringMat = TestArenaBuilder.MakeUrpMat("Mat_LobbyRangerRing_" + callsign, armorTint, 0.88f, 0f, armorTint * 2.1f);
            TestArenaBuilder.AddPart(npcGo.transform, "RangerFootHalo", PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(1.15f, 0.02f, 1.15f), ringMat, null, true);
            return npcGo;
        }

        /// <summary>
        /// Spawns a real rigged & animated 3D Holographic Boss Sparring Target (using Boss1A_CaptainScrapbeard.fbx
        /// in sleek glowing Cyan/Gold Holo-Sim materials) for the East Wing Live-Fire Combat Range!
        /// </summary>
        public static LockOnTarget BuildLobbyHoloBossTarget(
            Transform parent,
            Vector3 worldPos,
            Vector3 lookAtWorldPos)
        {
            const string scrapFbxPath = "Assets/_Project/Art/Models/Bosses/CaptainScrapbeard/Boss1A_CaptainScrapbeard.fbx";

            GameObject root = new GameObject("CombatRange_HoloBossTarget");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = worldPos;
            Vector3 lookDir = lookAtWorldPos - worldPos;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                root.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            }

            Material matHoloArmor = TestArenaBuilder.MakeUrpMat("Mat_HoloSimArmor", new Color(0.08f, 0.56f, 0.86f), 0.88f, 0.35f, new Color(0.14f, 0.95f, 1.55f));
            Material matHoloEdge  = TestArenaBuilder.MakeUrpMat("Mat_HoloSimEdge",  new Color(0.24f, 0.96f, 1.00f), 0.92f, 0.10f, new Color(0.35f, 2.25f, 2.95f));
            Material matHoloCore  = TestArenaBuilder.MakeUrpMat("Mat_HoloSimCore",  new Color(1.00f, 0.68f, 0.16f), 0.92f, 0f,    new Color(2.75f, 1.45f, 0.25f));

            GameObject modelPivot = new GameObject("BossModelPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            modelPivot.transform.localScale = Vector3.one * 0.95f;

            RuntimeAnimatorController bossCtrl = AnimationRigFactory.EnsureBossAnimatorController("Scrapbeard", scrapFbxPath);
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(scrapFbxPath);
            if (fbx != null)
            {
                GameObject inst = UnityEngine.Object.Instantiate(fbx, modelPivot.transform);
                inst.name = "HoloScrapbeard_SimMesh";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                Animator anim = inst.GetComponent<Animator>();
                if (anim == null) anim = inst.AddComponent<Animator>();
                anim.runtimeAnimatorController = bossCtrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    Material[] src = rends[i].sharedMaterials;
                    Material[] holoMats = new Material[src.Length];
                    for (int m = 0; m < src.Length; m++)
                    {
                        string sn = src[m] != null ? src[m].name : "";
                        if (sn.Contains("Core") || sn.Contains("Gold")) holoMats[m] = matHoloCore;
                        else if (sn.Contains("Cyan") || sn.Contains("Brass")) holoMats[m] = matHoloEdge;
                        else holoMats[m] = matHoloArmor;
                    }
                    rends[i].sharedMaterials = holoMats;
                }
            }

            GameObject colGo = new GameObject("HoloTargetCollider");
            colGo.transform.SetParent(root.transform, false);
            colGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            SphereCollider sc = colGo.AddComponent<SphereCollider>();
            sc.radius = 2.35f;

            LockOnTarget target = root.AddComponent<LockOnTarget>();
            target.displayName = "HOLO-DREADNOUGHT SPARRING SIM";
            target.aimOffset = new Vector3(0f, 2.65f, 0f);
            target.maxLockDistance = 48f;
            target.isBoss = true;
            return target;
        }
    }
}
