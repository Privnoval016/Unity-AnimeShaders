using UnityEngine;

namespace AnimeShaders
{
    /** <summary>Writes a grass field's settings onto its material: the values the shader reads that the settings own.</summary> */
    public static class GrassMaterial
    {
        #region Public API

        /** <summary>Sets <paramref name="material" />'s thinning from <paramref name="settings" /> (an end of 0: never thinned).</summary> */
        public static void ApplySettings(Material material, GrassSettings settings)
        {
            material.SetFloat(AnimeShaderIds.MaterialProperties.GrassThinStart, settings.ThinningStart);
            material.SetFloat(AnimeShaderIds.MaterialProperties.GrassThinEnd, settings.ThinningEnd <= 0f ? 0f : Mathf.Max(settings.ThinningEnd, settings.ThinningStart));
            material.SetFloat(AnimeShaderIds.MaterialProperties.GrassShareKept, settings.ShareKept);
            material.SetFloat(AnimeShaderIds.MaterialProperties.GrassLowTierShare, settings.LowTierShare);
        }

        #endregion
    }
}
