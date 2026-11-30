using UnityEngine;

namespace SoothingStack.Atmosphere
{
    /// <summary>An editable environment for one core shape (Assets/_Project/Settings/Environments).</summary>
    [CreateAssetMenu(menuName = "Soothing Stack/Environment Preset", fileName = "Environment")]
    public class EnvironmentPreset : ScriptableObject
    {
        public CoreShape shape;
        public EnvironmentStyle style = new EnvironmentStyle();
    }
}
