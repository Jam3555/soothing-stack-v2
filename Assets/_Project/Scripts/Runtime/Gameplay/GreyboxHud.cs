using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>Throwaway IMGUI overlay for the greybox. Real UI comes later.</summary>
    [RequireComponent(typeof(MonolithGame))]
    public class GreyboxHud : MonoBehaviour
    {
        MonolithGame game;
        GUIStyle big, small, button;

        void Awake() => game = GetComponent<MonolithGame>();

        void OnGUI()
        {
            float s = Screen.height / 1080f;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
                button = new GUIStyle(GUI.skin.button);
            }
            big.fontSize = Mathf.RoundToInt(72 * s);
            small.fontSize = Mathf.RoundToInt(26 * s);
            button.fontSize = Mathf.RoundToInt(24 * s);
            big.normal.textColor = Color.white;
            small.normal.textColor = new Color(1f, 1f, 1f, 0.8f);

            float w = Screen.width;
            float bandH = Screen.height * 0.12f; // matches SwipeTapInput's ignored band

            // Buttons in the top band.
            float bw = 220 * s, bh = 64 * s, pad = 16 * s;
            string modeLabel = game.Mode == RunMode.Zen ? "Mode: Zen" : "Mode: Challenge";
            if (GUI.Button(new Rect(pad, pad, bw, bh), modeLabel, button))
                game.SetMode(game.Mode == RunMode.Zen ? RunMode.Challenge : RunMode.Zen);
            if (GUI.Button(new Rect(w - bw - pad, pad, bw, bh), "Restart", button))
                game.NewRun();

            GUI.Label(new Rect(0, bandH, w, 90 * s), game.Score.ToString(), big);
            GUI.Label(new Rect(0, bandH + 90 * s, w, 40 * s), $"best {game.Best}   streak {game.PerfectStreak}", small);
            GUI.Label(new Rect(0, bandH + 130 * s, w, 40 * s), game.LastEvent, small);

            GUI.Label(new Rect(0, Screen.height - 60 * s, w, 40 * s),
                "Tap / Space: drop     Swipe / Left-Right: turn the core", small);
        }
    }
}
