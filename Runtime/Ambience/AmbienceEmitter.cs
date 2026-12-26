using System.Collections.Generic;
using UnityEngine;

namespace AnimeShaders
{
    /**
     * <summary>A piece of ambience that draws hidden, never-saved renderers: built when it is switched on (in the Editor
     * too), taken down when it is switched off, and moved on each frame on unscaled time, so a freeze or a slow leaves it
     * drifting.</summary>
     */
    [ExecuteAlways]
    public abstract class AmbienceEmitter : MonoBehaviour
    {
        #region Private Fields

        private readonly List<Renderer> _renderers = new();

        #endregion

        #region Properties

        /** <summary>The built renderers.</summary> */
        internal IReadOnlyList<Renderer> Renderers => _renderers;

        /** <summary>What is wrong with its settings, or null.</summary> */
        internal abstract string Warning { get; }

        #endregion

        #region MonoBehaviour Callbacks

        private void OnEnable()
        {
            Build();
        }

        private void LateUpdate()
        {
            Tick();
        }

        private void OnDisable()
        {
            Clear();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += BuildIfStillOn;
        }
#endif

        #endregion

        #region Public API

        /** <summary>Takes what it draws down and, if it is switched on, builds it again from its settings.</summary> */
        public void Build()
        {
            Clear();
            if (!isActiveAndEnabled)
                return;
            Make();
            Advance(0f);
        }

        #endregion

        #region Helpers

        /** <summary>Moves it on by this frame's step.</summary> */
        internal void Tick()
        {
            Advance(WindMath.Step(Time.captureDeltaTime, Time.unscaledDeltaTime, Time.maximumDeltaTime));
        }

        /** <summary>Moves it on by <paramref name="seconds" />, allocating nothing.</summary> */
        internal abstract void Advance(float seconds);

        /** <summary>Makes its renderers, giving each to <see cref="Keep" />.</summary> */
        private protected abstract void Make();

        /** <summary>Lists a renderer it made.</summary> */
        private protected void Keep(Renderer made)
        {
            _renderers.Add(made);
        }

        /** <summary>Takes down what <see cref="Make" /> made.</summary> */
        private protected virtual void Clear()
        {
            _renderers.Clear();
        }

        /** <summary>What is wrong with <paramref name="material" /> for the shader named, or null.</summary> */
        private protected static string MaterialWarning(Material material, string shader)
        {
            if (material == null)
                return "No material: nothing is drawn.";
            return material.shader.name == shader ? null : $"The material's shader is not {shader}.";
        }

        private void BuildIfStillOn()
        {
            if (this != null && isActiveAndEnabled)
                Build();
        }

        #endregion
    }
}
