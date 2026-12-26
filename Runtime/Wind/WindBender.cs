using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>A body that parts the grass round it: a sphere that follows this object, registered with
     * <see cref="WindBenders" /> while switched on. A <see cref="WorldWind" /> in the scene publishes it.</summary>
     */
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class WindBender : MonoBehaviour
    {
        #region Inspector Fields

        [Tooltip("How far from its centre the body parts grass, in metres. 0: it parts nothing.")]
        [SerializeField] [Range(0f, 5f)] private float radius = 0.4f;

        [Tooltip("The centre from this object in metres, turned with it. Grass below the sphere's underside is left alone, so keep the underside near the feet.")]
        [SerializeField] private Vector3 offset = new(0f, 0.4f, 0f);

        #endregion

        #region Properties

        /** <summary>The reach in metres; 0 or less parts nothing.</summary> */
        public float Radius => radius;

        /** <summary>Whether it parts anything: it has a reach, and stands in a scene that is played or edited, not a prefab opened alone.</summary> */
        internal bool Parts
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene))
                    return false;
#endif
                return radius > 0f;
            }
        }

        /** <summary>The centre in world space.</summary> */
        public Vector3 Centre => transform.position + transform.rotation * offset;

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            if (radius <= 0f)
                Debug.LogWarning($"{name}: a wind bender with no radius parts nothing.", this);
            WindBenders.Add(this);
        }

        private void OnDisable()
        {
            WindBenders.Remove(this);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            if (TryGetComponent(out CharacterController controller))
                Fit(controller.radius, controller.center.y - controller.height * 0.5f);
            else if (TryGetComponent(out CapsuleCollider capsule))
                Fit(capsule.radius, capsule.center.y - capsule.height * 0.5f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(Centre, Mathf.Max(0f, radius));
        }
#endif

        #endregion

        #region Helpers

#if UNITY_EDITOR
        /** <summary>Takes a capsule's radius, the sphere resting at its foot.</summary> */
        private void Fit(float capsuleRadius, float foot)
        {
            radius = capsuleRadius;
            offset = new Vector3(0f, foot + capsuleRadius, 0f);
        }
#endif

        #endregion
    }
}
