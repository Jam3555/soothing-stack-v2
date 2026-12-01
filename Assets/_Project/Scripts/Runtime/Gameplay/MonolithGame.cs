using System.Collections;
using System.Collections.Generic;
using System.IO;
using SoothingStack.Atmosphere;
using SoothingStack.Audio;
using SoothingStack.Controls;
using SoothingStack.Core;
using SoothingStack.Fx;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    public enum RunMode
    {
        /// <summary>No fail: a missed block falls away and the run continues.</summary>
        Zen,
        /// <summary>A miss (or the wrong face colour) ends the run. Continue hook comes later.</summary>
        Challenge
    }

    /// <summary>
    /// Greybox for the 360-degree cube. A six-sided cube floats at the centre with one coloured face to start.
    /// Every 15 solid stacks another face unlocks with a new colour. Each incoming block takes the colour of
    /// an unlocked face; the player drags the cube to bring that face to the top and stacks outward along its
    /// normal. Blocks drop under plain gravity and land solid (no wobble). Overhangs are cut off and fall as
    /// physics bricks. Each face's stack is worked out in that face's own frame, so the maths never changes.
    /// </summary>
    public class MonolithGame : MonoBehaviour
    {
        [SerializeField] Material blockMaterial;

        [Header("Shape")]
        [SerializeField] float layerHeight = 0.5f;
        [SerializeField] float coreSize = CoreSize;
        [Tooltip("Gap between the sliding block and the stack. 0 = v1 style: it slides flush on the stack and rubs.")]
        [SerializeField] float hoverHeight = 0f;

        [Header("Feel")]
        [Tooltip("Units per second a block slides across the face (v1: 1).")]
        [SerializeField, Range(0.3f, 6f)] float blockSpeed = SlideCadence.V1Speed * SpeedBoost;
        [SerializeField] float perfectWindowStart = 0.14f;
        [SerializeField] float perfectWindowMin = 0.08f;
        [SerializeField] int blocksToMinWindow = 60;
        [SerializeField] int comboEvery = 3;
        [Tooltip("Solid stacks per milestone. Each milestone also unlocks the next face.")]
        [SerializeField] int faceUnlockEvery = DefaultFaceUnlockEvery;
        [Tooltip("Placed blocks between milestone chimes, geometry and the slow orbit.")]
        [SerializeField] int milestoneEvery = DefaultMilestoneEvery;
        [SerializeField] int superMilestoneEvery = 60;
        [Tooltip("Multiplier on Physics.gravity for the scripted drop of a placed block.")]
        [SerializeField] float dropGravityScale = 2.5f;

        [Header("Debris")]
        [Tooltip("Density used for falling bricks (concrete is about 2.4).")]
        [SerializeField] float brickDensity = 2.4f;
        [Tooltip("A falling piece that drops further than this breaks apart when it lands (ruling C1).")]
        [SerializeField] float breakFallDistance = 3f;
        [Tooltip("Pull on falling pieces, straight into the face they came from, as a multiple of normal gravity " +
                 "(matches the placed block's drop so it reads as one firm gravity).")]
        [SerializeField] float debrisGravityScale = 2.5f;
        [Tooltip("Pieces in flight at once; the oldest are removed past this.")]
        [SerializeField] int maxLoosePieces = 90;
        [Tooltip("Pieces stuck to the cube. They stay for the whole run unless there are more than this.")]
        [SerializeField] int maxWeldedPieces = 200;

        [Header("Mode")]
        [SerializeField] RunMode mode = RunMode.Zen;
        [Tooltip("Zen: misses in a row before the game offers to start over (0 = never).")]
        [SerializeField] int zenMissLimit = 5;

        class FaceStack
        {
            public Transform root;
            public Renderer plate;
            public Vector2 topCenter;
            public Vector2 topSize;
            public float topY;
            public int count;
            public bool unlocked;
            /// <summary>The tower reached <see cref="TowerHeight"/>: it takes no more blocks.</summary>
            public bool complete;
            /// <summary>Unlocked and still building: the only faces that take play.</summary>
            public bool Open => unlocked && !complete;
            /// <summary>The brick on top of this face's stack (it breathes when this face is the beacon), and its resting glow.</summary>
            public Renderer top;
            public float topGlow;
        }

        MonolithAudio audioOut;
        PointerDragInput input;
        CameraRig rig;
        MonolithEnvironment environment;
        int runsStarted;

        /// <summary>The level this game is in (0 = level 1): which gradient the blocks use. Moves on with each new game.</summary>
        public int Level { get; private set; }

        MonolithCube cube;
        SacredGeometryFx fx;
        readonly Queue<DebrisPiece> welded = new Queue<DebrisPiece>();
        Transform debrisRoot;
        FaceStack[] faces;

        MonolithStructure structure;
        SlidingBlock current;
        int currentColour;
        int sliderFace = -1;
        bool dropping;
        bool tapQueued;
        float tapQueuedAt;
        float ignoreTapsUntil;
        int presentedFace = -1;
        FaceHalo[] halos;
        int debugUnlocks;
        int forcedNextColour = -1;
        bool awaitingGlide;
        int landedSinceAllOpen;
        int levelBaseScore;
        bool levelComplete;

        public RunMode Mode => mode;
        /// <summary>Blocks placed this game, carried on across levels.</summary>
        public int Score => levelBaseScore + LevelBlocks;
        /// <summary>Blocks placed on this level's monolith (faces unlock from this).</summary>
        public int LevelBlocks => structure != null ? structure.Count : 0;
        /// <summary>Towers finished on this level.</summary>
        public int TowersComplete { get; private set; }
        /// <summary>True between finishing all six towers and the next level beginning.</summary>
        public bool LevelComplete => levelComplete;
        public int Best { get; private set; }
        public int PerfectStreak { get; private set; }
        public int MatchBonus { get; private set; }
        public bool IsGameOver { get; private set; }
        /// <summary>Misses in a row (Zen). A landed block resets it.</summary>
        public int MissStreak { get; private set; }
        /// <summary>Zen: too many misses in a row; waiting for the player to start over or keep going.</summary>
        public bool AwaitingMissChoice { get; private set; }
        public int ZenMissLimit => zenMissLimit;
        public bool EndedByPlayer { get; private set; }
        public string LastEvent { get; private set; } = "";
        public int UnlockedFaces { get; private set; }
        public float PerfectWindow => StackSlicer.PerfectWindowFor(Score, perfectWindowStart, perfectWindowMin, blocksToMinWindow);
        public int FaceUnlockEvery => faceUnlockEvery;
        public int MilestoneEvery => milestoneEvery;

        /// <summary>Blocks slide 20% faster than v1's cadence (playtest round 16).</summary>
        public const float SpeedBoost = 1.2f;
        /// <summary>A new face opens every 3 placed blocks, so all six are in play early (playtest round 16).</summary>
        public const int DefaultFaceUnlockEvery = 3;
        /// <summary>Once every face is open, after this many landed blocks the camera glides to the lowest stack
        /// and the next block goes there (playtest round 22), so play keeps moving round the monolith.</summary>
        public const int GlideToLowestEvery = 6;

        /// <summary>True when the <paramref name="landed"/>th landing since all faces opened should send the camera
        /// to the lowest stack.</summary>
        public static bool ShouldGlideToLowest(int landed, int every) => every > 0 && landed > 0 && landed % every == 0;

        /// <summary>The face with the shortest stack. Ties are broken by <paramref name="pick"/> (given how many tie,
        /// returns which one), so equal stacks are chosen at random.</summary>
        public static int LowestStack(int[] counts, System.Func<int, int> pick)
        {
            int min = int.MaxValue, ties = 0;
            foreach (int c in counts)
            {
                if (c < min) { min = c; ties = 1; }
                else if (c == min) ties++;
            }
            int chosen = ties > 1 ? Mathf.Clamp(pick(ties), 0, ties - 1) : 0;
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] == min && chosen-- == 0) return i;
            return 0;
        }

        /// <summary>Milestones keep their own, slower rhythm.</summary>
        public const int DefaultMilestoneEvery = 15;

        /// <summary>A tower is complete at this many blocks: it has climbed its whole gradient (playtest round 23).</summary>
        public const int TowerHeight = BlockPalette.GradientLayers;
        /// <summary>How long the level-complete celebration plays before the next level begins.</summary>
        public const float LevelCelebrationSeconds = 5f;

        public static bool IsTowerComplete(int blocks) => blocks >= TowerHeight;

        /// <summary>True when every one of the six towers is complete.</summary>
        public static bool IsLevelComplete(int[] counts)
        {
            if (counts == null || counts.Length == 0) return false;
            foreach (int c in counts) if (!IsTowerComplete(c)) return false;
            return true;
        }
        public bool AllFacesUnlocked => UnlockedFaces >= CubeFaces.Count;
        /// <summary>Solid stacks placed toward the next face unlock.</summary>
        public int ProgressToNextFace => faceUnlockEvery > 0 ? LevelBlocks % faceUnlockEvery : 0;
        public bool HasIncoming => current != null;
        /// <summary>True while the next block is held back until a camera glide has settled on its resting view.</summary>
        public bool WaitingForCamera => awaitingGlide;
        /// <summary>The face that wants the next block: it (and the brick on top of its stack) breathes. -1 when none.</summary>
        public int BeaconFace => IsGameOver || faces == null ? -1
            : current != null ? currentColour
            : forcedNextColour >= 0 ? forcedNextColour : currentColour;
        /// <summary>True when the beacon face is turned away from the player, so an edge glow shows which way to orbit.</summary>
        public bool BeaconNeedsCue { get; private set; }
        /// <summary>Screen direction (y up) from the cube toward the beacon face.</summary>
        public Vector2 BeaconScreenDirection { get; private set; }
        public Color BeaconColour => BeaconFace >= 0 ? BlockPalette.Plate(BeaconFace) : Color.white;
        /// <summary>Short pause after a glide before the next block appears, so it arrives on a still view.</summary>
        public const float GlideSettleSeconds = 0.25f;
        public int IncomingColourIndex => currentColour;
        /// <summary>The face in play: the one turned toward the player (see CubeFaces.PresentedFace).</summary>
        public int StackFace => presentedFace >= 0 ? presentedFace : 0;
        public bool StackFaceUnlocked => faces != null && faces[StackFace].unlocked;

        void Awake()
        {
            audioOut = GetOrAdd<MonolithAudio>(gameObject);
            input = GetOrAdd<PointerDragInput>(gameObject);
            GetOrAdd<GreyboxHud>(gameObject);
            fx = GetOrAdd<SacredGeometryFx>(gameObject);
            environment = GetComponent<MonolithEnvironment>();

            var cam = Camera.main;
            if (cam != null) rig = GetOrAdd<CameraRig>(cam.gameObject);

            if (blockMaterial == null)
            {
                var shader = Shader.Find(GelMaterial.ShaderName);
                blockMaterial = new Material(shader != null ? shader : Shader.Find("Standard"));
                if (shader != null) GelMaterial.SetOpaque(blockMaterial);
            }
        }

        void OnEnable()
        {
            input.Tapped += OnTap;
            input.DragBegan += OnDragBegan;
            input.Dragged += OnDragged;
            input.DragEnded += OnDragEnded;
            input.Turned += OnTurned;
            input.UnlockNextPressed += DebugUnlockNextFace;
            input.EndRunPressed += EndRun;
            input.Zoomed += OnZoomed;
            input.Orbited += OnOrbited;
            input.RecentrePressed += OnRecentre;
        }

        void OnDisable()
        {
            input.Tapped -= OnTap;
            input.DragBegan -= OnDragBegan;
            input.Dragged -= OnDragged;
            input.DragEnded -= OnDragEnded;
            input.Turned -= OnTurned;
            input.UnlockNextPressed -= DebugUnlockNextFace;
            input.EndRunPressed -= EndRun;
            input.Zoomed -= OnZoomed;
            input.Orbited -= OnOrbited;
            input.RecentrePressed -= OnRecentre;
        }

        void Start() => NewRun();

        public void SetMode(RunMode newMode)
        {
            mode = newMode;
            NewRun();
        }

        // ---------------- Run lifecycle ----------------

        public void NewRun() => BeginLevel(keepScore: false);

        /// <summary>Builds a fresh monolith for the next level. <paramref name="keepScore"/>: the score carries on
        /// (a level was completed); otherwise this is a new game from zero.</summary>
        void BeginLevel(bool keepScore)
        {
            levelBaseScore = keepScore ? Score : 0;
            levelComplete = false;
            TowersComplete = 0;
            StopAllCoroutines();
            if (cube != null) Destroy(cube.gameObject);
            if (debrisRoot != null) Destroy(debrisRoot.gameObject);
            current = null;

            debrisRoot = new GameObject("Debris").transform;
            debrisRoot.SetParent(transform, false);

            // The cube: a kinematic body so falling bricks collide properly with it and its stacks as it turns.
            var cubeGo = new GameObject("MonolithCube");
            cubeGo.transform.SetParent(transform, false);
            var body = cubeGo.AddComponent<Rigidbody>();
            body.isKinematic = true;
            cube = cubeGo.AddComponent<MonolithCube>();
            cube.Init(rig != null ? rig.Cam : Camera.main);

            // Each new game is the next level: one of James's gradients for every block, under its complementary sky.
            Level = BlockPalette.ForRun(runsStarted++);
            BlockPalette.UseLevel(Level);
            environment?.UseLevel(Level);
            Color coreTone = environment != null && environment.Style != null ? environment.Style.coreColour : new Color(0.52f, 0.5f, 0.58f);
            var core = MakeBlock("CoreBody", cube.transform, Vector3.one * coreSize, Vector3.zero, CoreGlowColour(coreTone));
            // The core is gel too, a little clearer and lit from within.
            var coreMat = core.GetComponent<Renderer>().sharedMaterial;
            if (coreMat.HasProperty("_Glow"))
            {
                coreMat.SetFloat("_Glow", CoreGlow);
                GelMaterial.SetTranslucent(coreMat, CoreOpacity);
                GelMaterial.SetCoreConcrete(coreMat);
            }
            // The clear core takes soft shadows from the stacks but casts none of its own.
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            core.GetComponent<Collider>().enabled = true;

            float half = coreSize * 0.5f;
            faces = new FaceStack[CubeFaces.Count];
            halos = new FaceHalo[CubeFaces.Count];
            for (int i = 0; i < CubeFaces.Count; i++)
            {
                var root = new GameObject("Face_" + CubeFaces.Names[i]).transform;
                root.SetParent(cube.transform, false);
                root.localRotation = CubeFaces.Frame(i);
                root.localPosition = CubeFaces.Normal(i) * half;

                // No plate geometry on the outside of the core any more (it read as a frame round the cube):
                // the face's own surface glows, and the slabs are a touch narrower so a glowing rim shows round them.
                var plate = MakeBlock("Plate", root, new Vector3(coreSize, 0.01f, coreSize), Vector3.zero, LockedColour(i));
                plate.GetComponent<Renderer>().enabled = false;
                if (fx.GlowMaterial != null) halos[i] = FaceHalo.Create(root, half, new Material(fx.GlowMaterial), BlockPalette.Plate(i));
                faces[i] = new FaceStack
                {
                    root = root,
                    plate = plate.GetComponent<Renderer>(),
                    topCenter = Vector2.zero,
                    topSize = new Vector2(coreSize * FaceHalo.SlabFraction, coreSize * FaceHalo.SlabFraction),
                    topY = 0f
                };
            }

            // No ground: the cube floats in space and falling pieces are pulled back onto it.
            welded.Clear();

            structure = new MonolithStructure { layerHeight = layerHeight, faceCount = 1 };
            if (!keepScore)
            {
                PerfectStreak = 0;
                MatchBonus = 0;
            }
            IsGameOver = false;
            EndedByPlayer = false;
            MissStreak = 0;
            AwaitingMissChoice = false;
            dropping = false;
            tapQueued = false;
            debugUnlocks = 0;
            forcedNextColour = -1;
            landedSinceAllOpen = 0;
            sliderFace = -1;
            presentedFace = -1;
            UnlockedFaces = 0;
            UnlockFace(0, announce: false);
            LastEvent = mode == RunMode.Zen ? "Zen: missed blocks fall away" : "Challenge: a miss or wrong colour ends the run";

            rig?.SnapTo(FocusPoint(), StackRadius());
            // v1's rune lights keep v1's size relative to a block.
            fx.RuneScale = RuneEffect.ScaleFor(coreSize * FaceHalo.SlabFraction);
            UpdatePresentedFace();
            environment?.ResetGrowth();
            SpawnNext();
        }

        /// <summary>Ends the run on purpose (HUD button or Esc). Tap afterwards to start a new one.</summary>
        public void EndRun()
        {
            if (IsGameOver || structure == null) return;
            StopAllCoroutines();
            if (current != null) Destroy(current.gameObject);
            current = null;
            dropping = false;
            if (cube != null) cube.Locked = false;
            IsGameOver = true;
            EndedByPlayer = true;
            LastEvent = "Run ended";
            SaveStructure();
        }

        void Update()
        {
            TrimDebris();
            if (cube == null) return;
            UpdatePresentedFace();

            if (current != null && !dropping)
            {
                // Play moves to the face turned toward the player once the cube has settled (orbiting never unsettles it).
                if (cube.IsSettled && presentedFace != sliderFace) AttachSlider(presentedFace);
                // The block keeps sliding while the cube turns or the view orbits.
                bool show = sliderFace >= 0 && faces[sliderFace].Open;
                current.GetComponent<Renderer>().enabled = show;
                current.enabled = show;
            }
            UpdateHalos();

            if (tapQueued)
            {
                if (CanDrop) { tapQueued = false; Drop(); }
                else if (Time.time - tapQueuedAt > 0.6f) tapQueued = false;
            }

            bool overlapping = false;
            if (CanDrop)
            {
                var fs = faces[sliderFace];
                AxisSpan baseSpan = BaseSpan(fs, current.AlongX);
                // Both blocks share the same size on this axis, so they touch while |offset| < size.
                overlapping = Mathf.Abs(current.AxisPosition - baseSpan.Center) < baseSpan.Size;
            }
            audioOut.SetRub(overlapping);

            rig?.Frame(FocusPoint(), StackRadius());
            UpdateBackground();
        }

        bool CanDrop => current != null && current.enabled && !dropping && !IsGameOver && cube != null
                        && sliderFace >= 0 && faces[sliderFace].Open && !levelComplete;

        void UpdatePresentedFace()
        {
            var cam = rig != null ? rig.Cam : Camera.main;
            if (cube == null || cam == null)
            {
                if (presentedFace < 0) presentedFace = 0;
                return;
            }
            Vector3 toCam = (cam.transform.position - cube.transform.position).normalized;
            presentedFace = CubeFaces.PresentedFace(cube.transform.rotation, toCam, cam.transform.up, presentedFace, i => faces[i].Open);
        }

        /// <summary>
        /// The breathing beacon: the face that wants the next block glows brightest on a slow breath, and so does the
        /// brick on top of its stack; other open faces glow softly. If the beacon face is turned away, flag the edge cue.
        /// </summary>
        void UpdateHalos()
        {
            if (halos == null || faces == null) return;
            int target = BeaconFace;
            float breath = Beacon.Breath(Time.time);
            for (int i = 0; i < halos.Length; i++)
            {
                if (halos[i] != null) halos[i].SetLevel(FaceHalo.Level(i == target, faces[i].unlocked && !IsGameOver, Time.time));
                var top = faces[i].top;
                if (top != null && top.sharedMaterial.HasProperty("_Glow"))
                    top.sharedMaterial.SetFloat("_Glow", faces[i].topGlow + (i == target ? Beacon.TopPulse * breath : 0f));
            }
            UpdateBeaconCue(target);
        }

        void UpdateBeaconCue(int target)
        {
            var cam = rig != null ? rig.Cam : Camera.main;
            if (target < 0 || cam == null || cube == null || AwaitingMissChoice || !faces[target].Open)
            {
                BeaconNeedsCue = false;
                return;
            }
            Vector3 centre = cube.transform.position;
            Vector3 n = faces[target].root.up;
            BeaconNeedsCue = Beacon.NeedsCue(n, cam.transform.position - centre);
            if (!BeaconNeedsCue) return;
            Vector3 c = cam.WorldToScreenPoint(centre);
            Vector3 p = cam.WorldToScreenPoint(centre + n * (coreSize * 0.5f + faces[target].topY + 1.5f));
            BeaconScreenDirection = Beacon.ScreenDirection(c, p, p.z);
        }

        // ---------------- Input ----------------

        // Every drag orbits the camera, and the view stays where it is left (playtest round 12). The cube itself
        // stays still: play follows the open face turned toward you, and blocks always fall toward that face.
        void OnDragBegan() { }

        void OnDragged(Vector2 delta) => rig?.Orbit(delta);

        void OnDragEnded() { }

        void OnTurned(Vector2Int steps) => rig?.OrbitSteps(steps);

        void OnZoomed(float notches) => rig?.Zoom(notches);

        void OnOrbited(Vector2 pixels) => rig?.Orbit(pixels);

        /// <summary>C / Home: glide to the resting view of the face in play.</summary>
        void OnRecentre()
        {
            if (faces != null) rig?.FlyToFace(faces[StackFace].root.rotation, CameraRig.ReturnSeconds);
        }

        void OnTap()
        {
            // The miss prompt is answered with its buttons; a press that just answered it is not a drop.
            if (AwaitingMissChoice || Time.unscaledTime < ignoreTapsUntil) return;
            if (IsGameOver)
            {
                NewRun();
                return;
            }
            if (CanDrop)
            {
                Drop();
            }
            else if (current != null && !dropping)
            {
                // Tapped while the cube is still settling: drop as soon as it lands on a face.
                tapQueued = true;
                tapQueuedAt = Time.time;
            }
        }

        /// <summary>Playtest key N: unlock the next face now, and give the current block its colour.</summary>
        void DebugUnlockNextFace()
        {
            if (IsGameOver || AllFacesUnlocked) return;
            debugUnlocks++;
            ApplyUnlocks();
            if (current != null && !dropping)
            {
                SetIncomingColour(UnlockedFaces - 1);
                forcedNextColour = -1;
            }
        }

        // ---------------- Dropping ----------------

        void Drop()
        {
            var fs = faces[sliderFace];
            dropping = true;
            // The view stays wherever the player has orbited to: blocks keep sliding and dropping from any angle.
            current.enabled = false;

            bool match = currentColour == sliderFace;
            if (!match && mode == RunMode.Challenge)
            {
                HandleMiss("Wrong colour for this face: run over (tap to restart)");
                return;
            }

            bool alongX = current.AlongX;
            AxisSpan baseSpan = BaseSpan(fs, alongX);
            var moving = new AxisSpan(current.AxisPosition, alongX ? fs.topSize.x : fs.topSize.y);
            DropResult result = StackSlicer.Resolve(baseSpan, moving, PerfectWindow);

            if (result.Kind == DropKind.Miss) HandleMiss(mode == RunMode.Zen ? "Missed: it falls away" : "Missed: run over (tap to restart)");
            else Place(fs, result, alongX, match);
        }

        void Place(FaceStack fs, DropResult result, bool alongX, bool match)
        {
            bool perfect = result.Kind == DropKind.Perfect;
            PerfectStreak = perfect ? PerfectStreak + 1 : 0;
            MissStreak = 0;
            if (match && UnlockedFaces > 1) MatchBonus++;
            float pitch = HeightPitch();

            Vector2 newCenter = alongX ? new Vector2(result.Placed.Center, fs.topCenter.y) : new Vector2(fs.topCenter.x, result.Placed.Center);
            Vector2 newSize = alongX ? new Vector2(result.Placed.Size, fs.topSize.y) : new Vector2(fs.topSize.x, result.Placed.Size);

            Transform block = current.transform;
            float hoverY = block.localPosition.y;
            int layerIndex = fs.count;

            if (result.Kind == DropKind.Chop && result.HasOverhang)
                SpawnOverhang(fs, result, alongX, hoverY, block.GetComponent<Renderer>().sharedMaterial, pitch);

            block.localScale = new Vector3(newSize.x, layerHeight, newSize.y);
            BrickMesh.Fit(block.gameObject, block.localScale);
            // Bricks wear their face's colour, following the height gradient up that face's stack.
            SetBlockColour(block, FaceColour(sliderFace, layerIndex));
            SetBlockGlow(block, BlockPalette.BrickGlow(layerIndex));
            block.localPosition = new Vector3(newCenter.x, hoverY, newCenter.y);
            Vector3 finalPos = new Vector3(newCenter.x, fs.topY + layerHeight * 0.5f, newCenter.y);

            structure.layers.Add(new MonolithLayer
            {
                faceIndex = sliderFace,
                center = newCenter,
                size = newSize,
                height = fs.topY,
                perfect = perfect
            });
            fs.topCenter = newCenter;
            fs.topSize = newSize;
            fs.topY += layerHeight;
            fs.count++;
            if (Score > Best) Best = Score;

            bool reachedMilestone = milestoneEvery > 0 && Score % milestoneEvery == 0;
            CuePlan plan = CuePlanner.ForDrop(result.Kind, PerfectStreak, comboEvery, reachedMilestone);
            string what = perfect
                ? (PerfectStreak > 1 ? $"Perfect x{PerfectStreak}" : "Perfect")
                : $"Chopped {Mathf.Abs(result.Offset):0.00}";
            LastEvent = !match ? what + " (not this face's colour)" : what;

            // The break sounds at the moment of the cut, like v1. Chimes wait for the landing.
            foreach (var cue in plan.Material) audioOut.PlayMaterial(cue, pitch);
            plan.Material.Clear();


            current = null;
            int scoreAtPlace = Score;
            Color tint = BlockPalette.Glow(layerIndex);
            Vector3 topLocal = GlowAnchor(fs.topY);

            StartCoroutine(DropUnderGravity(block, finalPos, () =>
            {
                block.GetComponent<Collider>().enabled = true;
                audioOut.Play(plan, pitch, PerfectStreak);
                // Glowing geometry plays from the same success cues as the chimes, so it never shows on a chop.
                fx.Play(plan.Success, fs.root, topLocal, tint);
                dropping = false;
                fs.top = block.GetComponent<Renderer>();
                fs.topGlow = BlockPalette.BrickGlow(layerIndex);
                if (reachedMilestone) StartCoroutine(Milestone(scoreAtPlace, fs.root, topLocal, tint));
                bool wasAllOpen = AllFacesUnlocked;
                ApplyUnlocks();
                if (!fs.complete && IsTowerComplete(fs.count))
                {
                    CompleteTower(fs, topLocal, tint);
                    if (levelComplete) return;
                }
                else if (wasAllOpen && ShouldGlideToLowest(++landedSinceAllOpen, GlideToLowestEvery)) GlideToLowestStack();
                SpawnNext();
            }));
        }

        /// <summary>Plain accelerating fall that stops dead on contact: solid, no bounce, no wobble.</summary>
        IEnumerator DropUnderGravity(Transform block, Vector3 finalLocalPos, System.Action onLanded)
        {
            float g = Physics.gravity.magnitude * dropGravityScale;
            float velocity = 0f;
            Vector3 p = block.localPosition;
            while (p.y > finalLocalPos.y)
            {
                velocity += g * Time.deltaTime;
                p.y -= velocity * Time.deltaTime;
                if (p.y < finalLocalPos.y) p.y = finalLocalPos.y;
                block.localPosition = p;
                yield return null;
            }
            block.localPosition = finalLocalPos;
            onLanded?.Invoke();
        }

        void HandleMiss(string message)
        {
            float pitch = HeightPitch();
            PerfectStreak = 0;
            GameObject missed = current.gameObject;
            current = null;
            dropping = false;

            // The whole block falls under gravity and breaks if it falls far. Stone sounds only, no chime.
            MakeDebris(missed, pitch, 2, Vector3.zero);
            LastEvent = message;

            if (mode == RunMode.Zen)
            {
                MissStreak++;
                if (ShouldOfferRestart(MissStreak, zenMissLimit))
                {
                    AwaitingMissChoice = true;
                    LastEvent = $"{MissStreak} misses in a row";
                }
                else StartCoroutine(SpawnAfter(0.5f));
            }
            else
            {
                IsGameOver = true;
                SaveStructure();
            }
        }

        /// <summary>True once a Zen run has missed <paramref name="limit"/> blocks in a row (limit 0 = never).</summary>
        public static bool ShouldOfferRestart(int missStreak, int limit) => limit > 0 && missStreak >= limit;

        /// <summary>Where a success glow plays on a face: always the centre of the face plane, at the stack's
        /// height, whatever the block's offset, so the ghosts stack up in one clean column.</summary>
        public static Vector3 GlowAnchor(float topY) => new Vector3(0f, topY + 0.03f, 0f);

        /// <summary>Miss prompt: keep the run and carry on.</summary>
        public void KeepGoingAfterMisses()
        {
            if (!AwaitingMissChoice) return;
            AwaitingMissChoice = false;
            MissStreak = 0;
            ignoreTapsUntil = Time.unscaledTime + 0.3f;
            LastEvent = "Keep going";
            SpawnNext();
        }

        /// <summary>Miss prompt: start a fresh run.</summary>
        public void StartOverAfterMisses()
        {
            ignoreTapsUntil = Time.unscaledTime + 0.3f;
            NewRun();
        }

        IEnumerator SpawnAfterGlide()
        {
            awaitingGlide = true;
            while (rig != null && rig.IsFlying) yield return null;
            yield return new WaitForSeconds(GlideSettleSeconds);
            awaitingGlide = false;
            UpdatePresentedFace();
            SpawnNext();
        }

        IEnumerator SpawnAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            SpawnNext();
        }

        IEnumerator Milestone(int blockCount, Transform faceRoot, Vector3 topLocal, Color tint)
        {
            // A separate success event, after the landing.
            yield return new WaitForSeconds(0.5f);
            CuePlan plan = CuePlanner.ForMilestone(blockCount, superMilestoneEvery);
            audioOut.Play(plan, 1f, PerfectStreak);
            fx.Play(plan.Success, faceRoot, topLocal, tint);
            rig?.PlayMilestoneOrbit();
        }

        // ---------------- Faces ----------------

        void ApplyUnlocks()
        {
            int target = CubeFaces.UnlockedFaces(LevelBlocks, faceUnlockEvery, debugUnlocks);
            while (UnlockedFaces < target) UnlockFace(UnlockedFaces, announce: true);
        }

        void UnlockFace(int index, bool announce)
        {
            var fs = faces[index];
            fs.unlocked = true;
            fs.plate.sharedMaterial.SetColor("_BaseColor", BlockPalette.Plate(index));
            UnlockedFaces = index + 1;
            structure.faceCount = UnlockedFaces;
            if (announce)
            {
                // The next block belongs on the new face, and the camera glides round to show it.
                forcedNextColour = index;
                LastEvent = $"New face unlocked: {CubeFaces.Names[index]}";
                // ...to that face's resting view: the default view carried onto the new face.
                rig?.FlyToFace(fs.root.rotation);
            }
        }

        /// <summary>Sends the next block to the shortest stack (a random one if they tie) and glides the camera to
        /// that face's resting view; the block waits for the glide to settle, as for a new face.</summary>
        void GlideToLowestStack()
        {
            var counts = new int[faces.Length];
            // Only towers still building are candidates.
            for (int i = 0; i < faces.Length; i++) counts[i] = faces[i].Open ? faces[i].count : int.MaxValue;
            int face = LowestStack(counts, n => Random.Range(0, n));
            if (!faces[face].Open) return;
            forcedNextColour = face;
            LastEvent = $"On to the {CubeFaces.Names[face]} face";
            rig?.FlyToFace(faces[face].root.rotation);
        }

        /// <summary>A tower has climbed its whole gradient: it is crowned and takes no more blocks. Play glides on
        /// to the shortest tower still building; when all six are done, the level is complete.</summary>
        void CompleteTower(FaceStack fs, Vector3 topLocal, Color tint)
        {
            fs.complete = true;
            TowersComplete++;
            StartCoroutine(TowerCrown(fs.root, topLocal, tint));
            var counts = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++) counts[i] = faces[i].count;
            if (IsLevelComplete(counts))
            {
                levelComplete = true;
                LastEvent = $"Level {Level + 1} complete";
                StartCoroutine(CelebrateLevel(fs.root, topLocal, tint));
                return;
            }
            LastEvent = $"Tower complete ({TowersComplete} of {CubeFaces.Count})";
            landedSinceAllOpen = 0;
            GlideToLowestStack();
        }

        IEnumerator TowerCrown(Transform faceRoot, Vector3 topLocal, Color tint)
        {
            yield return new WaitForSeconds(0.5f);
            CuePlan plan = CuePlanner.ForMilestone(1, 0);
            audioOut.Play(plan, 1f, PerfectStreak);
            fx.Play(plan.Success, faceRoot, topLocal, tint);
        }

        /// <summary>All six towers complete: the super rune, a slow orbit, then the next level.</summary>
        IEnumerator CelebrateLevel(Transform faceRoot, Vector3 topLocal, Color tint)
        {
            yield return new WaitForSeconds(0.6f);
            CuePlan plan = CuePlanner.ForMilestone(1, 1);
            audioOut.Play(plan, 1f, PerfectStreak);
            fx.Play(plan.Success, faceRoot, topLocal, tint);
            rig?.PlayMilestoneOrbit();
            yield return new WaitForSeconds(LevelCelebrationSeconds);
            BeginLevel(keepScore: true);
        }

        // ---------------- Spawning ----------------

        void SpawnNext()
        {
            if (IsGameOver || AwaitingMissChoice || current != null || levelComplete) return;
            // Never spawn into a moving view: wait for the glide to a new face to settle on its resting view.
            if (rig != null && rig.IsFlying)
            {
                if (!awaitingGlide) StartCoroutine(SpawnAfterGlide());
                return;
            }
            int colour = forcedNextColour >= 0 && faces[forcedNextColour].Open ? forcedNextColour : RandomOpenFace();
            forcedNextColour = -1;

            var go = MakeBlock("Block", cube.transform, Vector3.one, Vector3.zero, Color.white);
            current = go.AddComponent<SlidingBlock>();
            current.enabled = false;
            go.GetComponent<Renderer>().enabled = false;
            sliderFace = -1;
            SetIncomingColour(colour);
            UpdatePresentedFace();
            if (presentedFace >= 0) AttachSlider(presentedFace);
        }

        int RandomOpenFace()
        {
            int open = 0;
            for (int i = 0; i < UnlockedFaces; i++) if (faces[i].Open) open++;
            if (open == 0) return 0;
            int pick = Random.Range(0, open);
            for (int i = 0; i < UnlockedFaces; i++)
                if (faces[i].Open && pick-- == 0) return i;
            return 0;
        }

        /// <summary>Which face this block belongs on (its face glows brightest). The block itself always shows the
        /// colour it will have in the stack it is sliding over, one step paler than the block below.</summary>
        void SetIncomingColour(int colour)
        {
            currentColour = colour;
        }

        /// <summary>Puts the sliding block above the face that is now on top and restarts its pass.</summary>
        void AttachSlider(int face)
        {
            sliderFace = face;
            var fs = faces[face];
            Transform t = current.transform;
            t.SetParent(fs.root, false);
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(fs.topSize.x, layerHeight, fs.topSize.y);
            BrickMesh.Fit(current.gameObject, t.localScale);
            current.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", FaceColour(face, fs.count));
            SetBlockGlow(current.transform, BlockPalette.BrickGlow(fs.count));

            // v1 cadence: swing about the face centre (not the drifting stack top), span set by the block's size,
            // always starting from the near (minimum) end.
            bool alongX = fs.count % 2 == 0;
            float otherCenter = alongX ? fs.topCenter.y : fs.topCenter.x;
            float blockSize = alongX ? fs.topSize.x : fs.topSize.y;
            current.Begin(alongX, 0f, otherCenter, SlideCadence.HalfRange(coreSize, blockSize),
                fs.topY + layerHeight * 0.5f + hoverHeight, blockSpeed, startFromMin: true);

            if (!fs.unlocked) LastEvent = "Locked face: turn or orbit to a glowing face";
            else if (LastEvent.StartsWith("Locked face")) LastEvent = currentColour == face ? "Colours match" : "Different colour from this face";
        }

        void SpawnOverhang(FaceStack fs, DropResult result, bool alongX, float hoverY, Material mat, float pitch)
        {
            // A hair's gap outward, so the cut piece falls clear of the stack instead of welding to its side at once.
            float outward = Mathf.Sign(result.Overhang.Center - result.Placed.Center) * 0.03f;
            Vector3 localPos = alongX
                ? new Vector3(result.Overhang.Center + outward, hoverY, fs.topCenter.y)
                : new Vector3(fs.topCenter.x, hoverY, result.Overhang.Center + outward);
            Vector3 scale = alongX
                ? new Vector3(result.Overhang.Size, layerHeight, fs.topSize.y)
                : new Vector3(fs.topSize.x, layerHeight, result.Overhang.Size);

            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Overhang";
            piece.transform.SetParent(fs.root, false);
            piece.transform.localPosition = localPos;
            piece.transform.localScale = scale;
            BrickMesh.Fit(piece, scale);
            piece.GetComponent<Renderer>().sharedMaterial = mat;

            MakeDebris(piece, pitch, 2, Vector3.zero);
        }

        void MakeDebris(GameObject go, float pitch, int soundedImpacts, Vector3 velocity)
        {
            // Keep the world pose and size, but leave the cube so it falls under world gravity.
            Vector3 worldScale = go.transform.lossyScale;
            go.transform.SetParent(debrisRoot, true);
            go.transform.localScale = worldScale;

            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.enabled = true;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = true;
                col.sharedMaterial = DebrisPiece.Concrete;
            }
            var sliding = go.GetComponent<SlidingBlock>();
            if (sliding != null) Destroy(sliding);

            var rb = GetOrAdd<Rigidbody>(go);
            rb.mass = Mathf.Max(0.1f, worldScale.x * worldScale.y * worldScale.z * brickDensity);
            rb.linearDamping = 0f;
            rb.angularDamping = 0.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity;

            // Gravity runs inward along the normal of the face being played: straight down while it is on top.
            Vector3 fallLocal = -CubeFaces.Normal(sliderFace >= 0 ? sliderFace : StackFace);
            go.AddComponent<DebrisPiece>().Init(audioOut, cube.transform, fallLocal, Physics.gravity.magnitude * debrisGravityScale,
                pitch, soundedImpacts, breakFallDistance, OnDebrisWelded);
        }

        /// <summary>Keeps the pile bounded: removes the oldest pieces first.</summary>
        void TrimDebris()
        {
            if (debrisRoot == null) return;
            int excess = debrisRoot.childCount - maxLoosePieces;
            for (int i = 0; i < excess; i++) Destroy(debrisRoot.GetChild(i).gameObject);
        }

        // ---------------- Helpers ----------------

        static T GetOrAdd<T>(GameObject go) where T : Component
            => go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

        static AxisSpan BaseSpan(FaceStack fs, bool alongX)
            => alongX ? new AxisSpan(fs.topCenter.x, fs.topSize.x) : new AxisSpan(fs.topCenter.y, fs.topSize.y);

        float HeightPitch()
        {
            // v1: 0.8 at the base up to 1.5 at 100 blocks (ruling D4: unchanged).
            return Mathf.Lerp(0.8f, 1.5f, Mathf.Clamp01(Score / 100f));
        }

        /// <summary>Distance from the cube centre to the furthest stack top.</summary>
        float Radius()
        {
            float max = 0f;
            if (faces != null) foreach (var f in faces) max = Mathf.Max(max, f.topY);
            return coreSize * 0.5f + max;
        }

        /// <summary>Height of the stack in play, from the cube centre (drives the camera zoom).</summary>
        float StackRadius()
        {
            if (cube == null || faces == null) return coreSize * 0.5f;
            return coreSize * 0.5f + faces[StackFace].topY;
        }

        /// <summary>Camera aim: part way from the cube centre toward the top of the stack in play, whichever way it points.</summary>
        Vector3 FocusPoint()
        {
            if (cube == null || faces == null) return Vector3.zero;
            int f = StackFace;
            return cube.transform.position + cube.transform.rotation * CubeFaces.Normal(f) * (0.55f * (coreSize * 0.5f + faces[f].topY));
        }

        void OnDebrisWelded(DebrisPiece piece)
        {
            welded.Enqueue(piece);
            // Stuck pieces stay for the run; only past the cap do the oldest shrink away.
            while (welded.Count > maxWeldedPieces)
            {
                var old = welded.Dequeue();
                if (old != null) old.Retire();
            }
        }


        GameObject MakeBlock(string name, Transform parent, Vector3 scale, Vector3 localPos, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.transform.localPosition = localPos;
            BrickMesh.Fit(go, scale);
            go.GetComponent<Renderer>().sharedMaterial = Tinted(color);
            var col = go.GetComponent<Collider>();
            col.sharedMaterial = DebrisPiece.Concrete;
            col.enabled = false;
            return go;
        }

        Material Tinted(Color c)
        {
            var m = new Material(blockMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else m.color = c;
            // Each brick shows a different patch of the concrete, so neighbours never look stamped.
            if (m.HasProperty("_BaseMap")) m.SetTextureOffset("_BaseMap", new Vector2(Random.value, Random.value));
            return m;
        }

        static void SetBlockGlow(Transform block, float glow)
        {
            var mat = block.GetComponent<Renderer>().sharedMaterial;
            if (mat.HasProperty("_Glow")) mat.SetFloat("_Glow", glow);
        }

        static void SetBlockColour(Transform block, Color c)
        {
            var mat = block.GetComponent<Renderer>().sharedMaterial;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        }

        /// <summary>Brick colour at a layer: the level's gradient, deep at the base to light at the top of the tower.
        /// Every block takes exactly this colour (perfects are no longer whitened, round 23).</summary>
        public static Color FaceColour(int face, int layer) => BlockPalette.Block(face, layer);

        static Color LockedColour(int face) => BlockPalette.Locked(face);

        /// <summary>Edge of the core cube: 15% larger than the original 3 (playtest round 11).</summary>
        public const float CoreSize = 3.45f;

        /// <summary>Inner glow of the core (the bricks use the material's softer default).</summary>
        public const float CoreGlow = 0.6f;
        /// <summary>The core is clearer than the bricks, so stacks behind it show through softly.</summary>
        public const float CoreOpacity = 0.4f;

        /// <summary>The core's gel colour: the environment's core tone, lifted toward white so it glows rather than looms.</summary>
        public static Color CoreGlowColour(Color tone) => Color.Lerp(tone, Color.white, 0.5f);

        /// <summary>The sky drifts from its fresh palette toward its grown one as the tallest stack rises.</summary>
        void UpdateBackground() => environment?.SetGrowth(Radius() / 40f);

        void SaveStructure()
        {
            if (structure == null) return;
            try
            {
                File.WriteAllText(Path.Combine(Application.persistentDataPath, "monolith_last_run.json"), structure.ToJson(true));
            }
            catch (IOException e)
            {
                Debug.LogWarning($"Could not save monolith structure: {e.Message}");
            }
        }

        void OnApplicationQuit() => SaveStructure();
    }
}
