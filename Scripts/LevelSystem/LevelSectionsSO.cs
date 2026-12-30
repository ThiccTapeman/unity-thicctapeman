using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>An ordered, reusable collection of baked sections making up one level.</summary>
    [CreateAssetMenu(menuName = "ThiccTapeman/Level System/Sections", fileName = "Level Sections")]
    public sealed class LevelSectionsSO : ScriptableObject
    {
        [SerializeField] private List<LevelSectionSO> sections = new();
        public IReadOnlyList<LevelSectionSO> Sections => sections;
    }
}
