using UnityEditor;
using UnityEngine;

namespace AnimeShaders.EditorTools
{
    /** <summary>A <see cref="GrassSettings" />' inspector: warns of a missing or wrong template, thinning that ends before it starts, and a chunk over the tuft ceiling.</summary> */
    [CustomEditor(typeof(GrassSettings))]
    public sealed class GrassSettingsEditor : Editor
    {
        #region Private Fields

        /** <summary>Tufts in one chunk above which the inspector warns: past it, memory and draw cost grow faster than the look gains.</summary> */
        public const int TuftCeiling = 4096;

        #endregion

        #region Public API

        /** <summary>The fields, then the warnings.</summary> */
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var settings = (GrassSettings)target;
            if (settings.TemplateMaterial == null)
                EditorGUILayout.HelpBox("No template material: a field builds nothing.", MessageType.Warning);
            else if (settings.TemplateMaterial.shader == null || settings.TemplateMaterial.shader.name != AnimeShaderIds.GrassShader)
                EditorGUILayout.HelpBox($"The template must use {AnimeShaderIds.GrassShader}.", MessageType.Warning);
            if (settings.ThinningEnd < settings.ThinningStart)
                EditorGUILayout.HelpBox("Thinning ends before it starts.", MessageType.Warning);
            GrassSettings.ChunkCeiling(settings.Density, settings.ChunkSize, settings.BladesPerTuft.y, out int tufts, out long bytes);
            string estimate = $"Up to {tufts} tufts and {bytes / 1024f / 1024f:0.0} MB a chunk.";
            EditorGUILayout.HelpBox(estimate, tufts > TuftCeiling ? MessageType.Warning : MessageType.Info);
        }

        #endregion
    }
}
