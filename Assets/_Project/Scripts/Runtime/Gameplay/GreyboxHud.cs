using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Minimal IMGUI overlay for the greybox, kept to a slim strip at the top so the monolith has the screen.
    /// Row 1: small Mode / End / Restart buttons. Row 2: score, with a one-line summary, the face-unlock bar, and
    /// two swatches (next block, face on top). Event text shows briefly, then fades. Real UI comes later.
    /// </summary>
    [RequireComponent(typeof(MonolithGame))]
    public class GreyboxHud : MonoBehaviour
    {
        const float EventSeconds = 2.5f;
        const float EventFadeSeconds = 0.8f;

        MonolithGame game;
        GUIStyle score, line, button, title, hint;
        string shownEvent = "";
        float eventAt = -10f;

        void Awake() => game = GetComponent<MonolithGame>();

        void OnGUI()
        {
            float s = Mathf.Min(Screen.height / 1080f, Screen.width / 600f);
            if (score == null)
            {
                score = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
                line = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
                hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter };
                button = new GUIStyle(GUI.skin.button);
            }
            score.fontSize = Mathf.RoundToInt(40 * s);
            line.fontSize = Mathf.RoundToInt(17 * s);
            title.fontSize = Mathf.RoundToInt(36 * s);
            hint.fontSize = Mathf.RoundToInt(15 * s);
            button.fontSize = Mathf.RoundToInt(16 * s);
            score.normal.textColor = title.normal.textColor = Color.white;
            DrawBeaconCue(s);
            line.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            hint.normal.textColor = new Color(1f, 1f, 1f, 0.5f);

            float w = Screen.width;
            float pad = 8 * s, bh = 34 * s;

            // Row 1: small buttons in the reserved top band (PointerDragInput ignores presses there).
            float bw = Mathf.Min(150 * s, (w - pad * 4f) / 3f);
            if (GUI.Button(new Rect(pad, pad, bw, bh), game.Mode == RunMode.Zen ? "Zen" : "Challenge", button))
                game.SetMode(game.Mode == RunMode.Zen ? RunMode.Challenge : RunMode.Zen);
            GUI.enabled = !game.IsGameOver;
            if (GUI.Button(new Rect(w - pad * 2f - bw * 2f, pad, bw, bh), "End", button))
                game.EndRun();
            GUI.enabled = true;
            if (GUI.Button(new Rect(w - pad - bw, pad, bw, bh), "Restart", button))
                game.NewRun();

            // Row 2: score and one summary line.
            float y = pad * 2f + bh;
            GUI.Label(new Rect(0, y, w, 50 * s), game.Score.ToString(), score);
            y += 48 * s;
            string summary = $"level {game.Level + 1} · towers {game.TowersComplete}/{CubeFaces.Count} · streak {game.PerfectStreak} · best {game.Best} · faces {game.UnlockedFaces}/{CubeFaces.Count}";
            if (game.MatchBonus > 0) summary += $" · match {game.MatchBonus}";
            GUI.Label(new Rect(0, y, w, 24 * s), summary, line);
            y += 24 * s;

            // Face-unlock bar with the two swatches either side of it.
            float barW = w * 0.42f, barH = 4 * s, bx = (w - barW) * 0.5f, sw = 14 * s;
            float barY = y + sw * 0.5f - barH * 0.5f;
            if (!game.AllFacesUnlocked)
            {
                Fill(new Rect(bx, barY, barW, barH), new Color(1f, 1f, 1f, 0.15f));
                Fill(new Rect(bx, barY, barW * game.ProgressToNextFace / Mathf.Max(1, game.FaceUnlockEvery), barH),
                    new Color(1f, 1f, 1f, 0.7f));
            }
            if (game.HasIncoming && !game.IsGameOver)
            {
                // Left: the incoming block's colour. Right: the face on top (dim when locked).
                Fill(new Rect(bx - sw - 10 * s, y, sw, sw), MonolithGame.FaceColour(game.IncomingColourIndex, 0));
                Fill(new Rect(bx + barW + 10 * s, y, sw, sw),
                    game.StackFaceUnlocked ? MonolithGame.FaceColour(game.StackFace, 0) : new Color(0.3f, 0.3f, 0.34f));
            }
            y += sw + 6 * s;

            // Event text appears briefly, then fades.
            if (game.LastEvent != shownEvent)
            {
                shownEvent = game.LastEvent;
                eventAt = Time.unscaledTime;
            }
            float age = Time.unscaledTime - eventAt;
            if (!string.IsNullOrEmpty(shownEvent) && (age < EventSeconds + EventFadeSeconds || game.IsGameOver))
            {
                float a = game.IsGameOver ? 1f : 1f - Mathf.Clamp01((age - EventSeconds) / EventFadeSeconds);
                var c = line.normal.textColor;
                line.normal.textColor = new Color(c.r, c.g, c.b, c.a * a);
                GUI.Label(new Rect(16 * s, y, w - 32 * s, 24 * s), shownEvent, line);
                line.normal.textColor = c;
            }

            if (game.IsGameOver)
            {
                float pw = w * 0.8f, ph = 200 * s;
                var panel = new Rect((w - pw) * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
                Fill(panel, new Color(0f, 0f, 0f, 0.45f));
                GUI.Label(new Rect(panel.x, panel.y + 22 * s, pw, 48 * s), game.EndedByPlayer ? "Run ended" : "Run over", title);
                GUI.Label(new Rect(panel.x + 16 * s, panel.y + 90 * s, pw - 32 * s, 90 * s),
                    $"{game.Score} blocks · {game.UnlockedFaces} of {CubeFaces.Count} faces · best {game.Best}\n\nTap to start a new run", line);
            }

            if (game.AwaitingMissChoice)
            {
                // Zen has no fail, but a long run of misses offers a fresh start.
                float pw = w * 0.8f, ph = 190 * s;
                var panel = new Rect((w - pw) * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
                Fill(panel, new Color(0f, 0f, 0f, 0.45f));
                GUI.Label(new Rect(panel.x, panel.y + 18 * s, pw, 48 * s), $"{game.MissStreak} misses in a row", title);
                GUI.Label(new Rect(panel.x, panel.y + 66 * s, pw, 28 * s), "Start over, or keep this monolith going?", line);
                float pbw = Mathf.Min(200 * s, (pw - 48 * s) * 0.5f), pbh = 44 * s, py = panel.y + ph - pbh - 18 * s;
                if (GUI.Button(new Rect(panel.center.x - pbw - 8 * s, py, pbw, pbh), "Start over", button))
                    game.StartOverAfterMisses();
                if (GUI.Button(new Rect(panel.center.x + 8 * s, py, pbw, pbh), "Keep going", button))
                    game.KeepGoingAfterMisses();
            }

            // Controls hint only until the first block lands.
            if (game.Score == 0 && !game.IsGameOver)
            {
                GUI.Label(new Rect(8 * s, Screen.height - 48 * s, w - 16 * s, 44 * s),
                    "Drag: look around · Tap/Space: drop · Wheel/pinch: zoom\nFollow the breathing glow · C: this face's view", hint);
            }
        }

        static Texture2D glowSprite;

        /// <summary>A soft glow at the screen edge, on the side to orbit toward, breathing with the beacon.</summary>
        void DrawBeaconCue(float s)
        {
            if (!game.BeaconNeedsCue || game.IsGameOver || game.AwaitingMissChoice) return;
            if (glowSprite == null)
            {
                const int n = 64;
                glowSprite = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BeaconGlow" };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    glowSprite.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * a));
                }
                glowSprite.Apply();
            }
            Vector2 dir = game.BeaconScreenDirection;
            Vector2 p = Beacon.EdgePoint(new Vector2(Screen.width, Screen.height), dir, 0f);
            float size = Mathf.Min(Screen.width, Screen.height) * 0.55f;
            var c = Color.Lerp(game.BeaconColour, Color.white, 0.35f);
            c.a = Beacon.CueAlpha(Beacon.Breath(Time.time));
            var old = GUI.color;
            GUI.color = c;
            // Screen y is up; GUI y is down.
            GUI.DrawTexture(new Rect(p.x - size * 0.5f, Screen.height - p.y - size * 0.5f, size, size), glowSprite);
            GUI.color = old;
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
