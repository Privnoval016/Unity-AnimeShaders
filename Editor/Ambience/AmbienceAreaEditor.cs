using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>An <see cref="AmbienceArea" />'s inspector: warns with no profile, no director to draw it and a side of 0.</summary> */
    [CustomEditor(typeof(AmbienceArea))]
    public sealed class AmbienceAreaEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warnings.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var profile = serializedObject.FindProperty("profile").objectReferenceValue as AmbienceProfile;
            bool directed = FindAnyObjectByType<AmbienceDirector>() != null;
            foreach (string warning in AmbienceWarnings.Of(profile, directed))
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
            Vector3 size = serializedObject.FindProperty("size").vector3Value;
            if (Mathf.Min(size.x, size.y, size.z) <= 0f)
                EditorGUILayout.HelpBox("A side of the box is 0: nothing is ever inside.", MessageType.Warning);
        }

        #endregion
    }
}
