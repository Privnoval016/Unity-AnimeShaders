using System;
using UnityEngine;

namespace AnimeShaders
{
    /** <summary>One layer of motes, as data: its material (which says lit dust or glow, and its colour), how many, the box they fill round the camera and how they move.</summary> */
    [Serializable]
    public sealed class MoteRow
    {
        #region Inspector Fields

        [Tooltip("An Anime/Motes material: the motes' colour, whether they glow, and how soft they are. The row's numbers below replace the material's.")]
        [SerializeField] private Material material;

        [Tooltip("How many motes fill the box. 0: none.")]
        [SerializeField] [Range(0, 4000)] private int count = 140;

        [Tooltip("The box's size across x, y and z, in metres. A profile's row follows the camera and repeats every box; a Mote Box's stands still.")]
        [SerializeField] private Vector3 boxSize = new(16f, 6f, 16f);

        [Tooltip("How far ahead of the camera, along its view, the middle of a profile's box stands, in metres. A Mote Box does not use it.")]
        [SerializeField] [Range(0f, 30f)] private float ahead = 5f;

        [Tooltip("The smallest and largest mote's width, in metres, its soft edge included.")]
        [SerializeField] private Vector2 sizeRange = new(0.012f, 0.024f);

        [Tooltip("The share of the wind's speed the motes drift at.")]
        [SerializeField] [Range(0f, 2f)] private float driftShare = 0.25f;

        [Tooltip("How far a mote wanders to and fro, in metres, in time with the wind's sway.")]
        [SerializeField] [Range(0f, 1f)] private float wander = 0.07f;

        [Tooltip("Nearer the camera than this, in metres, a mote is gone; it is whole at twice this.")]
        [SerializeField] [Range(0f, 10f)] private float nearFade = 1f;

        [Tooltip("The share of the motes drawn on a quality level that thins scattered things.")]
        [SerializeField] [Range(0f, 1f)] private float lowTierShare = 0.5f;

        [Tooltip("Another number lays the motes out another way.")]
        [SerializeField] private int seed = 1;

        #endregion

        #region Properties

        /** <summary>The layer's material, or null.</summary> */
        public Material Material => material;

        /** <summary>How many motes.</summary> */
        public int Count => count;

        /** <summary>The box's size in metres.</summary> */
        public Vector3 BoxSize => boxSize;

        /** <summary>Metres the box's middle stands ahead of the camera.</summary> */
        public float Ahead => ahead;

        /** <summary>The smallest (x) and largest (y) width in metres.</summary> */
        public Vector2 SizeRange => sizeRange;

        /** <summary>The share of the wind's speed.</summary> */
        public float DriftShare => driftShare;

        /** <summary>Metres a mote wanders.</summary> */
        public float Wander => wander;

        /** <summary>Metres from the camera under which a mote is gone.</summary> */
        public float NearFade => nearFade;

        /** <summary>The share drawn on a thinned quality level.</summary> */
        public float LowTierShare => lowTierShare;

        /** <summary>The layout's seed.</summary> */
        public int Seed => seed;

        #endregion

        #region Public API

        /** <summary>A row with every number at its default and no material (the Inspector's).</summary> */
        public MoteRow()
        {
        }

        /** <summary>A row of <paramref name="count" /> motes of <paramref name="material" />, for rows built in code.</summary> */
        public MoteRow(Material material, int count, Vector3 boxSize, float driftShare = 0.25f, int seed = 1)
        {
            this.material = material;
            this.count = count;
            this.boxSize = boxSize;
            this.driftShare = driftShare;
            this.seed = seed;
        }

        #endregion
    }
}
