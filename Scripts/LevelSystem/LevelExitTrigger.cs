using UnityEngine;
using UnityEngine.Events;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>Player-only level exit. Progression runs after physics callbacks have finished.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Gameplay/Level Exit Trigger")]
    public sealed class LevelExitTrigger : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private LayerMask activationLayers = ~0;
        [Tooltip("Empty advances to the next entry in LevelManager.Levels.")]
        [SerializeField] private LevelSectionsSO nextLevel;
        [Tooltip("Disable to only invoke On Exit, for a custom ending or transition.")]
        [SerializeField] private bool loadNextLevel = true;
        [SerializeField] private UnityEvent onExit = new();
        [SerializeField] private UnityEvent onLastLevel = new();

        public bool HasExited { get; private set; }
        private bool exitPending;
        private LevelManager subscribedManager;

        private void Reset()
        {
            var colliders = GetComponents<Collider2D>();
            if (colliders.Length == 0) gameObject.AddComponent<BoxCollider2D>().isTrigger = true;
            else foreach (var collider in colliders) collider.isTrigger = true;
        }

        private void OnEnable()
        {
            Rearm();
            ResolveManager();
        }

        private void OnDisable()
        {
            exitPending = false;
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (subscribedManager == null) return;

            subscribedManager.OnReset -= Rearm;
            subscribedManager.OnLevelBuilt -= Rearm;
            subscribedManager = null;
        }

        private void Rearm()
        {
            HasExited = false;
            exitPending = false;
        }

        private void ResolveManager()
        {
            if (levelManager == null) levelManager = LevelManager.GetInstance();
            if (ReferenceEquals(levelManager, subscribedManager)) return;
            Unsubscribe();
            subscribedManager = levelManager;
            if (subscribedManager != null)
            {
                subscribedManager.OnReset += Rearm;
                subscribedManager.OnLevelBuilt += Rearm;
            }
        }
        private void OnTriggerEnter2D(Collider2D other) => TryExit(other.gameObject);

        /// <summary>Queues the exit for LateUpdate so physics callbacks can finish first.</summary>
        /// <param name="entrant">The object that entered the trigger.</param>
        /// <returns>True if this object queued a new exit.</returns>
        public bool TryExit(GameObject entrant)
        {
            if (entrant == null || string.IsNullOrWhiteSpace(playerTag)
                || (activationLayers.value & (1 << entrant.layer)) == 0) return false;
            for (Transform owner = entrant.transform; owner != null; owner = owner.parent)
                if (owner.CompareTag(playerTag)) return QueueExit();
            return false;
        }

        private bool QueueExit()
        {
            if (!isActiveAndEnabled || HasExited || Time.timeScale <= 0f) return false;
            ResolveManager();
            if (levelManager != null && (levelManager.IsResetting || levelManager.IsBuilding)) return false;
            if (loadNextLevel && levelManager == null)
            {
                Debug.LogWarning("LevelExitTrigger needs a LevelManager to load the next level.", this);
                return false;
            }
            HasExited = exitPending = true;
            return true;
        }

        private void LateUpdate()
        {
            if (!exitPending) return;
            exitPending = false;
            if (Time.timeScale <= 0f || (levelManager != null && (levelManager.IsResetting || levelManager.IsBuilding)))
            {
                HasExited = false;
                return;
            }
            // Capture references: loading a level may unload this trigger's entire section.
            var manager = levelManager;
            var destination = nextLevel;
            bool shouldLoad = loadNextLevel;
            var finished = onLastLevel;
            if (shouldLoad && destination == null && manager != null && manager.levels != null)
            {
                int current = manager.CurrentLevelIndex;
                if (current < 0 && manager.CurrentLevel == null) current = manager.initialLevelIndex;
                if (current >= 0 && current + 1 < manager.levels.Count)
                {
                    destination = manager.levels[current + 1];
                    if (destination == null)
                    {
                        HasExited = false;
                        Debug.LogWarning("Assign the next Sections asset in LevelManager.Levels.", this);
                        return;
                    }
                }
            }
            onExit.Invoke();
            if (!shouldLoad) return;
            if (destination != null && manager != null)
            {
                if (!manager.LoadLevel(destination)) HasExited = false;
                return;
            }
            if (manager == null)
            {
                finished.Invoke();
                return;
            }

            if (!manager.ResetLevelWithTransition(finished.Invoke)) HasExited = false;
        }
    }
}
