using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>A place's ambience as data: its layers of motes and what each sky makes of them. An
     * <see cref="AmbienceDirector" /> draws one; an <see cref="AmbienceArea" /> names another while something is inside
     * it. Wind and quality levels are not here: <see cref="WindSettings" /> and the pack's tiers own them.</summary>
     */
    [CreateAssetMenu(menuName = "Anime Shaders/Ambience Profile", fileName = "AmbienceProfile")]
    public sealed class AmbienceProfile : ScriptableObject
    {
        #region Inspector Fields

        [Tooltip("The layers of motes, each drawn on its own round the camera.")]
        [SerializeField] private List<MoteRow> motes = new();

        [Tooltip("What each sky changes. A sky with no row changes nothing.")]
        [SerializeField] private List<AmbienceSkyRow> skies = new();

        #endregion

        #region Properties

        /** <summary>The mote layers.</summary> */
        public IReadOnlyList<MoteRow> Motes => motes;

        /** <summary>The sky rows.</summary> */
        public IReadOnlyList<AmbienceSkyRow> Skies => skies;

        /** <summary>Goes up with each edit, so what was built from it knows to build again.</summary> */
        internal int Version { get; private set; }

        #endregion

        #region MonoBehaviour Callbacks

        private void OnValidate()
        {
            Changed();
        }

        #endregion

        #region Public API

        /** <summary>The row for <paramref name="sky" />, the first if it has several; <see cref="AmbienceSkyRow.Unchanged" /> with none.</summary> */
        public AmbienceSkyRow RowFor(SkyPreset sky)
        {
            if (sky != null)
                for (int i = 0; i < skies.Count; i++)
                    if (skies[i] != null && skies[i].Sky == sky)
                        return skies[i];
            return AmbienceSkyRow.Unchanged;
        }

        #endregion

        #region Helpers

        /** <summary>Replaces the rows.</summary> */
        internal void SetRows(IEnumerable<MoteRow> moteRows, params AmbienceSkyRow[] skyRows)
        {
            motes.Clear();
            motes.AddRange(moteRows);
            skies.Clear();
            skies.AddRange(skyRows);
            Changed();
        }

        private void Changed()
        {
            Version++;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        #endregion
    }
}
