using System;

namespace ThiccTapeman.FileSystem
{
    /// <summary>
    /// An object whose state can be captured and restored through ObjectData.
    /// </summary>
    public abstract class FileObject
    {
        /// <summary>
        /// A unique key that must be reused for this object across game sessions.
        /// For spawned objects, persist the generated key and reuse it on recreation.
        /// </summary>
        public string Id { get; }

        protected FileObject(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An object must have a persistent ID.", nameof(id));
            }

            Id = id;
        }

        public ObjectData Serialize()
        {
            ObjectData data = SerializeData();
            if (data == null)
            {
                throw new InvalidOperationException("SerializeData must return object data.");
            }

            data.id = Id;
            return data;
        }

        public void Load(ObjectData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (!string.Equals(data.id, Id, StringComparison.Ordinal))
            {
                throw new ArgumentException("The saved data belongs to a different object ID.", nameof(data));
            }

            LoadData(data);
        }

        /// <summary>
        /// Restores this object's state by ID. Returns false if no state was saved for it.
        /// </summary>
        public bool TryLoad(FileData fileData)
        {
            if (fileData == null)
            {
                throw new ArgumentNullException(nameof(fileData));
            }

            ObjectData data = fileData.GetObjectData(Id);
            if (data == null)
            {
                return false;
            }

            Load(data);
            return true;
        }

        protected abstract ObjectData SerializeData();
        protected abstract void LoadData(ObjectData data);
    }
}

