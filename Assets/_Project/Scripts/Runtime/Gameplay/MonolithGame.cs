using System.Collections;
using System.Collections.Generic;
using System.IO;
using SoothingStack.Audio;
using SoothingStack.Controls;
using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    public enum RunMode
    {
        /// <summary>No fail: a missed block falls away and the run continues.</summary>
        Zen,
        /// <summary>A full miss ends the run (Continue hook comes later).</summary>
        Challenge
    }

    /// <summary>
    /// Greybox prototype for Milestone 1: a single-face monolith core. Blocks slide across the active face
    /// and drop on tap under plain gravity, landing solid like brick or concrete (no wobble).
    /// Overhangs are cut off and fall as whole physics bricks. Swipe rotates the core.
    /// All stacking happens in core-local space, so rotating the core never changes the maths.
    /// </summary>
    public class MonolithGame : MonoBehaviour
    {
        [SerializeField] Material blockMaterial;

        [Header("Shape")]
        [SerializeField] float layerHeight = 0.5f;
        [SerializeField] float startSize = 3f;
        [SerializeField] float coreDepth = 8f;
        [SerializeField] float slideHalfRange = 4.6f;
        [SerializeField] float hoverHeight = 0.35f;

        [Header("Feel")]
        [SerializeField] float blockSpeed = 3.4f;
        [SerializeField] float perfectWindowStart = 0.14f;
        [SerializeField] float perfectWindowMin = 0.08f;
        [SerializeField] int blocksToMinWindow = 60;
        [SerializeField] int comboEvery = 3;
        [SerializeField] int milestoneEvery = 15;
        [SerializeField] int superMilestoneEvery = 60;
        [Tooltip("Multiplier on Physics.gravity for the scripted drop of a placed block.")]
        [SerializeField] float dropGravityScale = 2.5f;
        [Tooltip("Density used for falling bricks (concrete is about 2.4).")]
        [SerializeField] float brickDensity = 2.4f;
        [SerializeField] int maxLoosePieces = 60;
        [SerializeField] float coreTurnSmoothing = 0.12f;

        [Header("Mode")]
        [SerializeField] RunMode mode = RunMode.Zen;

        MonolithAudio audioOut;
        SwipeTapInput input;
        CameraRig rig;

        Transform core;
        Transform floor;
        readonly List<GameObject> loose = new List<GameObject>();

        MonolithStructure structure;
        Vector2 topCenter;
        Vector2 topSize;
        float topY;

        SlidingBlock current;
        bool acceptingInput;
        float targetYaw;
        float yawVelocity;

        public RunMode Mode => mode;
        public int Score => structure != null ? structure.Count : 0;
        public int Best { get; private set; }
        public int PerfectStreak { get; private set; }
        public bool IsGameOver { get; private set; }
        public string LastEvent { get; private set; } = "";
        public float PerfectWindow => StackSlicer.PerfectWindowFor(Score, perfectWindowStart, perfectWindowMin, blocksToMinWindow);

        void Awake()
        {
            audioOut = GetOrAdd<MonolithAudio>(gameObject);
            input = GetOrAdd<SwipeTapInput>(gameObject);
            GetOrAdd<GreyboxHud>(gameObject);

            var cam = Camera.main;
            if (cam != null) rig = GetOrAdd<CameraRig>(cam.gameObject);

            if (blockMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                blockMaterial = new Material(shader != null ? shader : Shader.Find("Standard"));
            }
        }

        void OnEnable()
        {
            input.Tapped += OnTap;
            input.Swiped += OnSwipe;
        }

        void OnDisable()
        {
            input.Tapped -= OnTap;
            input.Swiped -= OnSwipe;
        }

        void Start() => NewRun();

        public void SetMode(RunMode newMode)
        {
            mode = newMode;
            NewRun();
        }

        public void NewRun()
        {
            StopAllCoroutines();
            foreach (var go in loose) if (go != null) Destroy(go);
            loose.Clear();
            if (core != null) Destroy(core.gameObject);
            if (floor != null) Destroy(floor.gameObject);

            core = new GameObject("MonolithCore").transform;
            core.SetParent(transform, false);
            targetYaw = 0f;
            yawVelocity = 0f;

            // The core itself: a stone pillar whose top is the single active face (stage 1).
            var pillar = MakeBlock("CoreFace", core, new Vector3(startSize, coreDepth, startSize),
                new Vector3(0f, -coreDepth * 0.5f, 0f), new Color(0.32f, 0.33f, 0.38f));
            pillar.GetComponent<Collider>().enabled = true;

            // Ground for falling bricks to land on (and sound against).
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorGo.name = "Ground";
            floor = floorGo.transform;
            floor.SetParent(transform, false);
            floor.localPosition = new Vector3(0f, -coreDepth, 0f);
            floor.localScale = new Vector3(8f, 1f, 8f);
            floorGo.GetComponent<Renderer>().material = Tinted(new Color(0.2f, 0.21f, 0.25f));
            floorGo.GetComponent<Collider>().sharedMaterial = DebrisPiece.Concrete;

            structure = new MonolithStructure { layerHeight = layerHeight, faceCount = 1 };
            topCenter = Vector2.zero;
            topSize = new Vector2(startSize, startSize);
            topY = 0f;
            PerfectStreak = 0;
            IsGameOver = false;
            LastEvent = mode == RunMode.Zen ? "Zen: missed blocks fall away" : "Challenge: a miss ends the run";

            rig?.SnapTo(0f);
            SpawnNext();
        }

        void Update()
        {
            if (core != null)
            {
                float yaw = Mathf.SmoothDampAngle(core.localEulerAngles.y, targetYaw, ref yawVelocity, coreTurnSmoothing);
                core.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }

            bool overlapping = false;
            if (current != null && acceptingInput)
            {
                AxisSpan baseSpan = BaseSpan(current.AlongX);
                // Both blocks share the same size on this axis, so they touch while |offset| < size.
                overlapping = Mathf.Abs(current.AxisPosition - baseSpan.Center) < baseSpan.Size;
            }
            audioOut.SetRub(overlapping);

            UpdateBackground();
        }

        // ---------------- Input ----------------

        void OnSwipe(int direction)
        {
            if (IsGameOver) return;
            targetYaw -= 90f * direction;
        }

        void OnTap()
        {
            if (IsGameOver)
            {
                NewRun();
                return;
            }
            if (!acceptingInput || current == null) return;

            acceptingInput = false;
            current.enabled = false;
            bool alongX = current.AlongX;

            AxisSpan baseSpan = BaseSpan(alongX);
            var moving = new AxisSpan(current.AxisPosition, alongX ? topSize.x : topSize.y);
            DropResult result = StackSlicer.Resolve(baseSpan, moving, PerfectWindow);

            if (result.Kind == DropKind.Miss) HandleMiss();
            else Place(result, alongX);
        }

        // ---------------- Outcomes ----------------

        void Place(DropResult result, bool alongX)
        {
            bool perfect = result.Kind == DropKind.Perfect;
            PerfectStreak = perfect ? PerfectStreak + 1 : 0;
            float pitch = HeightPitch();

            Vector2 newCenter = alongX ? new Vector2(result.Placed.Center, topCenter.y) : new Vector2(topCenter.x, result.Placed.Center);
            Vector2 newSize = alongX ? new Vector2(result.Placed.Size, topSize.y) : new Vector2(topSize.x, result.Placed.Size);

            Transform block = current.transform;
            float hoverY = block.localPosition.y;

            if (result.Kind == DropKind.Chop && result.HasOverhang)
                SpawnOverhang(result, alongX, hoverY, block.GetComponent<Renderer>().sharedMaterial, pitch);

            block.localScale = new Vector3(newSize.x, layerHeight, newSize.y);
            block.localPosition = new Vector3(newCenter.x, hoverY, newCenter.y);
            Vector3 finalPos = new Vector3(newCenter.x, topY + layerHeight * 0.5f, newCenter.y);

            structure.layers.Add(new MonolithLayer
            {
                faceIndex = 0,
                center = newCenter,
                size = newSize,
                height = topY,
                perfect = perfect
            });
            topCenter = newCenter;
            topSize = newSize;
            topY += layerHeight;
            if (Score > Best) Best = Score;

            CuePlan plan = CuePlanner.ForDrop(result.Kind, PerfectStreak, comboEvery);
            LastEvent = perfect
                ? (PerfectStreak > 1 ? $"Perfect x{PerfectStreak}" : "Perfect")
                : $"Chopped {Mathf.Abs(result.Offset):0.00}";

            // The break sounds at the moment of the cut, like v1. Chimes wait for the landing.
            foreach (var cue in plan.Material) audioOut.PlayMaterial(cue, pitch);
            plan.Material.Clear();

            if (perfect) Brighten(block);

            current = null;
            bool reachedMilestone = milestoneEvery > 0 && Score % milestoneEvery == 0;
            int scoreAtPlace = Score;

            StartCoroutine(DropUnderGravity(block, finalPos, () =>
            {
                block.GetComponent<Collider>().enabled = true;
                audioOut.Play(plan, pitch, PerfectStreak);
                rig?.Follow(topY);
                if (reachedMilestone) StartCoroutine(Milestone(scoreAtPlace));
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

        void HandleMiss()
        {
            float pitch = HeightPitch();
            PerfectStreak = 0;
            GameObject missed = current.gameObject;
            current = null;

            // The whole block falls under gravity. Its impacts make the stone sounds; no chime, no crumble.
            MakeDebris(missed, pitch, 2, Vector3.zero);

            if (mode == RunMode.Zen)
            {
                LastEvent = "Missed: it falls away";
                StartCoroutine(SpawnAfter(0.5f));
            }
            else
            {
                LastEvent = "Missed: run over (tap to restart)";
                IsGameOver = true;
                SaveStructure();
            }
        }

        IEnumerator SpawnAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            SpawnNext();
        }

        IEnumerator Milestone(int blockCount)
        {
            // A separate success event, after the landing.
            yield return new WaitForSeconds(0.5f);
            audioOut.Play(CuePlanner.ForMilestone(blockCount, superMilestoneEvery), 1f, PerfectStreak);
            LastEvent = $"Milestone: {blockCount} blocks";
            rig?.PlayMilestoneOrbit();
        }

        // ---------------- Spawning ----------------

        void SpawnNext()
        {
            if (IsGameOver) return;
            bool alongX = Score % 2 == 0;
            var go = MakeBlock("Block", core, new Vector3(topSize.x, layerHeight, topSize.y), Vector3.zero, ColorForLayer(Score));
            current = go.AddComponent<SlidingBlock>();
            float slideCenter = alongX ? topCenter.x : topCenter.y;
            float otherCenter = alongX ? topCenter.y : topCenter.x;
            current.Begin(alongX, slideCenter, otherCenter, slideHalfRange,
                topY + layerHeight * 0.5f + hoverHeight, blockSpeed, startFromMin: (Score / 2) % 2 == 0);
            acceptingInput = true;
        }

        void SpawnOverhang(DropResult result, bool alongX, float hoverY, Material mat, float pitch)
        {
            Vector3 localPos = alongX
                ? new Vector3(result.Overhang.Center, hoverY, topCenter.y)
                : new Vector3(topCenter.x, hoverY, result.Overhang.Center);
            Vector3 scale = alongX
                ? new Vector3(result.Overhang.Size, layerHeight, topSize.y)
                : new Vector3(topSize.x, layerHeight, result.Overhang.Size);

            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Overhang";
            piece.transform.SetParent(core, false);
            piece.transform.localPosition = localPos;
            piece.transform.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = mat;

            MakeDebris(piece, pitch, 2, Vector3.zero);
        }

        void MakeDebris(GameObject go, float pitch, int soundedImpacts, Vector3 velocity)
        {
            go.transform.SetParent(null, true);
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = true;
                col.sharedMaterial = DebrisPiece.Concrete;
            }
            var sliding = go.GetComponent<SlidingBlock>();
            if (sliding != null) Destroy(sliding);

            var rb = GetOrAdd<Rigidbody>(go);
            Vector3 s = go.transform.lossyScale;
            rb.mass = Mathf.Max(0.1f, s.x * s.y * s.z * brickDensity);
            rb.linearDamping = 0f;
            rb.angularDamping = 0.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity;

            go.AddComponent<DebrisPiece>().Init(audioOut, pitch, soundedImpacts);
            loose.Add(go);

            // Keep the pile bounded: remove the oldest resting pieces (they are off camera by then).
            while (loose.Count > maxLoosePieces)
            {
                if (loose[0] != null) Destroy(loose[0]);
                loose.RemoveAt(0);
            }
        }

        // ---------------- Helpers ----------------

        static T GetOrAdd<T>(GameObject go) where T : Component
            => go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

        AxisSpan BaseSpan(bool alongX) => alongX ? new AxisSpan(topCenter.x, topSize.x) : new AxisSpan(topCenter.y, topSize.y);

        float HeightPitch()
        {
            // v1: 0.8 at the base up to 1.5 at 100 blocks.
            float t = Mathf.Clamp01(Score / 100f);
            return Mathf.Lerp(0.8f, 1.5f, t);
        }

        GameObject MakeBlock(string name, Transform parent, Vector3 scale, Vector3 localPos, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.transform.localPosition = localPos;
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
            return m;
        }

        static Color ColorForLayer(int index)
        {
            float hue = Mathf.Repeat(0.58f + index * 0.013f, 1f);
            return Color.HSVToRGB(hue, 0.32f, 0.88f);
        }

        static void Brighten(Transform block)
        {
            var mat = block.GetComponent<Renderer>().sharedMaterial;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.Lerp(mat.GetColor("_BaseColor"), Color.white, 0.25f));
        }

        void UpdateBackground()
        {
            if (rig == null) return;
            float t = Mathf.Clamp01(topY / 40f);
            Color low = new Color(0.10f, 0.11f, 0.16f);
            Color high = new Color(0.24f, 0.20f, 0.33f);
            rig.Cam.backgroundColor = Color.Lerp(rig.Cam.backgroundColor, Color.Lerp(low, high, t), Time.deltaTime * 2f);
        }

        void SaveStructure()
        {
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
