using System.Collections.Generic;
using System.IO;
using SoothingStack.Audio;
using SoothingStack.Fx;
using SoothingStack.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SoothingStack.EditorTools
{
    /// <summary>
    /// Generates the greybox scene from code, so it can be rebuilt in batch mode and reviewed as a diff.
    /// Menu: Soothing Stack > Build Greybox Scene.
    /// </summary>
    public static class GreyboxSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Greybox.unity";
        const string MaterialPath = "Assets/_Project/Materials/GreyboxStone.mat";

        [MenuItem("Soothing Stack/Build Greybox Scene")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            Directory.CreateDirectory("Assets/_Project/Materials");

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "GreyboxStone" };
                material.SetFloat("_Smoothness", 0.18f);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.11f, 0.16f);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraRig>();

            var lightGo = new GameObject("Key Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.35f;
            fill.color = new Color(0.65f, 0.72f, 1f);
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.48f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.3f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.15f);

            var gameGo = new GameObject("MonolithGame");
            var audio = gameGo.AddComponent<MonolithAudio>();
            var audioSo = new SerializedObject(audio);
            audioSo.FindProperty("library").objectReferenceValue = BuildAudioLibrary();
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            var game = gameGo.AddComponent<MonolithGame>();
            var so = new SerializedObject(game);
            so.FindProperty("blockMaterial").objectReferenceValue = material;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Original sacred geometry glow: our own shader in a material asset, so it is always in the build.
            var fx = gameGo.AddComponent<SacredGeometryFx>();
            var fxSo = new SerializedObject(fx);
            fxSo.FindProperty("glowMaterial").objectReferenceValue = BuildGlowMaterial();
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            // Bloom makes the HDR lines glow.
            cam.allowHDR = true;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volumeGo = new GameObject("PostFX");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = BuildPostFxProfile();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GreyboxSceneBuilder] Built {ScenePath}");
        }

        /// <summary>
        /// Fills the audio library. James's own sounds live in Assets/_Project/Audio/Original (tracked, Git LFS).
        /// Purchased sounds live in Assets/_Project/Audio/V1 (git-ignored, local only). Each clip is looked up
        /// in Original first, then V1. Missing clips are listed in one clear warning (ruling A3); the game
        /// then stays quiet for that cue.
        /// </summary>
        public static SoothingAudioLibrary BuildAudioLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoothingAudioLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SoothingAudioLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            var missing = new List<string>();
            lib.perfectChimes = Clips(missing, "Chimes", "Meditation_Power_Up_2.wav", "Meditation_Power_Up_3.wav", "Meditation_Power_Up_4.wav");
            lib.celebrationChimes = Clips(missing, "Chimes", "CeleChime1.mp3", "CeleChime2.mp3", "CeleChime3.mp3", "CeleChime4.mp3");
            lib.superCelebrationChime = Clip(missing, "Chimes", "SuperCeleChime.mp3");
            lib.chopBreaks = Clips(missing, "Breaks", "break1.wav", "break2.wav", "break3.wav", "break4.wav", "break5.wav", "break6.wav", "break7.wav");
            lib.debrisImpacts = Clips(missing, "Impacts", "CinderBreak.wav", "CinderBreak2.wav", "CinderBreak3.wav", "CinderBreak4.wav", "CinderBreak5.wav", "CinderBreak6.wav", "CinderBreak7.wav");
            lib.rubLoops = Clips(missing, "Drags", "BrickDrag_BW.17001-2.wav", "BrickDrag_BW.17002-1.wav", "BrickDrag_BW.17003-1.wav", "BrickDrag_BW.17006-1.wav");
            lib.music = Clip(missing, "Music", "ambient_1.mp3");

            EditorUtility.SetDirty(lib);
            int total = 27 - missing.Count;
            Debug.Log($"[GreyboxSceneBuilder] Audio library: {total}/27 clips found");
            if (missing.Count > 0)
            {
                Debug.LogWarning($"[GreyboxSceneBuilder] {missing.Count} sound(s) are missing, so those cues will be silent. " +
                                 $"Purchased sounds are not in the public repo; copy them into {V1Root}/<group>/ locally:\n  " +
                                 string.Join("\n  ", missing));
            }
            return lib;
        }

        const string GlowMaterialPath = "Assets/_Project/Materials/SacredGlow.mat";
        const string PostFxPath = "Assets/_Project/Settings/GreyboxPostFX.asset";

        static Material BuildGlowMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find("SoothingStack/GlowAdditive");
            if (shader == null)
            {
                Debug.LogError("[GreyboxSceneBuilder] SoothingStack/GlowAdditive shader not found.");
                return null;
            }
            mat = new Material(shader) { name = "SacredGlow" };
            AssetDatabase.CreateAsset(mat, GlowMaterialPath);
            return mat;
        }

        static VolumeProfile BuildPostFxProfile()
        {
            Directory.CreateDirectory("Assets/_Project/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostFxPath);
            }
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
                bloom.name = "Bloom";
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            // Wide halo for the bright lines. The fixed-size patterns are spread out, so it no longer washes into a blob;
            // the faint ghosts sit below the threshold and stay crisp.
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.75f);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        const string LibraryPath = "Assets/_Project/Audio/SoothingAudioLibrary.asset";
        const string OriginalRoot = "Assets/_Project/Audio/Original";
        const string V1Root = "Assets/_Project/Audio/V1";

        static AudioClip Clip(List<string> missing, string group, string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OriginalRoot}/{group}/{file}");
            if (clip == null) clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{V1Root}/{group}/{file}");
            if (clip == null) missing.Add($"{group}/{file}");
            return clip;
        }

        static List<AudioClip> Clips(List<string> missing, string group, params string[] files)
        {
            var list = new List<AudioClip>();
            foreach (var f in files)
            {
                var clip = Clip(missing, group, f);
                if (clip != null) list.Add(clip);
            }
            return list;
        }

        /// <summary>Portrait phone layout; desktop test builds open in a phone-shaped window.</summary>
        static void ApplyPlayerSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
        }
    }
}
