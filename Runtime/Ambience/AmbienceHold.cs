using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>A hold lowering the ambience's intensity until disposed: the lowest of all holds wins, whatever order they
     * are let go in, and the <see cref="AmbienceDirector" /> eases to it on unscaled time.</summary>
     */
    public sealed class AmbienceHold : IDisposable
    {
        #region Private Fields

        private static readonly List<AmbienceHold> Holds = new();

        #endregion

        #region Properties

        /** <summary>The intensity held: 1 changes nothing, 0 leaves no motes and no gusts.</summary> */
        public float Level { get; }

        /** <summary>The seconds a whole 1 of intensity takes to ease as this hold is taken or let go.</summary> */
        private float EaseSeconds { get; }

        /** <summary>The lowest level held, 1 with none.</summary> */
        public static float Lowest
        {
            get
            {
                float lowest = 1f;
                for (int i = 0; i < Holds.Count; i++)
                    lowest = Mathf.Min(lowest, Holds[i].Level);
                return lowest;
            }
        }

        /** <summary>The ease of the hold that last changed <see cref="Lowest" />.</summary> */
        internal static float Ease { get; private set; }

        #endregion

        #region Public API

        /** <summary>Holds the intensity at <paramref name="level" /> (kept in 0..1) until the hold is disposed.</summary> */
        public static AmbienceHold Push(float level, float easeSeconds = 0f)
        {
            var hold = new AmbienceHold(Mathf.Clamp01(level), Mathf.Max(0f, easeSeconds));
            float before = Lowest;
            Holds.Add(hold);
            hold.EaseIfChanged(before);
            return hold;
        }

        /** <summary>Lets go; again, nothing.</summary> */
        public void Dispose()
        {
            float before = Lowest;
            if (Holds.Remove(this))
                EaseIfChanged(before);
        }

        #endregion

        #region Helpers

        /** <summary>Forgets every hold, as each Play session starts.</summary> */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            Holds.Clear();
            Ease = 0f;
        }

        private void EaseIfChanged(float before)
        {
            if (!Mathf.Approximately(before, Lowest))
                Ease = EaseSeconds;
        }

        private AmbienceHold(float level, float easeSeconds)
        {
            Level = level;
            EaseSeconds = easeSeconds;
        }

        #endregion
    }
}
