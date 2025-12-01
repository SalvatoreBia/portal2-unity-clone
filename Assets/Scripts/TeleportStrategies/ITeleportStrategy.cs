using UnityEngine;

public interface ITeleportStrategy
{
    void OnPortalStay(GameObject fromPortal, GameObject toPortal);
    void OnPortalExit();
    void OnPortalEnter();
    void LateUpdate();
}
