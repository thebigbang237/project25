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
        private const string SkyPath = Folder + "/SkyMaterial.mat";

        static KitMaterialAsset()
        {
            EditorApplication.delayCall += Ensure;
        }

        [MenuItem("Project/Recreate Kit Material")]
        public static void Ensure()
        {
            EnsureOne(AssetPath, "Universal Render Pipeline/Lit", "KitMaterial");
            EnsureOne(SkyPath, "Universal Render Pipeline/Unlit", "SkyMaterial");
        }

        private static void EnsureOne(string path, string shaderName, string materialName)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Kit] Shader " + shaderName + " not found; cannot create " + path);
                return;
            }

            Directory.CreateDirectory(Folder);
            var material = new Material(shader) { name = materialName };
            material.color = Color.white;
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kit] Created " + path);
        }
    }
}
