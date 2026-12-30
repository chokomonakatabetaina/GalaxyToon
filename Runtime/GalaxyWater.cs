using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace GalaxyToon
{
    /// <summary>
    /// 人が入れる水面。置いた高さが水面になる。Humanoid のキャラが動くと波紋・泡・しぶきが出て、浸かった所は出た後も濡れたままになる(GalaxyShader/Toon の材質)。
    /// カメラが水に入ると水中の見え方に変わる。URP の Depth Texture と Opaque Texture をオンにして使う。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("GalaxyToon/Galaxy Water")]
    public sealed class GalaxyWater : MonoBehaviour
    {
        [Header("大きさ")]
        [Tooltip("水面の広さ(m)。")]
        public Vector2 size = new Vector2(20f, 20f);
        [Tooltip("波紋を計算する広さ(m)。この中だけ、キャラの動きで波が立つ。")]
        [Min(1f)] public float rippleArea = 10f;
        [Tooltip("波紋の中心。空なら水面の中心。")]
        public Transform rippleCenter;

        [Header("水の色")]
        public Color waterColor = new Color(0.22f, 0.62f, 0.62f);
        [Tooltip("濁り(1m あたり)。上げると底が見えなくなる。")]
        [Range(0f, 4f)] public float murk = 0.16f;
        [Tooltip("1m で吸われる光。赤から先に消えると青緑になる。")]
        public Color absorption = new Color(0.55f, 0.12f, 0.1f);
        [Tooltip("水面の材質(GalaxyShader/Water)。空なら既定の値で作る。")]
        public Material surfaceMaterial;

        [Header("波")]
        [Range(0f, 0.2f)] public float waveHeight = 0.012f;
        [Range(0.2f, 6f)] public float waveScale = 1.4f;
        [Range(0f, 3f)] public float waveSpeed = 1f;
        [Tooltip("キャラの動きで立つ波の強さ。")]
        [Range(0f, 3f)] public float rippleStrength = 1f;
        [Tooltip("キャラが進む向きと速さ(m/秒、XZ)。その場で歩くモーションでも、水が後ろへ流れて波が立つ。")]
        public Vector2 flow;
        [Range(0f, 1f)] public float rain;

        [Header("光")]
        [Range(0f, 3f)] public float caustics = 1f;
        [Range(0.3f, 8f)] public float causticsScale = 2.2f;
        [Range(0f, 3f)] public float causticsSpeed = 0.9f;
        [Range(0f, 3f)] public float lightShafts = 1f;

        [Header("泡・しぶき・濡れ")]
        [Range(0f, 3f)] public float splash = 1f;
        [Range(0f, 1f)] public float foamKeep = 0.65f;
        [Tooltip("浸かった所を濡らす強さ。部位ごとに濡れて、出たあとは乾いていく。")]
        [Range(0f, 1f)] public float wetStrength = 1f;
        [Tooltip("水に入らなくても全身を濡らす量(雨のあと・湯上がり)。")]
        [Range(0f, 1f)] public float baseWet;
        [Tooltip("水面より上まで濡れる高さ(m)。")]
        [Range(0f, 0.5f)] public float wetMargin = 0.07f;
        [Tooltip("水から出たあと、すっかり乾くまでの時間(秒)。0 = 乾かない。しずく、つや、布の濃さの順に消える。")]
        [Min(0f)] public float drySeconds = 40f;
        [Tooltip("濡れた体から落ちるしずくの大きさ(倍)。")]
        [Range(0.5f, 4f)] public float dripSize = 1f;
        [Tooltip("水から出たカメラのレンズを水が流れる。")]
        public bool lensWater = true;

        /// <summary>滝・湧き出し口など、泡を出し続ける所(ワールドの XZ と半径 m、w=強さ)。</summary>
        public readonly List<Vector4> foamSources = new List<Vector4>();

        /// <summary>この場面の水(無ければ null)。</summary>
        public static GalaxyWater Active { get; private set; }

        public float SurfaceHeight => transform.position.y;

        private const int SimSize = 512;
        private const int MaxPoints = 48;
        private const float SimStep = 1f / 60f;
        private const string ParticleShader = "GalaxyShader/WaterParticle";

        private static readonly int PlaneId = Shader.PropertyToID("_GalaxyWaterPlane");
        private static readonly int AreaId = Shader.PropertyToID("_GalaxyWaterArea");
        private static readonly int SimAreaId = Shader.PropertyToID("_GalaxyWaterSimArea");
        private static readonly int WaveId = Shader.PropertyToID("_GalaxyWaterWave");
        private static readonly int FlowId = Shader.PropertyToID("_GalaxyWaterFlow");
        private static readonly int CausticId = Shader.PropertyToID("_GalaxyWaterCaustic");
        private static readonly int ShallowId = Shader.PropertyToID("_GalaxyWaterShallow");
        private static readonly int AbsorbId = Shader.PropertyToID("_GalaxyWaterAbsorb");
        private static readonly int SimId = Shader.PropertyToID("_GalaxyWaterSim");
        private static readonly int WetLineId = Shader.PropertyToID("_GalaxyWetBody");
        private static readonly int WetFromId = Shader.PropertyToID("_GalaxyWetFrom");
        private static readonly int WetToId = Shader.PropertyToID("_GalaxyWetTo");
        private static readonly int WetAtId = Shader.PropertyToID("_GalaxyWetAt");
        private static readonly int WetPlaneId = Shader.PropertyToID("_GalaxyWetPlane");
        private static readonly int PointsId = Shader.PropertyToID("_SimPoints");
        private static readonly int PushesId = Shader.PropertyToID("_SimPushes");
        private static readonly int CountId = Shader.PropertyToID("_SimCount");
        private static readonly int StepId = Shader.PropertyToID("_SimStep");
        private static readonly int ShiftId = Shader.PropertyToID("_SimShift");

        private sealed class Segment
        {
            public Transform From, To;
            public float Radius;
            public Vector3 Last;
            public bool Touching;
            public Vector4 Wet; // 付け根から先まで 4 か所
            public Vector4 Run; // 上から伝ってくる水(かけられたとき)
            public bool Head;
        }

        private sealed class Body
        {
            public Animator Animator;
            public readonly List<Segment> Segments = new List<Segment>();
            public readonly List<Renderer> Renderers = new List<Renderer>();
            public float NextScan;
            public Vector4 Written;
        }

        private static readonly (HumanBodyBones from, HumanBodyBones to, float radius)[] BodyParts =
        {
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.085f), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.085f),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.06f), (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.06f),
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 0.05f), (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 0.05f),
            (HumanBodyBones.Hips, HumanBodyBones.Spine, 0.15f), (HumanBodyBones.Spine, HumanBodyBones.Chest, 0.14f), (HumanBodyBones.Chest, HumanBodyBones.Neck, 0.14f),
            (HumanBodyBones.Neck, HumanBodyBones.Head, 0.07f),
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0.05f), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 0.05f),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.045f), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.045f),
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleDistal, 0.035f), (HumanBodyBones.RightHand, HumanBodyBones.RightMiddleDistal, 0.035f),
        };

        private readonly List<Body> bodies = new List<Body>();
        // shortcut: 濡れるのは同時に 4 人まで(部位 16 × 4)。増やすときは GalaxyToonWet.hlsl の配列も広げる
        private const int MaxWetParts = 64;
        private readonly Vector4[] wetFrom = new Vector4[MaxWetParts];
        private readonly Vector4[] wetTo = new Vector4[MaxWetParts];
        private readonly Vector4[] wetAt = new Vector4[MaxWetParts];
        private int wetCount;
        private readonly Vector4[] points = new Vector4[MaxPoints];
        private readonly Vector4[] pushes = new Vector4[MaxPoints];
        private readonly List<(float time, Vector3 at, float size)> landings = new List<(float, Vector3, float)>();
        private int pointCount;
        private RenderTexture simA, simB;
        private Material simMaterial, ownSurface, underwaterMaterial, dropMaterial, bubbleMaterial, thrownMaterial;
        private Mesh mesh;
        private Vector2 meshSize;
        private GameObject surface;
        private MeshFilter surfaceFilter;
        private MeshRenderer surfaceRenderer;
        private ParticleSystem drops, bubbles, thrown;
        private MaterialPropertyBlock block;
        private Vector2 flowed;
        private Vector2 simCenter; // 波紋のテクスチャが、いま写している中心
        private float simTime, clock, nextFind, lastRealtime, lens;
        private bool cameraWasUnder;
        private UnderwaterPass pass;
        private SurfaceInputPass inputPass;

        /// <summary>水面の材質(色や映り込みを変えるとき)。</summary>
        public Material Surface => surfaceMaterial != null ? surfaceMaterial : ownSurface;

        private void OnEnable()
        {
            Active = this;
            block ??= new MaterialPropertyBlock();
            lastRealtime = Time.realtimeSinceStartup;
            nextFind = 0f;
            Build();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            WriteGlobals();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            foreach (var body in bodies) WriteWet(body, Vector4.zero);
            bodies.Clear();
            landings.Clear();
            throws.Clear();
            arrivals.Clear();
            if (Active == this)
            {
                Active = null;
                Shader.SetGlobalVector(PlaneId, Vector4.zero);
                Shader.SetGlobalTexture(SimId, Texture2D.blackTexture);
            }
            KillObject(surface);
            KillObject(drops != null ? drops.gameObject : null);
            KillObject(bubbles != null ? bubbles.gameObject : null);
            KillObject(thrown != null ? thrown.gameObject : null);
            Kill(mesh);
            Kill(simMaterial);
            Kill(ownSurface);
            Kill(underwaterMaterial);
            Kill(dropMaterial);
            Kill(bubbleMaterial);
            Kill(thrownMaterial);
            if (simA != null) { simA.Release(); Kill(simA); }
            if (simB != null) { simB.Release(); Kill(simB); }
            simA = simB = null;
        }

        private static void Kill(Object o)
        {
            if (o != null) DestroyImmediate(o);
        }

        private static void KillObject(GameObject o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        private static HideFlags ObjectFlags => Application.isPlaying ? HideFlags.HideInHierarchy : HideFlags.HideAndDontSave;

        private static Material Make(string shader)
        {
            var s = GalaxyToonShaders.Find(shader);
            if (s == null)
            {
                Debug.LogWarning("[GalaxyToon] シェーダーが見つかりません: " + shader);
                return null;
            }
            return new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        }

        private void Build()
        {
            simMaterial = Make("Hidden/GalaxyToon/WaterSim");
            underwaterMaterial = Make("Hidden/GalaxyToon/Underwater");
            if (surfaceMaterial == null) ownSurface = Make("GalaxyShader/Water");
            simA = NewSim();
            simB = NewSim();
            simCenter = SimCenter();
            surface = new GameObject("Surface") { hideFlags = ObjectFlags, layer = gameObject.layer };
            surface.transform.SetParent(transform, false);
            surfaceFilter = surface.AddComponent<MeshFilter>();
            surfaceRenderer = surface.AddComponent<MeshRenderer>();
            surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RebuildMesh();
            drops = Particles("Drops", dropMaterial = Make(ParticleShader), 0f, 1f, 600);
            bubbles = Particles("Bubbles", bubbleMaterial = Make(ParticleShader), 1f, -0.02f, 400);
            thrown = Particles("Thrown", thrownMaterial = Make(ParticleShader), 5f, 1f, 900);
        }

        private RenderTexture NewSim()
        {
            var rt = new RenderTexture(SimSize, SimSize, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "GalaxyWaterSim",
            };
            rt.Create();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = previous;
            return rt;
        }

        private ParticleSystem Particles(string label, Material material, float kind, float gravity, int max)
        {
            if (material == null) return null;
            var go = new GameObject(label) { hideFlags = ObjectFlags, layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop();
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            material.SetFloat("_Kind", kind);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (kind < 0.5f || kind > 4.5f)
            {
                // 速いしずくは飛ぶ向きに伸びる
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.012f;
                renderer.lengthScale = 1f;
            }
            system.Play();
            return system;
        }

        private void RebuildMesh()
        {
            meshSize = size;
            Kill(mesh);
            // 真ん中ほど細かい格子(キャラのまわりの波を形にする)
            const int n = 220;
            var vertices = new Vector3[(n + 1) * (n + 1)];
            var triangles = new int[n * n * 6];
            float Warp(float t) { t = t * 2f - 1f; return Mathf.Sign(t) * (0.32f * Mathf.Abs(t) + 0.68f * Mathf.Abs(t * t * t)); }
            for (int y = 0, k = 0; y <= n; y++)
                for (int x = 0; x <= n; x++, k++)
                    vertices[k] = new Vector3(Warp(x / (float)n) * size.x * 0.5f, 0f, Warp(y / (float)n) * size.y * 0.5f);
            for (int y = 0, k = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int a = y * (n + 1) + x, b = a + n + 1;
                    triangles[k++] = a; triangles[k++] = b; triangles[k++] = a + 1;
                    triangles[k++] = a + 1; triangles[k++] = b; triangles[k++] = b + 1;
                }
            mesh = new Mesh { name = "GalaxyWater", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32, vertices = vertices, triangles = triangles };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size.x, 1f, size.y));
            surfaceFilter.sharedMesh = mesh;
        }

        private Vector2 SimCenter()
        {
            var p = rippleCenter != null ? rippleCenter.position : transform.position;
            float texel = rippleArea / SimSize;
            return new Vector2(Mathf.Round(p.x / texel) * texel, Mathf.Round(p.z / texel) * texel);
        }

        private void WriteGlobals()
        {
            var center = simCenter;
            var p = transform.position;
            Shader.SetGlobalVector(PlaneId, new Vector4(p.y, 1f, clock, 0f));
            Shader.SetGlobalVector(AreaId, new Vector4(p.x, p.z, size.x * 0.5f, size.y * 0.5f));
            Shader.SetGlobalVector(SimAreaId, new Vector4(center.x, center.y, 1f / rippleArea, rippleArea / SimSize));
            Shader.SetGlobalVector(WaveId, new Vector4(waveHeight, waveScale, waveSpeed, 1f));
            Shader.SetGlobalVector(FlowId, new Vector4(flowed.x, flowed.y, 0f, 0f));
            Shader.SetGlobalVector(CausticId, new Vector4(caustics, causticsScale, causticsSpeed, rain));
            var c = waterColor.linear;
            Shader.SetGlobalVector(ShallowId, new Vector4(c.r, c.g, c.b, murk));
            Shader.SetGlobalVector(AbsorbId, new Vector4(absorption.r, absorption.g, absorption.b, 0f));
            if (simA != null) Shader.SetGlobalTexture(SimId, simA);
        }

        private void LateUpdate()
        {
            if (simA == null || surface == null) return;
            float now = Time.realtimeSinceStartup;
            float dt = Application.isPlaying ? Time.deltaTime : Mathf.Min(now - lastRealtime, 0.1f);
            lastRealtime = now;
            clock += dt;
            flowed += flow * dt;
            if (meshSize != size) RebuildMesh();
            surfaceRenderer.sharedMaterial = Surface;
            FindBodies(now);
            if (dt > 0f)
            {
                wetCount = 0;
                Pour(dt);
                foreach (var body in bodies) Track(body, dt);
                Shader.SetGlobalVectorArray(WetFromId, wetFrom);
                Shader.SetGlobalVectorArray(WetToId, wetTo);
                Shader.SetGlobalVectorArray(WetAtId, wetAt);
                Shader.SetGlobalVector(WetPlaneId, new Vector4(SurfaceHeight, wetMargin, 0f, 0f));
                Land();
                int oneShots = pointCount; // 雨・泡の出どころは毎フレーム足すので持ち越さない(速いフレームほど増える)
                AddRainAndSources();
                // 計算が進まなかったフレーム(60fps より速い)は、たたく高さの点(Disturb・入水・しずく)だけ次へ持ち越す。進んだら全部使い終わり
                int kept = 0;
                if (!Simulate(dt))
                    for (int i = 0; i < oneShots; i++)
                        if (points[i].w != 0f) { points[kept] = points[i]; pushes[kept] = pushes[i]; kept++; }
                pointCount = kept;
            }
            WriteGlobals();
            lens = Mathf.Max(0f, lens - dt * 0.45f);
        }

        private void FindBodies(float now)
        {
            if (now < nextFind) return;
            nextFind = now + 1f;
            bodies.RemoveAll(b => b.Animator == null);
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (!animator.isHuman || animator.avatar == null || bodies.Exists(b => b.Animator == animator)) continue;
                var body = new Body { Animator = animator };
                foreach (var (from, to, radius) in BodyParts)
                {
                    var a = animator.GetBoneTransform(from);
                    var b = animator.GetBoneTransform(to);
                    if (a == null) continue;
                    if (b == null) b = a.childCount > 0 ? a.GetChild(0) : null;
                    if (b == null) continue;
                    body.Segments.Add(new Segment { From = a, To = b, Radius = radius, Last = b.position, Head = to == HumanBodyBones.Head });
                }
                bodies.Add(body);
            }
        }

        private bool Inside(Vector3 p)
        {
            var c = transform.position;
            return Mathf.Abs(p.x - c.x) < size.x * 0.5f && Mathf.Abs(p.z - c.z) < size.y * 0.5f;
        }

        private void Track(Body body, float dt)
        {
            if (body.Animator == null || !body.Animator.gameObject.activeInHierarchy) return; // Animator を止めただけ(ラグドール・ポーズ)なら、骨は動くので濡れを追い続ける
            float level = SurfaceHeight;
            float scale = body.Animator.transform.lossyScale.y;
            int start = wetCount;
            bool inWater = false, wet = false;
            foreach (var s in body.Segments)
            {
                if (s.From == null || s.To == null) continue;
                Vector3 a = s.From.position, b = s.To.position;
                bool below = Mathf.Min(a.y, b.y) < level && Inside(b);
                bool crosses = below && Mathf.Max(a.y, b.y) + s.Radius > level;
                var at = Mathf.Abs(a.y - b.y) < 1e-4f ? b : Vector3.Lerp(a, b, Mathf.Clamp01((level - a.y) / (b.y - a.y)));
                if (crosses)
                {
                    var velocity = s.Touching ? (at - s.Last) / dt : Vector3.zero;
                    if (velocity.magnitude > 6f) velocity = Vector3.zero;
                    var ground = new Vector3(velocity.x + flow.x, 0f, velocity.z + flow.y);
                    float speed = ground.magnitude;
                    float enter = s.Touching ? 0f : 1f;
                    AddPoint(at, s.Radius * scale * 2.1f, enter * -0.012f * rippleStrength, new Vector2(ground.x, ground.z) * 0.0018f * rippleStrength, Mathf.Clamp01(speed - 0.2f) * 0.24f * splash);
                    if (splash > 0f && (speed > 0.55f || enter > 0f)) Splash(at, ground, s.Radius * scale, speed + enter * 1.2f, dt);
                    Bubble(at, s.Radius * scale, speed, dt);
                }
                s.Touching = crosses;
                s.Last = at;
                inWater |= below;
                Soak(s, a, b, level, scale, dt);
                float most = Mathf.Max(Mathf.Max(s.Wet.x, s.Wet.y), Mathf.Max(s.Wet.z, s.Wet.w));
                wet |= most > 0.001f;
                // 濡れた先から、しずくが落ちる
                if (s.Wet.w > 0.35f && Mathf.Min(a.y, b.y) > level + 0.02f)
                    Drip(b + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * (s.Radius * scale), s.Wet.w * s.Wet.w * 1.6f, dt);
                if (wetCount >= MaxWetParts) continue;
                wetFrom[wetCount] = new Vector4(a.x, a.y, a.z, s.Radius * scale);
                wetTo[wetCount] = b;
                wetAt[wetCount] = s.Wet;
                wetCount++;
            }

            if (!wet) wetCount = start; // 乾いている人は、濡れの枠(4 人ぶん)を使わない
            WriteWet(body, wet && wetStrength > 0.001f && wetCount > start ? new Vector4(start, wetCount - start, wetStrength, inWater ? 1f : 0f) : Vector4.zero);
        }

        /// <summary>部位の濡れ: 水に入った所はすぐ濡れ、出た所は上から先に乾く。雨と baseWet は全身を濡らす。</summary>
        private void Soak(Segment s, Vector3 a, Vector3 b, float level, float scale, float dt)
        {
            float rainy = rain > 0f ? 0.45f + rain * 0.55f : 0f;
            for (int i = 0; i < 4; i++)
            {
                var p = Vector3.Lerp(a, b, i / 3f);
                float w = s.Wet[i];
                if (Inside(p) && p.y < level + wetMargin * scale) w = Mathf.MoveTowards(w, 1f, dt * 8f);
                else
                {
                    bool upper = p.y > (a.y + b.y) * 0.5f;
                    if (drySeconds > 0f) w = Mathf.Max(0f, w - dt / drySeconds * (upper ? 1.15f : 0.9f));
                    if (w < rainy) w = Mathf.MoveTowards(w, rainy, dt * 0.2f * rain);
                }
                float run = s.Run[i];
                if (w < run) w = Mathf.MoveTowards(w, run, dt * 1.4f);
                s.Run[i] = Mathf.Max(0f, run - dt * 0.4f);
                s.Wet[i] = Mathf.Max(w, baseWet);
            }
        }

        /// <summary>すぐに乾かす。</summary>
        public void Dry()
        {
            foreach (var body in bodies)
                foreach (var s in body.Segments) s.Wet = s.Run = Vector4.zero;
        }

        private void WriteWet(Body body, Vector4 value)
        {
            if (body.Animator == null) return;
            bool rescan = Time.realtimeSinceStartup >= body.NextScan;
            if (rescan)
            {
                body.NextScan = Time.realtimeSinceStartup + 1f;
                body.Renderers.Clear();
                body.Animator.GetComponentsInChildren(true, body.Renderers);
            }
            if (!rescan && value == body.Written) return;
            if (value == Vector4.zero && body.Written == Vector4.zero) return;
            foreach (var r in body.Renderers)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(block);
                block.SetVector(WetLineId, value);
                r.SetPropertyBlock(block);
            }
            body.Written = value;
        }

        /// <summary>水面をたたく(物が落ちた・石を投げたなど)。height は水面を動かす高さ(m、マイナスで沈む)。</summary>
        public void Disturb(Vector3 position, float radius, float height, float foam = 0f) => AddPoint(position, radius, height, Vector2.zero, foam);

        private void AddPoint(Vector3 at, float radius, float height, Vector2 push, float foam)
        {
            if (pointCount >= MaxPoints) return;
            var center = SimCenter();
            var uv = new Vector2((at.x - center.x) / rippleArea + 0.5f, (at.z - center.y) / rippleArea + 0.5f);
            if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return;
            points[pointCount] = new Vector4(uv.x, uv.y, Mathf.Max(radius, rippleArea / SimSize * 1.5f) / rippleArea, height);
            pushes[pointCount] = new Vector4(push.x, push.y, foam, 0f);
            pointCount++;
        }

        private float dropDebt, bubbleDebt, dripDebt;

        private sealed class Thrown { public Vector3 From, Velocity; public int Count, Left; }
        private struct Arrival { public float Time; public Vector3 At, Velocity; public Animator Body; public bool OnWater; }
        private readonly List<Thrown> throws = new List<Thrown>();
        private readonly List<Arrival> arrivals = new List<Arrival>();
        private const float ThrowSeconds = 0.2f;

        /// <summary>かけた水がキャラに当たった(キャラ・当たった所・水の速さ)。1 フレームに 1 回まで。</summary>
        public event System.Action<Animator, Vector3, Vector3> HitBody;

        /// <summary>水をかける。from から to へ投げた水が、当たったキャラの部位を濡らし、下へ伝う。水面に落ちた分は波紋になる。amount は量(1 = 手おけ 1 杯)。</summary>
        public void Throw(Vector3 from, Vector3 to, float amount = 1f)
        {
            int count = Mathf.RoundToInt(Mathf.Clamp(amount, 0f, 4f) * 170f);
            if (count == 0 || throws.Count > 12) return;
            float time = Mathf.Clamp(Vector3.Distance(from, to) / 5f, 0.12f, 0.7f);
            throws.Add(new Thrown { From = from, Velocity = (to - from) / time - Physics.gravity * (time * 0.5f), Count = count, Left = count });
        }

        /// <summary>投げた水を出し、着いた粒で濡らす。</summary>
        private void Pour(float dt)
        {
            for (int k = throws.Count - 1; k >= 0; k--)
            {
                var t = throws[k];
                int n = Mathf.Min(t.Left, Mathf.CeilToInt(t.Count * dt / ThrowSeconds));
                t.Left -= n;
                if (t.Left <= 0) throws.RemoveAt(k);
                float speed = t.Velocity.magnitude;
                for (int i = 0; i < n; i++)
                {
                    // 大きいかたまりは少なく真ん中に、小さい粒は多く外へ散る
                    float small = Random.value;
                    var velocity = t.Velocity * Random.Range(0.88f, 1.08f) + Random.insideUnitSphere * (speed * Mathf.Lerp(0.05f, 0.15f, small));
                    var from = t.From + Random.insideUnitSphere * 0.06f;
                    var arrival = Fly(from, velocity);
                    if (thrown != null)
                    {
                        var p = new ParticleSystem.EmitParams { position = from, velocity = velocity, startSize = Mathf.Lerp(0.09f, 0.012f, Mathf.Sqrt(small)), startLifetime = Mathf.Max(arrival.Time, 0.03f), startColor = new Color(Random.value, 1f, 1f, 1f) };
                        thrown.Emit(p, 1);
                    }
                    arrival.Time += clock;
                    if (arrivals.Count < 1500) arrivals.Add(arrival);
                }
            }

            bool told = false;
            for (int k = arrivals.Count - 1; k >= 0; k--)
            {
                var a = arrivals[k];
                if (a.Time > clock) continue;
                arrivals[k] = arrivals[arrivals.Count - 1];
                arrivals.RemoveAt(arrivals.Count - 1);
                if (a.OnWater)
                {
                    if (Random.value < 0.3f) AddPoint(a.At, 0.05f, -0.005f, Vector2.zero, 0.25f * splash);
                    continue;
                }
                if (a.Body != null)
                {
                    Douse(a.At);
                    if (!told) HitBody?.Invoke(a.Body, a.At, a.Velocity);
                    told = true;
                }
                if (drops == null) continue;
                var back = new Vector3(a.Velocity.x, 0f, a.Velocity.z) * -0.12f;
                Emit(drops, a.At + back * 0.05f, back + Random.insideUnitSphere * 0.8f + Vector3.up * Random.Range(0.1f, 0.9f), Random.Range(0.002f, 0.006f), Random.Range(0.25f, 0.5f), 0.55f);
            }
        }

        /// <summary>投げた粒が、キャラ・水面・床のどれにいつ当たるか。</summary>
        private Arrival Fly(Vector3 at, Vector3 velocity)
        {
            const float step = 0.02f;
            var a = new Arrival { At = at, Velocity = velocity };
            for (; a.Time < 1.6f; a.Time += step)
            {
                foreach (var body in bodies)
                {
                    if (body.Animator == null || !body.Animator.gameObject.activeInHierarchy) continue;
                    float scale = body.Animator.transform.lossyScale.y;
                    foreach (var s in body.Segments)
                    {
                        if (s.From == null || s.To == null) continue;
                        Vector3 from = s.From.position, along = End(s, scale) - from;
                        float k = Mathf.Clamp01(Vector3.Dot(a.At - from, along) / Mathf.Max(along.sqrMagnitude, 1e-6f));
                        float reach = (s.Head && k > 0.4f ? 0.1f : s.Radius * 1.15f + 0.01f) * scale; // 服と髪の厚み
                        if ((a.At - from - along * k).sqrMagnitude > reach * reach) continue;
                        a.Body = body.Animator;
                        return a;
                    }
                    // 足が水面より上なら、足もとの高さが床
                    float floor = body.Animator.transform.position.y;
                    if (floor > SurfaceHeight && a.At.y < floor && (a.At - body.Animator.transform.position).sqrMagnitude < 4f) return a;
                }
                if (a.At.y < SurfaceHeight && Inside(a.At)) { a.OnWater = true; return a; }
                a.At += a.Velocity * step + Physics.gravity * (0.5f * step * step);
                a.Velocity += Physics.gravity * step;
            }
            return a;
        }

        /// <summary>部位の先。頭は首の付け根の骨までしか無いので、頭の真ん中まで伸ばす。</summary>
        private static Vector3 End(Segment s, float scale) => s.Head ? s.To.position + (s.To.position - s.From.position).normalized * (0.1f * scale) : s.To.position;

        /// <summary>当たった所を濡らし、その下の部位へ水を伝わせる。</summary>
        private void Douse(Vector3 at)
        {
            foreach (var body in bodies)
            {
                if (body.Animator == null) continue;
                float scale = body.Animator.transform.lossyScale.y;
                foreach (var s in body.Segments)
                {
                    if (s.From == null || s.To == null) continue;
                    Vector3 from = s.From.position, to = End(s, scale);
                    for (int i = 0; i < 4; i++)
                    {
                        var d = at - Vector3.Lerp(from, to, i / 3f);
                        float near = (s.Radius + 0.1f) * scale;
                        if (d.sqrMagnitude < near * near) s.Wet[i] = Mathf.Min(1f, s.Wet[i] + 0.14f);
                        else if (d.y > 0f && d.x * d.x + d.z * d.z < 0.045f * scale * scale) s.Run[i] = Mathf.Max(s.Run[i], Mathf.Min(1f, s.Run[i] + 0.06f) * Mathf.Clamp01(1.15f - d.y / (1.3f * scale)));
                    }
                }
            }
        }

        private void Splash(Vector3 at, Vector3 motion, float radius, float speed, float dt)
        {
            if (drops == null) return;
            dropDebt += Mathf.Min(speed, 3f) * splash * 70f * dt;
            while (dropDebt >= 1f)
            {
                dropDebt -= 1f;
                var side = Random.insideUnitCircle.normalized;
                var out3 = new Vector3(side.x, 0f, side.y);
                float up = Random.Range(0.5f, 1f) * Mathf.Min(0.7f + speed * 0.75f, 2.6f);
                var velocity = out3 * Random.Range(0.15f, 0.7f) + motion * Random.Range(0.1f, 0.55f) + Vector3.up * up;
                Emit(drops, at + out3 * radius, velocity, Random.Range(0.003f, 0.009f), 2f * up / 9.81f, 1f);
            }
        }

        private void Drip(Vector3 at, float rate, float dt)
        {
            if (drops == null) return;
            dripDebt += rate * dt;
            if (dripDebt < 1f) return;
            dripDebt = 0f;
            float fall = Mathf.Sqrt(Mathf.Max(at.y - SurfaceHeight, 0.01f) * 2f / 9.81f);
            Emit(drops, at, Vector3.zero, Random.Range(0.005f, 0.009f) * dripSize, fall, 1f);
            if (landings.Count < 32) landings.Add((clock + fall, at, 0.0035f * dripSize));
        }

        private void Bubble(Vector3 at, float radius, float speed, float dt)
        {
            if (bubbles == null) return;
            bubbleDebt += (0.6f + speed * 14f) * splash * dt;
            while (bubbleDebt >= 1f)
            {
                bubbleDebt -= 1f;
                var start = at + Random.insideUnitSphere * (radius + 0.12f) + Vector3.down * Random.Range(0.08f, 0.5f);
                Emit(bubbles, start, new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(0.04f, 0.16f), Random.Range(-0.05f, 0.05f)) - new Vector3(flow.x, 0f, flow.y) * 0.5f, Random.Range(0.003f, 0.012f), Mathf.Min((SurfaceHeight - start.y) / 0.14f, 3f), 0.8f);
            }
        }

        private static void Emit(ParticleSystem system, Vector3 at, Vector3 velocity, float particleSize, float life, float alpha)
        {
            var p = new ParticleSystem.EmitParams { position = at, velocity = velocity, startSize = particleSize, startLifetime = Mathf.Max(life, 0.05f), startColor = new Color(1f, 1f, 1f, alpha) };
            system.Emit(p, 1);
        }

        private void Land()
        {
            for (int i = landings.Count - 1; i >= 0; i--)
            {
                if (landings[i].time > clock) continue;
                AddPoint(landings[i].at, 0.03f, -landings[i].size, Vector2.zero, 0f);
                landings.RemoveAt(i);
            }
        }

        private void AddRainAndSources()
        {
            foreach (var s in foamSources)
            {
                Splash(new Vector3(s.x, SurfaceHeight, s.y), Vector3.zero, s.z * 0.8f, 1.6f * s.w, Time.deltaTime);
                for (int i = 0; i < 6; i++)
                {
                    var o = Random.insideUnitCircle * s.z;
                    AddPoint(new Vector3(s.x + o.x, 0f, s.y + o.y), 0.11f, Random.Range(-0.006f, 0.005f) * s.w, Vector2.zero, 0.3f * s.w);
                }
            }
            if (rain <= 0f) return;
            int n = Mathf.RoundToInt(rain * 5f);
            var c = SimCenter();
            for (int i = 0; i < n; i++)
                AddPoint(new Vector3(c.x + Random.Range(-0.5f, 0.5f) * rippleArea, 0f, c.y + Random.Range(-0.5f, 0.5f) * rippleArea), 0.03f, -0.004f, Vector2.zero, 0f);
        }

        /// <summary>波紋の計算を進める。1 歩でも進んだら true。</summary>
        private bool Simulate(float dt)
        {
            if (simMaterial == null) return true;
            simTime = Mathf.Min(simTime + dt, SimStep * 4f);
            int steps = 0;
            while (simTime >= SimStep && steps < 4)
            {
                simTime -= SimStep;
                simMaterial.SetVectorArray(PointsId, points);
                simMaterial.SetVectorArray(PushesId, pushes);
                simMaterial.SetInt(CountId, pointCount);
                simMaterial.SetVector(StepId, new Vector4(0.28f, 0.992f, Mathf.Lerp(0.96f, 0.998f, foamKeep), 0f));
                // 波紋の中心が動いたぶん、前の絵をずらして読む(ずらさないと、波紋と泡が中心について来る)
                var center = SimCenter();
                var moved = (center - simCenter) / rippleArea;
                simCenter = center;
                simMaterial.SetVector(ShiftId, new Vector4(flow.x * SimStep / rippleArea + moved.x, flow.y * SimStep / rippleArea + moved.y, 0f, 0f));
                Graphics.Blit(simA, simB, simMaterial, 0);
                (simA, simB) = (simB, simA);
                steps++;
                // たたく高さは 1 回だけ(計算の回数で深さが変わらないように)
                for (int i = 0; i < pointCount; i++) points[i].w = 0f;
            }
            return steps > 0;
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
            var data = camera.GetUniversalAdditionalCameraData();
            if (data == null || data.scriptableRenderer == null) return;
            data.scriptableRenderer.EnqueuePass(inputPass ??= new SurfaceInputPass());
            if (underwaterMaterial == null || data.renderType == CameraRenderType.Overlay) return; // 重ねるカメラ(UI・武器)で、水中の色をもう一度掛けない
            var p = camera.transform.position;
            bool near = Inside(p) && p.y < SurfaceHeight + 0.35f + camera.nearClipPlane;
            if (camera == Camera.main)
            {
                bool under = Inside(p) && p.y < SurfaceHeight;
                if (cameraWasUnder && !under && lensWater) lens = 1f;
                cameraWasUnder = under;
            }
            float wet = camera == Camera.main ? lens : 0f;
            if (!near && wet <= 0.001f) return;
            pass ??= new UnderwaterPass();
            pass.Setup(underwaterMaterial, new Vector4(wet, lightShafts, 1f, 0.004f + camera.nearClipPlane * 0.012f));
            data.scriptableRenderer.EnqueuePass(pass);
        }

        /// <summary>何も描かない。水面が底を読めるように、深度と画面の色を半透明の前に用意させる(新しく作った URP Renderer は、深度を半透明の後に写す設定になっている)。</summary>
        private sealed class SurfaceInputPass : ScriptableRenderPass
        {
            public SurfaceInputPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) { }
        }

        private sealed class UnderwaterPass : ScriptableRenderPass
        {
            private static readonly int ParamsId = Shader.PropertyToID("_UnderwaterParams");
            private Material material;

            public UnderwaterPass()
            {
                renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public void Setup(Material m, Vector4 values)
            {
                material = m;
                material.SetVector(ParamsId, values);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (material == null || resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var desc = renderGraph.GetTextureDesc(source);
                desc.name = "GalaxyToon_Underwater";
                desc.clearBuffer = false;
                desc.depthBufferBits = DepthBits.None;
                desc.msaaSamples = MSAASamples.None;
                var target = renderGraph.CreateTexture(desc);
                using (var builder = renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, target, material, 0), "GalaxyToon Underwater", true))
                {
                    builder.UseAllGlobalTextures(true);
                }
                GalaxyScreenFeatureBase.SetScreen(renderGraph, frameData, source, target);
            }
        }
    }
}
