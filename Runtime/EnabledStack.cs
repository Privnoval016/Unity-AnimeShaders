using System.Collections.Generic;

namespace AnimeShaders
{
    /** <summary>The switched-on instances of a component only one of which may act: the one switched on last, and once it goes, the one before it.</summary> */
    internal sealed class EnabledStack<T> where T : class
    {
        #region Private Fields

        private readonly List<T> _enabled = new();

        #endregion

        #region Properties

        /** <summary>The one that acts, or null.</summary> */
        public T Current => _enabled.Count > 0 ? _enabled[^1] : null;

        #endregion

        #region Public API

        /** <summary>Makes <paramref name="instance" /> the one that acts.</summary> */
        public void Add(T instance)
        {
            _enabled.Remove(instance);
            _enabled.Add(instance);
        }

        /** <summary>Takes <paramref name="instance" /> off; whether it was the one that acts.</summary> */
        public bool Remove(T instance)
        {
            bool acted = Current == instance;
            _enabled.Remove(instance);
            return acted;
        }

        #endregion
    }
}
