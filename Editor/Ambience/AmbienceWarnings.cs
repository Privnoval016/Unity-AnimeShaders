using System.Collections.Generic;

namespace AnimeShaders.EditorTools
{
    /** <summary>What is wrong with an ambience asset or component, as the lines its inspector shows.</summary> */
    internal static class AmbienceWarnings
    {
        #region Public API

        /** <summary>No rows; a row with no material, the wrong shader, shapes counted but not given, or no motes; a sky twice or missing; a row that hides everything.</summary> */
        public static IEnumerable<string> Of(AmbienceProfile profile)
        {
            if (profile.Motes.Count == 0)
                yield return "No mote rows: nothing is drawn.";
            for (int i = 0; i < profile.Motes.Count; i++)
            {
                MoteRow row = profile.Motes[i];
                if (row.Material == null)
                    yield return $"Mote row {i + 1} has no material: it is left out.";
                else if (row.Material.shader == null || row.Material.shader.name != AnimeShaderIds.MoteShader)
                    yield return $"Mote row {i + 1}'s material should use {AnimeShaderIds.MoteShader}.";
                else if (row.Material.GetFloat(AnimeShaderIds.Motes.MoteShapeCount) > 0f && row.Material.GetTexture(AnimeShaderIds.Motes.MoteShapes) == null)
                    yield return $"Mote row {i + 1}'s material counts shapes but has none: its motes are squares.";
                if (row.Count <= 0)
                    yield return $"Mote row {i + 1} has no motes: it is left out.";
            }
            var seen = new HashSet<SkyPreset>();
            for (int i = 0; i < profile.Skies.Count; i++)
            {
                AmbienceSkyRow row = profile.Skies[i];
                if (row.Sky == null)
                    yield return $"Sky row {i + 1} has no sky.";
                else if (!seen.Add(row.Sky))
                    yield return $"{row.Sky.name} has more than one row: the first is used.";
                if (row.Motes <= 0f && row.Glow <= 0f)
                    yield return $"Sky row {i + 1} draws no motes.";
            }
        }

        /** <summary>No profile; no director in the loaded scenes.</summary> */
        public static IEnumerable<string> Of(AmbienceProfile areaProfile, bool hasDirector)
        {
            if (areaProfile == null)
                yield return "No profile: the area does nothing.";
            if (!hasDirector)
                yield return "No Ambience Director: nothing draws the area's profile.";
        }

        #endregion
    }
}
