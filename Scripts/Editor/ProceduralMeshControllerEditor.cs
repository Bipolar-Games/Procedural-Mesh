using UnityEditor;
using UnityEngine;

namespace Bipolar.ProceduralMeshes.Editor
{
    [CustomEditor(typeof(ProceduralMeshController))]
    public class ProceduralMeshControllerEditor : UnityEditor.Editor
    {
        private const string ProceduralMeshPropertyName = "source";

        private UnityEditor.Editor meshInnerEditor;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();

            DrawExpandableProceduralMeshField();
            EditorGUILayout.Space();

            var filtersProperty = serializedObject.FindProperty("meshFilters");
            EditorGUILayout.PropertyField(filtersProperty, true);

            var collidersProperty = serializedObject.FindProperty("meshColliders");
            EditorGUILayout.PropertyField(collidersProperty, true);

            EditorGUILayout.Space();
            string detachedPropertyName = Application.IsPlaying(target) ? "isDetached" : "startDetached";
            var detachedProperty = serializedObject.FindProperty(detachedPropertyName);
            EditorGUILayout.PropertyField(detachedProperty);

            if (EditorGUI.EndChangeCheck())
                serializedObject.ApplyModifiedProperties();
        }

        private void DrawExpandableProceduralMeshField()
        {
            var proceduralMeshProperty = serializedObject.FindProperty(ProceduralMeshPropertyName);
            var rect = EditorGUILayout.GetControlRect();
            EditorGUI.PropertyField(rect, proceduralMeshProperty);
            if (proceduralMeshProperty.objectReferenceValue)
            {
                proceduralMeshProperty.isExpanded = EditorGUI.Foldout(rect, proceduralMeshProperty.isExpanded, GUIContent.none);
                if (proceduralMeshProperty.isExpanded)
                {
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
            }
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
