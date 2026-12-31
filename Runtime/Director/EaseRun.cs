using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AnimeShaders
{
    /** <summary>One eased change under the light director: how much of it is done, on the director's clock. Ticks only while it runs: before each frame renders, and on the Editor's update outside Play Mode.</summary> */
    internal sealed class EaseRun
    {
        #region Private Fields

        private readonly Action _moved;
        private double _started;
        private float _seconds;
        private bool _hooked;

        #endregion

        #region Properties

        /** <summary>Whether the change is still under way.</summary> */
        public bool Running { get; private set; }

        /** <summary>How much of the change is done, 0 to 1, slow at both ends.</summary> */
        public float Share { get; private set; } = 1f;

        #endregion

        #region Public API

        /** <summary>A change that tells <paramref name="moved" /> each time it has moved on.</summary> */
        public EaseRun(Action moved)
        {
            _moved = moved;
        }

        /** <summary>Starts it from nothing done, over <paramref name="seconds" /> (more than 0).</summary> */
        public void Begin(float seconds)
        {
            _seconds = seconds;
            _started = SkyEase.Clock();
            Share = 0f;
            Running = true;
            Hook();
        }

        /** <summary>Ends it, all done.</summary> */
        public void End()
        {
            Share = 1f;
            Running = false;
            Unhook();
        }

        /** <summary>Moves it to the clock's time and tells of it; nothing when it is not running.</summary> */
        public void Tick()
        {
            if (Advance())
                _moved();
        }

        #endregion

        #region Helpers

        private bool Advance()
        {
            if (!Running)
                return false;
            float t = Mathf.Clamp01((float)((SkyEase.Clock() - _started) / _seconds));
            Share = t * t * (3f - 2f * t);
            if (t >= 1f)
                End();
            return true;
        }

        private void Hook()
        {
            if (_hooked)
                return;
            _hooked = true;
            Application.onBeforeRender += Tick;
#if UNITY_EDITOR
            EditorApplication.update += TickOutsidePlay;
#endif
        }

        private void Unhook()
        {
            if (!_hooked)
                return;
            _hooked = false;
            Application.onBeforeRender -= Tick;
#if UNITY_EDITOR
            EditorApplication.update -= TickOutsidePlay;
#endif
        }

#if UNITY_EDITOR
        /** <summary>The Editor's tick outside Play Mode (a preview, a scrubbed timeline), repainting the views it moved.</summary> */
        private void TickOutsidePlay()
        {
            if (Application.isPlaying || !Advance())
                return;
            _moved();
            SceneView.RepaintAll();
        }
#endif

        #endregion
    }
}
