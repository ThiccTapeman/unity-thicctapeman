using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>
    /// Reparents a moving object to the level section it is currently inside.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelSectionDynamicAnchor : MonoBehaviour
    {
        // ------------------------------------ //
        // Configuration And State              //
        // ------------------------------------ //
        #region Configuration And State

        [FormerlySerializedAs("levelSystem")]
        public LevelManager levelManager;
        public bool searchOnEnable = true;
        public bool keepWorldPosition = true;

        private LevelSection currentSection;

        #endregion

        // ------------------------------------ //
        // Manager Lookup                       //
        // ------------------------------------ //
        #region Manager Lookup

        private void OnEnable()
        {
            if (levelManager == null && searchOnEnable)
            {
                levelManager = FindFirstObjectByType<LevelManager>();
            }
        }

        #endregion

        // ------------------------------------ //
        // Section Reparenting                  //
        // ------------------------------------ //
        #region Section Reparenting

        private void LateUpdate()
        {
            if (levelManager == null)
            {
                if (searchOnEnable)
                {
                    levelManager = FindFirstObjectByType<LevelManager>();
                }

                if (levelManager == null)
                {
                    return;
                }
            }

            LevelSection targetSection = levelManager.GetSectionAtPosition(transform.position);
            if (targetSection == null || targetSection == currentSection)
            {
                return;
            }

            Transform targetRoot = targetSection.GetOrCreatePrefabRoot();
            transform.SetParent(targetRoot, keepWorldPosition);
            currentSection = targetSection;
        }

        #endregion

    }
}
