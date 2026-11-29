using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.FileSystem
{
    /// <summary>
    /// The contents of one file, containing the saved state of its objects.
    /// </summary>
    [Serializable]
    public class FileData
    {
        // Preserve the concrete types and fields of object-specific data.
        [SerializeReference] public List<ObjectData> objects = new List<ObjectData>();

        public virtual string GetSaveableString()
        {
            ValidateObjectIds();
            return JsonUtility.ToJson(this);
        }

        /// <summary>
        /// Finds saved state by its persistent ID, regardless of list order.
        /// Returns null if this object has no saved state.
        /// </summary>
        public ObjectData GetObjectData(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An object ID is required.", nameof(id));
            }

            ValidateObjectIds();
            foreach (ObjectData data in objects)
            {
                if (string.Equals(data.id, id, StringComparison.Ordinal))
                {
                    return data;
                }
            }

            return null;
        }

        internal void ValidateObjectIds()
        {
            if (objects == null)
            {
                throw new InvalidOperationException("The saved object list cannot be null.");
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ObjectData data in objects)
            {
                if (data == null || string.IsNullOrWhiteSpace(data.id))
                {
                    throw new InvalidOperationException("Every saved object must have a persistent ID.");
                }

                if (!ids.Add(data.id))
                {
                    throw new InvalidOperationException($"Duplicate saved object ID '{data.id}'.");
                }
            }
        }

        /// <summary>
        /// Called after deserialization to restore any runtime state owned by the data.
        /// </summary>
        public virtual void Load() { }
    }
}
