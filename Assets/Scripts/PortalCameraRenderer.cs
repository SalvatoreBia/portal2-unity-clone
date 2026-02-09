using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Handles the rendering lifecycle for all active portals in the scene.
/// Maintains a registry of active portals and triggers their rendering in LateUpdate.
/// </summary>
public class PortalCameraRenderer : MonoBehaviour
{
    /// <summary> List of all currently registered and active PortalLogic instances. </summary>
    private static List<PortalLogic> portals = new List<PortalLogic>();

    /// <summary>
    /// Static registration method for portals to add themselves to the render list.
    /// </summary>
    /// <param name="portal">The portal instance to register.</param>
    public static void RegisterPortal(PortalLogic portal)
    {
        if (!portals.Contains(portal))
        {
            portals.Add(portal);
        }
    }

    /// <summary>
    /// Static unregistration method for portals to remove themselves from the render list.
    /// </summary>
    /// <param name="portal">The portal instance to unregister.</param>
    public static void UnregisterPortal(PortalLogic portal)
    {
        if (portals.Contains(portal))
        {
            portals.Remove(portal);
        }
    }

    /// <summary>
    /// Triggers the portal rendering process after all other camera calculations are complete.
    /// </summary>
    void LateUpdate()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            RenderPortals(mainCam);
        }
    }

    /// <summary>
    /// Iterates through all registered portals and calls their individual Render methods.
    /// </summary>
    /// <param name="currentCamera">The main viewpoint camera.</param>
    private void RenderPortals(Camera currentCamera)
    {
        if (portals == null || currentCamera == null) return;
        
        for (int i = 0; i < portals.Count; i++)
        {
            if (portals[i] != null)
            {
                portals[i].Render();
            }
        }
    }
}
