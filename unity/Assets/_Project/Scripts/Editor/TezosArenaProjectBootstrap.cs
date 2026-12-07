using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.UI;

namespace TezosArena.Editor
{
    /// <summary>
    /// Configures Unity 6.6 URP + WebGL project settings, builds the Milestone 1 SmokeTest scene,
    /// and exports a verified Brotli WebGL build to unity/Builds/WebGL.
    /// </summary>
    public static class TezosArenaProjectBootstrap
    {
        private const string SmokeScenePath = "Assets/_Project/Scenes/SmokeTest.unity";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string WebGLBuildDir = "Builds/WebGL";

        [MenuItem("TezosArena/Milestone 1/Configure Project & Create SmokeTest Scene")]
        public static void ConfigureProjectAndScene()
        {
            ConfigurePlayerAndWebGLSettings();
            CreateSmokeTestScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TezosArena] Milestone 1 configuration and SmokeTest scene complete.");
        }

        [MenuItem("TezosArena/Milestone 1/Build WebGL Smoke Test")]
        public static void ConfigureAndBuildSmokeTest()
        {
            ConfigureProjectAndScene();
            BuildWebGLSmokeTest();
        }

        private static void ConfigurePlayerAndWebGLSettings()
        {
            PlayerSettings.companyName = "TezosArena";
            PlayerSettings.productName = "TEZOS ARENA";
            PlayerSettings.bundleVersion = "0.1.0-m1";
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            EditorSettings.serializationMode = SerializationMode.ForceText;

            // Ensure WebGL graphics API uses WebGL 2.0 by default for broad Chrome/Firefox reach
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

            // Brotli compression with no JS fallback (Cloudflare Pages + local harness serve Content-Encoding: br)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:TezosArena";
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.showDiagnostics = false;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;

            // Enable WebAssembly 2023 when exposed by the active Unity 6 Editor API
            TrySetBoolProperty(typeof(PlayerSettings.WebGL), "wasm2023", true);

            // Conservative stripping for Milestone 1 stability (avoid aggressive LTO regressions)
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);

            // Ensure WebGL uses URP pipeline asset cleanly
            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                UniversalRenderPipelineAsset rp =
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset") ??
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
                if (rp != null)
                {
                    GraphicsSettings.defaultRenderPipeline = rp;
                }
            }
        }

        private static void TrySetBoolProperty(Type targetType, string propName, bool value)
        {
            PropertyInfo prop = targetType.GetProperty(propName, BindingFlags.Public | BindingFlags.Static);
            if (prop != null && prop.CanWrite && prop.PropertyType == typeof(bool))
            {
                prop.SetValue(null, value);
                Debug.Log($"[TezosArena] Set {targetType.Name}.{propName} = {value}");
            }
        }

        private static Material CreateOrUpdateUrpMaterial(string fileName, Color baseColor, float smoothness = 0.35f, Color? emission = null)
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/{fileName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Could not locate 'Universal Render Pipeline/Lit' shader.");
            }

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateSmokeTestScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Stylized sunlit sky & ambient lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.72f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.38f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.22f);

            // Directional sun
            GameObject sunGo = new GameObject("Directional Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);

            // Materials reflecting TEZOS ARENA stylized palette
            Material floorMat = CreateOrUpdateUrpMaterial("Mat_SmokeFloor", new Color(0.16f, 0.22f, 0.30f), 0.25f);
            Material trimMat = CreateOrUpdateUrpMaterial("Mat_SmokeCyanTrim", new Color(0.12f, 0.82f, 0.92f), 0.65f, new Color(0.08f, 0.55f, 0.68f));
            Material platformMat = CreateOrUpdateUrpMaterial("Mat_SmokePlatform", new Color(0.28f, 0.36f, 0.48f), 0.30f);
            Material heroFurMat = CreateOrUpdateUrpMaterial("Mat_HeroProxyFur", new Color(0.84f, 0.42f, 0.16f), 0.25f);
            Material heroArmorMat = CreateOrUpdateUrpMaterial("Mat_HeroProxyArmor", new Color(0.42f, 0.22f, 0.68f), 0.60f, new Color(0.20f, 0.08f, 0.38f));
            Material beaconMat = CreateOrUpdateUrpMaterial("Mat_SmokeBeacon", new Color(0.66f, 0.32f, 0.96f), 0.75f, new Color(0.42f, 0.18f, 0.82f));

            // Lit 3D arena floor + glowing border ring
            GameObject envRoot = new GameObject("Environment");
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ArenaFloor";
            floor.transform.SetParent(envRoot.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(36f, 1f, 36f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Four glowing perimeter rails
            Vector3[] railPos =
            {
                new Vector3(0f, 0.12f, 17.5f),
                new Vector3(0f, 0.12f, -17.5f),
                new Vector3(17.5f, 0.12f, 0f),
                new Vector3(-17.5f, 0.12f, 0f),
            };
            Vector3[] railScale =
            {
                new Vector3(35.5f, 0.24f, 0.4f),
                new Vector3(35.5f, 0.24f, 0.4f),
                new Vector3(0.4f, 0.24f, 35.5f),
                new Vector3(0.4f, 0.24f, 35.5f),
            };
            for (int i = 0; i < railPos.Length; i++)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = $"ArenaRail_{i}";
                rail.transform.SetParent(envRoot.transform);
                rail.transform.position = railPos[i];
                rail.transform.localScale = railScale[i];
                rail.GetComponent<Renderer>().sharedMaterial = trimMat;
            }

            // Reference platforms around the test floor
            Vector3[] platPos =
            {
                new Vector3(-7f, 0.6f, 6f),
                new Vector3(7f, 1.1f, 6f),
                new Vector3(0f, 0.4f, 10f),
            };
            Vector3[] platScale =
            {
                new Vector3(4f, 1.2f, 4f),
                new Vector3(4f, 2.2f, 4f),
                new Vector3(5f, 0.8f, 3f),
            };
            for (int i = 0; i < platPos.Length; i++)
            {
                GameObject plat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plat.name = $"ReferenceBlock_{i}";
                plat.transform.SetParent(envRoot.transform);
                plat.transform.position = platPos[i];
                plat.transform.localScale = platScale[i];
                plat.GetComponent<Renderer>().sharedMaterial = platformMat;
            }

            // Rotating stylized beacon at center-back to visually verify 60 FPS motion immediately
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beacon.name = "SpinningBeacon";
            beacon.transform.SetParent(envRoot.transform);
            beacon.transform.position = new Vector3(0f, 3.0f, 10f);
            beacon.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
            beacon.GetComponent<Renderer>().sharedMaterial = beaconMat;

            // Multi-part Hero Proxy (copper-orange + purple/cyan silhouette preview)
            GameObject heroRoot = new GameObject("HeroProxy");
            heroRoot.transform.position = Vector3.zero;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(heroRoot.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            body.GetComponent<Renderer>().sharedMaterial = heroFurMat;

            GameObject backpack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backpack.name = "MechanicBackpack";
            backpack.transform.SetParent(heroRoot.transform, false);
            backpack.transform.localPosition = new Vector3(0f, 1.15f, -0.45f);
            backpack.transform.localScale = new Vector3(0.55f, 0.65f, 0.35f);
            backpack.GetComponent<Renderer>().sharedMaterial = heroArmorMat;

            GameObject earL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            earL.name = "EarLeft";
            earL.transform.SetParent(heroRoot.transform, false);
            earL.transform.localPosition = new Vector3(-0.32f, 2.05f, 0f);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            earL.transform.localScale = new Vector3(0.18f, 0.55f, 0.14f);
            earL.GetComponent<Renderer>().sharedMaterial = heroFurMat;

            GameObject earR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            earR.name = "EarRight";
            earR.transform.SetParent(heroRoot.transform, false);
            earR.transform.localPosition = new Vector3(0.32f, 2.05f, 0f);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            earR.transform.localScale = new Vector3(0.18f, 0.55f, 0.14f);
            earR.GetComponent<Renderer>().sharedMaterial = heroFurMat;

            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "VisorFacingIndicator";
            visor.transform.SetParent(heroRoot.transform, false);
            visor.transform.localPosition = new Vector3(0f, 1.62f, 0.42f);
            visor.transform.localScale = new Vector3(0.48f, 0.18f, 0.16f);
            visor.GetComponent<Renderer>().sharedMaterial = trimMat;

            // Main URP Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.21f, 0.36f);
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(0f, 5f, -9f);
            camGo.transform.LookAt(new Vector3(0f, 1.5f, 0f));

            // SmokeTest Systems Root
            GameObject sysGo = new GameObject("SmokeTestSystems");
            PerformanceMonitor perf = sysGo.AddComponent<PerformanceMonitor>();
            TezosInputMonitor input = sysGo.AddComponent<TezosInputMonitor>();
            SmokeTestRigController rig = sysGo.AddComponent<SmokeTestRigController>();
            SmokeTestHud hud = sysGo.AddComponent<SmokeTestHud>();

            rig.inputMonitor = input;
            rig.heroProxy = heroRoot.transform;
            rig.cameraTransform = camGo.transform;
            rig.spinningBeacon = beacon.transform;

            hud.perfMonitor = perf;
            hud.inputMonitor = input;

            Directory.CreateDirectory(Path.GetDirectoryName(SmokeScenePath) ?? "Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, SmokeScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SmokeScenePath, true)
            };
        }

        private static void BuildWebGLSmokeTest()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            if (Directory.Exists(WebGLBuildDir))
            {
                Directory.Delete(WebGLBuildDir, true);
            }
            Directory.CreateDirectory(WebGLBuildDir);

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { SmokeScenePath },
                locationPathName = WebGLBuildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[TezosArena] WebGL build FAILED: {summary.result} ({summary.totalErrors} error(s))");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[TezosArena] WebGL build SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s -> {Path.GetFullPath(WebGLBuildDir)} (total size: {summary.totalSize / (1024f * 1024f):F2} MiB)");
        }
    }
}
