using UnityEngine;

namespace GalaxyToon
{
    /// <summary>コンポーネントが名前で探すシェーダー。どのマテリアルからも使われない物はビルドで外れるので、Resources の GalaxyToonShaders に並べて残す(新しく名前で探すシェーダーも、そこへ足す)。</summary>
    internal static class GalaxyToonShaders
    {
        private static ShaderVariantCollection kept;

        public static Shader Find(string name)
        {
            if (kept == null) kept = Resources.Load<ShaderVariantCollection>("GalaxyToonShaders");
            return Shader.Find(name);
        }
    }
}
