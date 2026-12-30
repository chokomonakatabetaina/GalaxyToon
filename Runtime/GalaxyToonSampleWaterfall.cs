using UnityEngine;

namespace GalaxyToon
{
    /// <summary>サンプルシーン用: 滝が落ちる所の水面に、泡としぶきを出し続ける。落ちる所(中心)に置く。</summary>
    [AddComponentMenu("GalaxyToon/Samples/Galaxy Toon Sample Waterfall")]
    public sealed class GalaxyToonSampleWaterfall : MonoBehaviour
    {
        public GalaxyWater water;
        [Tooltip("滝の幅(m)。")] public float width = 1f;
        [Tooltip("泡としぶきの強さ。")] public float strength = 0.6f;

        private readonly Vector4[] sources = new Vector4[2];

        private void OnEnable()
        {
            if (water == null) return;
            for (int i = 0; i < sources.Length; i++)
            {
                Vector3 at = transform.TransformPoint(new Vector3((i - 0.5f) * width * 0.5f, 0f, 0f));
                water.foamSources.Add(sources[i] = new Vector4(at.x, at.z, width * 0.3f, strength));
            }
        }

        private void OnDisable()
        {
            if (water != null) foreach (var s in sources) water.foamSources.Remove(s);
        }
    }
}
