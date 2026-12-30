using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using static GalaxyToon.Editor.GalaxyToonText;
using SourceKind = GalaxyToon.GalaxyToonConvert.SourceKind;

namespace GalaxyToon.Editor
{
    /// <summary>ほかのシェーダー(MToon・lilToon・UTS・URP Lit・Standard など)のマテリアルを GalaxyShader/Toon に移す。
    /// 部位(肌・顔・髪・服…)をマテリアル名から推測してプリセットを当て、その上に元の色・テクスチャ・影の境界・輪郭線などを写す。
    /// VRM のキャラは、選んで実行するだけで GalaxyToonFace・瞳と頬・なめらか法線・髪の影までまとめて設定できる。
    /// 既定では元のマテリアルは書き換えず、複製を作って Renderer に差し替える(VRM から取り込んだマテリアルは書き換えられないため)。</summary>
    public sealed class GalaxyToonMigrator : EditorWindow
    {

        /// <summary>部位 → 当てるプリセット名(0 は当てない)。</summary>
        private static readonly string[] PartPresets = { "", "肌", "顔", "髪", "服", "金属", "顔パーツ" };
        private static string[] PartNames => new[] { L("(当てない)", "(None)"), L("肌", "Skin"), L("顔", "Face"), L("髪", "Hair"), L("服", "Clothes"), L("金属", "Metal"), L("顔パーツ", "Face Parts") };
        private const int PartNone = 0, PartSkin = 1, PartFace = 2, PartHair = 3, PartCloth = 4, PartMetal = 5, PartFaceParts = 6;

        private sealed class Entry
        {
            public Material material;
            public SourceKind kind;
            public int part;
            public bool include = true;
            public readonly List<(Renderer renderer, int slot)> users = new List<(Renderer, int)>();
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<GameObject> roots = new List<GameObject>();
        private bool overwrite;
        private string folder = "", autoFolder = ""; // autoFolder: 自動で入れた保存先(手で変えていなければ、選び直したキャラに合わせ直す)
        private bool addFace = true, findEyes = true, bakeOutline = true, hairShadow = true;
        private Vector2 scroll;
        private string message;

        [MenuItem("Tools/GalaxyToon/GalaxyToon に移行 (MToon・lilToon・Lit など)", false, 0)]
        public static void Open()
        {
            var w = GetWindow<GalaxyToonMigrator>(L("GalaxyToon に移行", "Migrate to GalaxyToon"));
            w.Collect();
        }

        private void OnSelectionChange() { if (folder == autoFolder) folder = ""; Collect(); Repaint(); }

        // ---------------------------------------------------------------- 画面

        private void OnGUI()
        {
            titleContent.text = L("GalaxyToon に移行", "Migrate to GalaxyToon");
            EditorGUILayout.HelpBox(L(
                "ほかのシェーダー(MToon・lilToon・UTS・URP Lit・Standard など)のマテリアルを GalaxyShader/Toon に移します。\nヒエラルキーでキャラを選ぶか、Project でマテリアルを選んでください。部位はマテリアル名から推測し、プリセットを当ててから元の色・テクスチャ・影・輪郭線を写します。",
                "Migrates materials from other shaders (MToon, lilToon, UTS, URP Lit, Standard, etc.) to GalaxyShader/Toon.\nSelect a character in the Hierarchy or materials in the Project. The body part is guessed from the material name; a preset is applied, then the original colors, textures, shading, and outline are copied."), MessageType.Info);

            if (entries.Count == 0)
            {
                EditorGUILayout.HelpBox(L("移行するマテリアルがありません。キャラかマテリアルを選んでください。", "No materials to migrate. Select a character or materials."), MessageType.None);
                return;
            }

            // ---- マテリアルの一覧(含める・元のシェーダー・部位)
            EditorGUILayout.LabelField(L($"マテリアル ({entries.Count})", $"Materials ({entries.Count})"), EditorStyles.boldLabel);
            using (var sv = new EditorGUILayout.ScrollViewScope(scroll, GUILayout.MaxHeight(260f)))
            {
                scroll = sv.scrollPosition;
                foreach (Entry e in entries)
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(e.kind == SourceKind.GalaxyToon))
                            e.include = EditorGUILayout.Toggle(e.include && e.kind != SourceKind.GalaxyToon, GUILayout.Width(16f));
                        using (new EditorGUI.DisabledScope(true))
                            EditorGUILayout.ObjectField(e.material, typeof(Material), false, GUILayout.MinWidth(120f));
                        GUILayout.Label(KindName(e.kind), EditorStyles.miniLabel, GUILayout.Width(90f));
                        using (new EditorGUI.DisabledScope(e.kind == SourceKind.GalaxyToon))
                            e.part = EditorGUILayout.Popup(e.part, PartNames, GUILayout.Width(90f));
                    }
            }

            // ---- 保存のしかた
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(L("保存", "Output"), EditorStyles.boldLabel);
            overwrite = EditorGUILayout.Toggle(new GUIContent(L("元のマテリアルを書き換える", "Overwrite Original Materials"), L(
                "OFF(おすすめ): 複製を作って Renderer に差し替えます。元のマテリアルは残ります。\nON: 元のマテリアルのシェーダーを変えます。VRM などから取り込んだ、書き換えられないマテリアルは複製になります。",
                "OFF (recommended): creates copies and assigns them to the renderers. The originals are kept.\nON: changes the shader of the original materials. Read-only materials (imported from VRM, etc.) are copied instead.")), overwrite);
            using (new EditorGUI.DisabledScope(overwrite))
            using (new EditorGUILayout.HorizontalScope())
            {
                folder = EditorGUILayout.TextField(new GUIContent(L("保存先フォルダ", "Output Folder"), L("複製したマテリアルの保存先(Assets からのパス)。同じ名前があれば上書きします(GUID は保ちます)。", "Where copied materials are saved (path under Assets). Existing files with the same name are updated in place (GUIDs are kept).")), folder);
                if (GUILayout.Button(L("選ぶ", "Browse"), GUILayout.Width(52f)))
                {
                    string picked = EditorUtility.OpenFolderPanel(L("保存先フォルダ", "Output Folder"), "Assets", "");
                    if (!string.IsNullOrEmpty(picked) && picked.StartsWith(Application.dataPath)) folder = "Assets" + picked.Substring(Application.dataPath.Length);
                }
            }

            // ---- キャラのセットアップ
            using (new EditorGUI.DisabledScope(roots.Count == 0))
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.LabelField(L($"キャラのセットアップ ({roots.Count} 体)", $"Character Setup ({roots.Count})"), EditorStyles.boldLabel);
                addFace = EditorGUILayout.Toggle(new GUIContent(L("Galaxy Toon Face を付ける", "Add Galaxy Toon Face"), L("顔の陰影・SDF 顔影・髪の影が首の向きについてくるようにします。", "Makes face shading, SDF face shadows, and hair shadows follow the head.")), addFace);
                findEyes = EditorGUILayout.Toggle(new GUIContent(L("瞳と頬の位置を探す", "Find Eyes and Cheeks"), L("「瞳の範囲を探す」「頬の位置を探す」と同じ処理です。", "Same as \"Find Eye Range\" and \"Find Cheek Position\".")), findEyes);
                bakeOutline = EditorGUILayout.Toggle(new GUIContent(L("輪郭線のなめらか法線を焼く", "Bake Outline Normals"), L("角で輪郭線が割れないようにします。焼いたメッシュは OutlineNormals フォルダに保存され、元の FBX / VRM は変わりません。", "Prevents the outline from splitting at hard edges. Baked meshes are saved to an OutlineNormals folder; the original FBX / VRM is not changed.")), bakeOutline);
                hairShadow = EditorGUILayout.Toggle(new GUIContent(L("髪の影を設定する", "Set Up Hair Shadow"), L("髪に「髪の影を落とす」、顔と瞳に「髪の影を受ける」を当て、URP Renderer に髪の影の機能を追加します。", "Applies \"Cast Hair Shadow\" to hair and \"Receive Hair Shadow\" to the face and irises, and adds the hair shadow feature to the URP Renderer.")), hairShadow);
            }

            EditorGUILayout.Space(8f);
            int count = 0;
            foreach (Entry e in entries) if (e.include && e.kind != SourceKind.GalaxyToon) count++;
            using (new EditorGUI.DisabledScope(count == 0))
                if (GUILayout.Button(L($"移行する ({count} 個)", $"Migrate ({count})"), GUILayout.Height(30f))) Run();
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
        }

        private static string KindName(SourceKind k)
        {
            switch (k)
            {
                case SourceKind.MToon: return "MToon (VRM 0.x)";
                case SourceKind.MToon10: return "MToon (VRM 1.0)";
                case SourceKind.LilToon: return "lilToon";
                case SourceKind.Uts: return "UTS";
                case SourceKind.UrpLit: return "URP Lit";
                case SourceKind.UrpUnlit: return "URP Unlit";
                case SourceKind.Standard: return "Standard";
                case SourceKind.GalaxyToon: return L("移行済み", "Done");
                default: return L("その他", "Other");
            }
        }

        // ---------------------------------------------------------------- 選択からマテリアルを集める

        private void Collect()
        {
            var old = new Dictionary<Material, Entry>();
            foreach (Entry e in entries) old[e.material] = e;
            entries.Clear();
            roots.Clear();
            var byMaterial = new Dictionary<Material, Entry>();

            Entry Add(Material m, string rendererName)
            {
                if (m == null) return null;
                if (!byMaterial.TryGetValue(m, out Entry e))
                {
                    e = new Entry { material = m, kind = Detect(m) };
                    e.part = GuessPart(m.name);
                    if (e.part == PartNone && rendererName != null) e.part = GuessPart(rendererName);
                    if (old.TryGetValue(m, out Entry prev)) { e.include = prev.include; e.part = prev.part; } // 手で変えた部位は保つ
                    byMaterial[m] = e;
                    entries.Add(e);
                }
                return e;
            }

            foreach (GameObject go in Selection.gameObjects)
            {
                if (EditorUtility.IsPersistent(go)) continue; // Project のプレハブは対象外(シーンに置いて実行)
                GameObject root = CharacterRoot(go);
                if (!roots.Contains(root)) roots.Add(root);
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) Add(mats[i], r.name)?.users.Add((r, i));
                }
            }
            foreach (Object o in Selection.objects) if (o is Material m) Add(m, null);

            if (string.IsNullOrEmpty(folder)) folder = autoFolder = DefaultFolder();
            message = null;
        }

        private static GameObject CharacterRoot(GameObject go)
        {
            Animator a = go.GetComponentInParent<Animator>(true);
            return a != null ? a.gameObject : go.transform.root.gameObject;
        }

        private string DefaultFolder()
        {
            foreach (GameObject root in roots)
            {
                string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
                if (!string.IsNullOrEmpty(prefab) && prefab.StartsWith("Assets/")) return Path.GetDirectoryName(prefab).Replace('\\', '/') + "/GalaxyToon";
            }
            foreach (Entry e in entries)
            {
                string path = AssetDatabase.GetAssetPath(e.material);
                if (path.StartsWith("Assets/")) return Path.GetDirectoryName(path).Replace('\\', '/') + "/GalaxyToon";
            }
            return "Assets/GalaxyToonMigrated";
        }



        public static SourceKind Detect(Material m) => GalaxyToonConvert.Detect(m);
        public static int GuessPart(string name) => GalaxyToonConvert.GuessPart(name);
        public static Material Convert(Material src, SourceKind kind, string preset, bool hairShadow, List<string> notes) => GalaxyToonConvert.Convert(src, kind, preset, hairShadow, notes);

        // ---------------------------------------------------------------- 移行

        private void Run()
        {
            Shader toon = Shader.Find("GalaxyShader/Toon");
            if (toon == null) { message = L("GalaxyShader/Toon が見つかりません。", "GalaxyShader/Toon was not found."); return; }
            if (!folder.StartsWith("Assets")) { message = L("保存先フォルダは Assets の中にしてください。", "The output folder must be inside Assets."); return; }

            Undo.SetCurrentGroupName(L("GalaxyToon に移行", "Migrate to GalaxyToon"));
            int group = Undo.GetCurrentGroup();
            var log = new StringBuilder();
            var usedPaths = new HashSet<string>();
            foreach (Entry e in entries) if (e.include && e.kind != SourceKind.GalaxyToon) usedPaths.Add(AssetDatabase.GetAssetPath(e.material)); // 元のマテリアルがある場所を保存先にしても、元を上書きしない
            int migrated = 0;
            bool anyHair = false;

            try
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    Entry e = entries[i];
                    if (!e.include || e.kind == SourceKind.GalaxyToon) continue;
                    EditorUtility.DisplayProgressBar(L("GalaxyToon に移行", "Migrate to GalaxyToon"), e.material.name, (float)i / entries.Count);

                    var notes = new List<string>();
                    Material fresh = Convert(e.material, e.kind, PartPresets[e.part], hairShadow, notes);
                    anyHair |= e.part == PartHair;

                    Material target;
                    if (overwrite && CanEdit(e.material))
                    {
                        target = e.material;
                        Undo.RecordObject(target, "GalaxyToon に移行");
                        fresh.name = target.name;
                        EditorUtility.CopySerialized(fresh, target);
                    }
                    else
                    {
                        target = SaveCopy(fresh, folder, usedPaths);
                        foreach (var (r, slot) in e.users)
                        {
                            if (r == null) continue;
                            Undo.RecordObject(r, "GalaxyToon に移行");
                            Material[] mats = r.sharedMaterials;
                            if (slot < mats.Length) { mats[slot] = target; r.sharedMaterials = mats; }
                            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                        }
                    }
                    Object.DestroyImmediate(fresh);
                    EditorUtility.SetDirty(target);
                    migrated++;
                    log.AppendLine($"  {e.material.name} ({KindName(e.kind)}{(e.part > 0 ? " / " + PartNames[e.part] : "")}) → {AssetDatabase.GetAssetPath(target)}{(notes.Count > 0 ? "\n      " + string.Join("\n      ", notes) : "")}");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.SaveAssets();

            // ---- キャラのセットアップ(差し替え後のマテリアルに対して)
            foreach (GameObject root in roots)
            {
                if (root == null) continue;
                if (addFace && root.GetComponent<GalaxyToonFace>() == null) Undo.AddComponent<GalaxyToonFace>(root);
                if (findEyes) FindEyesAndCheeks(root, log);
                if (bakeOutline)
                {
                    int baked = GalaxyToonOutlineNormalBaker.Bake(root, folder + "/OutlineNormals");
                    log.AppendLine(L($"  輪郭線: {root.name} の {baked} 個のメッシュになめらか法線を焼きました", $"  Outline: baked smooth normals into {baked} mesh(es) of {root.name}"));
                }
            }
            if (hairShadow && anyHair) GalaxyToonTools.EnableHairShadow();
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(group);

            message = L($"{migrated} 個のマテリアルを移行しました。詳しくは Console を見てください。", $"Migrated {migrated} material(s). See the Console for details.");
            Debug.Log(L("[GalaxyToon 移行]\n", "[GalaxyToon Migration]\n") + log);
            string done = message;
            Collect(); // 一覧を移行後の状態にする(message が消えるので戻す)
            message = done;
        }

        private static bool CanEdit(Material m)
        {
            string path = AssetDatabase.GetAssetPath(m);
            return path.StartsWith("Assets/") && path.EndsWith(".mat") && AssetDatabase.IsMainAsset(m);
        }

        /// <summary>保存先に .mat として保存する。同じ名前があれば中身を入れ替える(GUID を保つので、ほかからの参照が切れない)。</summary>
        private static Material SaveCopy(Material fresh, string folder, HashSet<string> usedPaths)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = "Assets";
                foreach (string part in folder.Substring("Assets".Length).Split('/'))
                {
                    if (string.IsNullOrEmpty(part)) continue;
                    if (!AssetDatabase.IsValidFolder(parent + "/" + part)) AssetDatabase.CreateFolder(parent, part);
                    parent += "/" + part;
                }
            }
            string name = fresh.name;
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            string path = $"{folder}/{name}.mat";
            for (int i = 2; usedPaths.Contains(path); i++) path = $"{folder}/{name}_{i}.mat"; // 同じ名前の別マテリアル
            usedPaths.Add(path);

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null) { var copy = new Material(fresh) { name = fresh.name }; AssetDatabase.CreateAsset(copy, path); return copy; }
            Undo.RecordObject(existing, "GalaxyToon に移行");
            fresh.name = existing.name;
            EditorUtility.CopySerialized(fresh, existing);
            return existing;
        }

        private static void FindEyesAndCheeks(GameObject root, StringBuilder log)
        {
            foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (GalaxyToonEyeFinder.TryFind(smr, out Material face, out Vector4 r1, out Vector4 r2) && face.shader.name == "GalaxyShader/Toon")
                {
                    Undo.RecordObject(face, "瞳の範囲");
                    face.SetVector("_EyeRect1", r1); face.SetVector("_EyeRect2", r2);
                    face.SetFloat("_UseEye", 1f);
                    GalaxyToonGUI.Apply(face);
                    log.AppendLine(L($"  瞳: {face.name} に範囲を入れました", $"  Eyes: set the iris range on {face.name}"));
                }
                if (GalaxyToonEyeFinder.TryFindCheeks(smr, out Material skin, out Vector4 uv, out float size) && skin.shader.name == "GalaxyShader/Toon")
                {
                    Undo.RecordObject(skin, "頬の位置");
                    skin.SetVector("_BlushUV", uv); skin.SetFloat("_BlushSize", size);
                    EditorUtility.SetDirty(skin);
                    log.AppendLine(L($"  頬: {skin.name} に位置を入れました", $"  Cheeks: set the cheek position on {skin.name}"));
                }
            }
        }

        // ---------------------------------------------------------------- 値の写し方
    }
}
