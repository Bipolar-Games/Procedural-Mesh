using UnityEditor;
using UnityEngine;

namespace Bipolar.ProceduralMeshes.Editor
{
    [CustomEditor(typeof(ProceduralMeshController))]
    public class ProceduralMeshControllerEditor : UnityEditor.Editor
    {
        private const string ProceduralMeshPropertyName = "source";
        private const string MeshFiltersPropertyName = "meshFilters";
        private const string MeshCollidersPropertyName = "meshColliders";
        private const string TargetsListPropertyName = "targets";
        private const string IsDetachedPropertyName = "isDetached";

        private static readonly GUIContent IsDetachedLabel = new GUIContent("Is Detached",
            "Keeps the current shape, ignoring changes of the source");
        private static readonly GUIContent StartDetachedLabel = new GUIContent("Start Detached",
            "The mesh will be detached when the game starts. In Edit Mode it stays attached");

        private UnityEditor.Editor meshInnerEditor;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();

            DrawExpandableProceduralMeshField();
            EditorGUILayout.Space();

            DrawTargetsField(MeshFiltersPropertyName);
            DrawTargetsField(MeshCollidersPropertyName);

            EditorGUILayout.Space();
            var detachedProperty = serializedObject.FindProperty(IsDetachedPropertyName);
            var detachedLabel = Application.IsPlaying(target) ? IsDetachedLabel : StartDetachedLabel;
            EditorGUILayout.PropertyField(detachedProperty, detachedLabel);

            if (EditorGUI.EndChangeCheck())
                serializedObject.ApplyModifiedProperties();
        }

        private void DrawTargetsField(string containerPropertyName)
        {
            var containerProperty = serializedObject.FindProperty(containerPropertyName);
            var listProperty = containerProperty.FindPropertyRelative(TargetsListPropertyName);
            EditorGUILayout.PropertyField(listProperty, new GUIContent(containerProperty.displayName), true);
        }

        private void DrawExpandableProceduralMeshField()
        {
            var proceduralMeshProperty = serializedObject.FindProperty(ProceduralMeshPropertyName);
            var rect = EditorGUILayout.GetControlRect();
            EditorGUI.PropertyField(rect, proceduralMeshProperty);
            if (proceduralMeshProperty.objectReferenceValue == null)
                return;

            proceduralMeshProperty.isExpanded = EditorGUI.Foldout(rect, proceduralMeshProperty.isExpanded, GUIContent.none);
            if (proceduralMeshProperty.isExpanded == false)
                return;
            
            EditorGUI.indentLevel++;
            if (proceduralMeshProperty != null && proceduralMeshProperty.objectReferenceValue is ProceduralMesh proceduralMesh)
            {
                if (meshInnerEditor == null || meshInnerEditor.target != proceduralMesh)
                {
                    DisposeInnerEditor();
                    meshInnerEditor = CreateEditor(proceduralMesh);
                }
                meshInnerEditor.DrawDefaultInspector();
            }
            EditorGUI.indentLevel--;
        }

        private void OnDisable()
        {
            DisposeInnerEditor();
        }

        private void DisposeInnerEditor()
        {
            if (meshInnerEditor)
            {
                DestroyImmediate(meshInnerEditor);
                meshInnerEditor = null;
            }
        }
    }
}
