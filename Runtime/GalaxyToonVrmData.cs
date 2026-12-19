using System;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

namespace GalaxyToon
{
    /// <summary>VRM(glb)の extras に入れる、GalaxyToon のマテリアルと部品の設定。</summary>
    [Serializable]
    public sealed class GalaxyToonVrmData
    {
        public const string ExtrasKey = "galaxyToon";

        public int version = 1;
        public List<MaterialData> materials = new List<MaterialData>();
        public List<SlotData> slots = new List<SlotData>();
        public List<ImageData> images = new List<ImageData>();
        public List<ComponentData> components = new List<ComponentData>();
        public List<MeshData> meshes = new List<MeshData>();
        public SceneData scene;

        /// <summary>書き出したときの光と画面（Volume）。キャラの Prefab とは別の「名前_Scene」Prefab にする。</summary>
        [Serializable]
        public sealed class SceneData
        {
            public bool captured;
            public Vector4 toonLightDir, toonLightColor, backLightDir;
            public Color backLightColor;
            public float night;
            public bool hasSun;
            public Quaternion sunRotation;
            public Color sunColor;
            public float sunIntensity;
            public int ambientMode;
            public Color ambientLight;
            public float ambientIntensity;
            public float[] ambientProbe;
            public float shadeFade, lightLevel, lightCeilingOff;
            public List<ComponentData> volume = new List<ComponentData>();
            public List<LightData> lights = new List<LightData>();
            public GalaxyToonAnimeLines.Settings animeLines;
        }

        [Serializable]
        public sealed class LightData
        {
            public string name;
            public Quaternion rotation;
            public Color color;
            public float intensity;
            public int shadows;
            public float shadowStrength = 1f;
        }

        [Serializable]
        public sealed class MaterialData
        {
            public string name;
            public string shader;
            public int renderQueue;
            public List<string> keywords = new List<string>();
            public List<FloatValue> floats = new List<FloatValue>();
            public List<VectorValue> colors = new List<VectorValue>();
            public List<VectorValue> vectors = new List<VectorValue>();
            public List<TextureValue> textures = new List<TextureValue>();
        }

        [Serializable] public struct FloatValue { public string key; public float value; }
        [Serializable] public struct VectorValue { public string key; public float x, y, z, w; }

        [Serializable]
        public struct TextureValue
        {
            public string key;
            public int image;
            public float scaleX, scaleY, offsetX, offsetY;
        }

        [Serializable]
        public sealed class SlotData
        {
            public string renderer;
            public int slot;
            public int material;
        }

        [Serializable]
        public sealed class ImageData
        {
            public string name;
            public string sourceTexture;
            public string extension;
            public string data;
            public bool linear;
            public int wrap;
            public int filter;
            public bool noMipmaps;
        }

        [Serializable]
        public sealed class ComponentData
        {
            public string path;
            public string type;
            public string json;
        }

        [Serializable]
        public sealed class MeshData
        {
            public string renderer;
            public bool added;
            public int vertexCount;
            public List<ChannelData> channels = new List<ChannelData>();
            public float[] vertices;
            public float[] normals;
            public float[] tangents;
            public List<SubMeshData> subMeshes = new List<SubMeshData>();
            public int[] boneIndices;
            public float[] boneWeights;
            public float[] bindposes;
            public string[] bones;
            public string rootBone;
            public float[] bounds;
        }

        [Serializable]
        public sealed class ChannelData
        {
            public int channel;
            public int dimension;
            public float[] values;
        }

        [Serializable]
        public sealed class SubMeshData
        {
            public int[] triangles;
        }

        public const int ColorChannel = -1;

        public static string PathOf(UnityEngine.Transform root, UnityEngine.Transform t)
        {
            var parts = new List<string>();
            for (var c = t; c != null && c != root; c = c.parent) parts.Insert(0, c.name);
            return string.Join("/", parts);
        }

        public static string ReadJsonFromGlb(byte[] glb)
        {
            if (glb == null || glb.Length < 20 || BitConverter.ToUInt32(glb, 0) != 0x46546C67) return null;
            var length = (int)BitConverter.ToUInt32(glb, 12);
            if (BitConverter.ToUInt32(glb, 16) != 0x4E4F534A || 20 + length > glb.Length) return null;
            var text = Encoding.UTF8.GetString(glb, 20, length);
            var extras = FindMember(text, 0, "extras");
            if (extras < 0) return null;
            var start = FindMember(text, extras, ExtrasKey);
            if (start < 0) return null;
            var end = SkipValue(text, start);
            return end > start ? text.Substring(start, end - start) : null;
        }

        private static int FindMember(string text, int objectStart, string key)
        {
            var i = SkipSpace(text, objectStart);
            if (i >= text.Length || text[i] != '{') return -1;
            i++;
            while (true)
            {
                i = SkipSpace(text, i);
                if (i >= text.Length || text[i] == '}') return -1;
                var keyEnd = SkipValue(text, i);
                var name = text.Substring(i + 1, keyEnd - i - 2);
                i = SkipSpace(text, keyEnd);
                if (i >= text.Length || text[i] != ':') return -1;
                i = SkipSpace(text, i + 1);
                if (name == key) return i;
                i = SkipSpace(text, SkipValue(text, i));
                if (i < text.Length && text[i] == ',') i++;
            }
        }

        private static int SkipSpace(string text, int i)
        {
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            return i;
        }

        private static int SkipValue(string text, int i)
        {
            if (i >= text.Length) return i;
            if (text[i] == '"')
            {
                for (i++; i < text.Length; i++)
                {
                    if (text[i] == '\\') i++;
                    else if (text[i] == '"') return i + 1;
                }
                return i;
            }

            if (text[i] == '{' || text[i] == '[')
            {
                var depth = 0;
                for (; i < text.Length; i++)
                {
                    var c = text[i];
                    if (c == '"') { i = SkipValue(text, i) - 1; continue; }
                    if (c == '{' || c == '[') depth++;
                    else if ((c == '}' || c == ']') && --depth == 0) return i + 1;
                }
                return i;
            }

            while (i < text.Length && text[i] != ',' && text[i] != '}' && text[i] != ']') i++;
            return i;
        }
    }
}
