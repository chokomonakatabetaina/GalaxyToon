using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalaxyToon
{
    /// <summary>前髪の毛先をグラデーションで半透明にする(眉・目が前髪越しに見える)。キャラのルートに付ける。再生中だけ動く。
    /// 髪は「前髪以外 = 不透明(深度・髪影はそのまま)」と「前髪 = 顔パーツのあとに半透明で重ねる複製」に分けて描く。
    /// 複製は前髪の範囲にかかる三角形だけを抜き出した小さなメッシュ(深度用・色用の2組のサブメッシュ、スキニングは1回)。</summary>
    [AddComponentMenu("GalaxyToon/Galaxy Toon See-Through Bangs")]
    [DefaultExecutionOrder(100)] // 髪の揺れ・ライトなどが髪に入れた値を、同じフレームで前髪へ写す
    public sealed class GalaxyToonSeeThroughBangs : MonoBehaviour
    {
        [Range(0f, 1f), Tooltip("毛先がいちばん透けるときの透け具合(1 で完全に透ける)。")]
        public float strength = 0.6f;
        [Tooltip("前髪の付け根(生え際)の高さ(目の高さから上へ m)。これより下・顔の前の髪を前髪として扱う。")]
        public float hairlineAboveEyes = 0.13f;
        [Tooltip("前髪の毛先の高さ(目の高さから上へ m)。ここでいちばん透ける。")]
        public float tipAboveEyes = -0.01f;
        [Range(0f, 1f), Tooltip("付け根から毛先までのうち、透けない(黒地)割合。0.6 = 付け根から 3/5 までは透けない。")]
        public float opaquePortion = 0.6f;
        [Tooltip("透ける左右の幅の半分(m)。こめかみより内側。")]
        public float halfWidth = 0.075f;
        [Tooltip("髪のマテリアル名に含まれる文字(大文字小文字は区別しない)。")]
        public string hairMaterialKeyword = "hair";

        internal const string TipsSuffix = " (Bangs Tips)";
        private const int TipsQueue = 3001; // 眉毛(2999)・まつ毛(3000)のあと。+0 で深度、+1 で色
        private static readonly int FadeModeId = Shader.PropertyToID("_BangFadeMode");
        private static readonly int CenterId = Shader.PropertyToID("_GalaxyBangCenter");
        private static readonly int UpId = Shader.PropertyToID("_GalaxyBangUp");
        private static readonly int ForwardId = Shader.PropertyToID("_GalaxyBangForward");
        private static readonly int RangeId = Shader.PropertyToID("_GalaxyBangRange");
        private static readonly int RegionId = Shader.PropertyToID("_GalaxyBangRegion");
        // キャラごとの MaterialPropertyBlock 用(シーンに複数キャラいても干渉しない)
        private static readonly int LocalCenterId = Shader.PropertyToID("_BangCenter");
        private static readonly int LocalUpId = Shader.PropertyToID("_BangUp");
        private static readonly int LocalForwardId = Shader.PropertyToID("_BangForward");
        private static readonly int LocalRangeId = Shader.PropertyToID("_BangRange");
        private static readonly int LocalRegionId = Shader.PropertyToID("_BangRegion");
        private readonly List<(SkinnedMeshRenderer source, SkinnedMeshRenderer copy)> copies = new List<(SkinnedMeshRenderer, SkinnedMeshRenderer)>();
        private readonly Dictionary<Material, Material> originals = new Dictionary<Material, Material>(); // 不透明側 → 元の髪のマテリアル
        private readonly List<(Material solid, Material tips, Material depth)> synced = new List<(Material, Material, Material)>();
        private readonly Dictionary<SkinnedMeshRenderer, (Mesh mesh, Material[] hair)> checkedSources = new Dictionary<SkinnedMeshRenderer, (Mesh, Material[])>();
        private readonly List<Material> slots = new List<Material>();
        private float nextCheck;
        private bool hairMoved;
        private readonly List<Mesh> createdMeshes = new List<Mesh>();
        private Transform head;
        private Vector3 upInHead, forwardInHead;
        private float eyeHeight, eyeForward;
        private MaterialPropertyBlock block;

        private System.Collections.IEnumerator Start()
        {
            if (!Application.isPlaying) yield break;
            yield return null; // Animator が1度姿勢を書いてから測る(バインド姿勢が使えないリグがある)
            block = new MaterialPropertyBlock();
            var animator = GetComponent<Animator>();
            bool human = animator != null && animator.isHuman;
            head = human ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head == null) // Generic リグは名前で頭ボーンを探す
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                    if ((t.name == "head" || t.name == "Head") && t.GetComponent<Renderer>() == null) { head = t; break; }
            if (head == null) { Debug.LogWarning("[SeeThroughBangs] 頭ボーンがありません", this); enabled = false; yield break; }
            upInHead = Quaternion.Inverse(head.rotation) * transform.up;
            forwardInHead = Quaternion.Inverse(head.rotation) * transform.forward;
            var eye = human ? animator.GetBoneTransform(HumanBodyBones.LeftEye) : null;
            Vector3 eyePos = eye != null ? eye.position : FindEyeBones(head, out Vector3 avg) ? avg : head.position + transform.up * 0.07f + transform.forward * 0.06f;
            eyeHeight = Vector3.Dot(eyePos - head.position, transform.up);
            eyeForward = Vector3.Dot(eyePos - head.position, transform.forward);
            hairMoved = true; // 次の LateUpdate で作る(転送で現れる途中なら、終わってから)
        }

        /// <summary>前髪のある髪のレンダラーごとに、前髪の範囲を捨てる不透明側と、前髪だけの半透明の複製を作る。</summary>
        private void BuildCopies()
        {
            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var idle = new HashSet<Material>(originals.Keys); // いまどの髪にも付いていない不透明側
            foreach (var r in renderers) idle.ExceptWith(r.sharedMaterials);
            foreach (var r in renderers)
            {
                // 持ち主のいない前髪の写し(キャラを Instantiate で写すと付いてくる)は消す。残すと前髪が 2 重に描かれる
                if (r.name.EndsWith(TipsSuffix))
                {
                    if (r.GetComponentInParent<GalaxyToonSeeThroughBangs>(true) == this) { r.enabled = false; Destroy(r.gameObject); } // 下に付けた別のキャラの写しは消さない
                    continue;
                }
                if (r.sharedMesh == null) continue;
                var hair = HairSlots(r);
                checkedSources[r] = (r.sharedMesh, hair);
                var subs = Enumerable.Range(0, Mathf.Min(hair.Length, r.sharedMesh.subMeshCount)).Where(i => hair[i] != null).ToList();
                if (subs.Count == 0) continue;
                if (!r.sharedMesh.isReadable) Debug.LogWarning("[SeeThroughBangs] 髪のメッシュ「" + r.sharedMesh.name + "」は Read/Write がオフです。ビルドしたアプリでは読めないので、前髪が透けません(モデルの取り込み設定でオンにしてください)", r);
                Mesh bangs = ExtractBangs(r, subs);
                if (bangs == null) continue; // このメッシュには前髪がない(後ろ髪など): 元のまま不透明で描く
                createdMeshes.Add(bangs);
                var mats = r.sharedMaterials;
                var depthMats = new List<Material>();
                var tipMats = new List<Material>();
                foreach (int i in subs)
                {
                    var tips = new Material(mats[i]) { name = mats[i].name + TipsSuffix };
                    var depth = new Material(mats[i]) { name = mats[i].name + TipsSuffix + " (Depth)" };
                    SetUpTips(tips, depth);
                    depthMats.Add(depth); tipMats.Add(tips);
                    mats[i] = hair[i] = SolidFor(mats[i], idle);
                    synced.Add((mats[i], tips, depth));
                }
                r.sharedMaterials = mats;
                depthMats.AddRange(tipMats);
                copies.Add((r, CopyRenderer(r, r.name + TipsSuffix, bangs, depthMats.ToArray())));
            }
            // 元のマテリアルが消えた不透明側は、もう戻す先も使い道も無い
            foreach (var m in idle) if (originals[m] == null) { originals.Remove(m); Destroy(m); }
        }

        /// <summary>髪のマテリアルの不透明側。もう不透明側ならそのまま、前に同じマテリアルから作って空いている物があれば使い回す(髪を替えるたびに増やさない)。</summary>
        private Material SolidFor(Material m, HashSet<Material> idle)
        {
            if (originals.ContainsKey(m)) return m;
            var solid = idle.FirstOrDefault(s => s != null && originals[s] == m);
            if (solid == null)
            {
                solid = new Material(m) { name = m.name + " (Bangs Solid)" };
                originals[solid] = m;
            }
            else
            {
                idle.Remove(solid);
                solid.shader = m.shader;
                solid.CopyPropertiesFromMaterial(m);
            }
            solid.SetFloat(FadeModeId, 1f);
            return solid;
        }

        /// <summary>色を描かない物(髪の影だけを落とす写しなど)は、透ける前髪が要らないので髪に数えない。数えると、写しの持ち主とマテリアルを取り合って作り直し続け、前髪がちらつく。</summary>
        private bool IsHair(Material m) => m != null && m.name.IndexOf(hairMaterialKeyword, System.StringComparison.OrdinalIgnoreCase) >= 0 && m.HasProperty(FadeModeId) && m.GetShaderPassEnabled("UniversalForward");

        /// <summary>レンダラーのマテリアルのうち、髪でない所を null にした物。</summary>
        private Material[] HairSlots(Renderer r) => System.Array.ConvertAll(r.sharedMaterials, m => IsHair(m) ? m : null);

        /// <summary>前髪側の2枚(色・深度)を、不透明側と違う所だけ設定する。</summary>
        private void SetUpTips(Material tips, Material depth)
        {
            foreach (var m in new[] { tips, depth })
            {
                m.SetFloat(FadeModeId, 2f);
                m.SetFloat("_BangFadeStrength", strength);
                if (m.HasProperty("_AlphaToMask")) m.SetFloat("_AlphaToMask", 0f); // 縁をなめらかにする切り抜きは、透け具合を 50% で二値にしてしまう
            }
            tips.SetFloat("_ZWrite", 0f);
            tips.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            tips.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            tips.renderQueue = TipsQueue + 1;
            // 前髪の深度だけ先に書く: 半透明側はいちばん手前の束だけが重なる(奥の層が透けて白っぽくならない)
            depth.SetFloat("_ZWrite", 1f);
            depth.SetFloat("_SrcBlend", (float)BlendMode.Zero);
            depth.SetFloat("_DstBlend", (float)BlendMode.One);
            if (depth.HasProperty("_OutlineWidth")) depth.SetFloat("_OutlineWidth", 0f);
            depth.renderQueue = TipsQueue;
        }

        /// <summary>
        /// 付けたあとで髪が作り直された(レンダラーが消えた・メッシュやマテリアルが替わった・髪が増えた)か。
        /// 作り直されると、複製は古いまま(または消えて)、新しい髪には「前髪の範囲を捨てる」マテリアルだけが残って前髪が四角く抜ける。
        /// </summary>
        private bool HairChanged()
        {
            foreach (var pair in checkedSources) if (pair.Key == null || pair.Key.sharedMesh != pair.Value.mesh) return true;
            foreach (var (source, copy) in copies) if (source == null || copy == null) return true;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || r.name.EndsWith(TipsSuffix)) continue;
                var hair = HairSlots(r);
                if (hair.All(m => m == null)) continue; // 髪でないマテリアルに替わっている間(点滅の演出など)は、LateUpdate が前髪側を隠すだけ
                if (!checkedSources.TryGetValue(r, out var last) || !hair.SequenceEqual(last.hair)) return true;
            }
            return false;
        }

        /// <summary>転送の演出が、髪のマテリアルを一時的に差し替えているか。終われば元に戻るので、それまでは作り直さない。</summary>
        private bool Teleporting() => GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.sharedMaterials.Any(m => IsHair(m) && m.name.EndsWith(GalaxyTeleport.InstanceSuffix)));

        /// <summary>髪のメッシュの頂点を、メッシュを替えずに書き換えたときに呼ぶ(変形ツールなど)。前髪の複製を作り直す。</summary>
        public void MarkHairChanged(SkinnedMeshRenderer source)
        {
            if (source == null || !checkedSources.ContainsKey(source)) return;
            hairMoved = true;
            nextCheck = Mathf.Min(nextCheck, Time.unscaledTime + 0.1f);
        }

        private void RebuildCopies()
        {
            hairMoved = false;
            ClearCopies();
            checkedSources.Clear();
            BuildCopies();
        }

        private void ClearCopies()
        {
            foreach (var (_, copy) in copies)
            {
                if (copy == null) continue;
                copy.enabled = false; // Destroy はフレームの終わりに効く: 作り直したフレームで新旧の前髪が重なって濃くならないように
                Destroy(copy.gameObject);
            }
            foreach (var (_, tips, depth) in synced) { Destroy(tips); Destroy(depth); }
            foreach (var m in createdMeshes) Destroy(m);
            copies.Clear();
            synced.Clear();
            createdMeshes.Clear();
        }

        /// <summary>今の姿勢で、前髪の範囲(顔の前・生え際より下・左右の幅の内側。少し余裕をもたせる)に頂点がかかる三角形だけを集めたメッシュ。
        /// サブメッシュは [深度用 × n, 色用 × n](同じ三角形)。頂点は使うものだけに詰める。</summary>
        private Mesh ExtractBangs(SkinnedMeshRenderer r, List<int> subs)
        {
            Mesh src = r.sharedMesh;
            var baked = new Mesh();
            r.BakeMesh(baked, true); // 拡大率を外した頂点になるので TransformPoint で戻す(FBX の 100 倍などが付いたレンダラーでも正しく)
            Vector3[] posePos = baked.vertices;
            Destroy(baked);
            Vector3 up = transform.up, fwd = transform.forward;
            // 余裕は揺れもの・待機モーションで毛束が範囲へ入ってくる分(足りないと不透明側だけ消えて穴があく)
            float top = eyeHeight + hairlineAboveEyes + 0.06f, front = eyeForward - 0.06f, width = halfWidth + 0.06f;
            bool In(int v)
            {
                Vector3 d = r.transform.TransformPoint(posePos[v]) - head.position;
                float h = Vector3.Dot(d, up), f = Vector3.Dot(d, fwd);
                return h < top && f > front && (d - up * h - fwd * f).magnitude < width;
            }

            var remap = new Dictionary<int, int>();
            var order = new List<int>();
            var tris = new List<int[]>();
            foreach (int s in subs)
            {
                int[] t = src.GetTriangles(s);
                var keep = new List<int>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (!In(t[i]) && !In(t[i + 1]) && !In(t[i + 2])) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        if (!remap.TryGetValue(t[i + k], out int n)) { n = order.Count; remap[t[i + k]] = n; order.Add(t[i + k]); }
                        keep.Add(n);
                    }
                }
                tris.Add(keep.ToArray());
            }
            if (order.Count == 0) return null;

            T[] Pick<T>(T[] a)
            {
                if (a == null || a.Length != src.vertexCount) return null;
                var o = new T[order.Count];
                for (int i = 0; i < o.Length; i++) o[i] = a[order[i]];
                return o;
            }
            var m = new Mesh { name = src.name + " (Bangs)" };
            m.indexFormat = order.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.vertices = Pick(src.vertices);
            var normals = Pick(src.normals); if (normals != null) m.normals = normals;
            var tangents = Pick(src.tangents); if (tangents != null) m.tangents = tangents;
            var colors = Pick(src.colors32); if (colors != null) m.colors32 = colors;
            var uv = new List<Vector4>();
            for (int ch = 0; ch < 8; ch++)
            {
                uv.Clear();
                src.GetUVs(ch, uv);
                if (uv.Count != src.vertexCount) continue;
                var o = new List<Vector4>(order.Count);
                foreach (int v in order) o.Add(uv[v]);
                m.SetUVs(ch, o); // 輪郭線のなめらか法線など、uv に入れた値もそのまま
            }
            // ボーンの重み(1頂点あたりの本数は可変)
            var perVertex = src.GetBonesPerVertex();
            var weights = src.GetAllBoneWeights();
            var start = new int[src.vertexCount];
            for (int i = 1; i < start.Length; i++) start[i] = start[i - 1] + perVertex[i - 1];
            var newPer = new NativeArray<byte>(order.Count, Allocator.Temp);
            var newW = new List<BoneWeight1>();
            for (int i = 0; i < order.Count; i++)
            {
                int v = order[i];
                newPer[i] = perVertex[v];
                for (int k = 0; k < perVertex[v]; k++) newW.Add(weights[start[v] + k]);
            }
            var newWeights = new NativeArray<BoneWeight1>(newW.ToArray(), Allocator.Temp);
            m.SetBoneWeights(newPer, newWeights);
            newPer.Dispose(); newWeights.Dispose();
            m.bindposes = src.bindposes;
            // ブレンドシェイプ(順番は元と同じなので重みはそのまま写せる)
            var dv = new Vector3[src.vertexCount]; var dn = new Vector3[src.vertexCount]; var dt = new Vector3[src.vertexCount];
            for (int s = 0; s < src.blendShapeCount; s++)
                for (int f = 0; f < src.GetBlendShapeFrameCount(s); f++)
                {
                    src.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                    m.AddBlendShapeFrame(src.GetBlendShapeName(s), src.GetBlendShapeFrameWeight(s, f), Pick(dv), Pick(dn), Pick(dt));
                }
            m.subMeshCount = tris.Count * 2;
            for (int i = 0; i < tris.Count; i++) { m.SetTriangles(tris[i], i); m.SetTriangles(tris[i], tris.Count + i); }
            m.bounds = src.bounds;
            m.UploadMeshData(true); // CPU 側のコピーは捨てる
            return m;
        }

        /// <summary>Humanoid の目が未割り当てのとき(EyeBone L/R などの独自ボーン)、頭の下の「eye」を含むボーンの平均位置を目とする。</summary>
        private static bool FindEyeBones(Transform head, out Vector3 average)
        {
            average = Vector3.zero;
            int n = 0;
            foreach (var t in head.GetComponentsInChildren<Transform>(true))
            {
                string name = t.name.ToLowerInvariant();
                if (t == head || !name.Contains("eye") || name.Contains("brow") || name.Contains("lash") || name.Contains("star")) continue;
                if (t.GetComponent<Renderer>() != null) continue; // メッシュのオブジェクトは除く
                average += t.position; n++;
            }
            if (n == 0) return false;
            average /= n;
            return true;
        }

        private static SkinnedMeshRenderer CopyRenderer(SkinnedMeshRenderer src, string name, Mesh mesh, Material[] mats)
        {
            var go = new GameObject(name) { layer = src.gameObject.layer }; // 髪と同じレイヤー(キャラだけを写すカメラでも、前髪が抜けない)
            go.transform.SetParent(src.transform, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.renderingLayerMask = src.renderingLayerMask;
            r.lightProbeUsage = src.lightProbeUsage;
            r.probeAnchor = src.probeAnchor;
            r.sharedMesh = mesh;
            r.bones = src.bones;
            r.rootBone = src.rootBone;
            r.localBounds = src.localBounds;
            r.updateWhenOffscreen = src.updateWhenOffscreen;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterials = mats;
            return r;
        }

        private void LateUpdate()
        {
            if (head == null) return;
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                if ((hairMoved || HairChanged()) && !Teleporting()) RebuildCopies();
            }
            Vector3 up = head.rotation * upInHead, forward = head.rotation * forwardInHead;
            float activeFlag = copies.Count > 0 ? 1f : 0f;
            var centerVec = new Vector4(head.position.x, head.position.y, head.position.z, activeFlag);
            float top = eyeHeight + hairlineAboveEyes, tip = eyeHeight + tipAboveEyes;
            float fadeStart = Mathf.Lerp(top, tip, opaquePortion); // 付け根から opaquePortion までは透けない
            var rangeVec = new Vector4(fadeStart, tip, halfWidth, eyeForward - 0.01f);
            var regionVec = new Vector4(top, 0f, 0f, 0f);
            // 不透明側にあとから入った値(影の色・焼いたマップなど)を前髪側へ写す。写さないと前髪の範囲の端で色が段になり、線に見える
            foreach (var (solid, tips, depth) in synced)
            {
                if (solid == null || tips == null || depth == null) continue;
                tips.CopyPropertiesFromMaterial(solid);
                depth.CopyPropertiesFromMaterial(solid);
                SetUpTips(tips, depth);
            }
            // 後方互換のためグローバルにも入れつつ、各キャラの Renderer ごとに MaterialPropertyBlock で個別に渡す(複数キャラ対応)
            Shader.SetGlobalVector(CenterId, centerVec);
            Shader.SetGlobalVector(UpId, up);
            Shader.SetGlobalVector(ForwardId, forward);
            Shader.SetGlobalVector(RangeId, rangeVec);
            Shader.SetGlobalVector(RegionId, regionVec);
            foreach (var (source, copy) in copies)
            {
                if (source == null || copy == null) continue;
                // 髪の揺れ(Renderer ごとの上書き値)と前髪透過の座標・ブレンドシェイプを写す
                source.GetPropertyBlock(block);
                block.SetVector(LocalCenterId, centerVec);
                block.SetVector(LocalUpId, up);
                block.SetVector(LocalForwardId, forward);
                block.SetVector(LocalRangeId, rangeVec);
                block.SetVector(LocalRegionId, regionVec);
                source.SetPropertyBlock(block);
                copy.SetPropertyBlock(block);
                int n = copy.sharedMesh.blendShapeCount;
                for (int i = 0; i < n; i++) copy.SetBlendShapeWeight(i, source.GetBlendShapeWeight(i));
                source.GetSharedMaterials(slots);
                // 前髪側は、元の髪が前髪の範囲を捨てているときだけ重ねる(捨てないマテリアルに替わったら、前髪まで元の髪が描く)
                copy.enabled = source.enabled && slots.Exists(m => m != null && m.HasProperty(FadeModeId) && m.GetFloat(FadeModeId) == 1f);
            }
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) return;
            Shader.SetGlobalVector(CenterId, Vector4.zero); // 透けを止める
            if (block == null) return;
            foreach (var (source, copy) in copies)
            {
                if (source != null)
                {
                    source.GetPropertyBlock(block);
                    block.SetVector(LocalCenterId, Vector4.zero);
                    source.SetPropertyBlock(block);
                }
                if (copy != null)
                {
                    copy.GetPropertyBlock(block);
                    block.SetVector(LocalCenterId, Vector4.zero);
                    copy.SetPropertyBlock(block);
                }
            }
        }

        private void OnDestroy()
        {
            ClearCopies();
            foreach (var r in checkedSources.Keys)
                if (r != null) r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => m != null && originals.TryGetValue(m, out var original) ? original : m);
            foreach (var m in originals.Keys) Destroy(m);
        }
    }
}
