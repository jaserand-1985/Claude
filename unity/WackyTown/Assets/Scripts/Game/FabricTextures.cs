using UnityEngine;
using WackyTown.Plush;

namespace WackyTown.Game
{
    // The ten fabric layers of fabric.js as one texture array. FabricTexture.cs makes the bytes, and this binds them once as
    // the global _WackyFabricArray, which every plush material samples (Assets/Shaders/PlushFabric.shader).
    public static class FabricTextures
    {
        public const string GlobalName = "_WackyFabricArray";
        public const int Size = 256; // fabric.js makes its layers 256 texels square

        // The bound array, made the first time it is needed. No static field holds it: the global does.
        public static Texture2DArray EnsureBound()
        {
            var bound = Shader.GetGlobalTexture(GlobalName) as Texture2DArray;
            if (bound != null) return bound;

            byte[] data = FabricTexture.Generate(Size);
            int texels = Size * Size;
            var tex = new Texture2DArray(Size, Size, FabricTexture.Layers, TextureFormat.RGBA32, true, true)
            {
                name = "Wacky fabric layers",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
                hideFlags = HideFlags.HideAndDontSave,
            };

            // the layers are stored one after another, four bytes a texel (albedo, cavity, and the bump's two slopes)
            var pixels = new Color32[texels];
            for (int layer = 0; layer < FabricTexture.Layers; layer++)
            {
                int offset = layer * texels * 4;
                for (int i = 0; i < texels; i++)
                {
                    int b = offset + i * 4;
                    pixels[i] = new Color32(data[b], data[b + 1], data[b + 2], data[b + 3]);
                }
                tex.SetPixels32(pixels, layer, 0);
            }
            tex.Apply(true, false);

            Shader.SetGlobalTexture(GlobalName, tex);
            return tex;
        }
    }
}
