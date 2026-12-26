using UnityEngine;

namespace AnimeShaders
{
    /** <summary>How hard a scene's wind blows and how it gusts, as data; held by a <see cref="WorldWind" />.</summary> */
    [CreateAssetMenu(menuName = "Anime Shaders/Wind Settings", fileName = "WindSettings")]
    public sealed class WindSettings : ScriptableObject
    {
        #region Inspector Fields

        [Tooltip("The steady wind across the ground, in metres a second: how fast gusts travel and how hard things lean. 0: nothing moves.")]
        [SerializeField] [Range(0f, 10f)] private float strength = 1.5f;

        [Tooltip("How much a gust adds, as a share of the steady strength. 0: a steady wind.")]
        [SerializeField] [Range(0f, 2f)] private float gustStrength = 0.6f;

        [Tooltip("A typical gust's size across the ground, in metres.")]
        [SerializeField] [Range(1f, 50f)] private float gustSize = 6f;

        [Tooltip("How many times a second things sway to and fro.")]
        [SerializeField] [Range(0f, 3f)] private float swayRate = 0.6f;

        [Header("Used with no sky")]
        [Tooltip("The wind's direction across x and z, used only while no sky preset is applied (a sky's own cloud wind wins).")]
        [SerializeField] private Vector2 direction = new(1f, 0.3f);

        #endregion

        #region Properties

        /** <summary>The steady wind's speed across the ground, in metres a second.</summary> */
        public float Strength => strength;

        /** <summary>What a gust adds, as a share of <see cref="Strength" />.</summary> */
        public float GustStrength => gustStrength;

        /** <summary>A typical gust's size in metres.</summary> */
        public float GustSize => gustSize;

        /** <summary>Sways a second.</summary> */
        public float SwayRate => swayRate;

        /** <summary>The direction across x and z with no sky; any length.</summary> */
        public Vector2 Direction => direction;

        #endregion
    }
}
