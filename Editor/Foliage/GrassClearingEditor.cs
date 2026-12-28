using UnityEditor;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="GrassClearing" />'s inspector: the shape's own size only, and warnings for one of no size and for no field to clear.</summary> */
    [CustomEditor(typeof(GrassClearing))]
    public sealed class GrassClearingEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warnings.</summary> */
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty shape = serializedObject.FindProperty("shape");
            SerializedProperty radius = serializedObject.FindProperty("radius");
            SerializedProperty size = serializedObject.FindProperty("size");
            SerializedProperty softEdge = serializedObject.FindProperty("softEdge");
            bool disc = shape.enumValueIndex == (int)GrassClearingShape.Disc;
            EditorGUILayout.PropertyField(shape);
            EditorGUILayout.PropertyField(disc ? radius : size);
            EditorGUILayout.PropertyField(softEdge);
            serializedObject.ApplyModifiedProperties();

            bool hasSize = disc ? radius.floatValue > 0f : size.vector2Value.x > 0f && size.vector2Value.y > 0f;
            if (!hasSize)
                EditorGUILayout.HelpBox(softEdge.floatValue > 0f ? "No size: grass only thins toward its middle." : "No size: nothing is cleared.", MessageType.Warning);
            if (FindAnyObjectByType<GrassField>() == null)
                EditorGUILayout.HelpBox("No Grass Field in the open scenes: there is nothing to clear.", MessageType.Warning);
        }

        #endregion
    }
}
