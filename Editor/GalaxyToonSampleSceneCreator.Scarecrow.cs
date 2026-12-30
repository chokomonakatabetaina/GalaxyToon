using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GalaxyToon.Editor
{
    /// <summary>水のサンプルシーンに立つ、藁のカカシ。腕を広げた Humanoid なので、かけられた水の濡れ・しずく・乾きは <see cref="GalaxyWater"/> がそのまま扱う。</summary>
    public static partial class GalaxyToonSampleSceneCreator
    {
        /// <summary>カカシの骨。名前は HumanBodyBones と同じ。足の骨は、藁の裾の先で止める(そこからしずくが落ちる)。</summary>
        private static readonly (string bone, string parent, Vector3 at)[] ScarecrowBones =
        {
            ("Hips", null, new Vector3(0f, 0.8f, 0f)), ("Spine", "Hips", new Vector3(0f, 0.92f, 0f)), ("Chest", "Spine", new Vector3(0f, 1.05f, 0f)),
            ("Neck", "Chest", new Vector3(0f, 1.25f, 0f)), ("Head", "Neck", new Vector3(0f, 1.34f, 0f)),
            ("LeftUpperArm", "Chest", new Vector3(-0.12f, 1.17f, 0f)), ("LeftLowerArm", "LeftUpperArm", new Vector3(-0.38f, 1.17f, 0f)), ("LeftHand", "LeftLowerArm", new Vector3(-0.64f, 1.17f, 0f)),
            ("RightUpperArm", "Chest", new Vector3(0.12f, 1.17f, 0f)), ("RightLowerArm", "RightUpperArm", new Vector3(0.38f, 1.17f, 0f)), ("RightHand", "RightLowerArm", new Vector3(0.64f, 1.17f, 0f)),
            ("LeftUpperLeg", "Hips", new Vector3(-0.09f, 0.78f, 0f)), ("LeftLowerLeg", "LeftUpperLeg", new Vector3(-0.09f, 0.56f, 0f)), ("LeftFoot", "LeftLowerLeg", new Vector3(-0.09f, 0.36f, 0f)),
            ("RightUpperLeg", "Hips", new Vector3(0.09f, 0.78f, 0f)), ("RightLowerLeg", "RightUpperLeg", new Vector3(0.09f, 0.56f, 0f)), ("RightFoot", "RightLowerLeg", new Vector3(0.09f, 0.36f, 0f)),
        };

        private static GameObject Scarecrow(Shader shader, string samples)
        {
            var random = new System.Random(5);
            // 藁の筋: 横 32 列で色を変え、縦に少しむらを付ける
            Paint("Straw", 128, (x, y) =>
            {
                float tone = 0.72f + 0.28f * Hash(x / 4, 3) - 0.12f * Hash(x / 4, y / 9) - (x % 4 == 0 ? 0.12f : 0f);
                return new Color(tone, tone * (0.94f - 0.05f * Hash(x / 4, 8)), tone * 0.85f);
            });
            Material straw = Look(shader, "Water_Straw", new Color(0.93f, 0.76f, 0.4f));
            straw.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/Sample_Straw.png"));
            Material cloth = Look(shader, "Water_Sack", new Color(0.9f, 0.84f, 0.7f));
            Material wood = Look(shader, "Water_Wood", new Color(0.45f, 0.31f, 0.2f));
            Material rope = Look(shader, "Water_Rope", new Color(0.62f, 0.16f, 0.13f));
            Material ink = Look(shader, "Water_Ink", new Color(0.1f, 0.08f, 0.08f));

            var root = new GameObject("Scarecrow (Click)");
            var sheaf = new Builder();
            Sheaf(sheaf, random, new Vector3(0f, 1.27f, 0f), new Vector3(0f, 0.8f, 0f), 0.09f, 0.13f, 90, 0.03f);
            Sheaf(sheaf, random, new Vector3(0f, 0.86f, 0f), new Vector3(0f, 0.4f, 0f), 0.09f, 0.25f, 150, 0.06f);
            foreach (float side in new[] { -1f, 1f }) Sheaf(sheaf, random, new Vector3(side * 0.05f, 1.18f, 0f), new Vector3(side * 0.66f, 1.16f, 0f), 0.065f, 0.075f, 70, 0.06f);
            // 笠: 上を一点に集めた藁
            Sheaf(sheaf, random, new Vector3(0f, 1.71f, 0f), new Vector3(0f, 1.5f, 0f), 0.012f, 0.32f, 170, 0.02f);
            Part(root, "Straw", sheaf, straw);

            var frame = new Builder();
            frame.Limb(new Vector3(0f, -0.9f, 0f), new Vector3(0f, 1.3f, 0f), 0.032f, 0.028f);
            frame.Limb(new Vector3(-0.8f, 1.17f, 0f), new Vector3(0.8f, 1.17f, 0f), 0.02f, 0.02f);
            Part(root, "Frame", frame, wood);

            var ties = new Builder();
            ties.Limb(new Vector3(0f, 0.86f, 0f), new Vector3(0f, 0.8f, 0f), 0.135f, 0.135f);
            ties.Limb(new Vector3(0f, 1.29f, 0f), new Vector3(0f, 1.24f, 0f), 0.09f, 0.1f);
            foreach (float side in new[] { -1f, 1f }) ties.Limb(new Vector3(side * 0.52f, 1.165f, 0f), new Vector3(side * 0.56f, 1.165f, 0f), 0.08f, 0.08f);
            Part(root, "Rope", ties, rope);

            Ball(root, "Face", new Vector3(0f, 1.42f, 0f), new Vector3(0.27f, 0.29f, 0.26f), cloth);
            foreach (float side in new[] { -1f, 1f }) Ball(root, "Eye", new Vector3(side * 0.052f, 1.44f, 0.12f), new Vector3(0.03f, 0.042f, 0.02f), ink);
            var mouth = new Builder();
            mouth.Limb(new Vector3(-0.045f, 1.375f, 0.121f), new Vector3(0f, 1.36f, 0.127f), 0.006f, 0.006f);
            mouth.Limb(new Vector3(0f, 1.36f, 0.127f), new Vector3(0.045f, 1.375f, 0.121f), 0.006f, 0.006f);
            Part(root, "Mouth", mouth, ink);

            var trunk = root.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(0f, 0.85f, 0f);
            trunk.height = 1.7f;
            trunk.radius = 0.2f;
            var arms = root.AddComponent<BoxCollider>();
            arms.center = new Vector3(0f, 1.17f, 0f);
            arms.size = new Vector3(1.4f, 0.16f, 0.16f);

            var animator = root.AddComponent<Animator>();
            animator.avatar = ScarecrowAvatar(root, samples + "/GalaxyToon_ScarecrowAvatar.asset");
            return root;
        }

        private static Material Look(Shader shader, string name, Color color)
        {
            Material m = NewMaterial(shader, name, 0);
            P(m, "服"); // 描画モードが「アニメ」だと、水の濡れは出ない
            C(m, "_BaseColor", color);
            F(m, "_LightCeiling", 1f);
            F(m, "_OutlineWidth", 0.04f);
            GalaxyToonGUI.Apply(m);
            return m;
        }

        private static Avatar ScarecrowAvatar(GameObject root, string path)
        {
            var bones = new Dictionary<string, Transform>();
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone> { new SkeletonBone { name = root.name, position = Vector3.zero, rotation = Quaternion.identity, scale = Vector3.one } };
            foreach (var (bone, parent, at) in ScarecrowBones)
            {
                var t = new GameObject(bone).transform;
                t.SetParent(parent == null ? root.transform : bones[parent], false);
                t.position = root.transform.TransformPoint(at);
                bones[bone] = t;
                human.Add(new HumanBone { boneName = bone, humanName = bone, limit = new HumanLimit { useDefaultValues = true } });
                skeleton.Add(new SkeletonBone { name = bone, position = t.localPosition, rotation = Quaternion.identity, scale = Vector3.one });
            }
            var avatar = AvatarBuilder.BuildHumanAvatar(root, new HumanDescription
            {
                human = human.ToArray(), skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f, armStretch = 0.05f, legStretch = 0.05f,
            });
            avatar.name = "GalaxyToon_ScarecrowAvatar";
            if (!avatar.isValid || !avatar.isHuman) Debug.LogWarning("[GalaxyToon] カカシを Humanoid にできませんでした(水をかけても濡れません)。");
            var existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (existing == null) { AssetDatabase.CreateAsset(avatar, path); return avatar; }
            EditorUtility.CopySerialized(avatar, existing); // 作り直しても GUID を保つ
            Object.DestroyImmediate(avatar);
            return existing;
        }

        private static void Part(GameObject root, string name, Builder shape, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = shape.ToMesh(name);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void Ball(GameObject root, string name, Vector3 at, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>藁の束: 中の芯と、その外側に並べた細い藁。先(to の側)は不ぞろいにする。</summary>
        private static void Sheaf(Builder b, System.Random random, Vector3 from, Vector3 to, float r0, float r1, int count, float ragged)
        {
            b.Limb(from, to, r0 * 0.85f, r1 * 0.8f, 10);
            Vector3 axis = (to - from).normalized;
            Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(axis, x);
            for (int i = 0; i < count; i++)
            {
                float a = (i + Range(random, -0.4f, 0.4f)) * Mathf.PI * 2f / count * 2f; // 2 周ぶん重ねる
                float depth = Range(random, 0.86f, 1.05f);
                Vector3 side = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                Vector3 drift = Vector3.Cross(axis, side) * Range(random, -0.12f, 0.12f);
                Vector3 start = from + side * (r0 * depth) - axis * Range(random, 0f, ragged * 0.3f);
                Vector3 end = to + (side + drift).normalized * (r1 * depth * Range(random, 0.96f, 1.12f)) + axis * Range(random, -ragged * 0.6f, ragged);
                b.Limb(start, end, Range(random, 0.006f, 0.01f), Range(random, 0.003f, 0.006f), 3, (float)random.NextDouble(), side * 2f); // 面の向きは束にそろえる(1 本ずつだと、濡れたつやがちらつく)
            }
        }

        /// <summary>頂点を足していくメッシュ。</summary>
        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            /// <summary>先細りの棒。uv は m 単位(しずくの粒の大きさをそろえるため)。</summary>
            public void Limb(Vector3 from, Vector3 to, float r0, float r1, int sides = 8, float u = 0f, Vector3 lean = default)
            {
                Vector3 axis = (to - from).normalized;
                Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(axis, x);
                float round = Mathf.PI * 2f * Mathf.Max(r0, r1);
                int start = vertices.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    Vector3 d = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                    vertices.Add(from + d * r0);
                    vertices.Add(to + d * r1);
                    normals.Add((d + lean).normalized);
                    normals.Add((d + lean).normalized);
                    uvs.Add(new Vector2(u + round * i / sides, 0f));
                    uvs.Add(new Vector2(u + round * i / sides, (to - from).magnitude));
                    if (i == sides) continue;
                    int k = start + i * 2;
                    triangles.AddRange(new[] { k, k + 2, k + 1, k + 2, k + 3, k + 1 });
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
