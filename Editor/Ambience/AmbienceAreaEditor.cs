using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>An <see cref="AmbienceArea" />'s inspector: warns with no profile and with no director to draw it.</summary> */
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
        }

        #endregion
    }
}
