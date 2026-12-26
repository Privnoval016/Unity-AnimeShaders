using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>An <see cref="AmbienceDirector" />'s inspector: warns with no profile, no wind and a second director, and rebuilds the layers.</summary> */
    [CustomEditor(typeof(AmbienceDirector))]
    public sealed class AmbienceDirectorEditor : Editor
    {
        #region Public API

        /** <summary>The fields, the warnings and a rebuild button.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (serializedObject.FindProperty("baseProfile").objectReferenceValue == null)
                EditorGUILayout.HelpBox("No profile: no motes outside an area.", MessageType.Warning);
            if (FindAnyObjectByType<WorldWind>() == null)
                EditorGUILayout.HelpBox("No World Wind: motes do not drift, and a sky's gusts do nothing.", MessageType.Warning);
            if (FindObjectsByType<AmbienceDirector>(FindObjectsInactive.Exclude).Count(director => director.enabled) > 1)
                EditorGUILayout.HelpBox("Another Ambience Director is loaded: only the one enabled last draws.", MessageType.Warning);
            if (GUILayout.Button("Rebuild"))
                ((AmbienceDirector)target).Rebuild();
        }

        #endregion
    }
}
