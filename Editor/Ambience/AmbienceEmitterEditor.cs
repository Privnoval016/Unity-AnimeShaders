using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>The inspector of every <see cref="AmbienceEmitter" />: its fields, its warning, and a Rebuild button.</summary> */
    [CustomEditor(typeof(AmbienceEmitter), true)]
    public sealed class AmbienceEmitterEditor : Editor
    {
        #region Public API

        /** <summary>The fields, then the warning and the button.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var emitter = (AmbienceEmitter)target;
            if (emitter.Warning != null)
                EditorGUILayout.HelpBox(emitter.Warning, MessageType.Warning);
            if (GUILayout.Button("Rebuild"))
                emitter.Build();
        }

        #endregion
    }
}
