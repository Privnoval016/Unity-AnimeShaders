using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>A place with its own ambience: while what it tracks is inside its box the <see cref="AmbienceDirector" />
     * draws its profile, and lets it go once that has passed the box's edge by the margin or as it is switched off. Of
     * areas overlapping, the one entered last wins. It follows its target in Play Mode.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class AmbienceArea : MonoBehaviour
    {
        #region Inspector Fields

        [Tooltip("The ambience inside.")]
        [SerializeField] private AmbienceProfile profile;

        [Tooltip("What decides being inside: a target transform (a player, a camera rig). Empty: the main camera.")]
        [SerializeField] private Transform tracked;

        [Tooltip("The box, in this object's space, centred on it.")]
        [SerializeField] private Vector3 size = new(20f, 8f, 20f);

        [Tooltip("Metres past the box's edge before the area is left, once inside (whatever the box's scale).")]
        [SerializeField, Min(0f)] private float edgeMargin = 1f;

        #endregion

        #region Private Fields

        private AmbiencePlace _place;
        private AmbienceProfile _known;

        #endregion

        #region Properties

        /** <summary>Whether what it tracks is inside and its profile asked for.</summary> */
        public bool Inside => _place != null;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            _known = profile;
            AmbiencePlace.Know(_known);
        }

        private void Update()
        {
            if (Application.isPlaying)
                Step(AreaBox.PositionOf(tracked));
        }

        private void OnDisable()
        {
            Leave();
            AmbiencePlace.Forget(_known);
            _known = null;
        }

        private void OnDrawGizmosSelected()
        {
            AreaBox.DrawGizmo(transform, size, AreaBox.AmbienceColour);
        }

        #endregion

        #region Public API

        /** <summary>Enters or leaves for what it tracks being at <paramref name="position" /> (none: leaves).</summary> */
        public void Step(Vector3? position)
        {
            bool inside = position != null && profile != null
                && AreaBox.Contains(transform, size, position.Value, Inside ? edgeMargin : 0f);
            if (inside && !Inside)
                _place = AmbiencePlace.Push(profile);
            else if (inside)
                _place.Profile = profile;
            else
                Leave();
        }

        #endregion

        #region Helpers

        private void Leave()
        {
            _place?.Dispose();
            _place = null;
        }

        #endregion
    }
}
