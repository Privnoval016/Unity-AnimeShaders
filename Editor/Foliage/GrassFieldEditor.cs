using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="GrassField" />'s inspector: warns of missing settings or ground, a ground not on Anime/Ground, an unreadable mask, and shows what is built.</summary> */
    [CustomEditor(typeof(GrassField))]
    public sealed class GrassFieldEditor : Editor
    {
        #region Private Fields

        private const string GroundShader = "Anime/Ground";

        #endregion

        #region Public API

        /** <summary>The fields, the warnings, what is built and a rebuild button.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var field = (GrassField)target;
            var settings = serializedObject.FindProperty("settings").objectReferenceValue as GrassSettings;
            var ground = serializedObject.FindProperty("groundMaterial").objectReferenceValue as Material;
            var mask = serializedObject.FindProperty("densityMask").objectReferenceValue as Texture2D;
            if (settings == null)
                EditorGUILayout.HelpBox("No grass settings: nothing is built.", MessageType.Warning);
            if (ground == null)
                EditorGUILayout.HelpBox("No ground material: nothing is built.", MessageType.Warning);
            else if (ground.shader == null || ground.shader.name != GroundShader)
                EditorGUILayout.HelpBox($"The ground material should use {GroundShader}: the grass takes its colours from it.", MessageType.Warning);
            if (mask != null && !mask.isReadable)
                EditorGUILayout.HelpBox("The density mask is not readable (Read/Write in its import settings): it is ignored.", MessageType.Warning);
            EditorGUILayout.LabelField("Built", $"{field.ChunkCount} chunks");
            if (GUILayout.Button("Rebuild"))
                field.Build();
        }

        #endregion
    }
}
