using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="GrassField" />'s inspector: warns of missing settings or ground, a ground not on Anime/Ground, an unreadable mask, nothing built and no wind, and shows what is built and what it holds.</summary> */
    [CustomEditor(typeof(GrassField))]
    public sealed class GrassFieldEditor : Editor
    {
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
            else if (ground.shader == null || ground.shader.name != AnimeShaderIds.GroundShader)
                EditorGUILayout.HelpBox($"The ground material should use {AnimeShaderIds.GroundShader}: the grass takes its colours from it.", MessageType.Warning);
            if (mask != null && !mask.isReadable)
                EditorGUILayout.HelpBox("The density mask is not readable (Read/Write in its import settings): it is ignored.", MessageType.Warning);
            if (settings != null && settings.TemplateMaterial != null && ground != null && field.isActiveAndEnabled && field.ChunkCount == 0)
                EditorGUILayout.HelpBox("Nothing grows: the size or density is 0, the ground layers meet nothing under the field, or it lies wholly inside the ground's circle or a clearing.", MessageType.Warning);
            if (FindAnyObjectByType<WorldWind>() == null)
                EditorGUILayout.HelpBox("No World Wind in the open scenes: the grass stands still and parts round nothing.", MessageType.Warning);
            (int tufts, long bytes) = field.Held;
            EditorGUILayout.LabelField("Built", $"{field.ChunkCount} chunks, {tufts:N0} tufts, {EditorUtility.FormatBytes(bytes)}");
            if (GUILayout.Button("Rebuild"))
                field.Build();
        }

        #endregion
    }
}
