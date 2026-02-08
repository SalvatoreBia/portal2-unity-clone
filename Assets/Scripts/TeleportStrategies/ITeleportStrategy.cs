using UnityEngine;

public interface ITeleportStrategy
{
    void OnPortalStay(GameObject fromPortal, GameObject toPortal);
    void OnPortalExit();
    void OnPortalEnter(GameObject fromPortal, GameObject toPortal);
    void LateUpdate();
    void FixedUpdate();

    // New methods to track portal association
    bool IsCurrentFromPortal(GameObject portal);
    bool IsCurrentToPortal(GameObject portal);
}
