using UnityEngine;

/// <summary>
/// Implements IGameManager to track the active orange and blue portals in the scene.
/// Acts as a central registry for accessing portal instances by color.
/// </summary>
public class PortalManager : MonoBehaviour, IGameManager
{
    /// <summary> Gets the current initialization status of the manager. </summary>
    public ManagerStatus status { get; private set; }

    /// <summary> Reference to the active orange portal GameObject. </summary>
    private GameObject _orangePortal;
    /// <summary> Reference to the active blue portal GameObject. </summary>
    private GameObject _bluePortal;

    /// <summary>
    /// Initializes the PortalManager and resets portal references.
    /// </summary>
    public void Startup()
    {
        status = ManagerStatus.Started;
        _orangePortal = null;
        _bluePortal = null;
    }

    /// <summary>
    /// Registers a portal GameObject under a specific color.
    /// </summary>
    /// <param name="portal">The portal GameObject to register.</param>
    /// <param name="color">The color identifier ("orange" or "blue").</param>
    public void SetPortal(GameObject portal, string color)
    {
        if (color == "orange")
        {
            _orangePortal = portal;
        }
        else if (color == "blue")
        {
            _bluePortal = portal;
        }
        else
        {
            Debug.LogWarning($"PortalManager: Attempted to set portal with unknown color '{color}'.");
        }
    }

    /// <summary>
    /// Retrieves the active portal GameObject for a specific color.
    /// </summary>
    /// <param name="color">The color identifier ("orange" or "blue").</param>
    /// <returns>The registered portal GameObject, or null if none is registered.</returns>
    public GameObject GetPortal(string color)
    {
        if (color == "orange")
        {
            return _orangePortal;
        }
        else if (color == "blue")
        {
            return _bluePortal;
        }
        else
        {
            Debug.LogWarning($"PortalManager: Attempted to get portal with unknown color '{color}'.");
            return null;
        }
    }
}