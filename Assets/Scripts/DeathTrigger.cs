using UnityEngine;

/// <summary>
/// A trigger volume that kills the player upon contact.
/// </summary>
public class DeathTrigger : MonoBehaviour
{
    /// <summary>
    /// Called when another collider enters the trigger. If it's the player, kills them via PlayerManager.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    void OnTriggerEnter(Collider other)
    {
        GameObject obj = other.gameObject;
        if (obj.name.ToLower() == "player")
        {
            if (Managers.Player != null)
            {
                Managers.Player.Kill();
            }
        }
    }
}
