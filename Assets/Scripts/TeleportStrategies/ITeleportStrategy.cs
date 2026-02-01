using UnityEngine;

public interface ITeleportStrategy
{
    void OnPortalStay(GameObject fromPortal, GameObject toPortal);
    void OnPortalExit();
    void OnPortalEnter(GameObject fromPortal, GameObject toPortal);
    void LateUpdate();
    void FixedUpdate();
}
