using UnityEditor;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="WindSettings" />' inspector: warns when its strength leaves everything still.</summary> */
    [CustomEditor(typeof(WindSettings))]
    public sealed class WindSettingsEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warning.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (((WindSettings)target).Strength <= 0f)
                EditorGUILayout.HelpBox("Strength 0: nothing moves.", MessageType.Warning);
        }

        #endregion
    }
}
