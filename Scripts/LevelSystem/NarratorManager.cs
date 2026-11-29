using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>
    /// Plays configurable narration for named events reported by the level manager.
    /// </summary>
    [DisallowMultipleComponent]
    public class NarratorManager : MonoBehaviour
    {
        // ------------------------------------ //
        // Narration Types                      //
        // ------------------------------------ //
        #region Narration Types

        [Serializable]
        public class NarrationTier
        {
            [Min(1)] public int minimumCount = 1;
            public List<string> narrationNames = new List<string>();
            public string narrationGroup;
        }

        [Serializable]
        public class EventNarration
        {
            public string eventId;
            public List<NarrationTier> tiers = new List<NarrationTier>();
        }

        #endregion

        // ------------------------------------ //
        // Configuration                        //
        // ------------------------------------ //
        #region Configuration

        [Header("Event Narration")]
        [SerializeField] private List<EventNarration> eventNarrations = new List<EventNarration>();
        [SerializeField] private List<NarrationTier> defaultTiers = new List<NarrationTier>();

        [Header("Playback")]
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private Transform narrationOrigin;
        [SerializeField] private bool followOrigin = true;
        [Range(0f, 2f)] [SerializeField] private float volumeMultiplier = 1f;

        #endregion

        // ------------------------------------ //
        // Event Subscription                   //
        // ------------------------------------ //
        #region Event Subscription

        private void OnEnable()
        {
            if (levelManager == null) levelManager = LevelManager.GetInstance();
            if (levelManager != null) levelManager.OnEventReported += PlayEvent;
        }

        private void OnDisable()
        {
            if (levelManager != null) levelManager.OnEventReported -= PlayEvent;
        }

        #endregion

        // ------------------------------------ //
        // Narration Playback                   //
        // ------------------------------------ //
        #region Narration Playback

        /// <summary>
        /// Plays the matching event tier, falling back to the configured default tiers.
        /// </summary>
        public void PlayEvent(string eventId, int count = 1)
        {
            string narrationName = ResolveNarrationName(eventId, count);
            if (string.IsNullOrWhiteSpace(narrationName) || SoundManager.Instance == null) return;

            Transform origin = narrationOrigin != null ? narrationOrigin : transform;
            SoundManager.Instance.PlayNarration(
                narrationName, origin.position, followOrigin ? origin : null, volumeMultiplier);
        }

        #endregion

        // ------------------------------------ //
        // Event And Tier Selection             //
        // ------------------------------------ //
        #region Event And Tier Selection

        public string ResolveNarrationName(string eventId, int count)
        {
            if (count <= 0) return null;
            if (!string.IsNullOrWhiteSpace(eventId) && eventNarrations != null)
            {
                foreach (EventNarration entry in eventNarrations)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.eventId)) continue;
                    if (!string.Equals(entry.eventId.Trim(), eventId.Trim(), StringComparison.OrdinalIgnoreCase)) continue;

                    string selected = ResolveTier(FindTier(entry.tiers, count));
                    if (!string.IsNullOrWhiteSpace(selected)) return selected;
                    break;
                }
            }

            return ResolveTier(FindTier(defaultTiers, count));
        }

        private static NarrationTier FindTier(List<NarrationTier> tiers, int count)
        {
            if (tiers == null) return null;
            NarrationTier selected = null;
            foreach (NarrationTier tier in tiers)
            {
                if (tier == null || tier.minimumCount < 1 || tier.minimumCount > count) continue;
                if (selected == null || tier.minimumCount > selected.minimumCount) selected = tier;
            }

            return selected;
        }

        #endregion

        // ------------------------------------ //
        // Narration Name Selection             //
        // ------------------------------------ //
        #region Narration Name Selection

        private static string ResolveTier(NarrationTier tier)
        {
            if (tier == null) return null;
            List<string> names = tier.narrationNames;
            if (names != null && names.Count > 0)
            {
                int start = UnityEngine.Random.Range(0, names.Count);
                for (int i = 0; i < names.Count; i++)
                {
                    string candidate = names[(start + i) % names.Count];
                    if (!string.IsNullOrWhiteSpace(candidate)) return candidate;
                }
            }

            return string.IsNullOrWhiteSpace(tier.narrationGroup) ? null : tier.narrationGroup;
        }

        #endregion

    }
}
