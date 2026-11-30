using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>Throwaway IMGUI overlay for the greybox. Real UI comes later.</summary>
    [RequireComponent(typeof(MonolithGame))]
    public class GreyboxHud : MonoBehaviour
    {
        MonolithGame game;
        GUIStyle big, small, left, button, title;

        void Awake() => game = GetComponent<MonolithGame>();

        void OnGUI()
        {
            float s = Screen.height / 1080f;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
                left = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
                button = new GUIStyle(GUI.skin.button);
            }
            big.fontSize = Mathf.RoundToInt(72 * s);
            small.fontSize = Mathf.RoundToInt(26 * s);
            left.fontSize = Mathf.RoundToInt(26 * s);
            title.fontSize = Mathf.RoundToInt(48 * s);
            button.fontSize = Mathf.RoundToInt(24 * s);
            big.normal.textColor = title.normal.textColor = Color.white;
            small.normal.textColor = left.normal.textColor = new Color(1f, 1f, 1f, 0.85f);

            float w = Screen.width;
            float bandH = Screen.height * 0.12f; // matches PointerDragInput's ignored band

            // Buttons in the top band.
            float pad = 12 * s, bh = 64 * s;
            float bw = (w - pad * 4f) / 3f;
            string modeLabel = game.Mode == RunMode.Zen ? "Mode: Zen" : "Mode: Challenge";
            if (GUI.Button(new Rect(pad, pad, bw, bh), modeLabel, button))
                game.SetMode(game.Mode == RunMode.Zen ? RunMode.Challenge : RunMode.Zen);
            GUI.enabled = !game.IsGameOver;
            if (GUI.Button(new Rect(pad * 2f + bw, pad, bw, bh), "End run", button))
                game.EndRun();
            GUI.enabled = true;
            if (GUI.Button(new Rect(pad * 3f + bw * 2f, pad, bw, bh), "Restart", button))
                game.NewRun();

            // Score and progress.
            float y = bandH;
            GUI.Label(new Rect(0, y, w, 90 * s), game.Score.ToString(), big);
            y += 88 * s;
            string bonus = game.MatchBonus > 0 ? $"   colour bonus {game.MatchBonus}" : "";
            GUI.Label(new Rect(0, y, w, 36 * s), $"streak {game.PerfectStreak}   best {game.Best}{bonus}", small);
            y += 36 * s;
            string faces = game.AllFacesUnlocked
                ? $"Faces {game.UnlockedFaces}/{CubeFaces.Count}: all unlocked"
                : $"Faces {game.UnlockedFaces}/{CubeFaces.Count}   next face in {game.FaceUnlockEvery - game.ProgressToNextFace}";
            GUI.Label(new Rect(0, y, w, 36 * s), faces, small);
            y += 40 * s;
            if (!game.AllFacesUnlocked)
            {
                float barW = w * 0.6f, barH = 10 * s, bx = (w - barW) * 0.5f;
                Fill(new Rect(bx, y, barW, barH), new Color(1f, 1f, 1f, 0.15f));
                Fill(new Rect(bx, y, barW * game.ProgressToNextFace / Mathf.Max(1, game.FaceUnlockEvery), barH),
                    new Color(1f, 1f, 1f, 0.7f));
                y += 22 * s;
            }

            // Incoming colour and the face on top.
            if (game.HasIncoming && !game.IsGameOver)
            {
                float sw = 34 * s;
                float rowX = w * 0.5f - 200 * s;
                Fill(new Rect(rowX, y, sw, sw), MonolithGame.FaceColour(game.IncomingColourIndex, 0));
                GUI.Label(new Rect(rowX + sw + 10 * s, y, 170 * s, sw), "next block", left);
                float rx = w * 0.5f + 20 * s;
                Fill(new Rect(rx, y, sw, sw), game.UpFaceUnlocked ? MonolithGame.FaceColour(game.UpFace, 0) : new Color(0.3f, 0.3f, 0.34f));
                GUI.Label(new Rect(rx + sw + 10 * s, y, 200 * s, sw),
                    game.UpFaceUnlocked ? "face on top" : "top: locked", left);
                y += sw + 12 * s;
            }

            GUI.Label(new Rect(16 * s, y, w - 32 * s, 70 * s), game.LastEvent, small);

            if (game.IsGameOver)
            {
                float pw = w * 0.84f, ph = 300 * s;
                var panel = new Rect((w - pw) * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
                Fill(panel, new Color(0f, 0f, 0f, 0.6f));
                GUI.Label(new Rect(panel.x, panel.y + 30 * s, pw, 60 * s), game.EndedByPlayer ? "Run ended" : "Run over", title);
                GUI.Label(new Rect(panel.x + 20 * s, panel.y + 110 * s, pw - 40 * s, 120 * s),
                    $"{game.Score} blocks   {game.UnlockedFaces} of {CubeFaces.Count} faces   best {game.Best}\n\nTap to start a new run", small);
            }

            GUI.Label(new Rect(8 * s, Screen.height - 80 * s, w - 16 * s, 76 * s),
                "Drag: turn   Tap / Space: drop\nArrows: quarter turn   N: next face   Esc: end", small);
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
