using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject that stores the configuration for game levels and their sequence.
/// </summary>
[CreateAssetMenu(fileName = "LevelConfiguration", menuName = "Portal/LevelConfig", order = 1)]
public class LevelConfiguration : ScriptableObject
{
    /// <summary>
    /// Data structure representing a single level's identification and display information.
    /// </summary>
    [System.Serializable]
    public struct LevelData
    {
        /// <summary>
        /// The internal scene name of the level.
        /// </summary>
        public string levelName;

        /// <summary>
        /// The name displayed to the player in the UI.
        /// </summary>
        public string displayName;
    }

    /// <summary>
    /// The list of levels in the game, ordered by their sequence in the campaign.
    /// </summary>
    public List<LevelData> levels;

    /// <summary>
    /// Retrieves the name of the next level in the sequence.
    /// </summary>
    /// <param name="currentLevelName">The name of the currently active level.</param>
    /// <returns>The name of the next level, or null if no further levels exist.</returns>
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

    /// <summary>
    /// Retrieves the display name for a given level scene name.
    /// </summary>
    /// <param name="levelName">The scene name of the level.</param>
    /// <returns>The display name if found, otherwise returns the levelName itself.</returns>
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
