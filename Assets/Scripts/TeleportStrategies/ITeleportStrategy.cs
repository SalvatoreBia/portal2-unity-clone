using UnityEngine;

/// <summary>
/// Defines the behavior for objects interacting with portals.
/// Different strategies can be implemented for players, props, or other teleportable entities.
/// </summary>
public interface ITeleportStrategy
{
    /// <summary>
    /// Called every frame while the object is inside a portal's trigger volume.
    /// handles the core teleportation logic and crossing detection.
    /// </summary>
    /// <param name="fromPortal">The portal the object is currently entering.</param>
    /// <param name="toPortal">The destination portal linked to fromPortal.</param>
    void OnPortalStay(GameObject fromPortal, GameObject toPortal);

    /// <summary>
    /// Called when the object leaves a portal's trigger volume.
    /// Used for cleanup and resetting state.
    /// </summary>
    void OnPortalExit();

    /// <summary>
    /// Called when the object first enters a portal's trigger volume.
    /// Initializes teleportation state and creates clones/phantoms if necessary.
    /// </summary>
    /// <param name="fromPortal">The portal being entered.</param>
    /// <param name="toPortal">The target portal.</param>
    void OnPortalEnter(GameObject fromPortal, GameObject toPortal);

    /// <summary>
    /// Standard Unity LateUpdate, used for visual synchronization after physics calculations.
    /// </summary>
    void LateUpdate();

    /// <summary>
    /// Standard Unity FixedUpdate, used for physics-related portal logic.
    /// </summary>
    void FixedUpdate();

    /// <summary>
    /// Checks if the specified portal is the one the object is currently "entering".
    /// </summary>
    /// <param name="portal">The portal to check.</param>
    /// <returns>True if it matches the current source portal.</returns>
    bool IsCurrentFromPortal(GameObject portal);

    /// <summary>
    /// Checks if the specified portal is the target destination for the current teleportation.
    /// </summary>
    /// <param name="portal">The portal to check.</param>
    /// <returns>True if it matches the current destination portal.</returns>
    bool IsCurrentToPortal(GameObject portal);
}
