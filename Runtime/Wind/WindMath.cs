using System;
using UnityEngine;

namespace AnimeShaders
{
    /** <summary>The wind's arithmetic: its frame step, its wraps and the gust field's period.</summary> */
    public static class WindMath
    {
        #region Properties

        /** <summary>How many gust sizes the gust noise (the pack noise's G channel) spans before it repeats.</summary> */
        public const int GustCells = 8;

        /** <summary>The <see cref="Step" /> of the frame now playing: what the wind and all that drifts in it move on by.</summary> */
        public static float FrameStep => Step(Time.captureDeltaTime, Time.unscaledDeltaTime, Time.maximumDeltaTime);

        #endregion

        #region Public API

        /** <summary>The metres after which the gust field repeats for gusts of <paramref name="gustSize" /> metres.</summary> */
        public static float GustPeriod(float gustSize)
        {
            return gustSize * GustCells;
        }

        /**
         * <summary>The seconds the wind advances this frame: the capture's step while frames are captured
         * (<paramref name="captureDelta" /> above 0), else the unscaled step held to <paramref name="maximumDelta" />, so
         * a load stall moves the wind one step.</summary>
         */
        public static float Step(float captureDelta, float unscaledDelta, float maximumDelta)
        {
            return captureDelta > 0f ? captureDelta : Math.Min(unscaledDelta, maximumDelta);
        }

        /** <summary><paramref name="value" /> wrapped into 0 up to (not including) <paramref name="period" />; 0 for a period of 0 or less.</summary> */
        public static double Wrap(double value, double period)
        {
            if (period <= 0d)
                return 0d;
            double wrapped = value - Math.Floor(value / period) * period;
            return wrapped < period ? wrapped : 0d;
        }

        #endregion
    }
}
