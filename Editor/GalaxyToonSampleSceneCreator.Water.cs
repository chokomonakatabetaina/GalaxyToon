using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalaxyToon.Editor
{
    /// <summary>水のサンプルシーン: 雪の中の温泉でサルを動かし、カカシに水をかける。</summary>
    public static partial class GalaxyToonSampleSceneCreator
    {
        private const float PoolDepth = 0.85f;
        private const float ScarecrowAngle = 2.5f;

        [MenuItem("Tools/GalaxyToon/サンプルシーンを作る (水とサル)", false, 1)]
        public static void CreateWaterMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log($"[GalaxyToon] 水のサンプルシーンを作りました: {CreateWater()}\n再生して、WASD で移動、スペースでジャンプ、クリックで水をかけ、ホイールでズームします。");
        }

        /// <summary>水のシーンを作って保存し、パスを返す。</summary>
        public static string CreateWater()
        {
            string samples = Prepare(out Shader shader);
            var monkeyMesh = AssetDatabase.LoadAssetAtPath<Mesh>(root + "/Samples/Models/Monkey.obj");
            if (monkeyMesh == null) throw new System.InvalidOperationException("サルのモデルがありません: " + root + "/Samples/Models/Monkey.obj");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sky = new Color(0.8f, 0.88f, 0.95f);

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -62f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.58f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 34f;

            // 地面(底は石、岸は雪)と岩
            Material stone = NewMaterial(shader, "Water_Stone", 0);
            P(stone, "コンクリート");
            C(stone, "_BaseColor", new Color(0.46f, 0.46f, 0.48f));
            F(stone, "_LightCeiling", 1f);
            GalaxyToonGUI.Apply(stone);
            Material snow = NewMaterial(shader, "Water_Snow", 0);
            P(snow, "雪");
            GalaxyToonGUI.Apply(snow);
            var ground = Solid("Ground", GroundMesh(), null, stone, snow);
            ground.transform.position = Vector3.zero;
            var random = new System.Random(23);
            var rocks = new[] { RockMesh(random), RockMesh(random), RockMesh(random) };
            var parent = new GameObject("Rocks").transform;
            for (int i = 0; i < 44; i++)
            {
                float angle = i * Mathf.PI * 2f / 44f + Range(random, -0.05f, 0.05f);
                // 手前(歩いて出入りする所)・奥の滝・カカシの所は空ける
                if (Mathf.Sin(angle) < -0.86f || Mathf.Sin(angle) > 0.93f || Mathf.Abs(angle - ScarecrowAngle) < 0.22f) continue;
                bool back = i % 3 == 0;
                float size = back ? Range(random, 0.7f, 1.3f) : Range(random, 0.35f, 0.75f);
                var rock = Solid("Rock", rocks[i % rocks.Length], parent, stone);
                rock.transform.position = OnShore(angle, back ? Range(random, 1f, 1.8f) : Range(random, 0f, 0.4f), size * 0.15f);
                rock.transform.rotation = Quaternion.Euler(0f, Range(random, 0f, 360f), 0f);
                rock.transform.localScale = new Vector3(size * Range(random, 0.9f, 1.4f), size * Range(random, 0.6f, 0.95f), size);
            }
            var fall = Waterfall(rocks, RockMesh(random, 0.5f), parent, stone, random);

            var scarecrow = Scarecrow(shader, samples);
            scarecrow.transform.position = OnShore(ScarecrowAngle, -1f, 0f); // 浅瀬に立てて、落ちたしずくで水面に輪ができるように
            scarecrow.transform.rotation = Quaternion.Euler(0f, 160f, 0f); // カメラの方を向く

            // サル
            Material fur = NewMaterial(shader, "Water_Monkey", 0);
            P(fur, "服");
            C(fur, "_BaseColor", new Color(0.88f, 0.72f, 0.6f));
            F(fur, "_LightCeiling", 1f);
            F(fur, "_UseFx", 1f); // 濡れを使う
            F(fur, "_WetDarken", 0.15f);
            GalaxyToonGUI.Apply(fur);
            var monkey = new GameObject("Monkey (WASD)", typeof(MeshFilter), typeof(MeshRenderer));
            monkey.GetComponent<MeshFilter>().sharedMesh = monkeyMesh;
            monkey.GetComponent<MeshRenderer>().sharedMaterial = fur;
            monkey.transform.position = new Vector3(0f, 0.05f, -1f);
            monkey.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // はじめはカメラを向く
            monkey.transform.localScale = Vector3.one * 0.4f;
            var body = monkey.AddComponent<CharacterController>();
            body.radius = 0.95f;
            body.height = 1.9f;
            body.slopeLimit = 50f;
            var effects = monkey.AddComponent<GalaxyToonEffects>();
            effects.wetDryPerSecond = 0.04f;

            // 水
            Material surface = Save(new Material(Shader.Find("GalaxyShader/Water")), "Water_Surface");
            C(surface, "_SkyTop", new Color(0.6f, 0.7f, 0.82f));
            C(surface, "_SkyHorizon", new Color(0.88f, 0.91f, 0.95f));
            C(surface, "_AccentA", new Color(0.75f, 0.85f, 1f, 0.4f));
            C(surface, "_AccentB", new Color(0.5f, 0.48f, 0.8f, 0.3f));
            F(surface, "_ReflectionStrength", 0.85f);
            var water = new GameObject("Galaxy Water").AddComponent<GalaxyWater>();
            water.size = new Vector2(18f, 18f);
            water.rippleArea = 11f;
            water.rippleCenter = monkey.transform;
            water.waterColor = new Color(0.28f, 0.66f, 0.66f);
            water.surfaceMaterial = surface;
            water.drySeconds = 25f; // かけられた水が乾くまで
            water.dripSize = 2.5f; // 離れて見ても、しずくが落ちるのが分かるように
            fall.water = water;
            Material steam = Save(new Material(Shader.Find("GalaxyShader/WaterParticle")), "Water_Steam");
            F(steam, "_Kind", 3f);
            F(steam, "_SoftDepth", 0.7f);
            C(steam, "_Color", new Color(1f, 1f, 1f, 0.1f));
            // 水面に刺さると、そこで切れて見えるので、少し上に出す
            Mist("Steam", steam, new Vector3(0f, 1.3f, 0f), new Vector3(8f, 0.3f, 8f), 1.2f, 2.3f, 7f, 7f, 1f);
            Mist("Spray", steam, fall.transform.position + new Vector3(0f, 0.5f, -0.1f), new Vector3(1.2f, 0.3f, 0.3f), 0.5f, 0.9f, 1.6f, 16f, 2f);

            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
            cam.gameObject.AddComponent<AudioListener>();

            var swimmer = monkey.AddComponent<GalaxyToonSampleSwimmer>();
            swimmer.water = water;
            swimmer.effects = effects;
            swimmer.view = cam.transform;
            Physics.SyncTransforms();
            swimmer.SnapView();

            AssetDatabase.SaveAssets();
            string path = samples + "/GalaxyToon_WaterSample.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        private static GameObject Solid(string name, Mesh mesh, Transform parent, params Material[] materials)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { isStatic = true };
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>岸から outward だけ外の点(池は少しいびつな丸)。</summary>
        private static Vector3 OnShore(float angle, float outward, float y)
        {
            float d = 5f + Mathf.Sin(angle * 3f + 1f) * 0.4f + Mathf.Sin(angle * 5f) * 0.18f + outward;
            return new Vector3(Mathf.Cos(angle) * d, y, Mathf.Sin(angle) * d);
        }

        /// <summary>池の底から岸へ上がる地面。水面は高さ 0。</summary>
        private static Mesh GroundMesh()
        {
            const int n = 96, inside = 6; // inside = 底の石にする輪の数
            var rings = new[] { -4.3f, -2.8f, -1.9f, -1.3f, -0.8f, -0.35f, 0f, 0.35f, 0.9f, 1.8f, 3.5f, 7f, 16f, 45f };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var parts = new[] { new List<int>(), new List<int>() };
            for (int r = 0; r < rings.Length; r++)
                for (int i = 0; i <= n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2.2f, 0.7f, rings[r]));
                    float y = Mathf.Lerp(-PoolDepth, 0.14f, t) + Mathf.Max(0f, rings[r]) * 0.03f * (1f + Mathf.Sin(a * 4f) * 0.5f);
                    var p = r == 0 ? new Vector3(0f, -PoolDepth, 0f) : OnShore(a, rings[r], y);
                    vertices.Add(p);
                    uvs.Add(new Vector2(p.x, p.z) * 0.5f);
                    if (i == n || r == rings.Length - 1) continue;
                    int k = r * (n + 1) + i;
                    parts[r < inside ? 0 : 1].AddRange(new[] { k, k + 1, k + n + 1, k + 1, k + n + 2, k + n + 1 });
                }
            var mesh = new Mesh { name = "Ground", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            for (int s = 0; s < 2; s++) mesh.SetTriangles(parts[s], s);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>球を平らな面で削った岩。flatTop が 0 より大きければ、上をその高さで平らにする。</summary>
        private static Mesh RockMesh(System.Random random, float flatTop = 0f)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var mesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(temp);
            mesh.name = "Rock";
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i] *= 2f; // 半径 1
            for (int c = 0; c < 16; c++)
            {
                float z = Range(random, -1f, 1f), a = Range(random, 0f, Mathf.PI * 2f), s = Mathf.Sqrt(1f - z * z);
                var n = new Vector3(s * Mathf.Cos(a), z, s * Mathf.Sin(a));
                float cut = Range(random, 0.55f, 0.9f);
                for (int i = 0; i < v.Length; i++) v[i] -= n * Mathf.Max(0f, Vector3.Dot(v[i], n) - cut) * 0.95f;
            }
            if (flatTop > 0f) for (int i = 0; i < v.Length; i++) v[i].y = Mathf.Min(v[i].y, flatTop + (v[i].y - flatTop) * 0.05f);
            mesh.vertices = v;
            mesh.RecalculateNormals();
            // 球の UV の継ぎ目で、同じ位置の頂点の法線をそろえる
            var normals = mesh.normals;
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 1000f);
            for (int i = 0; i < v.Length; i++) { sum.TryGetValue(Key(v[i]), out var had); sum[Key(v[i])] = had + normals[i]; }
            for (int i = 0; i < v.Length; i++) normals[i] = sum[Key(v[i])].normalized;
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>奥の岩場と、その上を流れて落ちる水。返すのは、水面に落ちる所。</summary>
        private static GalaxyToonSampleWaterfall Waterfall(Mesh[] rocks, Mesh ledge, Transform parent, Material stone, System.Random random)
        {
            Vector3 foot = OnShore(Mathf.PI * 0.5f, 0f, 0f);
            void Cliff(Mesh mesh, float x, float y, float z, float sx, float sy, float sz, float turn)
            {
                var rock = Solid("Cliff", mesh, parent, stone);
                rock.transform.position = foot + new Vector3(x, y, z);
                rock.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                rock.transform.localScale = new Vector3(sx, sy, sz);
            }
            Cliff(ledge, 0f, 0.65f, 1f, 1.6f, 2.2f, 1.1f, 0f); // 水が流れる、上の平らな岩
            Cliff(ledge, 0.1f, 0.95f, 2.5f, 1.5f, 2.2f, 1.3f, 70f);
            Cliff(rocks[0], -1.85f, 0.8f, 1f, 1.1f, 2.1f, 1.1f, 20f);
            Cliff(rocks[1], 1.9f, 0.7f, 1.1f, 1.1f, 2f, 1.1f, 140f);
            Cliff(rocks[2], -1.5f, 1.2f, 2.5f, 1.3f, 2.3f, 1.2f, 200f);
            Cliff(rocks[0], 1.7f, 1.1f, 2.6f, 1.3f, 2.1f, 1.2f, 80f);
            Cliff(rocks[1], -2.7f, 0.3f, 0.9f, 1.1f, 1.3f, 1f, 260f);
            Cliff(rocks[2], 2.8f, 0.3f, 0.9f, 1.1f, 1.2f, 1f, 310f);
            Cliff(rocks[0], -1.2f, 0f, -0.05f, 0.45f, 0.42f, 0.4f, 60f);
            Cliff(rocks[2], 1.25f, -0.02f, -0.05f, 0.42f, 0.36f, 0.4f, 10f);
            Physics.SyncTransforms();

            Material m = Save(new Material(Shader.Find("GalaxyShader/Waterfall")), "Water_Fall");
            var sheet = new GameObject("Waterfall", typeof(MeshFilter), typeof(MeshRenderer));
            sheet.GetComponent<MeshFilter>().sharedMesh = FallMesh(foot + new Vector3(0f, 0f, 1.7f), 1.5f, out float landing);
            var r = sheet.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var splash = new GameObject("Waterfall Splash").AddComponent<GalaxyToonSampleWaterfall>();
            splash.transform.position = new Vector3(foot.x, 0f, landing);
            splash.width = 1.4f;
            return splash;
        }

        /// <summary>水の道すじ: from の真上から手前(-Z)へ流し、岩があれば表面をなぞり、無くなれば落とす。</summary>
        private static Mesh FallMesh(Vector3 from, float width, out float landing)
        {
            const int across = 36, steps = 110;
            const float dt = 0.025f, thick = 0.03f;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var layers = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            float Ground(float x, float z) => Physics.Raycast(new Vector3(x, 6f, z), Vector3.down, out RaycastHit hit, 8f) ? hit.point.y : -1f;
            landing = 0f;
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i <= across; i++)
                {
                    float u = i / (float)across, speed = (1.35f + 0.15f * Mathf.Sin(u * 11f + layer * 2f)) * (1f + layer * 0.12f);
                    var p = new Vector3(from.x + (u - 0.5f) * width, 0f, from.z);
                    p.y = Ground(p.x, p.z) + thick;
                    float fall = 0f, air = 0f, hitFoam = 0f;
                    for (int s = 0; s <= steps; s++)
                    {
                        bool wet = p.y > 0f;
                        vertices.Add(p);
                        uvs.Add(new Vector2(u, s * dt));
                        layers.Add(new Vector2(layer, 0f));
                        colors.Add(new Color(Mathf.Clamp01(air / 0.35f), 1f, Mathf.Clamp01(Mathf.Max(hitFoam, 1f - p.y / 0.2f)), wet ? 1f : 0f));
                        if (i < across && s < steps)
                        {
                            int k = vertices.Count - 1;
                            triangles.AddRange(new[] { k, k + 1, k + steps + 1, k + 1, k + steps + 2, k + steps + 1 });
                        }
                        if (!wet) continue; // 水面に着いた後は、同じ所に重ねて消す
                        p.z -= speed * dt;
                        p.x += (u - 0.5f) * 0.12f * dt * (air > 0f ? 1f : 0f);
                        float ground = Ground(p.x, p.z) + thick + layer * 0.015f, before = p.y;
                        fall += Physics.gravity.y * dt;
                        p.y += fall * dt;
                        if (p.y < ground)
                        {
                            hitFoam = air > 0.15f ? 1f : Mathf.Max(0f, hitFoam - dt * 4f);
                            p.y = ground;
                            fall = Mathf.Min(0f, (p.y - before) / dt * 0.5f);
                            air = 0f;
                        }
                        else air += dt;
                        if (p.y <= 0f) { p.y = -0.01f; if (layer == 0) landing += p.z / (across + 1); }
                    }
                }
            var mesh = new Mesh { name = "Waterfall" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, layers);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static void Mist(string name, Material material, Vector3 at, Vector3 box, float size0, float size1, float life, float rate, float drift)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.position = at;
            var main = system.main;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startLifetime = life;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(-0.08f * drift, 0.18f * drift);
            wind.y = new ParticleSystem.MinMaxCurve(0.1f * drift, 0.32f * drift);
            wind.z = new ParticleSystem.MinMaxCurve(-0.05f * drift, 0.05f * drift);
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = fade;
            var r = system.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
