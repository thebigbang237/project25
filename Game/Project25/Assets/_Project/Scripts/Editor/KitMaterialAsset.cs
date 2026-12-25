using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Makes sure Resources/Classic/KitMaterial.mat exists. The kit's parts are painted at runtime from this
    /// one material; because it is a real asset, its shader is included in device builds.
    /// </summary>
    [InitializeOnLoad]
    public static class KitMaterialAsset
    {
        private const string Folder = "Assets/_Project/Resources/Classic";
        private const string AssetPath = Folder + "/KitMaterial.mat";

        static KitMaterialAsset()
        {
            EditorApplication.delayCall += Ensure;
        }

        [MenuItem("Project/Recreate Kit Material")]
        public static void Ensure()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(AssetPath) != null) return;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[Kit] URP Lit shader not found; cannot create " + AssetPath);
                return;
            }

            Directory.CreateDirectory(Folder);
            var material = new Material(shader) { name = "KitMaterial" };
            material.color = Color.white;
            AssetDatabase.CreateAsset(material, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kit] Created " + AssetPath);
        }
    }
}
