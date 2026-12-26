using System;
using UnityEngine;

namespace AnimeShaders
{
    /** <summary>What one sky makes of the ambience, as data: the shares of the motes and gusts under it and the colour of its glow.</summary> */
    [Serializable]
    public sealed class AmbienceSkyRow
    {
        #region Inspector Fields

        [Tooltip("The sky this row is for.")]
        [SerializeField] private SkyPreset sky;

        [Tooltip("The share of the lit motes drawn under this sky.")]
        [SerializeField] [Range(0f, 1f)] private float motes = 1f;

        [Tooltip("The share of the glowing motes drawn under this sky.")]
        [SerializeField] [Range(0f, 1f)] private float glow = 1f;

        [Tooltip("The wind's gusts under this sky, as a multiple of the wind settings' own.")]
        [SerializeField] [Range(0f, 2f)] private float gusts = 1f;

        [Tooltip("The glowing motes' colour under this sky. Alpha: how much of it replaces the material's; 0 keeps the material's.")]
        [SerializeField] private Color glowColour = new(1f, 0.92f, 0.72f, 0f);

        #endregion

        #region Properties

        /** <summary>What a sky with no row gets: every share 1 and the material's own glow.</summary> */
        public static AmbienceSkyRow Unchanged { get; } = new();

        /** <summary>The sky, or null.</summary> */
        public SkyPreset Sky => sky;

        /** <summary>The share of the lit motes.</summary> */
        public float Motes => motes;

        /** <summary>The share of the glowing motes.</summary> */
        public float Glow => glow;

        /** <summary>The gusts' multiple.</summary> */
        public float Gusts => gusts;

        /** <summary>The glow's colour; alpha is how much it replaces the material's.</summary> */
        public Color GlowColour => glowColour;

        #endregion

        #region Public API

        /** <summary>A row with every number at its default and no sky (the Inspector's).</summary> */
        public AmbienceSkyRow()
        {
        }

        /** <summary>A row for <paramref name="sky" />, for rows built in code.</summary> */
        public AmbienceSkyRow(SkyPreset sky, float motes = 1f, float glow = 1f, float gusts = 1f, Color glowColour = default)
        {
            this.sky = sky;
            this.motes = motes;
            this.glow = glow;
            this.gusts = gusts;
            this.glowColour = glowColour;
        }

        #endregion
    }
}
