using System;

namespace ThiccTapeman.FileSystem
{
    /// <summary>
    /// Saved state for one object. Mark derived classes with Serializable.
    /// </summary>
    [Serializable]
    public abstract class ObjectData
    {
        /// <summary>
        /// Persistent identity of the object this state belongs to.
        /// </summary>
        public string id;
    }
}
