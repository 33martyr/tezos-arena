using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TezosArena.Editor
{
    /// <summary>
    /// Configures Generic skeletal FBX import & loop settings and generates clean, deterministic
    /// Unity AnimatorControllers for our 25-bone Playable Hero (+ Co-Op Squad Rangers) and ALL 8 World Bosses!
    /// States are driven via Animator.CrossFadeInFixedTime for zero-stuck, instant-response console combat.
    /// </summary>
    public static class AnimationRigFactory
    {
        private const string AnimCtrlDir = "Assets/_Project/Art/Animations";
        private static readonly Dictionary<string, RuntimeAnimatorController> SessionCache = new Dictionary<string, RuntimeAnimatorController>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> HeroLoopClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Hero_Idle", "Hero_Walk", "Hero_Run", "Hero_Fall", "Hero_AimShoot", "Hero_Victory"
        };

        private static readonly string[] HeroClipNames =
        {
            "Hero_Idle", "Hero_Walk", "Hero_Run",
            "Hero_JumpUp", "Hero_Fall", "Hero_DoubleJump",
            "Hero_DodgeRoll", "Hero_DodgeSideR", "Hero_DodgeSideL", "Hero_DodgeBack",
            "Hero_MeleeSlash1", "Hero_MeleeSlash2", "Hero_MeleeSlash3",
            "Hero_AimShoot", "Hero_NovaCast", "Hero_Victory"
        };

        public static void ResetSessionCache()
        {
            SessionCache.Clear();
        }

        private static readonly HashSet<string> BossLoopClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Boss_Idle", "Boss_Stalk"
        };

        private static readonly string[] BossClipNames =
        {
            "Boss_Idle", "Boss_Stalk", "Boss_Attack", "Boss_Special", "Boss_Hit", "Boss_Defeat"
        };

        public static RuntimeAnimatorController EnsureHeroAnimatorController(string heroFbxPath)
        {
            string ctrlPath = $"{AnimCtrlDir}/AC_TezosHero.controller";
            if (SessionCache.TryGetValue(ctrlPath, out RuntimeAnimatorController cached) && cached != null)
            {
                return cached;
            }
            ConfigureAnimatedFbxImporter(heroFbxPath, HeroLoopClips);
            return BuildOrUpdateController(
                ctrlPath,
                heroFbxPath,
                HeroClipNames,
                defaultStateName: "Hero_Idle");
        }

        public static RuntimeAnimatorController EnsureBossAnimatorController(string bossKey, string bossFbxPath)
        {
            string ctrlPath = $"{AnimCtrlDir}/AC_Boss_{bossKey}.controller";
            if (SessionCache.TryGetValue(ctrlPath, out RuntimeAnimatorController cached) && cached != null)
            {
                return cached;
            }
            ConfigureAnimatedFbxImporter(bossFbxPath, BossLoopClips);
            return BuildOrUpdateController(
                ctrlPath,
                bossFbxPath,
                BossClipNames,
                defaultStateName: "Boss_Idle");
        }

        private static void ConfigureAnimatedFbxImporter(string fbxPath, HashSet<string> loopClipNames)
        {
            if (string.IsNullOrEmpty(fbxPath) || !File.Exists(fbxPath))
            {
                Debug.LogWarning($"[TezosArena] Animated FBX not found: {fbxPath}");
                return;
            }

            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
            ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.animationType != ModelImporterAnimationType.Generic)
            {
                imp.animationType = ModelImporterAnimationType.Generic;
                dirty = true;
            }
            if (!imp.importAnimation)
            {
                imp.importAnimation = true;
                dirty = true;
            }
            if (imp.animationCompression != ModelImporterAnimationCompression.Optimal)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Optimal;
                dirty = true;
            }
            if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                dirty = true;
            }

            ModelImporterClipAnimation[] defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                ModelImporterClipAnimation[] configured = new ModelImporterClipAnimation[defaults.Length];
                for (int i = 0; i < defaults.Length; i++)
                {
                    ModelImporterClipAnimation c = defaults[i];
                    string cleanName = NormalizeClipName(c.name);
                    c.name = cleanName;
                    c.loopTime = loopClipNames.Contains(cleanName);
                    c.loopPose = c.loopTime;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                    configured[i] = c;
                }
                imp.clipAnimations = configured;
                dirty = true;
            }

            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        private static RuntimeAnimatorController BuildOrUpdateController(
            string controllerPath,
            string fbxPath,
            string[] expectedStateNames,
            string defaultStateName)
        {
            if (SessionCache.TryGetValue(controllerPath, out RuntimeAnimatorController cached) && cached != null)
            {
                return cached;
            }

            Directory.CreateDirectory(AnimCtrlDir);

            // Load all imported AnimationClips from the FBX sub-assets
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            Dictionary<string, AnimationClip> clipMap = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < subAssets.Length; i++)
            {
                AnimationClip clip = subAssets[i] as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)) continue;
                string clean = NormalizeClipName(clip.name);
                clipMap[clean] = clip;
            }

            if (clipMap.Count == 0)
            {
                Debug.LogWarning($"[TezosArena] No AnimationClips found inside {fbxPath}!");
                return null;
            }

            // Update existing controller IN-PLACE so its asset GUID is 100% preserved across Hub, Arena Hero, and Co-Op Bots!
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            ChildAnimatorState[] existingStates = sm.states;
            for (int i = existingStates.Length - 1; i >= 0; i--)
            {
                sm.RemoveState(existingStates[i].state);
            }

            AnimatorState defaultState = null;
            int added = 0;
            for (int i = 0; i < expectedStateNames.Length; i++)
            {
                string stName = expectedStateNames[i];
                if (!clipMap.TryGetValue(stName, out AnimationClip clip)) continue;

                AnimatorState st = sm.AddState(stName, new Vector3(260f, i * 56f, 0f));
                st.motion = clip;
                st.writeDefaultValues = true;
                added++;

                if (string.Equals(stName, defaultStateName, StringComparison.OrdinalIgnoreCase))
                {
                    defaultState = st;
                }
            }

            if (defaultState != null)
            {
                sm.defaultState = defaultState;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            SessionCache[controllerPath] = ctrl;
            Debug.Log($"[TezosArena] Built AnimatorController '{Path.GetFileName(controllerPath)}' with {added} skeletal clips from {Path.GetFileName(fbxPath)} (GUID preserved).");
            return ctrl;
        }

        private static string NormalizeClipName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return string.Empty;
            int pipe = rawName.LastIndexOf('|');
            string s = pipe >= 0 ? rawName.Substring(pipe + 1) : rawName;
            return s.Trim();
        }
    }
}
