using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A trigger volume that updates the player's checkpoint when entered.
/// </summary>
public class CheckpointTrigger : MonoBehaviour
{
    /// <summary> Tracks if this trigger has already been activated. </summary>
    private bool _triggered = false;

    /// <summary> List of props that should be tracked at this checkpoint. </summary>
    [SerializeField] private List<GameObject> _currentProps;

    /// <summary>
    /// Called when another collider enters the trigger. If it's the player, updates their checkpoint.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    void OnTriggerEnter(Collider other)
    {
        GameObject obj = other.gameObject;
        GameObject player = Managers.Player.GetPlayer();
        if (obj != player) return;

        if (!_triggered)
        {
            PlayerCheckpoint cp = player.GetComponent<PlayerCheckpoint>();
            cp.UpdateCheckpoint(_currentProps);

            _triggered = true;
        }
    }
}
