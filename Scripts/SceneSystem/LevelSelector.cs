using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThiccTapeman.SceneSystem
{
    [System.Serializable]
    public struct LevelCompletionParams
    {
        public float completionTimeSeconds;
        public bool completedWithinTime;

        public static LevelCompletionParams FromTime(float completionTimeSeconds, float targetTimeSeconds)
        {
            return new LevelCompletionParams
            {
                completionTimeSeconds = completionTimeSeconds,
                completedWithinTime = completionTimeSeconds <= targetTimeSeconds
            };
        }
    }

    public class LevelSelector : MonoBehaviour
    {
        private static LevelSelector instance;

        public static LevelSelector GetInstance()
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<LevelSelector>();
                if (instance == null)
                {
                    GameObject obj = new GameObject("LevelSelector");
                    instance = obj.AddComponent<LevelSelector>();
                }
            }
            return instance;
        }

        [SerializeField] private List<LevelSO> levels = new List<LevelSO>();
        [SerializeField] private bool dontDestroyOnLoad = true;
        [SerializeField] private bool useSceneTransition = true;

        private int currentLevelIndex = -1;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                instance.OverrideLevels(levels);
                Destroy(gameObject);
                return;
            }
            instance = this;

            if (dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }

            UpdateCurrentLevelIndexFromScene();
            EnsureInitialUnlock();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UpdateCurrentLevelIndexFromScene();
        }

        public LevelSO GetCurrentLevel()
        {
            if (currentLevelIndex < 0 || currentLevelIndex >= levels.Count)
            {
                UpdateCurrentLevelIndexFromScene();
            }

            if (currentLevelIndex >= 0 && currentLevelIndex < levels.Count)
            {
                return levels[currentLevelIndex];
            }

            return null;
        }

        public IReadOnlyList<LevelSO> GetLevels()
        {
            return levels;
        }

        public void LoadLevel(int index)
        {
            if (index < 0 || index >= levels.Count)
            {
                Debug.LogWarning($"LevelSelector: invalid level index {index}.");
                return;
            }

            LevelSO level = levels[index];
            if (level == null || string.IsNullOrWhiteSpace(level.sceneName))
            {
                Debug.LogWarning("LevelSelector: level has no scene name.");
                return;
            }

            currentLevelIndex = index;
            if (useSceneTransition)
            {
                SceneTransition.GetInstance().TransitionToScene(level.sceneName);
                return;
            }

            SceneManager.LoadScene(level.sceneName);
        }

        public void LoadLevel(LevelSO level)
        {
            if (level == null)
            {
                Debug.LogWarning("LevelSelector: level is null.");
                return;
            }

            int index = levels.IndexOf(level);
            if (index < 0)
            {
                Debug.LogWarning($"LevelSelector: level not in list: {level.name}.");
                return;
            }

            LoadLevel(index);
        }

        public void LoadNextLevel()
        {
            if (levels.Count == 0)
            {
                Debug.LogWarning("LevelSelector: no levels configured.");
                return;
            }

            UpdateCurrentLevelIndexFromScene();

            int nextIndex = currentLevelIndex + 1;
            if (nextIndex < levels.Count) LoadLevel(nextIndex);
        }

        public void CompleteLevel(LevelCompletionParams completionParams)
        {
            LevelSO currentLevel = GetCurrentLevel();
            if (currentLevel == null)
            {
                Debug.LogWarning("LevelSelector: no current level found to complete.");
                return;
            }

            SetLevelUnlocked(currentLevel, true);
            SaveCompletion(currentLevel, completionParams);
            UnlockNextLevel(currentLevel);
            LoadNextLevel();
        }

        public bool IsLevelCompleted(LevelSO level)
        {
            string levelId = GetLevelId(level);
            if (string.IsNullOrEmpty(levelId)) return false;
            return PlayerPrefs.GetInt(CompletedKey(levelId), 0) == 1;
        }

        public bool IsLevelUnlocked(LevelSO level)
        {
            if (level == null) return false;
            string levelId = GetLevelId(level);
            if (string.IsNullOrEmpty(levelId)) return false;
            if (!PlayerPrefs.HasKey(UnlockedKey(levelId)))
            {
                return level.defaultUnlocked;
            }
            return PlayerPrefs.GetInt(UnlockedKey(levelId), 0) == 1;
        }

        public void SetLevelUnlocked(LevelSO level, bool unlocked)
        {
            if (level == null) return;
            string levelId = GetLevelId(level);
            if (string.IsNullOrEmpty(levelId)) return;
            PlayerPrefs.SetInt(UnlockedKey(levelId), unlocked ? 1 : 0);
            PlayerPrefs.Save();
        }

        public bool IsNextLevel(LevelSO level)
        {
            if (level == null) return false;
            for (int i = 0; i < levels.Count; i++)
            {
                LevelSO entry = levels[i];
                if (entry == null) continue;
                if (!IsLevelUnlocked(entry)) continue;
                if (IsLevelCompleted(entry)) continue;
                return entry == level;
            }
            return false;
        }

        public bool WasCompletedWithinTime(LevelSO level)
        {
            string levelId = GetLevelId(level);
            if (string.IsNullOrEmpty(levelId)) return false;
            return PlayerPrefs.GetInt(CompletedWithinTimeKey(levelId), 0) == 1;
        }

        public float GetBestTime(LevelSO level)
        {
            string levelId = GetLevelId(level);
            if (string.IsNullOrEmpty(levelId)) return -1f;
            return PlayerPrefs.GetFloat(BestTimeKey(levelId), -1f);
        }

        private void UpdateCurrentLevelIndexFromScene()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            currentLevelIndex = GetLevelIndexByScene(sceneName);
        }

        private int GetLevelIndexByScene(string sceneName)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null) continue;
                if (levels[i].sceneName == sceneName)
                {
                    return i;
                }
            }

            return -1;
        }

        private void SaveCompletion(LevelSO level, LevelCompletionParams completionParams)
        {
            string levelId = GetLevelId(level);
            if (string.IsNullOrEmpty(levelId))
            {
                Debug.LogWarning("LevelSelector: level has no id.");
                return;
            }

            PlayerPrefs.SetInt(CompletedKey(levelId), 1);
            if (completionParams.completedWithinTime)
            {
                PlayerPrefs.SetInt(CompletedWithinTimeKey(levelId), 1);
            }

            if (completionParams.completionTimeSeconds > 0f)
            {
                float bestTime = PlayerPrefs.GetFloat(BestTimeKey(levelId), -1f);
                if (bestTime < 0f || completionParams.completionTimeSeconds < bestTime)
                {
                    PlayerPrefs.SetFloat(BestTimeKey(levelId), completionParams.completionTimeSeconds);
                }
            }

            PlayerPrefs.Save();
        }

        private void EnsureInitialUnlock()
        {
            if (levels.Count == 0) return;

            bool anyUnlocked = false;
            for (int i = 0; i < levels.Count; i++)
            {
                if (IsLevelUnlocked(levels[i]))
                {
                    anyUnlocked = true;
                    break;
                }
            }

            if (!anyUnlocked)
            {
                SetLevelUnlocked(levels[0], true);
            }
        }

        private void UnlockNextLevel(LevelSO currentLevel)
        {
            int index = levels.IndexOf(currentLevel);
            if (index < 0) return;
            int nextIndex = index + 1;
            if (nextIndex < levels.Count && levels[nextIndex] != null)
            {
                SetLevelUnlocked(levels[nextIndex], true);
            }
        }

        private void OverrideLevels(List<LevelSO> newLevels)
        {
            if (newLevels == null || newLevels.Count == 0) return;
            levels = new List<LevelSO>(newLevels);
            UpdateCurrentLevelIndexFromScene();
            EnsureInitialUnlock();
        }

        private string GetLevelId(LevelSO level)
        {
            if (level == null) return string.Empty;
            if (!string.IsNullOrWhiteSpace(level.levelId)) return level.levelId;
            if (!string.IsNullOrWhiteSpace(level.sceneName)) return level.sceneName;
            return level.name;
        }

        private string CompletedKey(string levelId)
        {
            return $"LevelCompleted_{levelId}";
        }

        private string CompletedWithinTimeKey(string levelId)
        {
            return $"LevelCompletedWithinTime_{levelId}";
        }

        private string BestTimeKey(string levelId)
        {
            return $"LevelBestTime_{levelId}";
        }

        private string UnlockedKey(string levelId)
        {
            return $"LevelUnlocked_{levelId}";
        }
    }
}
