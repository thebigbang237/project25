using UnityEditor;

namespace Game.EditorTools
{
    /// <summary>
    /// Import rules for the Blender kit: meshes stay readable (the die reads its own faces at runtime),
    /// and no cameras, lights or materials are imported because colour comes from the board theme.
    /// </summary>
    public sealed class KitImportSettings : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Resources/Classic/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }
}
