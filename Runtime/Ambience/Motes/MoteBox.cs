using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>A fixed box of motes: dust in a place, such as inside a <see cref="LightShaft" />. The box stands at this
     * object, or in the middle of the shaft it is given, and shows only while that shaft does; its axes are the
     * world's. It is culled by the material's Pushed By Blows as it was when built: raise that and rebuild.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MoteBox : AmbienceEmitter
    {
        #region Inspector Fields

        [Tooltip("The motes: material, count, box, sizes and movement. Its distance ahead of the camera is not used.")]
        [SerializeField] private MoteRow motes = new(null, 40, new Vector3(0.7f, 1.4f, 0.7f), 0.08f, 11);

        [Tooltip("The shaft whose middle the box stands in, as the sun moves it. Switched off, it takes the motes with it. None: the box stands at this object.")]
        [SerializeField] private LightShaft shaft;

        #endregion

        #region Private Fields

        private MoteLayer _layer;

        #endregion

        #region Properties

        internal override string Warning => motes.Count <= 0 ? "No motes: nothing is drawn."
            : Mathf.Min(motes.BoxSize.x, motes.BoxSize.y, motes.BoxSize.z) <= 0f ? "A side of the box is 0: the motes lie flat or on one spot."
            : MaterialWarning(motes.Material, AnimeShaderIds.MoteShader);

        private Vector3 Centre => shaft != null ? shaft.Middle : transform.position;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = AreaBox.AmbienceColour;
            Gizmos.DrawWireCube(Centre, motes.BoxSize);
        }

        #endregion

        #region Helpers

        internal override void Advance(float seconds)
        {
            if (_layer == null)
                return;
            _layer.Renderer.enabled = shaft == null || shaft.isActiveAndEnabled;
            _layer.Place(Centre);
            _layer.Drift(WorldWind.Current);
        }

        private protected override void Make()
        {
            _layer = MoteLayer.Make(gameObject, motes, false);
            if (_layer != null)
                Keep(_layer.Renderer);
        }

        private protected override void Clear()
        {
            _layer?.Dispose();
            _layer = null;
            base.Clear();
        }

        #endregion
    }
}
