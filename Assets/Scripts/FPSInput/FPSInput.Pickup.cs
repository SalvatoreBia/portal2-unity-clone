using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles object pickup, drop, dragging,
/// and portal-aware raycasting for pickup.
/// </summary>
public partial class FPSInput
{
    // ===================== PICKUP INPUT =====================

    void HandlePickupInput()
    {
        // Premi una volta E: pickup o drop
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObj == null)
            {
                // Usiamo il nuovo Raycast che supporta i portali
                if (PortalRaycast(out RaycastHit hit, out bool throughPortal, out Transform hitSourcePortal, out Transform hitDestPortal))
                {
                    // Check if specific object forbids pickup
                    CompanionCube cube = hit.transform.GetComponent<CompanionCube>();
                    if (cube != null && !cube.CanPickup) return;

                    // Pickup
                    PickupObject(hit.transform.gameObject);

                    // Se abbiamo preso l'oggetto ATTRAVERSO un portale, attiviamo la logica Valve-style
                    if (throughPortal)
                    {
                        // === VALVE-STYLE: L'oggetto è dall'altra parte del portale ===
                        // hitSourcePortal = portale vicino al player
                        // hitDestPortal = portale vicino all'oggetto
                        _heldObjectOnOppositeSide = true;
                        _heldObjectPortal = hitSourcePortal.gameObject;
                        
                        Debug.Log($"[FPSInput] Picked up object through portal. Object on opposite side. Portal: {_heldObjectPortal.name}");
                        
                        // Manteniamo anche il vecchio sistema per compatibilità (ma non lo usiamo attivamente)
                        _currentSourcePortal = hitSourcePortal;
                        _currentDestPortal = hitDestPortal;
                        _portalHoldActive = true;
                        
                        // NON usiamo più l'ancora remota, il sistema Valve-style gestisce tutto in MoveDraggedObject
                        _activeHoldArea = holdArea; // Usiamo la holdArea normale, la trasformazione avviene in MoveDraggedObject
                        _activeRotationSource = transform;
                    }
                    else
                    {
                        // Pickup diretto (non attraverso portale) - reset stato
                        _heldObjectOnOppositeSide = false;
                        _heldObjectPortal = null;
                        _portalHoldActive = false;
                        _activeHoldArea = holdArea;
                        _activeRotationSource = transform;
                        _currentSourcePortal = null;
                        _currentDestPortal = null;
                    }
                }
            }
            else DropObject();
        }
    }

    // ===================== PORTAL RAYCAST =====================

    /// <summary>
    /// Esegue un raycast che può attraversare i portali.
    /// </summary>
    private bool PortalRaycast(out RaycastHit finalHit, out bool throughPortal, out Transform srcPortal, out Transform destPortal)
    {
        throughPortal = false;
        srcPortal = null;
        destPortal = null;
        finalHit = new RaycastHit();

        // 1. Raycast Iniziale - Usa RaycastAll per poter filtrare i cloni visuali
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        
        // Combiniamo draggableMask e portalMask per colpire entrambi
        LayerMask combinedMask = draggableMask | portalMask;

        RaycastHit[] hits = Physics.RaycastAll(ray, pickupRange, combinedMask);
        // Ordina per distanza
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            // Caso A: Abbiamo colpito un oggetto prendibile direttamente
            if (((1 << hit.collider.gameObject.layer) & draggableMask) != 0)
            {
                // Verifica extra: non è un portale? (se i layer si sovrappongono)
                if (hit.collider.GetComponentInParent<PortalLogic>() == null)
                {
                    // Ignora i cloni visuali (hanno nome che termina con "_")
                    if (hit.collider.gameObject.name.EndsWith("_"))
                    {
                        continue; // Passa al prossimo hit
                    }
                    
                    finalHit = hit;
                    return true;
                }
            }

            // Caso B: Abbiamo colpito un portale (o superficie portabile con portale attivo)
            PortalLogic portalLogic = hit.collider.GetComponentInParent<PortalLogic>();
            // Fallback: cerca nei figli (a volte il collider è sul padre)
            if (portalLogic == null) portalLogic = hit.collider.GetComponentInChildren<PortalLogic>();

            if (portalLogic != null && portalLogic.IsActive())
            {
                GameObject otherPortalObj = portalLogic.GetOtherPortal();
                if (otherPortalObj != null)
                {
                    // Troviamo il portale di destinazione
                    PortalLogic otherLogic = otherPortalObj.GetComponent<PortalLogic>();
                    if (otherLogic != null && otherLogic.IsActive())
                    {
                        // Calcoliamo la trasformazione del raggio
                        Transform entryT = portalLogic.transform;
                        Transform exitT = otherPortalObj.transform;

                        // Punto di ingresso relativo
                        Vector3 hitPointLocal = entryT.InverseTransformPoint(hit.point);
                        // Punto di uscita relativo (mirroring X e Z standard Portal)
                        Vector3 exitPointLocal = new Vector3(-hitPointLocal.x, hitPointLocal.y, -hitPointLocal.z);
                        Vector3 rayStartPos = exitT.TransformPoint(exitPointLocal);

                        // Direzione relativa
                        Vector3 localDir = entryT.InverseTransformDirection(ray.direction);
                        Vector3 localDirExit = new Vector3(-localDir.x, localDir.y, -localDir.z); 
                        Vector3 rayDir = exitT.TransformDirection(localDirExit);

                        // Distanza rimanente
                        float distanceLeft = pickupRange - hit.distance;

                        // 2. Raycast Secondario (dall'altra parte) - Usa RaycastAll per filtrare cloni
                        RaycastHit[] hits2 = Physics.RaycastAll(rayStartPos, rayDir, distanceLeft, draggableMask);
                        System.Array.Sort(hits2, (a, b) => a.distance.CompareTo(b.distance));

                        foreach (RaycastHit hit2 in hits2)
                        {
                            // Ignora i cloni visuali (hanno nome che termina con "_")
                            if (hit2.collider.gameObject.name.EndsWith("_"))
                            {
                                continue;
                            }
                            
                            finalHit = hit2;
                            throughPortal = true;
                            srcPortal = entryT;
                            destPortal = exitT;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    // ===================== PICKUP / DROP =====================

    public void PickupObject(GameObject pickObj)
    {
        heldObjRb = pickObj.GetComponent<Rigidbody>();
        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
            heldObj = pickObj;

            // IGNORA COLLISIONI TRA PLAYER E OGGETTO
            Collider objCol = heldObj.GetComponent<Collider>();
            if (_playerCollider != null && objCol != null)
            {
                Physics.IgnoreCollision(_playerCollider, objCol, true);
            }

            TeleportableObject teleportable = heldObj.GetComponent<TeleportableObject>();
            if (teleportable != null)
            {
                teleportable.isHeld = true;
            }

            // Notify Manager
            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(true);
            }
            Managers.GameMenu.ShowTooltip("Press E to release"); 
            Managers.Player.SoundCommunicator?.PlayHoldSound();

            // NON resettare lo stato qui - HandlePickupInput lo setta DOPO questa chiamata
            // se l'oggetto è stato preso attraverso un portale
        }
    }

    void DropObject()
    {
        if (heldObjRb != null)
        {
            if (heldObj != null)
            {
                // RIPRISTINA COLLISIONI PRIMA DI PERDERE RIFERIMENTO
                Collider objCol = heldObj.GetComponent<Collider>();
                if (_playerCollider != null && objCol != null)
                {
                    Physics.IgnoreCollision(_playerCollider, objCol, false);
                }

                TeleportableObject teleportable = heldObj.GetComponent<TeleportableObject>();
                if (teleportable != null)
                {
                    teleportable.isHeld = false;
                }
                
                // Salva riferimento e tempo per logica Jump/GroundCheck
                _lastHeldObj = heldObj;
                _lastDropTime = Time.time;
            }

            // Reset Valve-style portal state
            _heldObjectOnOppositeSide = false;
            _heldObjectPortal = null;
            _portalHoldActive = false;
            _activeHoldArea = holdArea;
            _activeRotationSource = transform;
            _currentSourcePortal = null;
            _currentDestPortal = null;
            _remoteHoldAnchorObj.SetActive(false);

            heldObjRb.useGravity = true;
            heldObjRb.linearDamping = 0.1f;
            heldObjRb.constraints = RigidbodyConstraints.None;
            
            // Limit release velocity
            if (heldObjRb.linearVelocity.magnitude > maxThrowVelocity)
            {
                heldObjRb.linearVelocity = heldObjRb.linearVelocity.normalized * maxThrowVelocity;
            }

            heldObjRb.transform.parent = null;
            heldObj = null;
            heldObjRb = null;

            // Notify Manager
            if (Managers.Player != null && Managers.Player is PlayerManager pm)
            {
                pm.SetHoldingObject(false);
            }
            
            Managers.Player.SoundCommunicator?.StopHoldSound();
        }
    }

    /// <summary>
    /// Force drops the currently held object. Called externally when the held object
    /// is teleported separately from the player (e.g., prop crosses portal before player).
    /// </summary>
    public void ForceDropObject()
    {
        DropObject();
    }

    /// <summary>
    /// Cleans up the hold state without accessing the held object's properties (which might be destroyed).
    /// Used when the held object is destroyed externally (e.g. Emancipation Grill).
    /// </summary>
    public void ForceClearHoldState()
    {
        heldObj = null;
        heldObjRb = null;
        _lastHeldObj = null;

        // Reset all portal holding flags
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
        _portalHoldActive = false;
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _currentSourcePortal = null;
        _currentDestPortal = null;
        if (_remoteHoldAnchorObj != null) _remoteHoldAnchorObj.SetActive(false);

        // Notify Manager
        if (Managers.Player != null && Managers.Player is PlayerManager pm)
        {
            pm.SetHoldingObject(false);
        }

        Managers.Player.SoundCommunicator?.StopHoldSound();
    }

    // ===================== ACCESSORS =====================

    public GameObject GetHeldObject()
    {
        return heldObj;
    }

    public Transform GetHoldArea()
    {
        return holdArea;
    }

    // ===================== DRAGGING =====================

    void MoveDraggedObject()
    {
        if (_activeHoldArea == null) return; // rotation source può essere null se usiamo transform

        // --- VALVE-STYLE: Se l'oggetto è dall'altra parte di un portale ---
        if (_heldObjectOnOppositeSide && _heldObjectPortal != null)
        {
            // Trova il portale linked
            PortalLogic portalLogic = _heldObjectPortal.GetComponent<PortalLogic>();
            if (portalLogic != null && portalLogic.IsActive())
            {
                GameObject otherPortal = portalLogic.GetOtherPortal();
                if (otherPortal != null)
                {
                    // Calcola la posizione target attraverso la trasformazione del portale
                    // Il player è vicino a _heldObjectPortal, l'oggetto è vicino a otherPortal
                    Transform srcPortal = _heldObjectPortal.transform;
                    Transform dstPortal = otherPortal.transform;
                    
                    // Posizione del holdArea relativa al portale del player
                    Vector3 localHoldPos = srcPortal.InverseTransformPoint(holdArea.position);
                    // Mirror X e Z
                    Vector3 mirroredPos = new Vector3(-localHoldPos.x, localHoldPos.y, -localHoldPos.z);
                    // Trasforma nello spazio del portale di destinazione (dove sta l'oggetto)
                    Vector3 targetPos = dstPortal.TransformPoint(mirroredPos);
                    
                    // Calcola rotazione target
                    Quaternion srcRot = Quaternion.LookRotation(-srcPortal.forward, srcPortal.up);
                    Quaternion dstRot = Quaternion.LookRotation(dstPortal.forward, dstPortal.up);
                    Quaternion rotDelta = dstRot * Quaternion.Inverse(srcRot);
                    Quaternion targetRot = rotDelta * holdArea.rotation;
                    
                    // Applica forza verso il target (attraverso il portale)
                    if (Vector3.Distance(heldObj.transform.position, targetPos) > HOLD_POSITION_THRESHOLD)
                    {
                        Vector3 toTarget = (targetPos - heldObj.transform.position);
                        heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
                    }
                    
                    heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, targetRot, Time.fixedDeltaTime * HOLD_ROTATION_LERP_SPEED));
                    return;
                }
            }
            
            // Se arriviamo qui, il portale non è più valido - drop the object
            Debug.Log("[FPSInput] Portal no longer valid while holding object on opposite side. Dropping.");
            DropObject();
            return;
        }

        // --- NUOVO: Aggiorna posizione Ancora Remota se necessario ---
        if (_portalHoldActive && _remoteHoldAnchorObj.activeSelf && _currentSourcePortal != null && _currentDestPortal != null)
        {
            // Calcoliamo dove deve essere l'ancora fantasma dall'altra parte
            // 1. Posizione della holdArea "vera" relativa al portale di entrata
            Vector3 localHoldPos = _currentSourcePortal.InverseTransformPoint(holdArea.position);
            // 2. Ruota di 180° su X e Z (mirroring standard dei portali)
            Vector3 mirroredPos = new Vector3(-localHoldPos.x, localHoldPos.y, -localHoldPos.z);
            // 3. Trasforma nello spazio del portale di uscita
            _remoteHoldAnchor.position = _currentDestPortal.TransformPoint(mirroredPos);
            
            // Aggiorna anche rotazione per allineamento
            Quaternion srcRot = Quaternion.LookRotation(-_currentSourcePortal.forward, _currentSourcePortal.up);
            Quaternion dstRot = Quaternion.LookRotation(_currentDestPortal.forward, _currentDestPortal.up);
            Quaternion rotDelta = dstRot * Quaternion.Inverse(srcRot);
            _remoteHoldAnchor.rotation = rotDelta * holdArea.rotation;
        }
        // -------------------------------------------------------------

        if (Vector3.Distance(heldObj.transform.position, _activeHoldArea.position) > HOLD_POSITION_THRESHOLD)
        {
            Vector3 toTarget = (_activeHoldArea.position - heldObj.transform.position);
            heldObjRb.AddForce(toTarget * pickupForce, ForceMode.Acceleration);
        }

        Transform rotSource = (_activeRotationSource != null) ? _activeRotationSource : transform;
        Quaternion finalTargetRot = rotSource.rotation;
        heldObjRb.MoveRotation(Quaternion.Lerp(heldObj.transform.rotation, finalTargetRot, Time.fixedDeltaTime * HOLD_ROTATION_LERP_SPEED));
    }
}
