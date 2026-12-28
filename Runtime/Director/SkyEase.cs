using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AnimeShaders
{
    /** <summary>The sky's values under the light director at one moment: brightness, cloud cover and tint (linear).</summary> */
    internal readonly struct SkyValues : IEquatable<SkyValues>
    {
        #region Properties

        /** <summary>The sky as the scene has it: no change.</summary> */
        public static SkyValues Rest => new(1f, 0f, Color.white);

        /** <summary>The sky's and haze's brightness multiplier.</summary> */
        public float Brightness { get; }

        /** <summary>The cloud cover raised to, 0 to 1.</summary> */
        public float Cover { get; }

        /** <summary>The sky's tint, linear; white leaves it.</summary> */
        public Color Tint { get; }

        #endregion

        #region Public API

        /** <summary>Values of a sky.</summary> */
        public SkyValues(float brightness, float cover, Color tint)
        {
            Brightness = brightness;
            Cover = cover;
            Tint = tint;
        }

        /** <summary>The values <paramref name="t" /> of the way from <paramref name="from" /> to <paramref name="to" />.</summary> */
        public static SkyValues Lerp(SkyValues from, SkyValues to, float t) =>
            new(Mathf.Lerp(from.Brightness, to.Brightness, t), Mathf.Lerp(from.Cover, to.Cover, t), Color.Lerp(from.Tint, to.Tint, t));

        /** <inheritdoc /> */
        public bool Equals(SkyValues other) => Brightness.Equals(other.Brightness) && Cover.Equals(other.Cover) && Tint.Equals(other.Tint);

        /** <inheritdoc /> */
        public override bool Equals(object other) => other is SkyValues values && Equals(values);

        /** <inheritdoc /> */
        public override int GetHashCode() => HashCode.Combine(Brightness, Cover, Tint);

        #endregion
    }

    /**
     * <summary>The sky's values eased from where they are toward what the lights set, over a change's seconds on real
     * time (hitstop never stalls it), so a sky gathers and clears instead of snapping. Ticks only while easing.</summary>
     */
    internal static class SkyEase
    {
        #region Private Fields

        private static SkyValues _from = SkyValues.Rest;
        private static SkyValues _to = SkyValues.Rest;
        private static double _started;
        private static float _seconds;
        private static bool _hooked;

        #endregion

        #region Properties

        /** <summary>The sky's values now.</summary> */
        public static SkyValues Now { get; private set; } = SkyValues.Rest;

        /** <summary>Whether a change is still easing.</summary> */
        public static bool Easing { get; private set; }

        /** <summary>Real time, in seconds.</summary> */
        internal static Func<double> RealTime { get; } = () => Time.realtimeSinceStartupAsDouble;

        /** <summary>The clock it eases on, in seconds; real time unless another is given.</summary> */
        internal static Func<double> Clock { get; set; } = RealTime;

        /** <summary>Told each time the eased values move, so they are written.</summary> */
        internal static event Action Moved = delegate { };

        #endregion

        #region Public API

        /** <summary>Eases toward <paramref name="target" /> over <paramref name="seconds" /> from where the sky is now; 0 seconds snaps.</summary> */
        public static void Toward(SkyValues target, float seconds)
        {
            if (Easing && target.Equals(_to))
                return;
            if (seconds <= 0f || target.Equals(Now))
            {
                Snap(target);
                return;
            }

            _from = Now;
            _to = target;
            _seconds = seconds;
            _started = Clock();
            Easing = true;
            Hook();
        }

        /** <summary>Sets the sky to <paramref name="values" /> at once, ending any ease.</summary> */
        public static void Snap(SkyValues values)
        {
            Now = values;
            _from = values;
            _to = values;
            Easing = false;
            Unhook();
        }

        /** <summary>Moves the ease to the clock's time; true when the values moved.</summary> */
        internal static bool Advance()
        {
            if (!Easing)
                return false;
            float t = Mathf.Clamp01((float)((Clock() - _started) / _seconds));
            Now = SkyValues.Lerp(_from, _to, t * t * (3f - 2f * t));
            if (t >= 1f)
            {
                Easing = false;
                Unhook();
            }
            return true;
        }

        #endregion

        #region Helpers

        private static void Hook()
        {
            if (_hooked)
                return;
            _hooked = true;
            Application.onBeforeRender += Tick;
#if UNITY_EDITOR
            EditorApplication.update += TickOutsidePlay;
#endif
        }

        private static void Unhook()
        {
            if (!_hooked)
                return;
            _hooked = false;
            Application.onBeforeRender -= Tick;
#if UNITY_EDITOR
            EditorApplication.update -= TickOutsidePlay;
#endif
        }

        /** <summary>Moves the ease on and has the moved values written.</summary> */
        internal static void Tick()
        {
            if (Advance())
                Moved();
        }

#if UNITY_EDITOR
        /** <summary>The Editor's tick outside Play Mode (a preview, a scrubbed timeline), repainting the views it moved.</summary> */
        private static void TickOutsidePlay()
        {
            if (Application.isPlaying || !Advance())
                return;
            Moved();
            SceneView.RepaintAll();
        }
#endif

        #endregion
    }
}
