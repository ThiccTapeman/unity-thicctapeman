using UnityEngine;

namespace ThiccTapeman.LevelSystem
{
    [DisallowMultipleComponent]
    public class LevelSectionObjectId : MonoBehaviour
    {
        // ------------------------------------ //
        // Identifier                           //
        // ------------------------------------ //
        #region Identifier

        [SerializeField] private string id;

        public string Id => id;

        #endregion

        // ------------------------------------ //
        // Editor ID Generation                 //
        // ------------------------------------ //
        #region Editor ID Generation

#if UNITY_EDITOR
        public void EnsureId()
        {
            if (string.IsNullOrEmpty(id))
            {
                id = System.Guid.NewGuid().ToString();
            }
        }
#endif

        #endregion

        // ------------------------------------ //
        // Identifier Assignment                //
        // ------------------------------------ //
        #region Identifier Assignment

        public void SetId(string value)
        {
            id = value;
        }

        #endregion

    }
}
