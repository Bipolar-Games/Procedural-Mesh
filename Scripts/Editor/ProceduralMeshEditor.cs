using System;
using UnityEditor;
using UnityEngine;

namespace Bipolar.ProceduralMeshes.Editor
{
    [CustomEditor(typeof(ProceduralMesh), editorForChildClasses: true)]
    public class ProceduralMeshEditor : UnityEditor.Editor, IDisposable
    {
        private MeshPreview meshPreview;

        [MenuItem("CONTEXT/" + nameof(ProceduralMesh) + "/Export Mesh")]
        private static void ExportMesh(MenuCommand command)
        {
            var meshAsset = (ProceduralMesh)command.context;

            // A copy, because the shared mesh is still owned and modified by the ProceduralMesh asset
            var mesh = Instantiate(meshAsset.SharedMesh);
            mesh.hideFlags = HideFlags.None;
            mesh.name = meshAsset.name;

            var meshAssetPath = AssetDatabase.GetAssetPath(meshAsset);
            var directoryPath = meshAssetPath.Substring(0, meshAssetPath.LastIndexOf('/'));
            string exportPath = AssetDatabase.GenerateUniqueAssetPath($"{directoryPath}/{mesh.name}.mesh");

            // Creates the asset after the user confirms its name in the Project window
            EditorUtility.FocusProjectWindow();
            ProjectWindowUtil.CreateAsset(mesh, exportPath);
        }

        public override bool HasPreviewGUI() => true;

        public override void OnPreviewGUI(Rect r, GUIStyle background)
        {
            // The shared mesh belongs to the asset, so the editor must not modify or destroy it
            var mesh = ((ProceduralMesh)target).SharedMesh;
            if (meshPreview == null)
                meshPreview = new MeshPreview(mesh);

            if (meshPreview.mesh != mesh)
                meshPreview.mesh = mesh;

            meshPreview.OnPreviewGUI(r, background);
        }

        public override void OnPreviewSettings()
        {
            base.OnPreviewSettings();
            meshPreview?.OnPreviewSettings();
        }

        private void OnDisable()
        {
            Dispose();
        }

        public void Dispose()
        {
            meshPreview?.Dispose();
            meshPreview = null;
        }
    }
}
