using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AnimeShaders
{
    /**
     * <summary>A hidden, never-saved renderer of a made mesh with its own copy of a material, in its owner's scene and on
     * its owner's layer. Disposing destroys all three. It is listed in
     * <see cref="AmbienceRenderers" /> while it stands, and casts and receives no shadow.</summary>
     */
    internal sealed class HiddenRenderer : IDisposable
    {
        #region Private Fields

        private readonly GameObject _holder;
        private readonly Mesh _mesh;

        #endregion

        #region Properties

        public Renderer Renderer { get; }

        public Material Material { get; }

        #endregion

        #region Public API

        /** <summary>Draws <paramref name="mesh" />, which it now owns, with a copy of <paramref name="source" />.</summary> */
        public HiddenRenderer(GameObject owner, Mesh mesh, Material source, string suffix)
        {
            _mesh = mesh;
            _holder = new GameObject(mesh.name) { hideFlags = HideFlags.HideAndDontSave, layer = owner.layer };
            SceneManager.MoveGameObjectToScene(_holder, owner.scene);
            _holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = _holder.AddComponent<MeshRenderer>();
            Material = new Material(source) { name = source.name + suffix, hideFlags = HideFlags.DontSave };
            renderer.sharedMaterial = Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic = false;
            Renderer = renderer;
            AmbienceRenderers.Add(renderer);
        }

        /** <summary>Stands the renderer at <paramref name="position" />, unturned and unscaled.</summary> */
        public void Place(Vector3 position)
        {
            _holder.transform.position = position;
        }

        public void Dispose()
        {
            AmbienceRenderers.Remove(Renderer);
            MadeObject.Destroy(_holder);
            MadeObject.Destroy(_mesh);
            MadeObject.Destroy(Material);
        }

        #endregion
    }
}
