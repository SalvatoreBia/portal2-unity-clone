using UnityEngine;

/// <summary>
/// A trigger component that detects when the player reaches the end of a level.
/// Notifies the GameMenuManager to display the level completion UI.
/// </summary>
[RequireComponent(typeof(Collider))]
public class VictoryTrigger : MonoBehaviour
{
    /// <summary>
    /// Checks for player entry and triggers the level completion sequence.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (Managers.GameMenu != null)
            {
                Managers.GameMenu.ShowLevelComplete();
            }
        }
    }
}

