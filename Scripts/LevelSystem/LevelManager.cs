using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>
    /// Activates level sections based on camera bounds.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelManager : MonoBehaviour
    {
        // ------------------------------------ //
        // Instance Handling                    //
        // ------------------------------------ //
        #region Instance Handling

        private static LevelManager instance;

        public event Action OnReset;
        public event Action OnResetStarted;
        /// <summary>Raised after a complete section build, including asynchronous builds. Cancelled builds do not notify.</summary>
        public event Action OnLevelBuilt;
        public event Action<Checkpoint> OnCheckpoint;
        public event Action<string, int> OnEventReported;

        public static LevelManager GetInstance()
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<LevelManager>();
            }

            return instance;
        }

        #endregion

        // ------------------------------------ //
        // Configuration And State              //
        // ------------------------------------ //
        #region Configuration And State

        public Camera targetCamera;
        [Min(0f)] public float activationBuffer = 2f;
        [Min(0)] public int loadBufferSections = 1;
        public bool unloadOutOfRange = true;
        public bool autoCollectSections = true;
        public bool autoBuildOnAwake = false;
        public bool buildAsync = false;
        [Min(1)] public int sectionsPerFrame = 1;
        public List<LevelSection> sections = new List<LevelSection>();
        public List<LevelSectionSO> sectionData = new List<LevelSectionSO>();
        [Tooltip("One Sections asset per level. An empty list keeps the original Section Data workflow.")]
        public List<LevelSectionsSO> levels = new List<LevelSectionsSO>();
        [Min(0)] public int initialLevelIndex;
        public LevelSectionsSO CurrentLevel { get; private set; }
        public int CurrentLevelIndex { get; private set; } = -1;
        public bool IsBuilding { get; private set; }
        private Coroutine buildRoutine;
        public Vector3 buildOrigin = Vector3.zero;
        public Vector2 buildDirection = Vector2.right;
        [Tooltip("Gap between sections along the build direction. Negative values overlap sections (for example -1 overlaps by one unit).")]
        public float sectionSpacing = 1f;
        public bool applySectionDataOnBuild = true;

        private readonly HashSet<string> orderMismatchLogs = new HashSet<string>();
        private readonly Dictionary<string, int> eventCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> usedMirrorTriggers = new HashSet<string>();

        [Header("Checkpoint Spawn Filtering")]
        [Tooltip("Prefab placement layers to skip in sections before the current checkpoint. Nothing skips no prefabs.")]
        public LayerMask skipSpawnLayersBeforeCheckpoint;

        private int checkpointSectionIndex = -1;

        public Checkpoint CurrentCheckpoint { get; private set; }
        public IReadOnlyDictionary<string, int> EventCounts => eventCounts;
        public int CheckpointSectionIndex => checkpointSectionIndex;

        #endregion

        // ------------------------------------ //
        // Lifecycle                            //
        // ------------------------------------ //
        #region Lifecycle

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;

            if (levels != null && levels.Count > 0 && SelectLevel(initialLevelIndex) && autoBuildOnAwake)
            {
                if (buildAsync) BuildLevelAsync(sectionsPerFrame);
                else BuildLevel();
                return;
            }

            if (autoBuildOnAwake && sectionData != null && sectionData.Count > 0)
            {
                if (buildAsync)
                {
                    BuildLevelAsync(sectionsPerFrame);
                }
                else
                {
                    BuildLevel();
                }
                return;
            }

            if (autoCollectSections)
            {
                CollectSections();
            }
        }

        private void LateUpdate()
        {
            if (IsBuilding || targetCamera == null)
            {
                return;
            }

            Bounds cameraBounds = GetCameraBounds(targetCamera, activationBuffer);
            Bounds cameraBoundsNoBuffer = GetCameraBounds(targetCamera, 0f);

            int minIndex;
            int maxIndex;
            if (!TryGetSectionRange(cameraBoundsNoBuffer, out minIndex, out maxIndex))
            {
                return;
            }

            int bufferedMin = Mathf.Max(0, minIndex - loadBufferSections);
            int bufferedMax = Mathf.Min(sections.Count - 1, maxIndex + loadBufferSections);

            for (int i = 0; i < sections.Count; i++)
            {
                LevelSection section = sections[i];
                if (section == null)
                {
                    continue;
                }

                ValidateSectionNeighbors(i, section);

                bool inRange = i >= bufferedMin && i <= bufferedMax;
                if (inRange)
                {
                    if (!section.IsLoaded())
                    {
                        section.ApplyFromData(true);
                    }

                    if (!section.gameObject.activeSelf)
                    {
                        section.SetSectionActive(true);
                    }
                }
                else
                {
                    if (section.gameObject.activeSelf)
                    {
                        section.SetSectionActive(false);
                    }

                    if (unloadOutOfRange)
                    {
                        section.UnloadSectionContents();
                    }
                }
            }
        }

        #endregion

        // ------------------------------------ //
        // Level Building                       //
        // ------------------------------------ //
        #region Level Building

        public void CollectSections()
        {
            sections.Clear();
            GetComponentsInChildren(true, sections);
        }

        /// <summary>Loads the selected sections, optionally using the registered transition.</summary>
        /// <param name="index">The zero-based index in levels.</param>
        /// <returns>True when the change was accepted. Listen to OnLevelBuilt for completion.</returns>
        public bool LoadLevel(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count || levels[index] == null) return false;
            var level = levels[index];
            return PresentLevelChange(() =>
            {
                SelectLevelData(level, index);
                BuildSelectedLevel();
            });
        }

        public bool LoadLevel(LevelSectionsSO level)
        {
            if (level == null) return false;
            return PresentLevelChange(() =>
            {
                SelectLevelData(level, levels != null ? levels.IndexOf(level) : -1);
                BuildSelectedLevel();
            });
        }

        private void BuildSelectedLevel()
        {
            if (Application.isPlaying && buildAsync) BuildLevelAsync(sectionsPerFrame);
            else BuildLevel();
        }

        private bool PresentLevelChange(Action applyChange)
        {
            if (Application.isPlaying && resetSequence is ILevelTransitionSequence presentation)
            {
                if (IsResetting || IsBuilding || presentation.IsPlaying) return false;
                return presentation.TryBeginTransition(this, applyChange);
            }
            applyChange();
            return true;
        }

        /// <summary>Runs a caller's change under the registered presentation, or immediately when none is registered.</summary>
        public bool RunTransition(Action whenCovered)
        {
            if (whenCovered == null || IsResetting || IsBuilding) return false;
            return PresentLevelChange(whenCovered);
        }

        /// <summary>Prepares a fresh attempt under the optional transition, then invokes whenReset under cover.</summary>
        public bool ResetLevelWithTransition(Action whenReset = null)
        {
            if (IsResetting || IsBuilding) return false;
            return PresentLevelChange(() => { ResetImmediately(); whenReset?.Invoke(); });
        }

        private bool SelectLevel(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count || levels[index] == null) return false;
            SelectLevelData(levels[index], index);
            return true;
        }

        private void SelectLevelData(LevelSectionsSO level, int index)
        {
            CurrentLevel = level;
            CurrentLevelIndex = index;
            sectionData = new List<LevelSectionSO>();
            foreach (LevelSectionSO section in level.Sections)
            {
                if (section != null) sectionData.Add(section);
            }

            ClearLevelProgress();
        }

        private void ClearLevelProgress()
        {
            CurrentCheckpoint = null;
            checkpointSectionIndex = -1;
            usedMirrorTriggers.Clear();
            eventCounts.Clear();
            orderMismatchLogs.Clear();
        }

        public void BuildLevel()
        {
            StopBuilding();
            var routine = BuildLevelRoutine(int.MaxValue);
            try { while (routine.MoveNext()) { } }
            finally { (routine as IDisposable)?.Dispose(); }
        }

        public void BuildLevelAsync(int perFrame = 1)
        {
            StopBuilding();
            buildRoutine = StartCoroutine(BuildLevelRoutine(perFrame));
        }

        private void StopBuilding()
        {
            if (buildRoutine != null) StopCoroutine(buildRoutine);
            buildRoutine = null;
            IsBuilding = false;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public System.Collections.IEnumerator BuildLevelRoutine(int perFrame = 1)
        {
            perFrame = Mathf.Max(1, perFrame);
            if (!Application.isPlaying && levels != null && levels.Count > 0) SelectLevel(initialLevelIndex);

            List<LevelSection> childSections = GetChildSections();
            // Snapshot input so changing the source asset cannot mix two levels during a multi-frame build.
            var data = new List<LevelSectionSO>();
            IReadOnlyList<LevelSectionSO> source = CurrentLevel != null ? CurrentLevel.Sections : sectionData;
            if (source != null) foreach (var item in source) if (item != null) data.Add(item);
            sections.Clear();
            foreach (var child in childSections)
            {
                child.SetSectionActive(false);
                child.UnloadSectionContents();
                child.sectionData = null;
            }
            IsBuilding = true;
            try
            {

                Vector3 direction = new Vector3(buildDirection.x, buildDirection.y, 0f);
                if (direction.sqrMagnitude < 0.0001f)
                {
                    direction = Vector3.right;
                }

                direction.Normalize();
                float offset = 0f;
                LevelSection previousSection = null;
                int builtThisFrame = 0;

                for (int i = 0; i < data.Count; i++)
                {
                    LevelSection section = i < childSections.Count
                        ? childSections[i]
                        : CreateSection(i);
                    if (section == null)
                    {
                        continue;
                    }

                    section.sectionData = data[i];
                    sections.Add(section);

                    // A reused scene root must match a newly created section root. Its old
                    // rotation/scale otherwise changes geometry without changing packing widths.
                    section.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    section.transform.localScale = Vector3.one;
                    ResetContentRoot(section, section.tilemapRoot);
                    ResetContentRoot(section, section.prefabRoot);

                    if (applySectionDataOnBuild)
                    {
                        section.ApplyFromData(true);
                    }

                    PlaceSection(section, previousSection, direction, ref offset);
                    section.SetSectionActive(true);
                    previousSection = section;

                    builtThisFrame++;
                    if (builtThisFrame >= perFrame && i < data.Count - 1)
                    {
                        builtThisFrame = 0;
                        yield return null;
                    }
                }
            }
            finally { IsBuilding = false; }
            OnLevelBuilt?.Invoke();
        }

        private void PlaceSection(LevelSection section, LevelSection previousSection, Vector3 direction, ref float offset)
        {
            // Connection metadata is needed even when building without loading contents.
            if (!applySectionDataOnBuild && section.sectionData != null)
            {
                section.SetConnectionHeights(section.sectionData.startLocalY, section.sectionData.endLocalY);
            }

            // Asset bounds are stable even while rebuilt renderers are inactive or have
            // not updated their world bounds yet. Live bounds can depend on the old placement.
            Bounds localBounds = section.sectionData != null && section.sectionData.localBounds.size != Vector3.zero
                ? section.sectionData.localBounds : section.GetLocalBounds();
            float centerProj = Vector3.Dot(direction, localBounds.center);
            float extentProj = Mathf.Abs(direction.x) * localBounds.extents.x +
                               Mathf.Abs(direction.y) * localBounds.extents.y +
                               Mathf.Abs(direction.z) * localBounds.extents.z;
            float minProj = centerProj - extentProj;

            section.transform.localPosition = buildOrigin + direction * (offset - minProj);
            float startWorldY = previousSection != null
                ? previousSection.EndWorldY
                : transform.TransformPoint(buildOrigin).y;
            section.AlignStartToWorldY(startWorldY);
            section.RecalculateBounds();

            offset += extentProj * 2f + sectionSpacing;
        }

        private static void ResetContentRoot(LevelSection section, Transform root)
        {
            if (root == null || root == section.transform || !root.IsChildOf(section.transform)) return;
            root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.localScale = Vector3.one;
        }

        #endregion

        // ------------------------------------ //
        // Camera Bounds And Section Queries    //
        // ------------------------------------ //
        #region Camera Bounds And Section Queries

        private Bounds GetCameraBounds(Camera cam, float buffer)
        {
            Vector3 size = Vector2.zero;
            Vector3 center = Vector2.zero;
            if (cam.orthographic)
            {
                float height = cam.orthographicSize * 2f;
                float width = height * cam.aspect;
                size = new Vector3(width + buffer * 2f, height + buffer * 2f, 0f);
                center = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
                return new Bounds(center, size);
            }

            Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, cam.nearClipPlane));
            Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, cam.nearClipPlane));
            center = (min + max) * 0.5f;
            size = new Vector3(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y), 0f);
            size += new Vector3(buffer * 2f, buffer * 2f, 0f);
            center.z = 0f;
            return new Bounds(center, size);
        }

        private bool BoundsOverlap2D(Bounds a, Bounds b)
        {
            return a.min.x <= b.max.x &&
                   a.max.x >= b.min.x &&
                   a.min.y <= b.max.y &&
                   a.max.y >= b.min.y;
        }

        private bool TryGetSectionRange(Bounds cameraBounds, out int minIndex, out int maxIndex)
        {
            minIndex = -1;
            maxIndex = -1;

            for (int i = 0; i < sections.Count; i++)
            {
                LevelSection section = sections[i];
                if (section == null)
                {
                    continue;
                }

                if (BoundsOverlap2D(cameraBounds, section.GetWorldBounds()))
                {
                    if (minIndex < 0)
                    {
                        minIndex = i;
                    }

                    maxIndex = i;
                }
            }

            if (minIndex >= 0)
            {
                return true;
            }

            float bestDistance = float.MaxValue;
            int bestIndex = -1;
            Vector3 center = cameraBounds.center;
            for (int i = 0; i < sections.Count; i++)
            {
                LevelSection section = sections[i];
                if (section == null)
                {
                    continue;
                }

                float distance = (section.GetWorldBounds().center - center).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
            {
                return false;
            }

            minIndex = bestIndex;
            maxIndex = bestIndex;
            return true;
        }

        public LevelSection GetSectionAtPosition(Vector3 position)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                LevelSection section = sections[i];
                if (section == null)
                {
                    continue;
                }

                Bounds bounds = section.GetWorldBounds();
                if (position.x >= bounds.min.x &&
                    position.x <= bounds.max.x &&
                    position.y >= bounds.min.y &&
                    position.y <= bounds.max.y)
                {
                    return section;
                }
            }

            return null;
        }

        #endregion

        // ------------------------------------ //
        // Checkpoint Handling                  //
        // ------------------------------------ //
        #region Checkpoint Handling

        /// <summary>Updates the active checkpoint before raising OnCheckpoint.</summary>
        /// <param name="checkpoint">The new checkpoint. Null and repeated activations are ignored.</param>
        public void SetCheckpoint(Checkpoint checkpoint)
        {
            if (checkpoint == null || checkpoint == CurrentCheckpoint)
            {
                return;
            }

            CurrentCheckpoint = checkpoint;
            int index = GetSectionIndexAtPosition(checkpoint.transform.position);
            if (index >= 0)
            {
                checkpointSectionIndex = Mathf.Max(checkpointSectionIndex, index);
            }
            OnCheckpoint?.Invoke(checkpoint);
        }

        #endregion

        // ------------------------------------ //
        // Gameplay Events                      //
        // ------------------------------------ //
        #region Gameplay Events

        /// <summary>
        /// Reports a named gameplay event and tracks how many times it has occurred.
        /// </summary>
        public void ReportEvent(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId)) return;
            eventId = eventId.Trim();
            int count = GetEventCount(eventId) + 1;
            eventCounts[eventId] = count;
            OnEventReported?.Invoke(eventId, count);
        }

        public int GetEventCount(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId)) return 0;
            return eventCounts.TryGetValue(eventId.Trim(), out int count) ? count : 0;
        }

        #endregion

        // ------------------------------------ //
        // Reset Handling                       //
        // ------------------------------------ //
        #region Reset Handling

        private ILevelResetSequence resetSequence;
        private bool resetPending;
        /// <summary>True while reset listeners are restoring a fresh attempt without a reset presentation.</summary>
        public bool IsImmediateReset { get; private set; }
        public bool IsResetting
        {
            get => resetPending || (resetSequence != null && resetSequence.IsPlaying);
            private set => resetPending = value;
        }
        public bool HasResetSequence => resetSequence != null;

        /// <summary>Registers one game's optional death/reset presentation without coupling the level system to it.</summary>
        public bool RegisterResetSequence(ILevelResetSequence sequence)
        {
            if (sequence == null || (resetSequence != null && !ReferenceEquals(resetSequence, sequence))) return false;
            resetSequence = sequence;
            return true;
        }

        public void UnregisterResetSequence(ILevelResetSequence sequence)
        {
            if (ReferenceEquals(resetSequence, sequence)) resetSequence = null;
        }

        public void ResetLevel()
        {
            if (IsResetting) return;
            IsResetting = true;
            bool completed = false;
            void Complete()
            {
                if (completed) return;
                completed = true;
                CompleteReset();
            }
            try
            {
                OnResetStarted?.Invoke();
                if (resetSequence != null && resetSequence.TryBeginReset(this, Complete)) return;
                Complete();
            }
            catch
            {
                IsResetting = false;
                throw;
            }
        }

        /// <summary>Clears progress and notifies OnReset synchronously, without OnResetStarted or the registered sequence.</summary>
        public void ResetLevelImmediately()
        {
            if (IsResetting || IsBuilding) return;
            ResetImmediately();
        }

        private void ResetImmediately()
        {
            IsResetting = true;
            IsImmediateReset = true;
            try
            {
                ClearLevelProgress();
                CompleteReset();
            }
            finally { IsImmediateReset = false; IsResetting = false; }
        }

        private void CompleteReset()
        {
            try
            {
                usedMirrorTriggers.Clear();
                OnReset?.Invoke();
            }
            finally { IsResetting = false; }
        }

        internal bool IsMirrorTriggerUsed(LevelSection section, string triggerId)
            => section != null && usedMirrorTriggers.Contains(section.GetInstanceID() + ":" + triggerId);

        internal void MarkMirrorTriggerUsed(LevelSection section, string triggerId)
        {
            if (section != null) usedMirrorTriggers.Add(section.GetInstanceID() + ":" + triggerId);
        }

        #endregion

        // ------------------------------------ //
        // Spawn Filtering                      //
        // ------------------------------------ //
        #region Spawn Filtering

        /// <summary>
        /// Filters any selected placement layer before the current checkpoint.
        /// </summary>
        public bool ShouldSkipSpawn(LevelSection section, int placementLayer)
        {
            if (section == null || placementLayer < 0 || placementLayer > 31) return false;
            if ((skipSpawnLayersBeforeCheckpoint.value & (1 << placementLayer)) == 0) return false;
            if (checkpointSectionIndex < 0) return false;
            int index = sections.IndexOf(section);
            return index >= 0 && index < checkpointSectionIndex;
        }

        #endregion

        // ------------------------------------ //
        // Section Helpers                      //
        // ------------------------------------ //
        #region Section Helpers

        private int GetSectionIndexAtPosition(Vector3 position)
        {
            if (sections == null || sections.Count == 0) return -1;
            LevelSection section = GetSectionAtPosition(position);
            if (section == null) return -1;
            return sections.IndexOf(section);
        }

        private List<LevelSection> GetChildSections()
        {
            List<LevelSection> list = new List<LevelSection>();
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                LevelSection section = child.GetComponent<LevelSection>();
                if (section != null)
                {
                    list.Add(section);
                }
            }

            return list;
        }

        private LevelSection CreateSection(int index)
        {
            GameObject go = new GameObject($"Section_{index}");
            go.transform.SetParent(transform, false);
            return go.AddComponent<LevelSection>();
        }

        #endregion

        // ------------------------------------ //
        // Neighbor Validation                  //
        // ------------------------------------ //
        #region Neighbor Validation

        private void ValidateSectionNeighbors(int index, LevelSection section)
        {
            if (section == null)
            {
                return;
            }

            LevelSection ahead = index + 1 < sections.Count ? sections[index + 1] : null;
            LevelSection behind = index - 1 >= 0 ? sections[index - 1] : null;

            if (section.needSectionAhead != null)
            {
                string key = $"{section.GetInstanceID()}_ahead";
                bool mismatch = ahead != section.needSectionAhead;
                if (mismatch)
                {
                    if (!orderMismatchLogs.Contains(key))
                    {
                        Debug.LogWarning(
                            $"{name}: Section '{section.name}' expects ahead '{section.needSectionAhead.name}' but found '{GetSectionName(ahead)}'.",
                            section);
                        orderMismatchLogs.Add(key);
                    }
                }
                else
                {
                    orderMismatchLogs.Remove(key);
                }
            }

            if (section.needSectionBehind != null)
            {
                string key = $"{section.GetInstanceID()}_behind";
                bool mismatch = behind != section.needSectionBehind;
                if (mismatch)
                {
                    if (!orderMismatchLogs.Contains(key))
                    {
                        Debug.LogWarning(
                            $"{name}: Section '{section.name}' expects behind '{section.needSectionBehind.name}' but found '{GetSectionName(behind)}'.",
                            section);
                        orderMismatchLogs.Add(key);
                    }
                }
                else
                {
                    orderMismatchLogs.Remove(key);
                }
            }
        }

        private string GetSectionName(LevelSection section)
        {
            return section != null ? section.name : "none";
        }

        #endregion

    }
}
