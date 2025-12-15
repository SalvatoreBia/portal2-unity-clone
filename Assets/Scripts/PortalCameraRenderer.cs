using UnityEngine;

public class PortalCameraRenderer : MonoBehaviour
{
    private static System.Collections.Generic.List<PortalLogic> portals = new System.Collections.Generic.List<PortalLogic>();

    void Awake()
    {
        // portals = FindObjectsOfType<PortalLogic>();
        // No longer finding on awake, using registration
    }

    public static void RegisterPortal(PortalLogic portal)
    {
        if (!portals.Contains(portal))
        {
            portals.Add(portal);
        }
    }

    public static void UnregisterPortal(PortalLogic portal)
    {
        if (portals.Contains(portal))
        {
            portals.Remove(portal);
        }
    }

    void LateUpdate()
    {
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            RenderPortals(mainCam);
        }
    }

    void RenderPortals(Camera currentCamera)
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
