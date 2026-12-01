using UnityEngine;
using UnityEngine.Rendering;

namespace SoothingStack.Atmosphere
{
    /// <summary>
    /// Applies the environment for the current core shape: gradient sky (our own GradientSky shader), sun glow,
    /// haze, fog, ambient light and key light. As the monolith grows the sky drifts slowly toward its "grown" palette.
    /// Adding a new core shape means adding a preset; nothing here changes.
    /// </summary>
    public class MonolithEnvironment : MonoBehaviour
    {
        [SerializeField] CoreShape shape = CoreShape.Cube;
        [Tooltip("One preset per core shape. A shape without one uses the built-in default.")]
        [SerializeField] EnvironmentPreset[] presets = new EnvironmentPreset[0];
        [SerializeField] Material skyMaterial;
        [SerializeField] Light keyLight;
        [Tooltip("How quickly the sky follows the monolith's growth.")]
        [SerializeField] float driftSharpness = 0.6f;

        static readonly int TopId = Shader.PropertyToID("_TopColor");
        static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
        static readonly int BottomId = Shader.PropertyToID("_BottomColor");
        static readonly int SunDirId = Shader.PropertyToID("_SunDirection");
        static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        static readonly int HazeId = Shader.PropertyToID("_HazeStrength");

        Material skyInstance;
        float growth, targetGrowth;
        EnvironmentStyle shapeStyle;

        public CoreShape Shape => shape;
        public EnvironmentStyle Style { get; private set; }

        void Awake()
        {
            shapeStyle = Resolve(shape);
            Style = LevelSkies.Apply(shapeStyle, 0);
            if (skyMaterial != null)
            {
                skyInstance = new Material(skyMaterial) { name = skyMaterial.name + " (run)" };
                RenderSettings.skybox = skyInstance;
            }
            var cam = Camera.main;
            if (cam != null) cam.clearFlags = skyInstance != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;

            RenderSettings.fog = Style.fogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Style.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (keyLight != null) keyLight.color = Style.keyLight;
            Apply(0f);
        }

        /// <summary>The style for a shape: its preset asset if there is one, else the built-in default.</summary>
        public EnvironmentStyle Resolve(CoreShape s)
        {
            if (presets != null)
                foreach (var p in presets)
                    if (p != null && p.shape == s && p.style != null) return p.style;
            return EnvironmentPresets.For(s);
        }

        /// <summary>Puts the world under the sky that complements block gradient <paramref name="level"/> (round 21).</summary>
        public void UseLevel(int level)
        {
            if (shapeStyle == null) shapeStyle = Resolve(shape);
            Style = LevelSkies.Apply(shapeStyle, level);
            if (keyLight != null) keyLight.color = Style.keyLight;
            Apply(growth);
        }

        /// <summary>0 for a fresh run up to 1 for a tall monolith.</summary>
        public void SetGrowth(float value) => targetGrowth = Mathf.Clamp01(value);

        public void ResetGrowth()
        {
            growth = targetGrowth = 0f;
            Apply(0f);
        }

        void Update()
        {
            growth = Mathf.Lerp(growth, targetGrowth, 1f - Mathf.Exp(-driftSharpness * Time.deltaTime));
            Apply(growth);
        }

        void Apply(float g)
        {
            if (Style == null) return;
            SkyPalette sky = Style.SkyAt(g);
            if (skyInstance != null)
            {
                skyInstance.SetColor(TopId, sky.top);
                skyInstance.SetColor(HorizonId, sky.horizon);
                skyInstance.SetColor(BottomId, sky.bottom);
                skyInstance.SetVector(SunDirId, Style.sunDirection.normalized);
                skyInstance.SetColor(SunColorId, Style.sunColour * Style.sunStrength);
                skyInstance.SetFloat(HazeId, Style.hazeBands);
            }
            else if (Camera.main != null)
            {
                Camera.main.backgroundColor = sky.horizon;
            }
            RenderSettings.fogColor = Style.FogAt(g);
            // Ambient light picks up the sky so pastel blocks sit in the same air.
            RenderSettings.ambientSkyColor = Color.Lerp(sky.top, Color.white, 0.25f) * 0.8f;
            RenderSettings.ambientEquatorColor = sky.horizon * 0.6f;
            RenderSettings.ambientGroundColor = sky.bottom * 0.4f;
        }
    }
}
