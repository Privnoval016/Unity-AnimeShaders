using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="WorldWind" />'s inspector: warns with no settings and with a second wind in its scene.</summary> */
    [CustomEditor(typeof(WorldWind))]
    public sealed class WorldWindEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warnings.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (serializedObject.FindProperty("settings").objectReferenceValue == null)
                EditorGUILayout.HelpBox("No wind settings: the air is still.", MessageType.Warning);
            if (SharesItsScene((WorldWind)target))
                EditorGUILayout.HelpBox("Another World Wind is in this scene: only the one enabled last writes.", MessageType.Warning);
        }

        #endregion

        #region Helpers

        private static bool SharesItsScene(WorldWind wind)
        {
            foreach (WorldWind other in FindObjectsByType<WorldWind>(FindObjectsInactive.Exclude))
                if (other != wind && other.gameObject.scene == wind.gameObject.scene)
                    return true;
            return false;
        }

        #endregion
    }
}
