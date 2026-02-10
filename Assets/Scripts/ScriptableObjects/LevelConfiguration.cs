using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject that stores the configuration for game levels and their sequence.
/// </summary>
[CreateAssetMenu(fileName = "LevelConfiguration", menuName = "Portal/LevelConfig", order = 1)]
public class LevelConfiguration : ScriptableObject
{
    [System.Serializable]
    public struct LevelData
    {
        public string levelName;
        public string displayName;
    }

    public List<LevelData> levels;

    public string GetNextLevel(string currentLevelName)
    {
        for (int i = 0; i < levels.Count; i++)
        {
            if (string.Equals(levels[i].levelName, currentLevelName, System.StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < levels.Count)
                {
                    return levels[i + 1].levelName;
                }
                break;
            }
        }
        return null;
    }

    public string GetLevelDisplayName(string levelName)
    {
        foreach (var level in levels)
        {
            if (string.Equals(level.levelName, levelName, System.StringComparison.OrdinalIgnoreCase))
            {
                return level.displayName;
            }
        }
        return levelName;
    }
}
