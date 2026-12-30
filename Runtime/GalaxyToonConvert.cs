using System;
using System.Collections.Generic;
using UnityEngine;

namespace GalaxyToon
{
    /// <summary>ほかのシェーダーのマテリアルを GalaxyShader/Toon に写す計算（移行の窓と、ビルドしたアプリの変換の両方で使う）。</summary>
    public static class GalaxyToonConvert
    {
        public enum SourceKind { MToon, MToon10, LilToon, Uts, UrpLit, UrpUnlit, Standard, Generic, GalaxyToon }

        public const int PartNone = 0, PartSkin = 1, PartFace = 2, PartHair = 3, PartCloth = 4, PartMetal = 5, PartFaceParts = 6;

        /// <summary>メモの文言（日本語・英語）。Editor が表示言語に合わせて入れる。無ければ日本語。</summary>
        public static Func<string, string, string> Localize;

        private static string L(string ja, string en) => Localize != null ? Localize(ja, en) : ja;

        public static SourceKind Detect(Material m)
        {
            string s = m.shader != null ? m.shader.name : "";
            string n = s.ToLowerInvariant();
            if (s.StartsWith("GalaxyShader/")) return SourceKind.GalaxyToon;
            if (n.Contains("mtoon10")) return SourceKind.MToon10;
            if (n.Contains("mtoon")) return SourceKind.MToon;
            if (n.Contains("liltoon") || n.Contains("ltspass") || n.StartsWith("_lil/")) return SourceKind.LilToon;
            if (n.Contains("toon") && (m.HasProperty("_1st_ShadeColor") || n.Contains("unitychan"))) return SourceKind.Uts;
            if (n.StartsWith("universal render pipeline/unlit")) return SourceKind.UrpUnlit;
            if (n.StartsWith("universal render pipeline/")) return SourceKind.UrpLit;
            if (s == "Standard" || s == "Standard (Specular setup)") return SourceKind.Standard;
            return SourceKind.Generic;
        }

        /// <summary>名前から部位を推測する。VRM のキャラによくある名前(Face_00_SKIN・HairBack_00_HAIR・EyeWhite_00_EYE・Tops_01_CLOTH など)にも合わせてある。</summary>
        public static int GuessPart(string name)
        {
            string n = name.ToLowerInvariant();
            bool Any(params string[] words) { foreach (string w in words) if (n.Contains(w)) return true; return false; }
            if (Any("eye", "iris", "pupil", "sclera", "lash", "brow", "mouth", "teeth", "tooth", "tongue", "highlight", "白目", "瞳", "まつ", "眉", "歯", "舌")) return PartFaceParts;
            if (Any("face", "顔")) return PartFace;
            if (Any("hair", "bang", "髪")) return PartHair;
            if (Any("metal", "金属")) return PartMetal;
            if (Any("skin", "body", "肌", "素体", "体")) return PartSkin;
            if (Any("cloth", "tops", "bottoms", "shoe", "shirt", "skirt", "pants", "dress", "jacket", "coat", "sock", "glove", "boot", "accessory", "服", "衣装")) return PartCloth;
            return PartNone;
        }

        /// <summary>src の見た目を写した GalaxyShader/Toon のマテリアル(保存前)を作る。プリセット → 元の値 の順に入れるので、元の色・影・輪郭線が優先される。</summary>
        public static Material Convert(Material src, SourceKind kind, string preset, bool hairShadow, List<string> notes)
        {
            var dst = new Material(Shader.Find("GalaxyShader/Toon")) { name = src.name.Replace(" (Instance)", "") }; // VRM から取り込んだマテリアルは名前に (Instance) が付く
            if (!string.IsNullOrEmpty(preset)) GalaxyToonMaterial.ApplyPreset(dst, preset);

            switch (kind)
            {
                case SourceKind.MToon:
                case SourceKind.MToon10: FromMToon(src, dst, kind == SourceKind.MToon10, notes); break;
                case SourceKind.LilToon: FromLilToon(src, dst, notes); break;
                case SourceKind.Uts: FromUts(src, dst, notes); break;
                case SourceKind.UrpLit:
                case SourceKind.UrpUnlit:
                case SourceKind.Standard: FromLit(src, dst, kind, string.IsNullOrEmpty(preset)); break;
                default: FromGeneric(src, dst); notes.Add(L("知らないシェーダーなので、色・テクスチャ・ノーマル・発光だけを写しました", "Unknown shader: only color, texture, normal map, and emission were copied")); break;
            }

            if (hairShadow)
            {
                string n = src.name.ToLowerInvariant();
                if (preset == "髪") GalaxyToonMaterial.ApplyPreset(dst, "髪の影を落とす");
                else if (preset == "顔" || (preset == "顔パーツ" && (n.Contains("iris") || n.Contains("pupil") || n.Contains("瞳")))) GalaxyToonMaterial.ApplyPreset(dst, "髪の影を受ける");
            }
            GalaxyToonMaterial.Apply(dst);
            return dst;
        }

        // ---- MToon(VRM 0.x の VRM/MToon、VRM 1.0 の MToon10)
        private static void FromMToon(Material src, Material dst, bool v10, List<string> notes)
        {
            Color baseColor = Col(src, Color.white, "_Color");
            Base(src, dst, "_MainTex", baseColor);
            Normal(src, dst, "_BumpMap", "_BumpScale");

            // 影色: MToon の影色は「地の色に掛ける色」ではなく影の色そのものなので、地の色で割って掛け算の色に直す
            Color shade = Col(src, new Color(0.97f, 0.81f, 0.86f), "_ShadeColor");
            dst.SetColor("_Shade1Tint", ShadeRatio(baseColor, shade));
            dst.SetColor("_Shade2Tint", new Color(1f, 1f, 1f, 0f));
            Texture main = Tex(src, "_MainTex"), shadeTex = Tex(src, "_ShadeTex", "_ShadeTexture");
            // 影テクスチャがメインと違えば、影色テクスチャとして使う(影の色 = 影テクスチャ × 影色。地の色では割らない)
            if (shadeTex != null && shadeTex != main) { dst.SetTexture("_ShadeMap", shadeTex); dst.SetColor("_Shade1Tint", new Color(shade.r, shade.g, shade.b, 1f)); }

            // 影の境界: GalaxyToon は (N・L)*0.5+0.5 の border を中心に blur の幅。
            // VRM 0.x は N・L が shift から lerp(1, shift, toony) の間で影から光へ移る。
            // VRM 1.0(MToon10)は N・L + shift が -(1 - toony) から 1 - toony の間で移る(shift が大きいほど明るい。0.x と向きが逆)
            float shift = Flt(src, v10 ? -0.05f : 0f, "_ShadingShiftFactor", "_ShadeShift");
            float toony = Flt(src, v10 ? 0.95f : 0.9f, "_ShadingToonyFactor", "_ShadeToony");
            float lower = v10 ? toony - 1f - shift : shift;
            float upper = v10 ? 1f - toony - shift : Mathf.Lerp(1f, shift, toony);
            dst.SetFloat("_Shade1Edge", Mathf.Clamp01((lower + upper) * 0.25f + 0.5f));
            dst.SetFloat("_Shade1Soft", Mathf.Clamp01((upper - lower) * 0.5f));

            Emission(src, dst, "_EmissionMap", "_EmissionColor");

            // マットキャップ(加算)
            Texture matcap = Tex(src, "_MatcapTex", "_SphereAdd");
            if (!IsDummy(matcap))
            {
                Color mc = v10 ? Col(src, Color.white, "_MatcapColor") : Color.white;
                if (mc.maxColorComponent > 0f) { dst.SetTexture("_MatCapTex", matcap); dst.SetColor("_MatCapColor", new Color(mc.r, mc.g, mc.b, 1f)); }
            }

            // リム(色が黒なら使っていないので、プリセットのリムを残す)
            Color rim = Col(src, Color.black, "_RimColor");
            if (rim.maxColorComponent > 0.001f)
            {
                dst.SetColor("_RimColor", new Color(rim.r, rim.g, rim.b, 1f));
                dst.SetFloat("_RimFalloff", Flt(src, 5f, "_RimFresnelPower")); // 読む方は MToon の項目名
            }

            // 輪郭線: 0=なし 1=ワールド 2=画面。VRM 0.x のワールドは cm、VRM 1.0 は m
            int mode = Mathf.RoundToInt(Flt(src, 0f, "_OutlineWidthMode"));
            float width = Flt(src, 0f, "_OutlineWidth");
            if (mode == 0 || width <= 0f) dst.SetFloat("_OutlineWidth", 0f);
            else
            {
                dst.SetFloat("_OutlineWidth", Mathf.Clamp(v10 ? width * 100f : width, 0f, 1f));
                dst.SetFloat("_AnimeOutlinePixel", mode == 2 ? 1f : 0f);
                if (mode == 2) notes.Add(L("輪郭線の「画面の太さ」は近い見た目に換算しました。太さを確かめてください", "Screen-space outline width was approximated; check the thickness"));
                dst.SetColor("_OutlineColor", Col(src, Color.black, "_OutlineColor"));
                dst.SetFloat("_OutlineTexBlend", 0f);
                dst.SetFloat("_OutlineLit", Flt(src, 1f, "_OutlineLightingMix"));
                Texture widthTex = Tex(src, "_OutlineWidthTex", "_OutlineWidthTexture");
                if (widthTex != null) dst.SetTexture("_OutlineThicknessMap", widthTex);
            }

            // 描画モード・面
            int blend = v10 ? Mathf.RoundToInt(Flt(src, 0f, "_AlphaMode")) : Mathf.RoundToInt(Flt(src, 0f, "_BlendMode"));
            dst.SetFloat("_RenderMode", blend == 0 ? 0f : blend == 1 ? 1f : 2f);
            dst.SetFloat("_Cutoff", Flt(src, 0.5f, "_Cutoff"));
            if (v10) dst.SetFloat("_Cull", Flt(src, 0f, "_DoubleSided") > 0.5f ? 0f : 2f);
            else dst.SetFloat("_Cull", Flt(src, 2f, "_CullMode"));
            if (v10 && src.HasProperty("_RenderQueueOffset")) dst.SetFloat("_QueueOffset", Mathf.Clamp(src.GetFloat("_RenderQueueOffset"), -9f, 9f));
        }

        // ---- lilToon(同じ意味の項目を、lilToon の名前から GalaxyToon の名前へ写す)
        private static void FromLilToon(Material src, Material dst, List<string> notes)
        {
            Color baseColor = Col(src, Color.white, "_Color");
            Base(src, dst, "_MainTex", baseColor);
            if (Flt(src, 1f, "_UseBumpMap") > 0.5f) Normal(src, dst, "_BumpMap", "_BumpScale");

            if (Flt(src, 0f, "_UseShadow") > 0.5f)
            {
                float strength = Flt(src, 1f, "_ShadowStrength");
                Color s1 = Col(src, dst.GetColor("_Shade1Tint"), "_ShadowColor"); s1.a *= strength;
                dst.SetColor("_Shade1Tint", s1);
                Copy(src, dst, "_ShadowBorder>_Shade1Edge", "_ShadowBlur>_Shade1Soft", "_Shadow2ndColor>_Shade2Tint", "_Shadow2ndBorder>_Shade2Edge", "_Shadow2ndBlur>_Shade2Soft",
                    "_Shadow3rdColor>_Shade3Tint", "_Shadow3rdBorder>_Shade3Edge", "_Shadow3rdBlur>_Shade3Soft", "_ShadowStrengthMask>_ShadeAmountMap");
            }
            else { dst.SetColor("_Shade1Tint", new Color(1f, 1f, 1f, 0f)); dst.SetColor("_Shade2Tint", new Color(1f, 1f, 1f, 0f)); }

            if (Flt(src, 0f, "_UseRim") > 0.5f) Copy(src, dst, "_RimColor", "_RimBorder>_RimEdge", "_RimBlur>_RimSoft", "_RimFresnelPower>_RimFalloff");
            if (Flt(src, 0f, "_UseMatCap") > 0.5f && !IsDummy(Tex(src, "_MatCapTex"))) Copy(src, dst, "_MatCapTex", "_MatCapColor");
            if (Flt(src, 0f, "_UseEmission") > 0.5f) Emission(src, dst, "_EmissionMap", "_EmissionColor");
            else dst.SetColor("_EmissionColor", Color.black);

            string shader = src.shader.name.ToLowerInvariant();
            if (shader.Contains("outline")) Copy(src, dst, "_OutlineWidth", "_OutlineColor", "_OutlineWidthMask>_OutlineThicknessMap");
            else dst.SetFloat("_OutlineWidth", 0f);

            // 描画モード: _TransparentMode(0=不透明 1=カットアウト 2=半透明…)。無ければシェーダー名
            float tm = src.HasProperty("_TransparentMode") ? src.GetFloat("_TransparentMode") : shader.Contains("cutout") ? 1f : shader.Contains("trans") ? 2f : 0f;
            dst.SetFloat("_RenderMode", tm < 0.5f ? 0f : tm < 1.5f ? 1f : 2f);
            if (tm > 2.5f) notes.Add(L("lilToon の屈折・ファーなどの特殊な描画モードは、半透明にしました", "lilToon special render modes (refraction, fur, etc.) were converted to Transparent"));
            Copy(src, dst, "_Cutoff", "_Cull");
        }

        // ---- UTS(Unity-Chan Toon Shader)
        private static void FromUts(Material src, Material dst, List<string> notes)
        {
            Color baseColor = Col(src, Color.white, "_BaseColor", "_Color");
            Base(src, dst, "_MainTex", baseColor);
            Normal(src, dst, "_NormalMap", "_BumpScale");

            dst.SetColor("_Shade1Tint", ShadeRatio(baseColor, Col(src, baseColor, "_1st_ShadeColor")));
            dst.SetFloat("_Shade1Edge", Flt(src, 0.5f, "_BaseColor_Step"));
            dst.SetFloat("_Shade1Soft", Flt(src, 0.0001f, "_BaseShade_Feather"));
            if (src.HasProperty("_2nd_ShadeColor"))
            {
                Color s2 = ShadeRatio(baseColor, src.GetColor("_2nd_ShadeColor"));
                dst.SetColor("_Shade2Tint", s2);
                dst.SetFloat("_Shade2Edge", Flt(src, 0f, "_ShadeColor_Step"));
                dst.SetFloat("_Shade2Soft", Flt(src, 0.0001f, "_1st2nd_Shades_Feather"));
            }
            if (Tex(src, "_1st_ShadeMap") is Texture t1 && t1 != Tex(src, "_MainTex")) notes.Add(L("1影のテクスチャはメインテクスチャと違うため写せません", "The 1st shade map differs from the main texture and cannot be copied"));

            if (Flt(src, 0f, "_RimLight") > 0.5f) { Color rim = Col(src, Color.white, "_RimLightColor"); dst.SetColor("_RimColor", new Color(rim.r, rim.g, rim.b, 1f)); }
            if (Flt(src, 0f, "_MatCap") > 0.5f && Tex(src, "_MatCap_Sampler") is Texture mc && !IsDummy(mc)) { dst.SetTexture("_MatCapTex", mc); dst.SetColor("_MatCapColor", Col(src, Color.white, "_MatCapColor")); }
            Emission(src, dst, "_Emissive_Tex", "_Emissive_Color");

            // 輪郭線: UTS の太さは 0.001m 単位 → cm
            if (src.HasProperty("_Outline_Width"))
            {
                dst.SetFloat("_OutlineWidth", Mathf.Clamp(src.GetFloat("_Outline_Width") * 0.1f, 0f, 1f));
                dst.SetColor("_OutlineColor", Col(src, Color.black, "_Outline_Color"));
            }
            string shader = src.shader.name.ToLowerInvariant();
            bool clip = Flt(src, 0f, "_ClippingMode") > 0.5f || shader.Contains("clipping");
            dst.SetFloat("_RenderMode", shader.Contains("trans") ? 2f : clip ? 1f : 0f);
            dst.SetFloat("_Cutoff", Flt(src, 0.5f, "_Clipping_Level", "_Cutoff"));
            dst.SetFloat("_Cull", Flt(src, 2f, "_CullMode"));
        }

        // ---- URP Lit / Simple Lit / Unlit、Built-in の Standard
        private static void FromLit(Material src, Material dst, SourceKind kind, bool copyGloss)
        {
            bool standard = kind == SourceKind.Standard;
            Color baseColor = Col(src, Color.white, standard ? "_Color" : "_BaseColor");
            Base(src, dst, standard ? "_MainTex" : "_BaseMap", baseColor);
            Normal(src, dst, "_BumpMap", "_BumpScale");
            if (Tex(src, "_OcclusionMap") is Texture ao) { dst.SetTexture("_OcclusionMap", ao); dst.SetFloat("_OcclusionStrength", Flt(src, 1f, "_OcclusionStrength")); }
            // 金属・つや: キャラのプリセットを当てたときは写さない(URP Lit の既定のつや 0.5 で、トゥーンの肌・服に映り込みが出てしまうため)
            Texture gloss = Tex(src, "_MetallicGlossMap");
            if (copyGloss || gloss != null)
            {
                dst.SetFloat("_Metallic", gloss != null ? 1f : Flt(src, 0f, "_Metallic")); // マップがあるとき、元のシェーダーは _Metallic を使わずマップの R をそのまま使う
                dst.SetFloat("_Smoothness", Flt(src, 0f, "_Smoothness", "_Glossiness"));
                if (gloss != null) dst.SetTexture("_MetallicGlossMap", gloss);
            }
            if (kind == SourceKind.UrpUnlit) { dst.SetFloat("_LightFloor", 1f); dst.SetColor("_Shade1Tint", new Color(1f, 1f, 1f, 0f)); }
            if (src.IsKeywordEnabled("_EMISSION")) Emission(src, dst, "_EmissionMap", "_EmissionColor");
            else dst.SetColor("_EmissionColor", Color.black);

            float mode;
            if (standard) { float m = Flt(src, 0f, "_Mode"); mode = m < 0.5f ? 0f : m < 1.5f ? 1f : 2f; }
            else mode = Flt(src, 0f, "_Surface") > 0.5f ? 2f : Flt(src, 0f, "_AlphaClip") > 0.5f ? 1f : 0f;
            dst.SetFloat("_RenderMode", mode);
            Copy(src, dst, "_Cutoff", "_Cull");
        }

        // ---- そのほか: 名前のよくある項目だけ
        private static void FromGeneric(Material src, Material dst)
        {
            Color baseColor = Col(src, Color.white, "_BaseColor", "_Color");
            Base(src, dst, src.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex", baseColor);
            Normal(src, dst, "_BumpMap", "_BumpScale");
            Emission(src, dst, "_EmissionMap", "_EmissionColor");
            int queue = src.renderQueue;
            dst.SetFloat("_RenderMode", queue >= 2900 ? 2f : queue >= 2450 ? 1f : 0f);
            dst.SetFloat("_Cutoff", Flt(src, 0.5f, "_Cutoff"));
            dst.SetFloat("_Cull", Flt(src, 2f, "_Cull", "_CullMode"));
        }

        // ---------------------------------------------------------------- 小さな道具

        private static void Base(Material src, Material dst, string texName, Color color)
        {
            dst.SetColor("_BaseColor", color);
            if (!src.HasProperty(texName)) return;
            dst.SetTexture("_BaseMap", src.GetTexture(texName));
            dst.SetTextureScale("_BaseMap", src.GetTextureScale(texName));
            dst.SetTextureOffset("_BaseMap", src.GetTextureOffset(texName));
        }

        private static void Normal(Material src, Material dst, string texName, string scaleName)
        {
            Texture n = Tex(src, texName);
            float scale = Mathf.Clamp(Flt(src, 1f, scaleName), 0f, 2f);
            if (IsDummy(n) || scale <= 0f) return; // 強さ 0 や平らなダミーを入れると、効かないノーマルマップの計算だけが増える
            dst.SetTexture("_BumpMap", n);
            dst.SetFloat("_BumpScale", scale);
        }

        private static void Emission(Material src, Material dst, string texName, string colorName)
        {
            Color c = Col(src, Color.black, colorName);
            dst.SetColor("_EmissionColor", c);
            if (c.maxColorComponent > 0f && Tex(src, texName) is Texture t) dst.SetTexture("_EmissionMap", t);
        }

        /// <summary>中身の無い小さなテクスチャか(使わない項目にも 8x8 のマットキャップ・平らなノーマルが入っているキャラがある)。写すと、効かない機能の計算が増える。</summary>
        private static bool IsDummy(Texture t) => t == null || (t.width <= 16 && t.height <= 16);

        /// <summary>影の色そのもの(shade)を、地の色(base)に掛ける色に直す。</summary>
        private static Color ShadeRatio(Color baseColor, Color shade)
        {
            float R(float s, float b) => Mathf.Clamp01(b > 0.01f ? s / b : s);
            return new Color(R(shade.r, baseColor.r), R(shade.g, baseColor.g), R(shade.b, baseColor.b), 1f);
        }

        /// <summary>同じ名前・同じ種類の項目をそのまま写す。</summary>
        private static void Copy(Material src, Material dst, params string[] names)
        {
            Shader s = dst.shader;
            foreach (string name in names)
            {
                // "元の名前>GalaxyToon の名前"。同じ名前なら 1 つだけ書く
                int split = name.IndexOf('>');
                string from = split < 0 ? name : name.Substring(0, split), n = split < 0 ? name : name.Substring(split + 1);
                if (!src.HasProperty(from) || !dst.HasProperty(n)) continue;
                int i = s.FindPropertyIndex(n);
                switch (s.GetPropertyType(i))
                {
                    case UnityEngine.Rendering.ShaderPropertyType.Texture: dst.SetTexture(n, src.GetTexture(from)); break;
                    case UnityEngine.Rendering.ShaderPropertyType.Color: dst.SetColor(n, src.GetColor(from)); break;
                    case UnityEngine.Rendering.ShaderPropertyType.Vector: dst.SetVector(n, src.GetVector(from)); break;
                    default: dst.SetFloat(n, src.GetFloat(from)); break;
                }
            }
        }

        private static Texture Tex(Material m, params string[] names)
        {
            foreach (string n in names) if (m.HasProperty(n) && m.GetTexture(n) != null) return m.GetTexture(n);
            return null;
        }

        private static Color Col(Material m, Color fallback, params string[] names)
        {
            foreach (string n in names) if (m.HasProperty(n)) return m.GetColor(n);
            return fallback;
        }

        private static float Flt(Material m, float fallback, params string[] names)
        {
            foreach (string n in names) if (m.HasProperty(n)) return m.GetFloat(n);
            return fallback;
        }
    }
}
