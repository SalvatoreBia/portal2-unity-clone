using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages the registration and retrieval of game objects.
/// Currently serves as a placeholder for advanced object tracking and duplication management.
/// </summary>
public class ObjectManager : MonoBehaviour, IGameManager {
    
    /// <summary> Internal list to track duplicated object pairs (e.g., originals and their clones). </summary>
    private List<(GameObject, GameObject)> _duplicated = new();

    /// <summary> Gets the current initialization status of the manager. </summary>
    public ManagerStatus status {get; private set;}

    /// <summary>
    /// Initializes the ObjectManager.
    /// </summary>
    public void Startup()
    {
        status = ManagerStatus.Started;
    }

    /// <summary>
    /// Retrieves a game object by its unique identifier.
    /// </summary>
    /// <param name="id">The unique ID of the object.</param>
    /// <returns>The matching GameObject, or null if not found.</returns>
    public GameObject GetObject(string id){
        return null;
    }
}