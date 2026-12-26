using System;
using NUnit.Framework;
using UnityEditor;
using Object = UnityEngine.Object;

namespace AnimeShaders.Tests
{
    /** <summary>Sets a made object's serialized fields, failing on a name it does not have.</summary> */
    public static class SerializedFields
    {
        #region Public API

        /** <summary>Writes <paramref name="field" /> of <paramref name="target" /> as <paramref name="write" /> says.</summary> */
        public static void Set(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"{target.GetType().Name} has no field {field}");
            write(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion
    }
}
