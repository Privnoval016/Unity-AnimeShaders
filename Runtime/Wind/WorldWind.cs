using System.Collections.Generic;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Wind;

namespace AnimeShaders
{
    /**
     * <summary>A scene's wind, and the one writer of the wind's globals: it blows the current sky preset's cloud wind's
     * way (its settings' own with no sky), moving on unscaled time, so a freeze or a slow leaves it drifting. Only the
     * one enabled last writes; as it goes it clears the globals and the one before it writes again. It publishes the grass's benders
     * (<see cref="WindBenders" />) with the wind, once a step.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class WorldWind : MonoBehaviour
    {
        #region Inspector Fields

        [Tooltip("How hard the wind blows and how it gusts. None: still air.")]
        [SerializeField] private WindSettings settings;

        #endregion

        #region Private Fields

        private static readonly EnabledStack<WorldWind> _enabled = new();

        private readonly List<WindGust> _gusts = new();

        private double _travelX;
        private double _travelZ;
        private double _sways;

        #endregion

        #region Properties

        /** <summary>The steady wind blowing now across x and z, in metres a second, its gusts left out; zero with none.</summary> */
        public static Vector2 Steady => Current != null && Current.settings != null ? Current.Direction() * Current.settings.Strength : Vector2.zero;

        /** <summary>The wind that writes, or null.</summary> */
        internal static WorldWind Current => _enabled.Current;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            if (Current == null)
                WindBenders.DropPushes();
            _enabled.Add(this);
            Publish(Direction());
        }

        private void Update()
        {
            Tick(WindMath.FrameStep);
        }

        private void OnDisable()
        {
            if (!_enabled.Remove(this))
                return;
            Shader.SetGlobalVector(Ids.AnimeWind, Vector4.zero);
            Shader.SetGlobalVector(Ids.AnimeWindMotion, Vector4.zero);
            WindBenders.Unpublish();
        }

        #endregion

        #region Public API

        /**
         * <summary>How far the wind has carried something moving at <paramref name="share" /> of its speed, across x and
         * z in metres, wrapped into the caller's own <paramref name="period" /> (the metres after which what it moves
         * repeats). Pass the share here rather than scaling the result, which would jump at the wrap.</summary>
         */
        public Vector2 Offset(float period, float share = 1f)
        {
            return new Vector2((float)WindMath.Wrap(_travelX * share, period), (float)WindMath.Wrap(_travelZ * share, period));
        }

        /** <summary>Scales the gusts by <paramref name="multiplier" /> until the hold is disposed; several holds multiply.</summary> */
        public WindGust PushGust(float multiplier = 1f)
        {
            var gust = new WindGust(_gusts, multiplier);
            _gusts.Add(gust);
            return gust;
        }

        #endregion

        #region Helpers

        /** <summary>Moves the wind on by <paramref name="seconds" /> and writes it, if this is the one that writes.</summary> */
        internal void Tick(float seconds)
        {
            if (Current != this)
                return;
            Vector2 direction = Direction();
            if (settings != null)
            {
                double metres = (double)settings.Strength * seconds;
                _travelX += direction.x * metres;
                _travelZ += direction.y * metres;
                _sways += (double)settings.SwayRate * seconds;
            }
            Publish(direction);
            WindBenders.Write(seconds);
        }

        private Vector2 Direction()
        {
            SkyPresetApplier sky = SkyPresetApplier.Current;
            if (sky != null && sky.Preset != null)
                return sky.Preset.Resolve().Wind.normalized;
            return settings != null ? settings.Direction.normalized : Vector2.zero;
        }

        private float GustMultiplier()
        {
            float product = 1f;
            for (int i = 0; i < _gusts.Count; i++)
                product *= Mathf.Max(0f, _gusts[i].Multiplier);
            return product;
        }

        private void Publish(Vector2 direction)
        {
            if (settings == null)
            {
                Shader.SetGlobalVector(Ids.AnimeWind, Vector4.zero);
                Shader.SetGlobalVector(Ids.AnimeWindMotion, Vector4.zero);
                return;
            }
            float period = WindMath.GustPeriod(settings.GustSize);
            Vector2 scroll = Offset(period);
            Shader.SetGlobalVector(Ids.AnimeWind, new Vector4(direction.x, direction.y, settings.Strength, settings.GustStrength * GustMultiplier()));
            Shader.SetGlobalVector(Ids.AnimeWindMotion, new Vector4(scroll.x, scroll.y, period > 0f ? 1f / period : 0f, (float)WindMath.Wrap(_sways, 1d)));
        }

        #endregion
    }
}
