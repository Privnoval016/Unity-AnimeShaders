using System.Collections.Generic;
using UnityEngine;
using Ids = AnimeShaders.AnimeShaderIds.Ambience;

namespace AnimeShaders
{
    /**
     * <summary>A scene's ambience and the one writer of its globals: it draws the mote layers of its profile (or of the
     * <see cref="AmbienceArea" /> entered last), applies what the current sky changes, eases to the lowest
     * <see cref="AmbienceHold" /> on unscaled time, scales the wind's gusts and quietens smoke and light shafts. Every
     * profile is built once, as it is known, in the Editor too; a step allocates nothing. Only the one enabled last draws
     * and writes; as it goes it clears the globals and the one before it takes over.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class AmbienceDirector : MonoBehaviour
    {
        #region Inspector Fields

        [Tooltip("The ambience where no area says otherwise. None: no motes.")]
        [SerializeField] private AmbienceProfile baseProfile;

        [Tooltip("How strong smoke stays when a hold takes the ambience to nothing: a hush quietens it, never removes it. 1: holds leave it alone.")]
        [SerializeField] [Range(0.2f, 1f)] private float smokeWhenHushed = 0.6f;

        [Tooltip("How strong light shafts stay when a hold takes the ambience to nothing. 1: holds leave them alone.")]
        [SerializeField] [Range(0.2f, 1f)] private float shaftWhenHushed = 0.5f;

        #endregion

        #region Private Fields

        private static readonly EnabledStack<AmbienceDirector> _enabled = new();

        private readonly List<Built> _built = new();
        private readonly List<Renderer> _renderers = new();

        private WindGust _gust;
        private WorldWind _gustWind;
        private float _level = 1f;

        #endregion

        #region Properties

        /** <summary>Every renderer it built, shown or not.</summary> */
        internal IReadOnlyList<Renderer> Renderers => _renderers;

        /** <summary>The intensity now, eased toward the lowest hold.</summary> */
        public float Level => _level;

        /** <summary>The director that draws and writes, or null.</summary> */
        internal static AmbienceDirector Current => _enabled.Current;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            _enabled.Add(this);
            _level = AmbienceHold.Lowest;
            Tick(0f);
        }

        private void LateUpdate()
        {
            Tick(WindMath.Step(Time.captureDeltaTime, Time.unscaledDeltaTime, Time.maximumDeltaTime));
        }

        private void OnDisable()
        {
            ReleaseGust();
            Clear();
            if (!_enabled.Remove(this))
                return;
            Shader.SetGlobalVector(Ids.AnimeAmbience, Vector4.zero);
            Shader.SetGlobalVector(Ids.AnimeAmbienceGlow, Vector4.zero);
        }

        #endregion

        #region Public API

        /** <summary>Takes every layer down and builds it again, after an edit to a row's material.</summary> */
        public void Rebuild()
        {
            Clear();
            Tick(0f);
        }

        #endregion

        #region Helpers

        /** <summary>Moves the ambience on by <paramref name="seconds" />.</summary> */
        internal void Tick(float seconds)
        {
            if (Current != this)
            {
                ReleaseGust();
                ShowOnly(null);
                return;
            }
            AmbienceProfile place = AmbiencePlace.Top;
            AmbienceProfile profile = place != null ? place : baseProfile;
            BuildKnown(profile);
            ShowOnly(profile);
            Ease(seconds);
            Write(profile);
        }

        private void BuildKnown(AmbienceProfile profile)
        {
            bool changed = Ensure(baseProfile) | Ensure(profile);
            IReadOnlyList<AmbienceProfile> known = AmbiencePlace.Known;
            for (int i = 0; i < known.Count; i++)
                changed |= Ensure(known[i]);
            if (changed)
                Collect();
        }

        /** <summary>Builds <paramref name="profile" />'s layers if they are not built or it was edited since; whether it did.</summary> */
        private bool Ensure(AmbienceProfile profile)
        {
            if (profile == null)
                return false;
            for (int i = 0; i < _built.Count; i++)
            {
                if (_built[i].Profile != profile)
                    continue;
                if (_built[i].Version == profile.Version)
                    return false;
                _built[i].Layers.Dispose();
                _built.RemoveAt(i);
                break;
            }
            _built.Add(new Built(profile, new MoteLayers(profile.Motes, gameObject)));
            return true;
        }

        private void Collect()
        {
            _renderers.Clear();
            foreach (Built built in _built)
                _renderers.AddRange(built.Layers.Renderers);
        }

        private void ShowOnly(AmbienceProfile profile)
        {
            WorldWind wind = WorldWind.Current;
            for (int i = 0; i < _built.Count; i++)
            {
                bool shown = profile != null && _built[i].Profile == profile;
                _built[i].Layers.Show(shown);
                if (shown)
                    _built[i].Layers.Drift(wind);
            }
        }

        private void Ease(float seconds)
        {
            float target = AmbienceHold.Lowest;
            float ease = AmbienceHold.Ease;
            _level = ease > 0f ? Mathf.MoveTowards(_level, target, seconds / ease) : target;
        }

        private void Write(AmbienceProfile profile)
        {
            SkyPresetApplier sky = SkyPresetApplier.Current;
            AmbienceSkyRow row = profile != null && sky != null ? profile.RowFor(sky.Preset) : AmbienceSkyRow.Unchanged;
            float motes = 1f - Mathf.Clamp01(row.Motes * _level);
            float glow = 1f - Mathf.Clamp01(row.Glow * _level);
            float smoke = 1f - Mathf.Lerp(smokeWhenHushed, 1f, _level);
            float shaft = 1f - Mathf.Lerp(shaftWhenHushed, 1f, _level);
            Shader.SetGlobalVector(Ids.AnimeAmbience, new Vector4(motes, glow, smoke, shaft));
            Color colour = QualitySettings.activeColorSpace == ColorSpace.Linear ? row.GlowColour.linear : row.GlowColour;
            Shader.SetGlobalVector(Ids.AnimeAmbienceGlow, colour);
            HoldGust(row.Gusts * _level);
        }

        private void HoldGust(float multiplier)
        {
            WorldWind wind = WorldWind.Current;
            if (wind != _gustWind)
            {
                ReleaseGust();
                _gust = wind != null ? wind.PushGust() : null;
                _gustWind = wind;
            }
            if (_gust != null)
                _gust.Multiplier = multiplier;
        }

        private void ReleaseGust()
        {
            _gust?.Dispose();
            _gust = null;
            _gustWind = null;
        }

        private void Clear()
        {
            if (_built.Count == 0)
                return;
            foreach (Built built in _built)
                built.Layers.Dispose();
            _built.Clear();
            Collect();
        }

        /** <summary>A profile's built layers and the version they were built from.</summary> */
        private readonly struct Built
        {
            public AmbienceProfile Profile { get; }

            public int Version { get; }

            public MoteLayers Layers { get; }

            public Built(AmbienceProfile profile, MoteLayers layers)
            {
                Profile = profile;
                Version = profile.Version;
                Layers = layers;
            }
        }

        #endregion
    }
}
