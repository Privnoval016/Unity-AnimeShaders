using UnityEditor;

namespace AnimeShaders.EditorTools
{
    /** <summary>An <see cref="AmbienceProfile" />'s inspector: the fields, then its warnings.</summary> */
    [CustomEditor(typeof(AmbienceProfile))]
    public sealed class AmbienceProfileEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warnings.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            foreach (string warning in AmbienceWarnings.Of((AmbienceProfile)target))
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }

        #endregion
    }
}
