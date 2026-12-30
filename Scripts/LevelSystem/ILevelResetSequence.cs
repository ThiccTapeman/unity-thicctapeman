using System;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>Optional reset presentation. Invoke complete once under cover; keep IsPlaying true through any reveal.</summary>
    public interface ILevelResetSequence
    {
        bool IsPlaying { get; }
        bool TryBeginReset(LevelManager manager, Action complete);
    }
}
