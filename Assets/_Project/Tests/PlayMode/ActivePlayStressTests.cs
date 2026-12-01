using System.Collections;
using System.Reflection;
using NUnit.Framework;
using SoothingStack.Gameplay;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SoothingStack.Tests
{
    /// <summary>
    /// Plays the real Greybox scene headlessly for a while: sliding, dropping (perfects, chops and misses),
    /// debris falling, resting and welding, cube turns, face unlocks, and free camera zoom / orbit.
    /// Fails on any error or exception in the log, on the game getting stuck mid-drop, or on runaway growth.
    /// </summary>
    public class ActivePlayStressTests
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        MonolithGame game;

        void Call(string method, params object[] args) => typeof(MonolithGame).GetMethod(method, Any).Invoke(game, args);
        bool Dropping => (bool)typeof(MonolithGame).GetField("dropping", Any).GetValue(game);

        /// <summary>Centre of the stack top on the slide axis (the drop target).</summary>
        float StackCentre(bool alongX)
        {
            var faces = (System.Array)typeof(MonolithGame).GetField("faces", Any).GetValue(game);
            int sf = (int)typeof(MonolithGame).GetField("sliderFace", Any).GetValue(game);
            if (faces == null || sf < 0) return 0f;
            object fs = faces.GetValue(sf);
            var c = (Vector2)fs.GetType().GetField("topCenter").GetValue(fs);
            return alongX ? c.x : c.y;
        }

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            SceneManager.LoadScene("Greybox");
            yield return null;
            yield return null;
            game = Object.FindAnyObjectByType<MonolithGame>();
            Assert.IsNotNull(game, "Greybox scene should contain the MonolithGame");
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SeveralMinutesOfActivePlay_NoErrors_NoStall_NoRunawayGrowth()
        {
            Random.InitState(1234);
            Time.timeScale = 4f;

            const float playSeconds = 300f;
            float nextTap = 1f, nextTurn = 6f, nextView = 2f;
            float stuckSince = -1f, longestStuck = 0f;
            int taps = 0, turns = 0, unlocks = 0;
            int welded = 0, maxLoose = 0;
            long memStart = 0;
            int meshesStart = 0, materialsStart = 0;
            float worstFrame = 0f;
            float nextFix = 0f;
            float aim = 0.5f;
            string lastEvent = "";
            var events = new System.Text.StringBuilder();

            float start = Time.time;
            while (Time.time - start < playSeconds)
            {
                float t = Time.time - start;
                worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
                if (t > 5f && memStart == 0)
                {
                    memStart = Profiler.GetTotalAllocatedMemoryLong();
                    meshesStart = Resources.FindObjectsOfTypeAll<Mesh>().Length;
                    materialsStart = Resources.FindObjectsOfTypeAll<Material>().Length;
                }

                // Tap like a player: wait until the block is over the stack, sometimes early or late on purpose.
                var cur = typeof(MonolithGame).GetField("current", Any).GetValue(game) as SlidingBlock;
                if (cur != null && cur.enabled && t >= nextTap)
                {
                    float offset = Mathf.Abs(cur.AxisPosition - StackCentre(cur.AlongX));
                    if (offset < aim)
                    {
                        Call("OnTap");
                        taps++;
                        nextTap = t + 0.3f;
                        float roll = Random.value;
                        aim = roll < 0.35f ? 0.12f : roll < 0.9f ? Random.Range(0.2f, 1.6f) : 9f; // perfect-ish, chop, or a miss
                    }
                }
                if (t >= nextTurn)
                {
                    var steps = Random.value < 0.5f ? new Vector2Int(Random.value < 0.5f ? 1 : -1, 0) : new Vector2Int(0, Random.value < 0.5f ? 1 : -1);
                    Call("OnTurned", steps);
                    turns++;
                    if (unlocks < 4 && Random.value < 0.4f)
                    {
                        Call("DebugUnlockNextFace");
                        unlocks++;
                    }
                    nextTurn = t + Random.Range(3f, 7f);
                }
                if (t >= nextView)
                {
                    Call("OnZoomed", Random.Range(-3f, 3f));
                    Call("OnOrbited", new Vector2(Random.Range(-400f, 400f), Random.Range(-200f, 200f)));
                    if (Random.value < 0.3f) Call("OnRecentre");
                    nextView = t + Random.Range(1f, 3f);
                }
                if (game.IsGameOver) Call("OnTap"); // start again
                if (game.AwaitingMissChoice) game.KeepGoingAfterMisses();
                // A player turns back to a coloured face if a turn lands on a locked one.
                if (!game.StackFaceUnlocked && t >= nextFix)
                {
                    Call("OnTurned", new Vector2Int(Random.value < 0.5f ? 1 : -1, Random.value < 0.5f ? 1 : 0));
                    nextFix = t + 0.8f;
                }
                if (game.LastEvent != lastEvent)
                {
                    lastEvent = game.LastEvent;
                    if (events.Length < 3000) events.Append(t.ToString("0.0")).Append(' ').Append(lastEvent).Append(" | ");
                }

                if (Dropping)
                {
                    if (stuckSince < 0f) stuckSince = t;
                    longestStuck = Mathf.Max(longestStuck, t - stuckSince);
                }
                else stuckSince = -1f;

                int loose = 0;
                foreach (var p in Object.FindObjectsByType<DebrisPiece>(FindObjectsSortMode.None))
                {
                    if (p.IsWelded) welded++;
                    else loose++;
                }
                maxLoose = Mathf.Max(maxLoose, loose);
                yield return null;
            }

            long memEnd = Profiler.GetTotalAllocatedMemoryLong();
            int meshesEnd = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            int materialsEnd = Resources.FindObjectsOfTypeAll<Material>().Length;
            string report = $"score {game.Score}, best {game.Best}, taps {taps}, turns {turns}, unlocks {unlocks}, " +
                            $"max loose pieces {maxLoose}, welded frames {welded}, longest stall {longestStuck:0.00}s, " +
                            $"worst frame {worstFrame * 1000f:0}ms, memory {memStart / 1048576}MB -> {memEnd / 1048576}MB, " +
                            $"meshes {meshesStart} -> {meshesEnd}, materials {materialsStart} -> {materialsEnd}";
            Debug.Log("[Stress] " + report + " || [Stress events] " + events);

            Assert.Greater(game.Best, 10, "blocks should keep landing: " + report);
            // The cube no longer turns (round 12), so chopped pieces fall straight past it and fade; welding onto a
            // neighbouring stack is now rare, so it is reported but not required.
            Assert.Less(longestStuck, 3f, "a drop must never leave the game stuck: " + report);
            Assert.LessOrEqual(maxLoose, 120, "loose debris must stay bounded: " + report);
            Assert.Less(memEnd - memStart, 300L * 1048576, "memory must not run away: " + report);
            Assert.Less(meshesEnd - meshesStart, 2000, "meshes must not pile up: " + report);
            Assert.Less(materialsEnd - materialsStart, 2000, "materials must not pile up: " + report);
        }

        [UnityTest]
        public IEnumerator DraggingToTheSide_StacksOnTheSideFace_AndTheViewStaysThere()
        {
            Time.timeScale = 2f;
            var rig = Object.FindAnyObjectByType<CameraRig>();
            for (int u = 0; u < 5; u++) Call("DebugUnlockNextFace");
            // An ordinary drag orbits down to a few degrees above the horizon: the side face toward the camera comes into play.
            float k = 240f / Mathf.Max(1f, Screen.width);
            Call("OnDragBegan");
            Call("OnDragged", new Vector2(0f, (rig.BasePitch - 5f) / k));
            Call("OnDragEnded");
            float start = Time.time;
            while (game.StackFace == 0 && Time.time - start < 5f) yield return null;
            int side = game.StackFace;
            Assert.AreNotEqual(0, side, "a side face should be in play");
            Vector3 viewBefore = rig.transform.position;

            int sf = -1;
            start = Time.time;
            int scoreBefore = game.Score;
            while (game.Score == scoreBefore && Time.time - start < 20f)
            {
                var cur = typeof(MonolithGame).GetField("current", Any).GetValue(game) as SlidingBlock;
                sf = (int)typeof(MonolithGame).GetField("sliderFace", Any).GetValue(game);
                if (cur != null && cur.enabled && !Dropping && sf == side && Mathf.Abs(cur.AxisPosition - StackCentre(cur.AlongX)) < 0.1f)
                {
                    Call("OnTap");
                }
                yield return null;
            }
            Assert.IsTrue(rig.IsInspecting, "the view stays where the drag left it");
            Assert.Less(Vector3.Angle(viewBefore - Vector3.zero, rig.transform.position - Vector3.zero), 20f, "no snap back");
            Assert.AreEqual(scoreBefore + 1, game.Score, "the block should land on the side face");
            Assert.AreEqual(side, sf);
            var faces = (System.Array)typeof(MonolithGame).GetField("faces", Any).GetValue(game);
            object fs = faces.GetValue(side);
            Assert.AreEqual(1, (int)fs.GetType().GetField("count").GetValue(fs), "it stacked on the side face, not the top");
        }

        [UnityTest]
        public IEnumerator ThreeStacks_OpenANewFace_TheNextBlockWaitsForTheGlide_ThenTheBeaconGuides()
        {
            Time.timeScale = 3f;
            var rig = Object.FindAnyObjectByType<CameraRig>();
            var faces = (System.Array)typeof(MonolithGame).GetField("faces", Any).GetValue(game);
            bool checkedTopBreath = false;
            float start = Time.time;
            while (game.UnlockedFaces < 2 && Time.time - start < 60f)
            {
                var cur = typeof(MonolithGame).GetField("current", Any).GetValue(game) as SlidingBlock;
                if (cur != null && cur.enabled && !Dropping && Mathf.Abs(cur.AxisPosition - StackCentre(cur.AlongX)) < 0.06f) Call("OnTap");
                // Once a brick is on the top face (the beacon), its glow breathes.
                object top0 = faces.GetValue(0);
                var topBrick = (Renderer)top0.GetType().GetField("top").GetValue(top0);
                if (!checkedTopBreath && topBrick != null && game.Score == 1 && game.BeaconFace == 0)
                {
                    float lo = float.MaxValue, hi = float.MinValue, t0 = Time.time;
                    while (Time.time - t0 < Beacon.BreathSeconds && game.Score == 1)
                    {
                        float g = topBrick.sharedMaterial.GetFloat("_Glow");
                        lo = Mathf.Min(lo, g);
                        hi = Mathf.Max(hi, g);
                        yield return null;
                    }
                    Assert.Greater(hi - lo, Beacon.TopPulse * 0.6f, "the top brick of the beacon face breathes");
                    checkedTopBreath = true;
                }
                yield return null;
            }
            Assert.IsTrue(checkedTopBreath, "the top-brick breath was measured");
            Assert.AreEqual(2, game.UnlockedFaces, "the second face opens after 3 stacks");
            Assert.AreEqual(3, game.Score);
            object fs = faces.GetValue(1);
            var root = (Transform)fs.GetType().GetField("root").GetValue(fs);

            // The glide is under way: no block may appear until the view has settled.
            Assert.IsTrue(rig.IsFlying, "gliding to the new face");
            Assert.AreEqual(1, game.BeaconFace, "the beacon is already on the new face");
            int framesWaiting = 0;
            while (rig.IsFlying)
            {
                Assert.IsFalse(game.HasIncoming, "no block spawns during the glide");
                framesWaiting++;
                yield return null;
            }
            Assert.Greater(framesWaiting, 10);
            float wait = Time.time;
            while (!game.HasIncoming && Time.time - wait < 2f) yield return null;
            Assert.IsTrue(game.HasIncoming, "the next block arrives once the view is still");
            Assert.IsFalse(game.WaitingForCamera);
            Assert.AreEqual(1, (int)typeof(MonolithGame).GetField("sliderFace", Any).GetValue(game), "it slides over the new face");
            Assert.IsFalse(game.BeaconNeedsCue, "the beacon face is in view: no edge cue");
            Assert.Less(Vector3.Angle(rig.transform.up, root.up), 35f, "the new face is 'up' on screen, like the default view");
            Vector3 toCam = (rig.transform.position - root.position).normalized;
            Assert.AreEqual(Vector3.Angle(Vector3.up, CameraRig.RestDirectionFor(Quaternion.identity, -40f, rig.BasePitch)),
                Vector3.Angle(root.up, rig.RestDirection), 0.5f, "same elevation over the new face as the default view");
            Assert.Greater(Vector3.Dot(toCam, root.up), 0.3f, "looking down onto the new face");
            Assert.AreEqual(1, game.StackFace, "play moves to the new face");
            Assert.IsFalse(rig.IsInspecting, "this is the face's resting view");
        }

        [UnityTest]
        public IEnumerator APerfect_PlaysV1sRuneLight_OnTheFace_ThenLeavesAFaintGhost()
        {
            Time.timeScale = 2f;
            var fx = Object.FindAnyObjectByType<SoothingStack.Fx.SacredGeometryFx>();
            Assume.That(fx.UsesRunes, "FX_UI rune lights not present in this checkout (kept out of the public repo)");
            float start = Time.time;
            while (game.Score < 1 && Time.time - start < 20f)
            {
                var cur = typeof(MonolithGame).GetField("current", Any).GetValue(game) as SlidingBlock;
                if (cur != null && cur.enabled && !Dropping && Mathf.Abs(cur.AxisPosition - StackCentre(cur.AlongX)) < 0.04f) Call("OnTap");
                yield return null;
            }
            Assert.AreEqual(1, game.PerfectStreak, "a perfect landing");
            yield return null;
            var rune = Object.FindAnyObjectByType<SoothingStack.Fx.RuneEffect>();
            Assert.IsNotNull(rune, "a v1 rune light is playing");
            Assert.IsTrue(rune.transform.parent.name.StartsWith("Face_"), "on the face that earned it");
            foreach (var r in rune.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                Assert.AreNotEqual(ParticleSystemRenderMode.HorizontalBillboard, r.renderMode, r.name);
                if (r.sharedMaterial.HasProperty("_TintColor"))
                    Assert.Greater(r.sharedMaterial.GetColor("_TintColor").maxColorComponent, 1f, r.name + " burns bright enough to bloom");
            }
            bool emitting = false;
            foreach (var ps in rune.GetComponentsInChildren<ParticleSystem>()) emitting |= ps.isPlaying;
            Assert.IsTrue(emitting);

            float wait = Time.time;
            while (Time.time - wait < Mathf.Max(SoothingStack.Fx.RuneEffect.Lifetime, SoothingStack.Fx.SacredGeometryFx.RuneGhostSettle) + 0.5f) yield return null;
            Assert.IsTrue(rune == null, "the rune light removes itself");
            SoothingStack.Fx.GlowBurst ghost = null;
            foreach (var g in Object.FindObjectsByType<SoothingStack.Fx.GlowBurst>(FindObjectsSortMode.None))
                if (g.name.StartsWith("RuneGhost")) ghost = g;
            Assert.IsNotNull(ghost, "a ghost of the rune stays (ruling R2)");
            Assert.AreEqual(SoothingStack.Fx.GlowEnvelope.GhostAlpha, ghost.CurrentAlpha, 1e-3f, "at the faint ghost level");
        }

        [UnityTest]
        public IEnumerator Zen_FiveMissesFromAnOrbitedView_OffersAFreshStart_AndCanKeepGoing()
        {
            Time.timeScale = 4f;
            var rig = Object.FindAnyObjectByType<CameraRig>();
            Assert.IsNotNull(rig);
            Call("OnOrbited", new Vector2(300f, -80f));
            yield return null;

            int misses = 0;
            float start = Time.time;
            while (misses < game.ZenMissLimit && Time.time - start < 120f)
            {
                var cur = typeof(MonolithGame).GetField("current", Any).GetValue(game) as SlidingBlock;
                // Tap only when the block is well clear of the stack, so every drop misses.
                if (cur != null && cur.enabled && !Dropping && Mathf.Abs(cur.AxisPosition - StackCentre(cur.AlongX)) > 3.3f)
                {
                    int before = game.MissStreak;
                    Call("OnTap");
                    if (game.MissStreak == before + 1) misses++;
                }
                yield return null;
            }

            Assert.AreEqual(game.ZenMissLimit, misses, "every deliberate miss should count");
            Assert.IsTrue(rig.IsInspecting, "dropping no longer snaps the orbited view home");
            Assert.IsTrue(game.AwaitingMissChoice, "the prompt should be up");
            Assert.IsFalse(game.HasIncoming, "no new block while the prompt is up");
            Assert.IsFalse(game.IsGameOver, "Zen still has no game over");

            game.KeepGoingAfterMisses();
            yield return null;
            Assert.IsFalse(game.AwaitingMissChoice);
            Assert.AreEqual(0, game.MissStreak);
            Assert.IsTrue(game.HasIncoming, "keep going brings the next block");
        }
    }
}
