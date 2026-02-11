using UnityEngine;

// Strategy pattern per il comportamento di teletrasporto (player, prop, ecc.).
public interface ITeleportStrategy
{
    void OnPortalStay(GameObject fromPortal, GameObject toPortal);

    void OnPortalExit();

    void OnPortalEnter(GameObject fromPortal, GameObject toPortal);

    void LateUpdate();

    void FixedUpdate();

    bool IsCurrentFromPortal(GameObject portal);

    bool IsCurrentToPortal(GameObject portal);
}
