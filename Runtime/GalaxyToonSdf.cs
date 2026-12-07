using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GalaxyToon
{
    /// <summary>SDF・厚みマップの計算に使うメッシュの値を読む。焼けないメッシュは、分かる言葉の ArgumentException で止める。
    /// 法線が無いメッシュは複製で計算する(元のメッシュ・読み取り専用の FBX を書き換えない)。</summary>
    internal static class GalaxyToonMeshInput
    {
        public static void Read(Mesh mesh, int subMesh, out Vector3[] positions, out Vector3[] normals, out Vector2[] uvs, out int[] tris)
        {
            if (mesh == null) throw new System.ArgumentException("メッシュがありません。");
            if (subMesh < 0 || subMesh >= mesh.subMeshCount) throw new System.ArgumentException($"サブメッシュ {subMesh} がありません(このメッシュは {mesh.subMeshCount} 個)。");
            positions = mesh.vertices;
            uvs = mesh.uv;
            tris = mesh.GetTriangles(subMesh);
            if (tris.Length == 0) throw new System.ArgumentException("このサブメッシュには三角形がありません。");
            if (uvs.Length != positions.Length) throw new System.ArgumentException("メッシュに UV がありません。");
            normals = mesh.normals;
            if (normals == null || normals.Length != positions.Length)
            {
                Mesh copy = Object.Instantiate(mesh);
                copy.RecalculateNormals();
                normals = copy.normals;
                Object.DestroyImmediate(copy);
            }
        }
    }

    /// <summary>SDF 影マップの計算(エディタ外からも呼べるように分けてある)。</summary>
    public static class GalaxyToonSdf
    {
        /// <summary>R=光が右から、G=光が左から回ってきたとき影に入る角度(0〜1 = 0〜180°)。メッシュの無い所は周りの値で埋める。</summary>
        public static Color[] Bake(Mesh mesh, int subMesh, int size, Vector3 forward, Vector3 right, float smoothness, float shapeBlend, bool sphereShape, float cheekHighlight = 0f)
        {
            GalaxyToonMeshInput.Read(mesh, subMesh, out Vector3[] positions, out Vector3[] normals, out Vector2[] uvs, out int[] tris);

            // ---- 使う頂点と、その範囲(キャラの 右・上・正面 の座標で。楕円体の中心と半径に使う)
            var used = new HashSet<int>(tris);
            forward.Normalize(); right.Normalize();
            Vector3 up = Vector3.Cross(forward, right).normalized;
            Vector3 Local(Vector3 p) => new Vector3(Vector3.Dot(p, right), Vector3.Dot(p, up), Vector3.Dot(p, forward));
            Bounds bounds = new Bounds(Local(positions[tris[0]]), Vector3.zero);
            foreach (int i in used) bounds.Encapsulate(Local(positions[i]));

            // ---- 法線をなめらかにする: 同じ位置の頂点(UV の継ぎ目)を1つとみなし、隣どうしで平均を繰り返す
            var weld = new Dictionary<Vector3Int, int>();
            var vertexGroup = new int[positions.Length];
            var groupNormals = new List<Vector3>();
            foreach (int i in used)
            {
                Vector3Int key = Vector3Int.RoundToInt(positions[i] * 10000f);
                if (!weld.TryGetValue(key, out int g)) { g = groupNormals.Count; weld[key] = g; groupNormals.Add(Vector3.zero); }
                vertexGroup[i] = g;
                groupNormals[g] += normals[i];
            }
            var neighbors = new List<int>[groupNormals.Count];
            for (int g = 0; g < neighbors.Length; g++) neighbors[g] = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = vertexGroup[tris[t + k]], b = vertexGroup[tris[t + (k + 1) % 3]];
                    if (a != b) { neighbors[a].Add(b); neighbors[b].Add(a); }
                }
            var smooth = groupNormals.ConvertAll(n => n.normalized);
            int iterations = Mathf.RoundToInt(smoothness * 40f);
            for (int it = 0; it < iterations; it++)
            {
                var next = new Vector3[smooth.Count];
                for (int g = 0; g < smooth.Count; g++)
                {
                    Vector3 sum = smooth[g];
                    foreach (int nb in neighbors[g]) sum += smooth[nb];
                    next[g] = sum.normalized;
                }
                smooth = new List<Vector3>(next);
            }

            // ---- 頭の形(顔=楕円体 / 髪=球)へ寄せる。座標は 右・上・正面。顔の中心は少し後ろ(顔の面より奥)
            Vector3 center = bounds.center - new Vector3(0f, 0f, sphereShape ? 0f : bounds.extents.magnitude * 0.35f);
            Vector3 radii = sphereShape ? Vector3.one * bounds.extents.magnitude : new Vector3(Mathf.Max(bounds.extents.x, 1e-4f), Mathf.Max(bounds.extents.y, 1e-4f), Mathf.Max(bounds.extents.z, 1e-4f) * 1.6f);

            // ---- 頂点ごとのしきい値
            var thresholdR = new float[positions.Length];
            var thresholdL = new float[positions.Length];
            foreach (int i in used)
            {
                Vector3 n = smooth[vertexGroup[i]];
                if (shapeBlend > 0f)
                {
                    Vector3 d = Local(positions[i]) - center;
                    Vector3 e = new Vector3(d.x / (radii.x * radii.x), d.y / (radii.y * radii.y), d.z / (radii.z * radii.z)).normalized;
                    Vector3 ellipsoidNormal = right * e.x + up * e.y + forward * e.z; // メッシュの空間へ戻す
                    n = Vector3.Slerp(n, ellipsoidNormal, shapeBlend);
                }
                // 法線の水平の向き φ(正面=0、右=+90°)。光が右から θ 回ったとき、|θ-φ|<90° の間は光が当たる
                float nf = Vector3.Dot(n, forward), nr = Vector3.Dot(n, right);
                float phi = Mathf.Atan2(nr, nf) * Mathf.Rad2Deg;
                float tr = Mathf.Clamp01((phi + 90f) / 180f);
                float tl = Mathf.Clamp01((-phi + 90f) / 180f);
                if (cheekHighlight > 0.001f && !sphereShape)
                {
                    // アニメ調のレンブラント光(頬の逆三角形ハイライト):
                    // 顔の正面に近い左右の頬(X: ±0.25〜0.72, Y: -0.28〜+0.18)に、上が広く下が細い三角形のしきい値ブーストを加える。
                    // これにより、光が反対側から斜め 45〜70° まで回っても反対側の頬に三角形の明るい島が残り、さらに横へ回るとすっと消える。
                    Vector3 rel = Local(positions[i]) - bounds.center;
                    float nx = rel.x / Mathf.Max(bounds.extents.x, 1e-4f);
                    float ny = rel.y / Mathf.Max(bounds.extents.y, 1e-4f);
                    float nz = rel.z / Mathf.Max(bounds.extents.z, 1e-4f);
                    if (nz > -0.1f)
                    {
                        // 上が広く下が尖った逆三角形の窓(yNorm: 下端 0 → 上端 1)
                        float yNorm = Mathf.Clamp01((ny - (-0.28f)) / (0.18f - (-0.28f)));
                        float triHalfWidth = Mathf.Lerp(0.04f, 0.24f, yNorm);
                        float vertWeight = Mathf.Sin(yNorm * Mathf.PI);
                        float frontWeight = Mathf.Clamp01((nz + 0.1f) * 1.5f);
                        // 左頬(nx < 0)は光が右から(R)のときに反対側の頬として残る / 右頬(nx > 0)は光が左から(G)のときに残る
                        float distL = Mathf.Abs(nx - (-0.46f));
                        float distR = Mathf.Abs(nx - 0.46f);
                        float triL = Mathf.Clamp01(1f - distL / Mathf.Max(triHalfWidth, 1e-3f)) * vertWeight * frontWeight;
                        float triR = Mathf.Clamp01(1f - distR / Mathf.Max(triHalfWidth, 1e-3f)) * vertWeight * frontWeight;
                        tr = Mathf.Clamp01(tr + triL * cheekHighlight * 0.22f);
                        tl = Mathf.Clamp01(tl + triR * cheekHighlight * 0.22f);
                    }
                }
                thresholdR[i] = tr;
                thresholdL[i] = tl;
            }

            // ---- UV 空間へ三角形を塗る
            var pixels = new Color[size * size];
            var filled = new bool[size * size];
            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                Vector2 p0 = uvs[i0] * size, p1 = uvs[i1] * size, p2 = uvs[i2] * size;
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x))));
                int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x))));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y))));
                int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y))));
                float area = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y);
                if (Mathf.Abs(area) < 1e-8f) continue;
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                        float w1 = ((p.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p.y - p0.y)) / area;
                        float w2 = ((p1.x - p0.x) * (p.y - p0.y) - (p.x - p0.x) * (p1.y - p0.y)) / area;
                        float w0 = 1f - w1 - w2;
                        if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f) continue;
                        int idx = y * size + x;
                        pixels[idx] = new Color(
                            thresholdR[i0] * w0 + thresholdR[i1] * w1 + thresholdR[i2] * w2,
                            thresholdL[i0] * w0 + thresholdL[i1] * w1 + thresholdL[i2] * w2, 0f, 1f);
                        filled[idx] = true;
                    }
            }

            // ---- 継ぎ目が出ないよう、塗っていない所を周りの値で数ピクセル埋める
            int pad = Mathf.Max(4, size / 128);
            for (int pass = 0; pass < pad; pass++)
            {
                var add = new List<(int, Color)>();
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int idx = y * size + x;
                        if (filled[idx]) continue;
                        Color sum = Color.clear; int count = 0;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                                int n = ny * size + nx;
                                if (filled[n]) { sum += pixels[n]; count++; }
                            }
                        if (count > 0) add.Add((idx, sum / count));
                    }
                foreach (var (idx, c) in add) { pixels[idx] = c; filled[idx] = true; }
            }
            for (int i = 0; i < pixels.Length; i++) if (!filled[i]) pixels[i] = new Color(0.5f, 0.5f, 0f, 1f);
            return pixels;
        }
    }
}
