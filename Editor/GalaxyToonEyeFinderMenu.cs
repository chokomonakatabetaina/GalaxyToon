using UnityEditor;
using UnityEngine;

namespace GalaxyToon.Editor
{
    /// <summary>瞳の範囲・頬の位置を探すメニュー（計算は <see cref="GalaxyToonEyeFinder"/>）。</summary>
    public static class GalaxyToonEyeFinderMenu
    {
        [MenuItem("Tools/GalaxyToon/瞳の範囲を探す (選択中のキャラ)", false, 21)]
        private static void FindSelected()
        {
            int n = 0;
            foreach (GameObject go in Selection.gameObjects)
                foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (GalaxyToonEyeFinder.TryFind(smr, out Material face, out Vector4 r1, out Vector4 r2))
                    {
                        Undo.RecordObject(face, "瞳の範囲");
                        face.SetVector("_EyeRect1", r1); face.SetVector("_EyeRect2", r2);
                        face.SetFloat("_UseEye", 1f);
                        GalaxyToonGUI.Apply(face);
                        Debug.Log($"[瞳] {smr.name}: {face.name} 瞳1 {r1} 瞳2 {r2}", face);
                        n++;
                    }
            if (n == 0) Debug.LogWarning("[瞳] 見つかりませんでした。顔(肌)と白目が同じ SkinnedMeshRenderer の別サブメッシュで、白目のマテリアル名に Sclera か Eye が入っている必要があります。");
        }

        [MenuItem("Tools/GalaxyToon/頬の位置を探す (選択中のキャラ)", false, 22)]
        private static void FindCheeksSelected()
        {
            int n = 0;
            foreach (GameObject go in Selection.gameObjects)
                foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (GalaxyToonEyeFinder.TryFindCheeks(smr, out Material skin, out Vector4 uv, out float size))
                    {
                        Undo.RecordObject(skin, "頬の位置");
                        skin.SetVector("_BlushUV", uv); skin.SetFloat("_BlushSize", size);
                        Debug.Log($"[頬] {smr.name}: {skin.name} 頬 {uv} 大きさ {size:F3}", skin);
                        n++;
                    }
            if (n == 0) Debug.LogWarning("[頬] 見つかりませんでした。白目(EyeWhite/Sclera)と肌(Skin/Face)が同じ SkinnedMeshRenderer の別サブメッシュである必要があります。");
        }
    }
}
