using UnityEditor;
using UnityEngine;

namespace ThiccTapeman.EditorUI
{
    public static class BuildTexture2DArray
    {
        [MenuItem("Assets/Build Texture2DArray From Selection", true)]
        private static bool Validate()
            => Selection.GetFiltered<Texture2D>(SelectionMode.DeepAssets).Length > 0;

        [MenuItem("Assets/Build Texture2DArray From Selection")]
        private static void Build()
        {
            var textures = Selection.GetFiltered<Texture2D>(SelectionMode.DeepAssets);
            if (textures.Length == 0) return;

            System.Array.Sort(textures, (a, b) => string.CompareOrdinal(a.name, b.name));

            int w = textures[0].width;
            int h = textures[0].height;
            var format = textures[0].format;
            int mipCount = textures[0].mipmapCount;
            bool linear = !textures[0].isDataSRGB;

            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i].width != w || textures[i].height != h)
                {
                    Debug.LogError($"Size mismatch: {textures[i].name} is {textures[i].width}x{textures[i].height}, expected {w}x{h}");
                    return;
                }
                if (textures[i].format != format)
                {
                    Debug.LogError($"Format mismatch: {textures[i].name} is {textures[i].format}, expected {format}");
                    return;
                }
                if (textures[i].mipmapCount != mipCount || textures[i].isDataSRGB != textures[0].isDataSRGB)
                {
                    Debug.LogError($"Mipmap or color space mismatch: {textures[i].name}");
                    return;
                }
            }

            var array = new Texture2DArray(w, h, textures.Length, format, mipCount, linear);
            array.wrapMode = TextureWrapMode.Clamp;
            array.filterMode = FilterMode.Bilinear;

            for (int slice = 0; slice < textures.Length; slice++)
            {
                Graphics.CopyTexture(textures[slice], 0, array, slice);
            }

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/TextureArray.asset");
            AssetDatabase.CreateAsset(array, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = array;
            Debug.Log($"Created Texture2DArray ({textures.Length} slices) at {path}");
        }
    }
}
