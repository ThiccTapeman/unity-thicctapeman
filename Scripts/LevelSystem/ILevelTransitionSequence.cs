using System;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>Optional presentation for level changes. Apply the change once under cover; remain playing until revealed.</summary>
    public interface ILevelTransitionSequence
    {
        bool IsPlaying { get; }
        bool TryBeginTransition(LevelManager manager, Action applyChange);
    }
}
