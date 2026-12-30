using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static GalaxyToon.Editor.GalaxyToonText;
using static GalaxyToon.GalaxyToonMaterial;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GalaxyToon.Tests.Editor")] // テストから見出しの一覧を読む

namespace GalaxyToon.Editor
{
    /// <summary>GalaxyShader/Toon の Inspector。一番上に「描画モード」「描画する面」「プリセット」、その下を折りたためる見出しに分けて並べる(開閉は記録)。
    /// 描画モードを選ぶだけでブレンド・ZWrite・描画順・使うパスが揃い、テクスチャを入れるだけでノーマルマップ・ランプ・レイヤーが有効になる。</summary>
    public sealed class GalaxyToonGUI : ShaderGUI
    {
        public enum RenderMode { Opaque = 0, Cutout = 1, Transparent = 2 }

        // 表示の文字は言語(GalaxyToonText)で変わるので、毎回作る
        private static GUIContent ModeLabel => new GUIContent(L("描画モード", "Render Mode"), L(
            "不透明: ふつうの面。\n切り抜き: テクスチャの透明部分を切り抜く(髪の毛先・レース・網など)。\n半透明: 透けて重なる(ガラス・頬染め・涙など)。半透明では輪郭線と影を落とすのを止めます。",
            "Opaque: a normal surface.\nCutout: cuts out transparent parts of the texture (hair tips, lace, mesh, etc.).\nTransparent: see-through and layered (glass, blush, tears, etc.). Transparent disables the outline and shadow casting."));
        private static string[] ModeNames => new[] { L("不透明", "Opaque"), L("切り抜き", "Cutout"), L("半透明", "Transparent") };
        private static GUIContent CullLabel => new GUIContent(L("描画する面", "Render Face"), L(
            "両面: 表も裏も描く(髪・スカート・薄い布)。\n表だけ: ふつうのモデル(軽い)。\n裏だけ: 特殊な用途(内側から見る球など)。",
            "Both: draws front and back (hair, skirts, thin cloth).\nFront: normal models (cheaper).\nBack: special uses (spheres seen from inside, etc.)."));
        private static string[] CullNames => new[] { L("両面", "Both"), L("裏だけ", "Back"), L("表だけ", "Front") }; // CullMode の値の順(Off=0, Front=1, Back=2)



        internal static (string title, string[] props)[] Sections => GalaxyToonMaterial.Sections;

        private static GUIStyle logoStyle;

        public override void OnGUI(MaterialEditor editor, MaterialProperty[] props)
        {
            // 小さなロゴ(右上)
            logoStyle ??= new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0.45f, 0.65f, 0.35f) } };
            using (new EditorGUILayout.HorizontalScope())
            {
                // 表示言語(既定は日本語)。選択は EditorPrefs に記憶
                int language = EditorGUILayout.Popup(English ? 1 : 0, LanguageNames, GUILayout.Width(80f));
                English = language == 1;
                GUILayout.Label("GalaxyToon  Author: @matechagame", logoStyle);
            }

            EditorGUI.BeginChangeCheck();

            // ---- 見比べ: シェーダー ON/OFF(全マテリアル共通。Ctrl+Shift+T でも切り替え)
            bool off = GalaxyToonTools.ShaderOff;
            Color offButtonBg = GUI.backgroundColor;
            if (off) GUI.backgroundColor = new Color(1f, 0.6f, 0.5f);
            if (GUILayout.Button(new GUIContent(off ? L("シェーダー OFF 中 (URP Lit で表示) — 押すと ON", "Shader OFF (shown with URP Lit) — click to turn ON") : L("シェーダー ON — 押すと OFF (URP Lit で見比べ)", "Shader ON — click to turn OFF (compare with URP Lit)"),
                L("GalaxyToon の全マテリアルを、同じテクスチャのまま URP 標準の Lit で描いて見比べます。マテリアルは変わりません。Ctrl+Shift+T", "Draws every GalaxyToon material with the standard URP Lit using the same textures, for comparison. Materials are not changed. Ctrl+Shift+T")), EditorStyles.miniButton))
                GalaxyToonTools.ToggleShaderOff();
            GUI.backgroundColor = offButtonBg;
            EditorGUILayout.Space(2f);

            // ---- 描画モード・描画する面・切り抜きのしきい値
            MaterialProperty mode = FindProperty("_RenderMode", props);
            EditorGUI.showMixedValue = mode.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.Popup(ModeLabel, (int)mode.floatValue, ModeNames);
            if (EditorGUI.EndChangeCheck()) { editor.RegisterPropertyChangeUndo("描画モード"); mode.floatValue = picked; }
            MaterialProperty cull = FindProperty("_Cull", props);
            EditorGUI.showMixedValue = cull.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int cullPicked = EditorGUILayout.Popup(CullLabel, (int)cull.floatValue, CullNames);
            if (EditorGUI.EndChangeCheck()) { editor.RegisterPropertyChangeUndo("描画する面"); cull.floatValue = cullPicked; }
            EditorGUI.showMixedValue = false;
            if ((RenderMode)(int)mode.floatValue == RenderMode.Cutout) editor.ShaderProperty(FindProperty("_Cutoff", props), L("切り抜きのしきい値", "Alpha Cutoff"));
            editor.ShaderProperty(FindProperty("_QueueOffset", props), new GUIContent(L("描画順のずらし", "Render Queue Offset"), L("同じ面に重ねた文字・デカール・ステッカーは +1 にすると、下の面より後に描かれて消えなくなります。", "Set text, decals, or stickers layered on the same surface to +1 so they draw after the surface below and don't disappear.")));

            // ---- プリセット(折りたためる): 押すと、その部位らしい値をまとめて入れる(テクスチャ・色・描画モードは変えない)
            bool presetsOpen = EditorPrefs.GetBool(PresetsFoldKey, true);
            bool presetsNext = EditorGUILayout.Foldout(presetsOpen, L("プリセット", "Presets"), true, EditorStyles.foldoutHeader);
            if (presetsNext != presetsOpen) EditorPrefs.SetBool(PresetsFoldKey, presetsNext);
            if (presetsNext)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    PresetRow(editor, new GUIContent(L("キャラ", "Character"), L("部位に合った影・リム・輪郭線などの値をまとめて入れます。テクスチャ・メインカラー・描画モードは変えません。", "Sets shadow, rim, outline, and other values suited to each body part. Textures, main color, and render mode are not changed.")), Presets);
                    PresetRow(editor, new GUIContent(L("キャラの質感", "Character Surfaces"), L("顔・髪・瞳・装甲のマテリアルごとに選びます。地色はメインカラーとテクスチャで指定します。", "Select a surface for each material. Set its base hue with the main color or texture.")), CharacterSurfacePresets);
                    PresetRow(editor, new GUIContent(L("背景", "Environment"), L("建物・小物向け。シーンのライト・環境光・影を受け、金属・つや・映り込みを素材らしく入れます。輪郭線は付けません。", "For buildings and props. Receives scene lights, ambient light, and shadows, and sets metallic, smoothness, and reflection to match the material. No outline.")), EnvironmentPresets);
                    PresetRow(editor, new GUIContent(L("肌・服の質感", "Skin / Cloth Surface"), L("肌の汗・濡れ・液体と、服の素材感(柔らかい布、ラテックス、革)。影やハイライトなど今の値の上に、質感だけ上書きします。", "Sweat, wetness, and liquid on skin, and cloth materials (soft fabric, latex, leather). Overwrites only the surface look on top of the current shadow and highlight values.")), SurfacePresets);
                    PresetRow(editor, new GUIContent(L("追加 (今の設定に足す)", "Add (on top of current)"), L("ほかの値は変えず、濡れ・汗・液体・汚れ・演出だけを足します。重ねて押せます(汗 + ウェット など)。", "Adds only wetness, sweat, liquid, dirt, or effects without changing other values. Can be stacked (Sweat + Wet, etc.).")), AdditivePresets);
                    PresetRow(editor, new GUIContent(L("キャラの仕上げ", "Character Finish"), L("髪の影・瞳・ラメ・近づくと透けるなど、キャラの見栄えを上げる機能を足します(ほかの値は変えない)。", "Adds features that polish the character, such as hair shadow, eyes, glitter, and fade when close (other values are not changed).")), FinishPresets);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PrefixLabel(new GUIContent(L("リセット", "Reset")));
                        if (GUILayout.Button(new GUIContent(L("基本以外リセット", "Reset All but Basic"), L("「基本」の項目(メインテクスチャ・メインカラー・立体感など)と描画モード・描画する面はそのまま、ほかの項目を全部初期値に戻す(影のランプ・マットキャップ・マスクなど、ほかのテクスチャも外れる)。", "Keeps the Basic section (main texture, main color, normal maps), render mode, and render face, and resets everything else to defaults (other textures such as ramps, MatCaps, and masks are removed).")), EditorStyles.miniButton))
                            foreach (Object t in editor.targets) { Undo.RecordObject(t, "基本以外リセット"); ResetExceptBase((Material)t); }
                    }
                }
            }
            // ---- 検索・アコーディオン・全部開く/閉じる
            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(L("テクスチャの見比べ", "Compare Textures"), L("各テクスチャの右の「オフ」で、選び直さずに有り/無しを切り替えられます(外している間も参照は保持)。", "Use Off next to each texture to toggle it without reassigning it (the reference is kept while it is off).")), GUILayout.Width(110f));
                if (GUILayout.Button(new GUIContent(L("全部オフ", "All Off"), L("入っているテクスチャを全部いったん外す(参照は保持)。", "Temporarily removes all assigned textures (references are kept).")), EditorStyles.miniButtonLeft, GUILayout.Width(60f)))
                    foreach (Object t in editor.targets) SetAllTextures((Material)t, false);
                if (GUILayout.Button(new GUIContent(L("全部戻す", "All On"), L("外していたテクスチャを全部戻す。", "Restores all removed textures.")), EditorStyles.miniButtonRight, GUILayout.Width(60f)))
                    foreach (Object t in editor.targets) SetAllTextures((Material)t, true);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                search = EditorGUILayout.TextField(search ?? "", EditorStyles.toolbarSearchField);
                bool accordion = EditorPrefs.GetBool(AccordionKey, true);
                bool next = GUILayout.Toggle(accordion, new GUIContent(L("1つずつ開く", "One at a Time"), L("ON: 見出しを開くと、ほかの見出しは自動で閉じる(アコーディオン)。", "ON: opening a section closes the others (accordion).")), EditorStyles.miniButton, GUILayout.Width(72f));
                if (next != accordion) EditorPrefs.SetBool(AccordionKey, next);
                using (new EditorGUI.DisabledScope(next))
                    if (GUILayout.Button(L("全部開く", "Expand"), EditorStyles.miniButtonLeft, GUILayout.Width(56f))) SetAll(true);
                if (GUILayout.Button(L("全部閉じる", "Collapse"), EditorStyles.miniButtonRight, GUILayout.Width(60f))) SetAll(false);
                GUILayout.Space(8f);
                if (GUILayout.Button(new GUIContent(L("全て初期化", "Reset All"), L("テクスチャ・描画モードも含めて、このマテリアルの全項目をシェーダの初期値に戻す(確認あり)。", "Resets every property of this material to the shader defaults, including textures and render mode (asks first).")), EditorStyles.miniButton, GUILayout.Width(64f))
                    && EditorUtility.DisplayDialog(L("全て初期化", "Reset All"), L("テクスチャ・描画モードも含めて、全項目を初期値に戻します。よろしいですか？", "Reset every property to its default, including textures and render mode?"), L("初期化", "Reset"), L("キャンセル", "Cancel")))
                    foreach (Object t in editor.targets) { Undo.RecordObject(t, "全て初期化"); ResetAll((Material)t); }
            }

            // ---- 見出しごと(箱で区切る)。検索中は、名前に検索語を含む項目だけを見出しごとに出す
            var shown = new System.Collections.Generic.HashSet<string> { "_RenderMode", "_Cull", "_Cutoff", "_QueueOffset" };
            var sections = new System.Collections.Generic.List<(string, string[])>(Sections);
            var otherNames = new System.Collections.Generic.List<string>();
            foreach (var (_, names) in Sections) foreach (string n in names) shown.Add(n);
            foreach (MaterialProperty p in props) if (!shown.Contains(p.name) && (p.propertyFlags & ShaderPropertyFlags.HideInInspector) == 0) otherNames.Add(p.name);
            if (otherNames.Count > 0) sections.Add(("その他", otherNames.ToArray()));

            bool searching = !string.IsNullOrWhiteSpace(search);
            int hits = 0;
            foreach (var (title, names) in sections)
            {
                var visible = new System.Collections.Generic.List<MaterialProperty>();
                foreach (string n in names)
                {
                    MaterialProperty p = FindProperty(n, props, false);
                    if (p == null || ((p.propertyFlags & ShaderPropertyFlags.HideInInspector) != 0 && !n.StartsWith("_Stencil"))) continue;
                    if (searching && !Matches(search, p.displayName, Property(p), p.name, title, Section(title))) continue;
                    visible.Add(p);
                }
                if (visible.Count == 0) continue;
                hits += visible.Count;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    bool inUse = SectionInUse((Material)editor.target, title);
                    string header = inUse ? Section(title) + L("  ● 使用中", "  ● In use") : Section(title);
                    if (searching) GUILayout.Label(header, EditorStyles.boldLabel);
                    else if (!Foldout(title, header, title == "基本(色・立体感)", inUse)) continue;
                    EditorGUI.indentLevel++;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button(new GUIContent(L("この項目を初期化", "Reset Section"), L($"「{title}」の項目だけを初期値に戻す(確認あり)。", $"Resets only the \"{Section(title)}\" properties to defaults (asks first).")), EditorStyles.miniButton, GUILayout.Width(110f))
                            && EditorUtility.DisplayDialog(L("項目を初期化", "Reset Section"), L($"「{title}」の項目を初期値に戻します。よろしいですか？", $"Reset the \"{Section(title)}\" properties to defaults?"), L("初期化", "Reset"), L("キャンセル", "Cancel")))
                            foreach (Object t in editor.targets) { Undo.RecordObject(t, title + " を初期化"); ResetProperties((Material)t, names); }
                    }
                    if (title.StartsWith("ステンシル")) StencilButtons(editor);
                    Shader shader = ((Material)editor.target).shader;
                    foreach (MaterialProperty p in visible)
                    {
                        Color prevBg = GUI.backgroundColor;
                        if (IsInUse(shader, p)) GUI.backgroundColor = InUseColor; // 初期値と違う = 効いている項目を着色(色は「表示の設定」)
                        if (p.propertyType == ShaderPropertyType.Texture) TextureRow(editor, p, props);
                        else editor.ShaderProperty(p, Property(p));
                        GUI.backgroundColor = prevBg;
                    }
                    EditorGUI.indentLevel--;
                }
            }
            if (searching && hits == 0) EditorGUILayout.HelpBox(L($"「{search}」に合う項目はありません。", $"No properties match \"{search}\"."), MessageType.None);

            EditorGUILayout.Space(6f);
            using (new EditorGUI.DisabledScope(true)) editor.RenderQueueField(); // 描画順は Apply が描画モードと「描画順のずらし」から決め直すので、表示だけ
            DisplaySettings();
            if (EditorGUI.EndChangeCheck()) foreach (Object target in editor.targets) Apply((Material)target); // モード・キーワードを揃える
        }

        private string search;
        private const string AccordionKey = "GalaxyToonGUI.Accordion";

        // ---- テクスチャの有り/無しの見比べ: 「オフ」でテクスチャを隠し枠(_X_Stash)へ退避し、もう一度押すと戻す
        private static string StashName(string texture) => texture + "_Stash";

        private static bool IsTextureOff(Material m, string texture) => m.HasProperty(StashName(texture)) && m.GetTexture(StashName(texture)) != null;

        /// <summary>on=false でテクスチャを退避して外す、on=true で戻す。</summary>
        public static void SetTextureOn(Material m, string texture, bool on)
        {
            string stash = StashName(texture);
            if (!m.HasProperty(stash)) return;
            if (!on && m.GetTexture(texture) != null && m.GetTexture(stash) == null) { m.SetTexture(stash, m.GetTexture(texture)); m.SetTexture(texture, null); }
            else if (on && m.GetTexture(stash) != null) { m.SetTexture(texture, m.GetTexture(stash)); m.SetTexture(stash, null); }
            Apply(m); // テクスチャで決まる機能(ノーマル・レイヤーなど)を合わせる
            EditorUtility.SetDirty(m);
        }

        public static void SetAllTextures(Material m, bool on)
        {
            Undo.RecordObject(m, on ? "テクスチャを全部戻す" : "テクスチャを全部オフ");
            Shader s = m.shader;
            for (int i = 0; i < s.GetPropertyCount(); i++)
                if (s.GetPropertyType(i) == ShaderPropertyType.Texture && !s.GetPropertyName(i).EndsWith("_Stash")) SetTextureOn(m, s.GetPropertyName(i), on);
        }

        private static void TextureRow(MaterialEditor editor, MaterialProperty p, MaterialProperty[] props)
        {
            var first = (Material)editor.target;
            bool off = IsTextureOff(first, p.name);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(off))
                    editor.ShaderProperty(p, off ? Property(p) + L(" (オフ中)", " (off)") : Property(p));
                bool hasAny = off || p.textureValue != null;
                using (new EditorGUI.DisabledScope(!hasAny))
                    if (GUILayout.Button(new GUIContent(off ? L("戻す", "On") : L("オフ", "Off"), L("テクスチャを選び直さずに、有り/無しを見比べる。", "Compare with and without the texture without reassigning it.")), EditorStyles.miniButton, GUILayout.Width(40f)))
                        foreach (Object t in editor.targets) { Undo.RecordObject(t, "テクスチャ " + (off ? "戻す" : "オフ")); SetTextureOn((Material)t, p.name, off); }
            }
        }

        /// <summary>ステンシルの決まった組み合わせ。瞳・眉を「書き込む」、髪を「透かす」にすると、髪の上から瞳が見える(髪の描画順を1つ後ろにする)。</summary>
        private static void StencilButtons(MaterialEditor editor)
        {
            EditorGUILayout.HelpBox(L("瞳・眉のマテリアルで「書き込む」、髪のマテリアルで「透かす」を押すと、髪の上から瞳が見えます。", "Press Write on the eye and eyebrow materials and See Through on the hair material to show the eyes over the hair."), MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent(L("書き込む (瞳・眉)", "Write (Eyes, Brows)"), L("ステンシル 1 を書き込む。描画順はそのまま。", "Writes stencil 1. The render queue is unchanged.")), EditorStyles.miniButtonLeft))
                    foreach (Object t in editor.targets) SetStencil((Material)t, 1, CompareFunction.Always, StencilOp.Replace, RenderQueue.Geometry);
                if (GUILayout.Button(new GUIContent(L("透かす (髪)", "See Through (Hair)"), L("ステンシル 1 の所は描かない。描画順を瞳の後(Geometry+1)にする。", "Does not draw where stencil is 1. Moves the render queue after the eyes (Geometry+1).")), EditorStyles.miniButtonMid))
                    foreach (Object t in editor.targets) SetStencil((Material)t, 1, CompareFunction.NotEqual, StencilOp.Keep, RenderQueue.Geometry + 1);
                if (GUILayout.Button(new GUIContent(L("使わない", "Off"), L("ステンシルを無効に戻す。", "Turns the stencil off.")), EditorStyles.miniButtonRight))
                    foreach (Object t in editor.targets) SetStencil((Material)t, 0, CompareFunction.Always, StencilOp.Keep, RenderQueue.Geometry);
            }
        }

        private static void SetStencil(Material m, int reference, CompareFunction comp, StencilOp pass, RenderQueue queue)
        {
            Undo.RecordObject(m, "ステンシル");
            m.SetFloat("_StencilRef", reference);
            m.SetFloat("_StencilComp", (float)comp);
            m.SetFloat("_StencilPass", (float)pass);
            m.SetFloat("_StencilFail", (float)StencilOp.Keep);
            m.SetFloat("_StencilZFail", (float)StencilOp.Keep);
            if (m.GetFloat("_RenderMode") < 1.5f) m.renderQueue = (int)queue; // 半透明は描画順を変えない
            EditorUtility.SetDirty(m);
        }
        private static string FoldKey(string title) => "GalaxyToonGUI.Fold." + title;

        // ---- 表示の設定(色は EditorPrefs に記憶。Inspector 下部の「表示の設定」で変更)
        private const string HeaderColorKey = "GalaxyToonGUI.HeaderInUseColor";
        private const string InUseColorKey = "GalaxyToonGUI.ItemInUseColor";
        private static readonly Color DefaultHeaderColor = new Color(1f, 0.95f, 0.55f, 0.45f);
        private static readonly Color DefaultInUseColor = new Color(0.72f, 1f, 0.72f);
        private static Color HeaderInUseColor => LoadColor(HeaderColorKey, DefaultHeaderColor);
        private static Color InUseColor => LoadColor(InUseColorKey, DefaultInUseColor);

        private static Color LoadColor(string key, Color fallback) =>
            ColorUtility.TryParseHtmlString("#" + EditorPrefs.GetString(key, ""), out Color c) ? c : fallback;

        private static void SaveColor(string key, Color c) => EditorPrefs.SetString(key, ColorUtility.ToHtmlStringRGBA(c));

        private static void DisplaySettings()
        {
            EditorGUILayout.Space(4f);
            bool open = EditorPrefs.GetBool(FoldKey("表示の設定"), false);
            bool next = EditorGUILayout.Foldout(open, L("表示の設定", "Display Settings"), true, EditorStyles.foldoutHeader);
            if (next != open) EditorPrefs.SetBool(FoldKey("表示の設定"), next);
            if (!next) return;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUI.BeginChangeCheck();
                Color header = EditorGUILayout.ColorField(new GUIContent(L("使用中の見出しの背景", "In-use Section Background"), L("機能が効いている見出し(折りたたみの行)の背景色。", "Background color of section headers whose feature is active.")), HeaderInUseColor);
                Color item = EditorGUILayout.ColorField(new GUIContent(L("使用中の項目の色", "In-use Property Color"), L("初期値と違う(効いている)項目の入力欄の色。", "Color of fields whose value differs from the default (active).")), InUseColor);
                if (EditorGUI.EndChangeCheck()) { SaveColor(HeaderColorKey, header); SaveColor(InUseColorKey, item); }
                if (GUILayout.Button(L("色を初期値に戻す", "Reset Colors"), EditorStyles.miniButton, GUILayout.Width(120f))) { EditorPrefs.DeleteKey(HeaderColorKey); EditorPrefs.DeleteKey(InUseColorKey); }
            }
        }

        /// <summary>指定した項目(とその退避枠)だけをシェーダの初期値に戻す。</summary>
        public static void ResetProperties(Material m, IEnumerable<string> names)
        {
            Shader s = m.shader;
            foreach (string name in names)
                foreach (string n in new[] { name, StashName(name) })
                {
                    int i = s.FindPropertyIndex(n);
                    if (i < 0) continue;
                    switch (s.GetPropertyType(i))
                    {
                        case ShaderPropertyType.Texture: m.SetTexture(n, null); break;
                        case ShaderPropertyType.Color: m.SetColor(n, (Color)s.GetPropertyDefaultVectorValue(i)); break;
                        case ShaderPropertyType.Vector: m.SetVector(n, s.GetPropertyDefaultVectorValue(i)); break;
                        default: m.SetFloat(n, s.GetPropertyDefaultFloatValue(i)); break;
                    }
                }
            Apply(m);
            EditorUtility.SetDirty(m);
        }

        /// <summary>全項目(テクスチャ・描画モード含む)をシェーダの初期値に戻す。</summary>
        public static void ResetAll(Material m)
        {
            var all = new List<string>();
            for (int i = 0; i < m.shader.GetPropertyCount(); i++) all.Add(m.shader.GetPropertyName(i));
            ResetProperties(m, all);
            m.renderQueue = -1;
            Apply(m);
        }

        /// <summary>「基本」(テクスチャ・色・立体感)と描画モード・描画する面以外を、シェーダの初期値に戻す。</summary>
        public static void ResetExceptBase(Material m)
        {
            var keep = new HashSet<string> { "_RenderMode", "_Cull", "_Cutoff", "_QueueOffset", "_SrcBlend", "_DstBlend", "_ZWrite", "_AlphaClip" };
            foreach (var (title, names) in Sections) if (title.StartsWith("基本")) foreach (string n in names) keep.Add(n);
            Shader s = m.shader;
            for (int i = 0; i < s.GetPropertyCount(); i++)
            {
                string n = s.GetPropertyName(i);
                if (keep.Contains(n) || n.EndsWith("_Stash") && keep.Contains(n.Substring(0, n.Length - "_Stash".Length))) continue;
                switch (s.GetPropertyType(i))
                {
                    case ShaderPropertyType.Texture: m.SetTexture(n, null); break;
                    case ShaderPropertyType.Color: m.SetColor(n, (Color)s.GetPropertyDefaultVectorValue(i)); break;
                    case ShaderPropertyType.Vector: m.SetVector(n, s.GetPropertyDefaultVectorValue(i)); break;
                    default: m.SetFloat(n, s.GetPropertyDefaultFloatValue(i)); break;
                }
            }
            Apply(m);
            EditorUtility.SetDirty(m);
        }

        /// <summary>値が初期値と違う(= 効いている)か。テクスチャは入っていれば使用中。</summary>
        public static bool IsInUse(Shader shader, MaterialProperty p)
        {
            int i = shader.FindPropertyIndex(p.name);
            if (i < 0) return false;
            switch (p.propertyType)
            {
                case ShaderPropertyType.Texture: return p.textureValue != null;
                case ShaderPropertyType.Color: return p.colorValue != (Color)shader.GetPropertyDefaultVectorValue(i);
                case ShaderPropertyType.Vector: return p.vectorValue != shader.GetPropertyDefaultVectorValue(i);
                default: return !Mathf.Approximately(p.floatValue, shader.GetPropertyDefaultFloatValue(i));
            }
        }



        public static bool SectionInUse(Material m, string title) => GalaxyToonMaterial.SectionInUse(m, title);

        /// <summary>見出し(折りたたみ)。アコーディオンが ON なら、開いたときにほかを閉じる。</summary>
        private static bool Foldout(string title, string header, bool defaultOpen, bool inUse = false)
        {
            bool open = EditorPrefs.GetBool(FoldKey(title), defaultOpen);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.foldoutHeader);
            if (inUse) EditorGUI.DrawRect(rect, HeaderInUseColor); // 使用中の見出しは背景を着色(色は「表示の設定」)
            bool next = EditorGUI.Foldout(rect, open, header, true, EditorStyles.foldoutHeader);
            if (next != open)
            {
                if (next && EditorPrefs.GetBool(AccordionKey, true)) SetAll(false);
                EditorPrefs.SetBool(FoldKey(title), next);
            }
            return next;
        }

        private static void SetAll(bool open)
        {
            foreach (var (title, _) in Sections) EditorPrefs.SetBool(FoldKey(title), open);
            EditorPrefs.SetBool(FoldKey("その他"), open);
        }

        /// <summary>空白区切りの語がすべて、項目名・内部名・見出しのどれかに含まれていれば一致(大文字小文字は区別しない)。</summary>
        private static bool Matches(string query, params string[] texts)
        {
            foreach (string word in query.Split(new[] { ' ', '　' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                bool found = false;
                foreach (string t in texts) if (t != null && t.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) { found = true; break; }
                if (!found) return false;
            }
            return true;
        }

        private static void PresetRow(MaterialEditor editor, GUIContent label, Preset[] presets)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(presets.Length / 6f));
            int perRow = Mathf.CeilToInt(presets.Length / (float)rows); // 多い行は 6 個までずつ、段に分ける
            for (int start = 0; start < presets.Length; start += perRow)
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (start == 0) EditorGUILayout.PrefixLabel(label);
                    else EditorGUILayout.PrefixLabel(" ");
                    for (int i = start; i < Mathf.Min(start + perRow, presets.Length); i++)
                    {
                        Preset preset = presets[i];
                        if (GUILayout.Button(new GUIContent(PresetName(preset.Name), PresetTooltip(preset.Name, preset.Tooltip)), EditorStyles.miniButton))
                            foreach (Object target in editor.targets) { Undo.RecordObject(target, "プリセット " + preset.Name); preset.Apply((Material)target); Apply((Material)target); }
                    }
                }
        }



        private const string PresetsFoldKey = "GalaxyToonGUI.Fold.Presets";

        public static bool ApplyPreset(Material material, string name) => GalaxyToonMaterial.ApplyPreset(material, name);

        public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
        {
            base.AssignNewShaderToMaterial(material, oldShader, newShader);
            Apply(material);
        }



        public static void Apply(Material material)
        {
            GalaxyToonMaterial.Apply(material);
            EditorUtility.SetDirty(material);
        }
    }
}
