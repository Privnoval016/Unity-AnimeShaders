using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>The profiles areas ask the <see cref="AmbienceDirector" /> for: the one pushed last and not yet let go
     * wins. Areas also make their profiles known as they are switched on, so the director builds them before anyone
     * enters.</summary>
     */
    internal sealed class AmbiencePlace : IDisposable
    {
        #region Private Fields

        private static readonly List<AmbiencePlace> Places = new();
        private static readonly List<AmbienceProfile> Profiles = new();

        #endregion

        #region Properties

        /** <summary>The profile this place asks for; changed, it keeps its turn among the others.</summary> */
        public AmbienceProfile Profile { get; set; }

        /** <summary>The profile asked for now, or null.</summary> */
        public static AmbienceProfile Top => Places.Count > 0 ? Places[Places.Count - 1].Profile : null;

        /** <summary>Every profile an area switched on may ask for, once for each area.</summary> */
        public static IReadOnlyList<AmbienceProfile> Known => Profiles;

        #endregion

        #region Public API

        /** <summary>Asks for <paramref name="profile" /> until disposed.</summary> */
        public static AmbiencePlace Push(AmbienceProfile profile)
        {
            var place = new AmbiencePlace(profile);
            Places.Add(place);
            return place;
        }

        /** <summary>Makes <paramref name="profile" /> known; null is ignored.</summary> */
        public static void Know(AmbienceProfile profile)
        {
            if (profile != null)
                Profiles.Add(profile);
        }

        /** <summary>Takes back one <see cref="Know" /> of <paramref name="profile" />.</summary> */
        public static void Forget(AmbienceProfile profile)
        {
            if (profile != null)
                Profiles.Remove(profile);
        }

        /** <summary>Lets go; again, nothing.</summary> */
        public void Dispose()
        {
            Places.Remove(this);
        }

        #endregion

        #region Helpers

        /** <summary>Forgets everything, as each Play session starts.</summary> */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            Places.Clear();
            Profiles.Clear();
        }

        private AmbiencePlace(AmbienceProfile profile)
        {
            Profile = profile;
        }

        #endregion
    }
}
