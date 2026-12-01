using System.Collections.Generic;
using System.IO;
using SoothingStack.Atmosphere;
using SoothingStack.Audio;
using SoothingStack.Core;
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

            var material = BuildStoneMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.98f, 0.83f, 0.76f);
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
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.62f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.5f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.2f, 0.25f);
            // Fog on in the saved scene, so the build keeps the fog shader variants.
            var cubeStyle = EnvironmentPresets.For(CoreShape.Cube);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = cubeStyle.fogDensity;
            RenderSettings.fogColor = cubeStyle.start.horizon;
            var skyMaterial = BuildSkyMaterial();
            RenderSettings.skybox = skyMaterial;

            var gameGo = new GameObject("MonolithGame");
            var audio = gameGo.AddComponent<MonolithAudio>();
            var audioSo = new SerializedObject(audio);
            audioSo.FindProperty("library").objectReferenceValue = BuildAudioLibrary();
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            // Environment per core shape: gradient sky, haze, fog and light. One editable preset asset per shape.
            var env = gameGo.AddComponent<MonolithEnvironment>();
            var envSo = new SerializedObject(env);
            envSo.FindProperty("shape").enumValueIndex = (int)CoreShape.Cube;
            envSo.FindProperty("skyMaterial").objectReferenceValue = skyMaterial;
            envSo.FindProperty("keyLight").objectReferenceValue = light;
            var presets = BuildEnvironmentPresets();
            var presetsProp = envSo.FindProperty("presets");
            presetsProp.arraySize = presets.Count;
            for (int i = 0; i < presets.Count; i++) presetsProp.GetArrayElementAtIndex(i).objectReferenceValue = presets[i];
            envSo.ApplyModifiedPropertiesWithoutUndo();

            var game = gameGo.AddComponent<MonolithGame>();
            // Heartbeat, focus and error breadcrumbs in Player.log, so playtest reports can be diagnosed headlessly.
            gameGo.AddComponent<RunDiagnostics>();
            var so = new SerializedObject(game);
            so.FindProperty("blockMaterial").objectReferenceValue = material;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Original sacred geometry glow: our own shader in a material asset, so it is always in the build.
            var fx = gameGo.AddComponent<SacredGeometryFx>();
            var fxSo = new SerializedObject(fx);
            fxSo.FindProperty("glowMaterial").objectReferenceValue = BuildGlowMaterial();
            // James's v1 rune lights (FX_UI pack), in cue order: perfect, combo, milestones A-C, super milestone.
            var runes = fxSo.FindProperty("runeEffects");
            runes.arraySize = RunePrefabs.Length;
            for (int i = 0; i < RunePrefabs.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RunePrefabs[i]);
                if (prefab == null) Debug.LogWarning("[GreyboxSceneBuilder] Missing v1 rune effect: " + RunePrefabs[i]);
                runes.GetArrayElementAtIndex(i).objectReferenceValue = prefab;
            }
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            // Bloom makes the HDR lines glow.
            cam.allowHDR = true;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            // Safety net: a single NaN pixel must never be spread across the screen by bloom.
            camData.stopNaN = true;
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
        public static readonly string[] RunePrefabs =
        {
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 1.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 2.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 3.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 4.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 5.prefab"
        };
        const string SkyMaterialPath = "Assets/_Project/Materials/GradientSky.mat";
        const string TexturesRoot = "Assets/_Project/Textures";
        const string AlbedoPath = TexturesRoot + "/ConcreteAlbedo.png";
        const string NormalPath = TexturesRoot + "/ConcreteNormal.png";
        const string EnvironmentsRoot = "Assets/_Project/Settings/Environments";

        /// <summary>
        /// The brick material: our soft translucent gel (Shaders/Gel.shader), tinted per brick. The procedural
        /// noise (ConcreteNoise) now only gives a faint inner cloudiness. Regenerated from code each build.
        /// </summary>
        static Material BuildStoneMaterial()
        {
            var albedo = WriteTexture(AlbedoPath, ConcreteNoise.BuildAlbedo(256, 7), normalMap: false);
            var normal = WriteTexture(NormalPath, ConcreteNoise.BuildNormal(256, 7, 3.5f), normalMap: true);
            var gel = Shader.Find(GelShader);

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(gel) { name = "GreyboxStone" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = gel;
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            // Solid bricks with the rock texture kept very dim (playtest round 11).
            SoothingStack.Gameplay.GelMaterial.SetOpaque(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        public const string GelShader = "SoothingStack/Gel";

        static Texture2D WriteTexture(string path, Texture2D tex, bool normalMap)
        {
            Directory.CreateDirectory(TexturesRoot);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material BuildSkyMaterial()
        {
            var shader = Shader.Find("SoothingStack/GradientSky");
            if (shader == null)
            {
                Debug.LogError("[GreyboxSceneBuilder] SoothingStack/GradientSky shader not found.");
                return null;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "GradientSky" };
                AssetDatabase.CreateAsset(mat, SkyMaterialPath);
            }
            var style = EnvironmentPresets.For(CoreShape.Cube);
            mat.SetColor("_TopColor", style.start.top);
            mat.SetColor("_HorizonColor", style.start.horizon);
            mat.SetColor("_BottomColor", style.start.bottom);
            mat.SetVector("_SunDirection", style.sunDirection.normalized);
            mat.SetColor("_SunColor", style.sunColour * style.sunStrength);
            mat.SetFloat("_HazeStrength", style.hazeBands);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>One preset asset per core shape. Existing assets keep James's edits; missing ones get the defaults.</summary>
        static List<EnvironmentPreset> BuildEnvironmentPresets()
        {
            Directory.CreateDirectory(EnvironmentsRoot);
            var list = new List<EnvironmentPreset>();
            foreach (CoreShape shape in System.Enum.GetValues(typeof(CoreShape)))
            {
                string path = $"{EnvironmentsRoot}/{shape}.asset";
                var preset = AssetDatabase.LoadAssetAtPath<EnvironmentPreset>(path);
                if (preset == null)
                {
                    preset = ScriptableObject.CreateInstance<EnvironmentPreset>();
                    preset.shape = shape;
                    preset.style = EnvironmentPresets.For(shape);
                    AssetDatabase.CreateAsset(preset, path);
                }
                list.Add(preset);
            }
            return list;
        }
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
