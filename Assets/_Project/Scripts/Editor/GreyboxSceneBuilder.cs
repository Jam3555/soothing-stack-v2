using System.Collections.Generic;
using System.IO;
using SoothingStack.Audio;
using SoothingStack.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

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

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GreyboxSceneBuilder] Built {ScenePath}");
        }

        /// <summary>
        /// Fills the audio library from James's v1 sounds in Assets/_Project/Audio/V1 (kept out of the public repo).
        /// Missing files just leave a list empty; the game then stays quiet for that cue.
        /// </summary>
        public static SoothingAudioLibrary BuildAudioLibrary()
        {
            const string root = "Assets/_Project/Audio/V1";
            var lib = AssetDatabase.LoadAssetAtPath<SoothingAudioLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SoothingAudioLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.perfectChimes = Clips(root + "/Chimes", "Meditation_Power_Up_2.wav", "Meditation_Power_Up_3.wav", "Meditation_Power_Up_4.wav");
            lib.celebrationChimes = Clips(root + "/Chimes", "CeleChime1.mp3", "CeleChime2.mp3", "CeleChime3.mp3", "CeleChime4.mp3");
            lib.superCelebrationChime = AssetDatabase.LoadAssetAtPath<AudioClip>(root + "/Chimes/SuperCeleChime.mp3");
            lib.chopBreaks = Clips(root + "/Breaks", "break1.wav", "break2.wav", "break3.wav", "break4.wav", "break5.wav", "break6.wav", "break7.wav");
            lib.debrisImpacts = Clips(root + "/Impacts", "CinderBreak.wav", "CinderBreak2.wav", "CinderBreak3.wav", "CinderBreak4.wav", "CinderBreak5.wav", "CinderBreak6.wav", "CinderBreak7.wav");
            lib.rubLoops = Clips(root + "/Drags", "BrickDrag_BW.17001-2.wav", "BrickDrag_BW.17002-1.wav", "BrickDrag_BW.17003-1.wav", "BrickDrag_BW.17006-1.wav");
            lib.music = AssetDatabase.LoadAssetAtPath<AudioClip>(root + "/Music/ambient_1.mp3");

            EditorUtility.SetDirty(lib);
            int total = lib.perfectChimes.Count + lib.celebrationChimes.Count + lib.chopBreaks.Count + lib.debrisImpacts.Count + lib.rubLoops.Count
                        + (lib.superCelebrationChime != null ? 1 : 0) + (lib.music != null ? 1 : 0);
            Debug.Log($"[GreyboxSceneBuilder] Audio library: {total}/27 clips found");
            return lib;
        }

        const string LibraryPath = "Assets/_Project/Audio/SoothingAudioLibrary.asset";

        static List<AudioClip> Clips(string folder, params string[] names)
        {
            var list = new List<AudioClip>();
            foreach (var n in names)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/{n}");
                if (clip != null) list.Add(clip);
                else Debug.LogWarning($"[GreyboxSceneBuilder] Missing audio: {folder}/{n}");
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
