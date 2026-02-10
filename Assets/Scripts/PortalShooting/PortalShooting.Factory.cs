using System;
using UnityEngine;

/// <summary>
/// Creazione e distruzione dei portali, calcolo delle dimensioni dal prefab.
///
/// InstantiatePortal gestisce l'intero ciclo: distrugge il vecchio portale (se esiste),
/// notifica l'altro portale del cambio, istanzia il prefab, assegna il colore e
/// registra il portale nel PortalManager.
///
/// Le dimensioni (altezza, larghezza, spessore della cornice, offset dalla superficie)
/// vengono calcolate automaticamente dal prefab a runtime, istanziandone una copia
/// temporanea per misurare i bounds dei renderer.
/// </summary>
public partial class PortalShooting
{
    private void InstantiatePortal(Vector3 position, Quaternion rotation, string portalColor, Material portalMaterial, Transform parent)
    {
        GameObject portalRef = Managers.Portal.GetPortal(portalColor);
        
        // Notifica tutti prima di distruggere il vecchio portale per evitare race condition
        if (portalRef != null)
        {
            PortalLogic oldLogic = portalRef.GetComponent<PortalLogic>();
            if (oldLogic != null)
            {
                Debug.Log($"[PORTAL_SHOOTING] Notifying teleportables before destroying {portalColor} portal.");
                oldLogic.NotifyTeleportablesBeforeDestruction();
            }
            
            string otherColor = (portalColor == "blue") ? "orange" : "blue";
            GameObject otherPortal = Managers.Portal.GetPortal(otherColor);
            
            if (otherPortal != null)
            {
                PortalLogic otherLogic = otherPortal.GetComponent<PortalLogic>();
                if (otherLogic != null)
                {
                    Debug.Log($"[PORTAL_SHOOTING] Notifying {otherColor} portal that {portalColor} is being replaced.");
                    otherLogic.ClearOtherPortal();
                }
            }
            
            Destroy(portalRef);
        }

        portalRef = Instantiate(_portalPrefab, position, rotation);

        PortalLogic logic = portalRef.GetComponent<PortalLogic>();
        logic.AssignColor(portalMaterial);

        portalRef.transform.SetParent(parent, true);
        Managers.Portal.SetPortal(portalRef, portalColor);

        if (Managers.GameMenu != null)
        {
            if (portalColor == "blue")
            {
                Managers.GameMenu.PlaceBluePortal();
            }
            else if (portalColor == "orange")
            {
                Managers.GameMenu.PlaceOrangePortal();
            }
        }
    }

    /// <summary>
    /// Crea il proiettile visivo (un cubo) che viaggerà fino alla superficie.
    /// Il componente PortalProjectile gestisce il volo e chiama ProcessPortalHit al contatto.
    /// </summary>
    private void FireProjectile(Material portalMaterial, string portalColor)
    {
        GameObject proj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        proj.name = "PortalProjectile_" + portalColor;
        proj.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
        
        proj.transform.position = _camera.transform.position + _camera.transform.forward * 0.5f;
        proj.transform.rotation = _camera.transform.rotation;

        Collider col = proj.GetComponent<Collider>();
        if (col) Destroy(col);

        Renderer rend = proj.GetComponent<Renderer>();
        if (rend) rend.material = portalMaterial;

        PortalProjectile pp = proj.AddComponent<PortalProjectile>();
        pp.Speed = 100f; 
        pp.PortalMaterial = portalMaterial;
        pp.PortalColor = portalColor;
        pp.PortalShooting = this;
        pp.HitMask = hitMask;
    }

    // ──────────────────────────────────────────────
    //  Calcolo dimensioni dal prefab
    // ──────────────────────────────────────────────

    /// <summary>
    /// Legge le dimensioni del portale dal prefab (BoxCollider + Renderer bounds).
    /// Chiamato in Start().
    /// </summary>
    private void GetPortalDimensionsFromPrefab()
    {
        if (_portalPrefab == null)
        {
            SetDefaultPortalDimensions();
            return;
        }

        Vector3 prefabScale = _portalPrefab.transform.localScale;
        BoxCollider collider = _portalPrefab.GetComponentInChildren<BoxCollider>();

        if (collider != null)
        {
            portalHeight = collider.size.y * prefabScale.y;
            portalWidth = collider.size.x * prefabScale.x;
            portalDepth = collider.size.z * prefabScale.z;
        }
        else
        {
            SetDefaultPortalDimensions();
        }

        CalculateFrameThickness(collider, prefabScale);
    }

    private void SetDefaultPortalDimensions()
    {
        portalHeight = 3.0f;
        portalWidth = 2.0f;
        portalDepth = 0.2f;
        CalculateDefaultSurfaceOffset();
    }

    /// <summary>
    /// Calcola lo spessore della cornice istanziando temporaneamente il prefab
    /// e confrontando i bounds dei renderer con quelli del collider.
    /// Lo "surfaceOffset" determina quanto il portale deve essere staccato dal muro
    /// per non compenetrare la geometria.
    /// </summary>
    private void CalculateFrameThickness(BoxCollider collider, Vector3 prefabScale)
    {
        GameObject temp = null;
        try
        {
            temp = Instantiate(_portalPrefab);
            temp.SetActive(false);
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;

            Renderer[] rends = temp.GetComponentsInChildren<Renderer>(true);
            if (rends == null || rends.Length == 0)
            {
                CalculateDefaultSurfaceOffset();
                return;
            }

            Bounds combined = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                combined.Encapsulate(rends[i].bounds);
            }

            Vector3 boundsSize = combined.size;
            portalHeight = Mathf.Max(portalHeight, boundsSize.y);
            portalWidth = Mathf.Max(portalWidth, boundsSize.x);
            portalDepth = Mathf.Max(portalDepth, boundsSize.z);

            if (collider != null)
            {
                Vector3 colliderWorldSize = new Vector3(
                    collider.size.x * prefabScale.x,
                    collider.size.y * prefabScale.y,
                    collider.size.z * prefabScale.z
                );

                portalFrameThicknessX = Mathf.Max(0f, boundsSize.x - colliderWorldSize.x) * 0.5f;
                portalFrameThicknessY = Mathf.Max(0f, boundsSize.y - colliderWorldSize.y) * 0.5f;
                portalFrameThicknessZ = Mathf.Max(0f, boundsSize.z - colliderWorldSize.z) * 0.5f;
            }
            else
            {
                portalFrameThicknessX = Mathf.Max(0f, boundsSize.x - portalWidth) * 0.5f;
                portalFrameThicknessY = Mathf.Max(0f, boundsSize.y - portalHeight) * 0.5f;
                portalFrameThicknessZ = Mathf.Max(0f, boundsSize.z - portalDepth) * 0.5f;
            }

            float pivotOffset = combined.center.z; 
            float backFaceOffset = pivotOffset + (boundsSize.z * 0.5f); 

            const float SURFACE_BUFFER = 0.01f;
            surfaceOffset = backFaceOffset + SURFACE_BUFFER;
        }
        catch (Exception)
        {
            CalculateDefaultSurfaceOffset();
        }
        finally
        {
            if (temp != null)
            {
                Destroy(temp);
            }
        }
    }

    private void CalculateDefaultSurfaceOffset()
    {
        const float SURFACE_BUFFER = 0.01f;
        surfaceOffset = (portalDepth * 0.5f) + SURFACE_BUFFER;
    }

    /// <summary>
    /// Distrugge entrambi i portali (blue e orange).
    /// </summary>
    public void DestroyPortals()
    {
        GameObject bluePortal = Managers.Portal.GetPortal("blue");
        if (bluePortal != null)
        {
            Destroy(bluePortal);
            Managers.Portal.SetPortal(null, "blue");
            if (Managers.GameMenu != null) Managers.GameMenu.UnplaceBluePortal();
        }
        GameObject orangePortal = Managers.Portal.GetPortal("orange");
        if (orangePortal != null)
        {
            Destroy(orangePortal);
            Managers.Portal.SetPortal(null, "orange");
            if (Managers.GameMenu != null) Managers.GameMenu.UnplaceOrangePortal();
        }
    }
}
