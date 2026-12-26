using UnityEditor;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="WindBender" />'s inspector: warns of a radius of 0.</summary> */
    [CustomEditor(typeof(WindBender))]
    [CanEditMultipleObjects]
    public sealed class WindBenderEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warning.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            SerializedProperty radius = serializedObject.FindProperty("radius");
            if (!radius.hasMultipleDifferentValues && radius.floatValue <= 0f)
                EditorGUILayout.HelpBox("No radius: this body parts no grass.", MessageType.Warning);
        }

        #endregion
    }
}
